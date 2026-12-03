"""Verify OTLP traces returned by Jaeger's v3 query API against the local SDK export."""

import argparse
import json
from pathlib import Path
import re
import time
from urllib.error import URLError
from urllib.parse import urlsplit
from urllib.request import ProxyHandler, build_opener

import verify_local_signals as local

OPENER = build_opener(ProxyHandler({}))
SERVICES = {"dotnet-guide-triage-api", "dotnet-guide-evidence-api"}
KINDS = {"Internal": 1, "Server": 2, "Client": 3}
STATUSES = {"Unset": 0, "Ok": 1, "Error": 2}


def local_url(value, path):
    url = urlsplit(value)
    assert url.scheme == "http" and url.hostname == "127.0.0.1" and url.port
    assert not url.username and not url.password and not url.query and not url.fragment
    assert url.path in path
    return value.rstrip("/")


def get(url):
    with OPENER.open(url, timeout=2) as response:
        assert response.status == 200
        return response.read()


def wait_for(url, parse):
    deadline = time.monotonic() + 15
    while True:
        try:
            content = get(url)
            return content, parse(content)
        except (URLError, ValueError) as error:
            if time.monotonic() >= deadline:
                raise RuntimeError(f"Jaeger did not return the expected data at {url}") from error
            time.sleep(0.15)


def ui_title(content):
    title = re.search(rb"<title>([^<]+)</title>", content, re.IGNORECASE)
    if not title or b"Jaeger" not in title.group(1):
        raise ValueError("Jaeger UI title was absent")
    return title.group(1).decode()


def json_objects(content):
    remaining = content.decode("utf-8").strip()
    decoder = json.JSONDecoder()
    while remaining:
        document, end = decoder.raw_decode(remaining)
        yield document
        remaining = remaining[end:].lstrip()


def trace_spans(content, expected_count=8):
    documents = list(json_objects(content))
    spans = {}
    for document in documents:
        if "result" not in document:
            raise ValueError(f"No result in Jaeger response: {document}")
        for resource_spans in document["result"]["resourceSpans"]:
            resource = attributes(resource_spans["resource"]["attributes"])
            for scope_spans in resource_spans["scopeSpans"]:
                scope = scope_spans["scope"]["name"]
                for span in scope_spans["spans"]:
                    assert span["spanId"] not in spans, "Duplicate span returned by Jaeger."
                    spans[span["spanId"]] = (resource["service.name"], scope, span)
    if len(spans) < expected_count:
        raise ValueError(f"Expected the complete trace, received {len(spans)} spans")
    assert len(spans) == expected_count
    return documents, spans


def attributes(items):
    def decode(value):
        kind, content = next(iter(value.items()))
        return int(content) if kind == "intValue" else content

    return {item["key"]: decode(item["value"]) for item in items}


def validate_trace(content, expected):
    documents, indexed_spans = trace_spans(content)
    assert not list(local.scan_fields(documents)), "Unexpected synthetic marker in a Jaeger query result."
    assert indexed_spans.keys() == {span["spanId"] for span in expected}

    for span in expected:
        service, scope, returned = indexed_spans[span["spanId"]]
        assert service == span["resource"]["service.name"] and scope == span["source"]
        assert returned["traceId"] == span["traceId"] and returned["name"] == span["name"]
        assert returned.get("parentSpanId", "0" * 16) == span["parentSpanId"], "Jaeger parent span ID differs from the SDK."
        assert returned["kind"] == KINDS[span["kind"]]
        assert returned.get("status", {}).get("code", 0) == STATUSES[span["status"]]
        exported_attributes = attributes(returned.get("attributes", []))
        for name in ("http.response.status_code", "error.type", "dotnet_guide.evidence.outcome",
                     "gen_ai.response.id", "gen_ai.usage.input_tokens", "gen_ai.usage.output_tokens"):
            assert exported_attributes.get(name) == span["attributes"].get(name), (span["name"], name)
        start = int(returned["startTimeUnixNano"])
        end = int(returned["endTimeUnixNano"])
        assert abs(start / 1000 - span["startUnixMicroseconds"]) <= 1000
        assert abs((end - start) / 1_000_000 - span["durationMilliseconds"]) <= 1


def matching_spans(root, trace_id):
    return [
        span for role in ("triage", "evidence")
        for span in local.read_spans(root / role / "spans.jsonl")
        if span["traceId"] == trace_id
    ]


def verify(root, query_url=None):
    local.verify(root)
    jaeger = root / "jaeger"
    if query_url:
        jaeger.mkdir()
        _, title = wait_for(query_url + "/", ui_title)
        services, _ = wait_for(query_url + "/api/v3/services", json.loads)
        (jaeger / "services.json").write_bytes(services)
        (jaeger / "ui.json").write_text(json.dumps({"status": 200, "title": title}) + "\n", encoding="utf-8")
    assert set(local.read_json(jaeger / "services.json")["services"]) >= SERVICES
    ui = local.read_json(jaeger / "ui.json")
    assert ui["status"] == 200 and "Jaeger" in ui["title"]

    summary = {}
    for case in local.SCENARIOS:
        replies = local.read_json(root / case / "http-responses.json")
        cases = []
        for index, reply in enumerate(replies, start=1):
            trace_id = reply["body"]["traceId"]
            assert re.fullmatch(r"[0-9a-f]{32}", trace_id)
            filename = f"{case}-{index}.jsonl"
            path = jaeger / filename
            expected = matching_spans(root / case, trace_id)
            if query_url:
                content, _ = wait_for(f"{query_url}/api/v3/traces/{trace_id}", trace_spans)
                path.write_bytes(content)
                _, title = wait_for(f"{query_url}/trace/{trace_id}", ui_title)
                assert title == ui["title"]
            validate_trace(path.read_bytes(), expected)
            evidence = next(span for span in expected if span["resource"]["service.name"] == "dotnet-guide-evidence-api")
            record = {
                "traceId": trace_id,
                "queryPath": f"/api/v3/traces/{trace_id}",
                "uiPath": f"/trace/{trace_id}",
                "spanCount": len(expected),
                "errorSpans": [span["name"] for span in expected if span["status"] == "Error"],
                "evidenceHttpStatus": evidence["attributes"]["http.response.status_code"],
                "evidenceDurationMilliseconds": evidence["durationMilliseconds"],
                "capture": filename,
            }
            cases.append(record)
        summary[case] = cases
        print(f"PASS Jaeger {case}: {len(cases)} stored traces × 8 matching spans")
    print("PASS both Jaeger services listed and query results matched IDs, links, durations, statuses, and selected attributes")
    return summary


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--app", type=Path)
    parser.add_argument("--otlp")
    parser.add_argument("--query")
    args = parser.parse_args()
    root = args.directory.resolve()

    if args.app:
        if not args.otlp or not args.query:
            parser.error("A live run needs --otlp and --query.")
        otlp = local_url(args.otlp, {"/v1/traces"})
        query = local_url(args.query, {"", "/"})
        wait_for(query + "/", ui_title)
        for case in local.SCENARIOS:
            local.exercise(args.app.resolve(), root / case, case, otlp)
            for role in ("triage", "evidence"):
                ready = local.read_json(root / case / role / "ready.json")
                assert ready["otlpEndpoint"] == otlp
        summary = verify(root, query)
        (root / "jaeger-summary.json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    else:
        assert local.read_json(root / "jaeger-summary.json") == verify(root)
    print("PASS six traces ingested through OTLP and verified through the Jaeger v3 query API")
