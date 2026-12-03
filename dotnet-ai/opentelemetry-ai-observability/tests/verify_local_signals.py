"""Verify real metrics exported by the pinned .NET AI and OpenTelemetry stack."""

import argparse
from contextlib import ExitStack, contextmanager
import json
import math
import os
from pathlib import Path
import re
import subprocess
import time
from urllib.parse import urlsplit
from urllib.request import ProxyHandler, Request, build_opener

SCENARIOS = ("healthy", "slow", "failed")
REQUEST_COUNT = 2
DELAY_MS = 1200
INCIDENT = "checkout-api"
AI_SOURCE = "Experimental.Microsoft.Extensions.AI"
MARKERS = tuple(f"DG_OBSERVABILITY_{field}_CANARY" for field in
                ("PROMPT", "TOOL_ARGUMENT", "TOOL_RESULT", "EVIDENCE_BODY", "RESPONSE"))


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def read_spans(path):
    return [json.loads(line) for line in path.read_text(encoding="utf-8").splitlines()]


@contextmanager
def service(dll, root, role, *arguments, otlp_endpoint=None, scenario=None, model_endpoint=None, model_id=None):
    output = root / role
    output.mkdir()
    environment = os.environ.copy()
    # Keep host-specific resource metadata out of the standalone evidence.
    environment.pop("OTEL_RESOURCE_ATTRIBUTES", None)
    environment.pop("OTEL_SERVICE_NAME", None)
    environment["OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT"] = "true"
    for key in ("DOTNET_GUIDE_OTLP_TRACES_ENDPOINT", "DOTNET_GUIDE_MODEL_ENDPOINT", "DOTNET_GUIDE_MODEL_ID"):
        environment.pop(key, None)
    if otlp_endpoint:
        environment["DOTNET_GUIDE_OTLP_TRACES_ENDPOINT"] = otlp_endpoint
    if model_endpoint:
        environment["DOTNET_GUIDE_MODEL_ENDPOINT"] = model_endpoint
        environment["DOTNET_GUIDE_MODEL_ID"] = model_id
    environment.pop("DOTNET_GUIDE_EVIDENCE_SCENARIO", None)
    if scenario is not None:
        environment["DOTNET_GUIDE_EVIDENCE_SCENARIO"] = scenario
    with (output / "process.log").open("w", encoding="utf-8") as log:
        process = subprocess.Popen(
            ["dotnet", str(dll), role, str(output), *arguments],
            stdout=log, stderr=subprocess.STDOUT, env=environment
        )
        try:
            ready_file = output / "ready.json"
            deadline = time.monotonic() + 20
            while not ready_file.exists():
                if process.poll() is not None or time.monotonic() >= deadline:
                    raise RuntimeError(f"{role} did not start. See {output / 'process.log'}.")
                time.sleep(0.05)
            ready = read_json(ready_file)
            assert ready["role"] == role and ready["pid"] == process.pid
            address = urlsplit(ready["url"])
            assert address.scheme == "http" and address.hostname == "127.0.0.1" and address.port
            yield ready
        finally:
            if process.poll() is None:
                process.terminate()
                try:
                    process.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()
            if process.returncode != 0:
                raise RuntimeError(f"{role} exited with {process.returncode}. See {output / 'process.log'}.")


def exercise(dll, root, scenario, otlp_endpoint=None):
    root.mkdir()
    with ExitStack() as stack:
        evidence = stack.enter_context(service(dll, root, "evidence", otlp_endpoint=otlp_endpoint, scenario=scenario))
        triage = stack.enter_context(service(dll, root, "triage", evidence["url"], otlp_endpoint=otlp_endpoint))
        opener = build_opener(ProxyHandler({}))
        question = {"question": f"Why did checkout-api errors spike? {MARKERS[0]}"}
        url = triage["url"] + f"/triage/{INCIDENT}"
        responses = []
        for _ in range(REQUEST_COUNT):
            request = Request(url, data=json.dumps(question).encode(), method="POST",
                              headers={"Content-Type": "application/json"})
            with opener.open(request, timeout=12) as reply:
                responses.append({"status": reply.status, "body": json.loads(reply.read())})
        (root / "http-request.json").write_text(json.dumps(
            {"method": "POST", "url": url, "body": question, "repetitions": REQUEST_COUNT}, indent=2) + "\n", encoding="utf-8")
        (root / "http-responses.json").write_text(json.dumps(responses, indent=2) + "\n", encoding="utf-8")


def verify_case(root):
    failed = root.name == "failed"
    downstream_code = 503 if failed else 200
    triage_ready = read_json(root / "triage" / "ready.json")
    evidence_ready = read_json(root / "evidence" / "ready.json")
    assert triage_ready["role"] == "triage" and evidence_ready["role"] == "evidence"
    assert triage_ready["pid"] != evidence_ready["pid"]
    assert triage_ready["url"] != evidence_ready["url"]
    assert triage_ready["captureEnvironment"] == evidence_ready["captureEnvironment"] == "true"
    triage = read_spans(root / "triage" / "spans.jsonl")
    evidence = read_spans(root / "evidence" / "spans.jsonl")
    assert len(triage) == REQUEST_COUNT * 7 and len(evidence) == REQUEST_COUNT
    assert all(span["resource"]["service.name"] == "dotnet-guide-triage-api"
               and span["processId"] == triage_ready["pid"] for span in triage)
    assert all(span["resource"]["service.name"] == "dotnet-guide-evidence-api"
               and span["processId"] == evidence_ready["pid"] for span in evidence)

    request = read_json(root / "http-request.json")
    assert request["method"] == "POST" and request["url"] == triage_ready["url"] + f"/triage/{INCIDENT}"
    assert request["repetitions"] == REQUEST_COUNT and MARKERS[0] in request["body"]["question"]
    responses = read_json(root / "http-responses.json")
    ids = {response["body"]["traceId"] for response in responses}
    assert len(responses) == len(ids) == REQUEST_COUNT
    assert ids == {span["traceId"] for span in [*triage, *evidence]}

    traces = []
    for response in responses:
        trace_id = response["body"]["traceId"]
        receiver, = (span for span in evidence if span["traceId"] == trace_id)
        trace = verify_trace([span for span in triage if span["traceId"] == trace_id],
                             receiver, evidence_ready["url"], response, failed, downstream_code)
        traces.append(trace)
    assert all(topology(trace) == topology(traces[0]) for trace in traces)
    print(f"PASS {root.name}: {REQUEST_COUNT} successful Triage responses with the expected eight-span trace")
    return traces


def verify_trace(triage, receiver, evidence_url, response, failed, downstream_code):
    server, = (span for span in triage if span["kind"] == "Server")
    lookup, = (span for span in triage if span["source"] == "DotnetGuide.Triage")
    client, = (span for span in triage if span["source"] == "System.Net.Http" and span["kind"] == "Client")
    ai = [span for span in triage if span["source"] == AI_SOURCE]
    assert len(ai) == 4
    orchestration, = (span for span in ai if span["name"] == "orchestrate_tools")
    tool, = (span for span in ai if span["name"] == "execute_tool lookup_evidence")
    model_calls = [span for span in ai if span["name"] == "chat scripted-model"]
    first, final = sorted(model_calls, key=lambda span: span["attributes"]["gen_ai.response.id"])

    spans = [*triage, receiver]
    trace_id = server["traceId"]
    assert re.fullmatch(r"[0-9a-f]{32}", trace_id) and int(trace_id, 16)
    assert all(span["traceId"] == trace_id for span in spans)
    assert all(re.fullmatch(r"[0-9a-f]{16}", span["spanId"]) and int(span["spanId"], 16) for span in spans)
    assert len({span["spanId"] for span in spans}) == 8
    assert server["parentSpanId"] == "0" * 16
    assert lookup["name"] == "dotnet-guide.triage.evidence_lookup" and lookup["kind"] == "Internal"
    assert tool["kind"] == orchestration["kind"] == "Internal" and receiver["kind"] == "Server"
    assert_parent(orchestration, server)
    for span in (first, tool, final):
        assert_parent(span, orchestration)
    assert_parent(lookup, tool)
    assert_parent(client, lookup)
    assert_parent(receiver, client)
    assert triage.index(first) < triage.index(client) < triage.index(lookup) < triage.index(tool) < triage.index(final)
    assert tool["attributes"]["gen_ai.tool.name"] == "lookup_evidence"
    assert tool["attributes"]["gen_ai.tool.call.id"] == "telemetry-evidence-call"

    for number, model_span, finish_reason in [(1, first, "tool_calls"), (2, final, "stop")]:
        attrs = model_span["attributes"]
        assert model_span["kind"] == "Client"
        assert attrs["gen_ai.operation.name"] == "chat" and attrs["gen_ai.provider.name"] == "dotnet-guide-scripted"
        assert attrs["gen_ai.request.model"] == attrs["gen_ai.response.model"] == "scripted-model"
        assert attrs["gen_ai.response.id"] == f"scripted-response-{number}"
        assert (attrs["gen_ai.usage.input_tokens"], attrs["gen_ai.usage.output_tokens"]) == (11, 7)
        assert json.loads(attrs["gen_ai.response.finish_reasons"]) == [finish_reason]

    expected_lookup_tags = {
        "dotnet_guide.evidence.http_status_code": downstream_code,
        "dotnet_guide.evidence.outcome": "unavailable" if failed else "available",
    }
    if failed:
        expected_lookup_tags["error.type"] = "evidence_unavailable"
    assert lookup["status"] == ("Error" if failed else "Ok")
    assert lookup["attributes"] == expected_lookup_tags
    assert lookup["statusDescription"] is None and lookup["events"] == []

    assert tool["status"] == ("Error" if failed else "Unset"), "Incorrect tool span status."
    assert tool["attributes"].get("error.type") == ("evidence_unavailable" if failed else None)
    assert all(span["status"] == "Unset" for span in (orchestration, first, final))
    for span, method, code in [(server, "POST", 200), (client, "GET", downstream_code),
                               (receiver, "GET", downstream_code)]:
        assert span["status"] == ("Error" if code == 503 else "Unset")
        assert span["attributes"]["http.request.method"] == method
        assert span["attributes"]["http.response.status_code"] == code
        assert span["attributes"].get("error.type") == ("503" if code == 503 else None)
    assert server["attributes"]["http.route"] == "/triage/{incidentId}"
    assert receiver["attributes"]["http.route"] == "/evidence/{incidentId}"
    assert client["attributes"]["url.full"] == evidence_url + f"/evidence/{INCIDENT}"

    assert response["status"] == 200
    body = response["body"]
    assert body["evidenceAvailable"] is (not failed)
    assert body["probe"] == {
        "modelCalls": 2, "toolCalls": 1, "sawPrompt": True,
        "sawToolArgument": True, "sawToolResult": True, "sawEvidence": not failed,
        "sawUnavailableEvidence": failed,
    }
    assert body["processId"] == server["processId"]
    assert body["traceId"] == trace_id and body["spanId"] == server["spanId"]
    if failed:
        assert body["evidence"] is None, "Fallback must not return evidence."
        assert body["answer"] == f"Evidence is unavailable. The cause is unconfirmed. {MARKERS[4]}"
    else:
        downstream = body["evidence"]
        assert downstream["incidentId"] == INCIDENT
        assert all(item in body["answer"] for item in ("E-201", "E-101", "The cause is unconfirmed.", MARKERS[4]))
        assert all(item in downstream["evidence"] for item in ("E-201", "E-101", MARKERS[3]))
        assert downstream["processId"] == receiver["processId"]
        assert downstream["traceId"] == trace_id and downstream["spanId"] == receiver["spanId"]
        assert downstream["parentSpanId"] == receiver["parentSpanId"]
        version, header_trace_id, parent_id, flags = downstream["receivedTraceparent"].split("-")
        assert version == "00" and header_trace_id == trace_id and parent_id == client["spanId"]
        assert re.fullmatch(r"[0-9a-f]{2}", flags) and int(flags, 16) & 1

    return {
        "Triage API": server, "Tool orchestration": orchestration, "First chat": first,
        "Evidence tool": tool, "Custom lookup": lookup, "Outbound HttpClient": client,
        "Evidence API": receiver, "Final chat": final,
    }


def assert_parent(child, parent):
    assert child["parentSpanId"] == parent["spanId"], (child["name"], parent["name"])


def topology(trace):
    labels = {span["spanId"]: label for label, span in trace.items()}
    return {label: (span["source"], span["name"], span["kind"], labels.get(span["parentSpanId"]))
            for label, span in trace.items()}


def scan_fields(value, path=()):
    if isinstance(value, dict):
        for key, entry in value.items():
            yield from scan_fields(key, (*path, key, "<field name>"))
            yield from scan_fields(entry, (*path, key))
    elif isinstance(value, list):
        for index, entry in enumerate(value):
            yield from scan_fields(entry, (*path, index))
    elif isinstance(value, str):
        for marker in MARKERS:
            if marker in value:
                yield marker, list(path)


HTTP_SERVER = "http.server.request.duration"
HTTP_CLIENT = "http.client.request.duration"
AI_DURATION = "gen_ai.client.operation.duration"
AI_TOKENS = "gen_ai.client.token.usage"
LOOKUP = "dotnet_guide.evidence.lookup.duration"


def metric_series(snapshot, name, meter, unit, series_count=1):
    metric, = (metric for metric in snapshot["metrics"] if metric["name"] == name)
    assert metric["meterName"] == meter and metric["unit"] == unit, (name, metric)
    assert metric["type"] == "Histogram" and metric["temporality"] == "Cumulative", name
    points = metric["points"]
    assert series_count is None or len(points) == series_count, (name, points)
    for point in points:
        assert math.isfinite(point["sum"]) and point["sum"] >= 0, name
        buckets = point["buckets"]
        assert buckets and buckets[-1]["upperBound"] is None
        assert all(bucket["count"] >= 0 for bucket in buckets)
        assert sum(bucket["count"] for bucket in buckets) == point["count"]
    return points


def verify_point(point, count, attributes):
    assert point["count"] == count, (point["count"], count)
    assert point["attributes"] == attributes, (point["attributes"], attributes)


def verify_metrics(root):
    failed = root.name == "failed"
    triage = read_json(root / "triage" / "metrics.json")
    evidence = read_json(root / "evidence" / "metrics.json")
    for role, snapshot, names in [
        ("triage", triage, {HTTP_SERVER, HTTP_CLIENT, AI_DURATION, AI_TOKENS, LOOKUP}),
        ("evidence", evidence, {HTTP_SERVER}),
    ]:
        assert snapshot["resource"]["service.name"] == f"dotnet-guide-{role}-api"
        assert snapshot["processId"] == read_json(root / role / "ready.json")["pid"]
        assert {metric["name"] for metric in snapshot["metrics"]} == names
        assert not list(scan_fields(snapshot)), f"Unexpected payload marker in {role} metrics."

    triage_http, = metric_series(triage, HTTP_SERVER, "Microsoft.AspNetCore.Hosting", "s")
    evidence_http, = metric_series(evidence, HTTP_SERVER, "Microsoft.AspNetCore.Hosting", "s")
    client_series = metric_series(triage, HTTP_CLIENT, "System.Net.Http", "s", series_count=None)
    client_http, = (point for point in client_series if point["attributes"]["http.request.method"] == "GET")
    otlp_endpoint = read_json(root / "triage" / "ready.json")["otlpEndpoint"]
    if otlp_endpoint is None:
        assert len(client_series) == 1
    else:
        exporter_http, = (point for point in client_series if point["attributes"]["http.request.method"] == "POST")
        assert len(client_series) == 2
        exporter_endpoint = urlsplit(otlp_endpoint)
        assert exporter_http["count"] >= 1
        assert exporter_http["attributes"] == {
            "http.request.method": "POST", "http.response.status_code": 200,
            "network.protocol.version": "1.1", "server.address": exporter_endpoint.hostname,
            "server.port": exporter_endpoint.port, "url.scheme": "http",
        }
    lookup, = metric_series(triage, LOOKUP, "DotnetGuide.Triage", "s")
    ai_duration, = metric_series(triage, AI_DURATION, AI_SOURCE, "s")
    token_series = metric_series(triage, AI_TOKENS, AI_SOURCE, "{token}", series_count=2)

    common_http = {"network.protocol.version": "1.1", "url.scheme": "http"}
    downstream_http = {**common_http, "http.request.method": "GET",
                       "http.response.status_code": 503 if failed else 200}
    if failed:
        downstream_http["error.type"] = "503"
    evidence_port = urlsplit(read_json(root / "evidence" / "ready.json")["url"]).port
    verify_point(triage_http, REQUEST_COUNT, {
        **common_http, "http.request.method": "POST", "http.response.status_code": 200,
        "http.route": "/triage/{incidentId}",
    })
    verify_point(evidence_http, REQUEST_COUNT, {**downstream_http, "http.route": "/evidence/{incidentId}"})
    verify_point(client_http, REQUEST_COUNT, {
        **downstream_http, "server.address": "127.0.0.1", "server.port": evidence_port,
    })
    verify_point(lookup, REQUEST_COUNT, {"dotnet_guide.evidence.outcome": "unavailable" if failed else "available"})

    ai_tags = {
        "gen_ai.operation.name": "chat",
        "gen_ai.provider.name": "dotnet-guide-scripted",
        "gen_ai.request.model": "scripted-model",
        "gen_ai.response.model": "scripted-model",
    }
    calls = REQUEST_COUNT * 2
    verify_point(ai_duration, calls, ai_tags)
    tokens = {point["attributes"]["gen_ai.token.type"]: point for point in token_series}
    assert set(tokens) == {"input", "output"}
    for key, per_call in [("input", 11), ("output", 7)]:
        verify_point(tokens[key], calls, {**ai_tags, "gen_ai.token.type": key})
        assert tokens[key]["sum"] == per_call * calls, f"Incorrect scripted {key} token total."

    means = {label: point["sum"] / point["count"] * 1000 for label, point in [
        ("triageHttpMs", triage_http), ("evidenceHttpMs", evidence_http),
        ("outboundHttpMs", client_http), ("lookupMs", lookup), ("chatMs", ai_duration)
    ]}
    print(f"PASS {root.name} metrics: {REQUEST_COUNT} HTTP/lookup observations, {calls} chat observations, "
          f"{tokens['input']['sum']:.0f} input and {tokens['output']['sum']:.0f} output synthetic tokens")
    print(f"  Evidence HTTP mean {means['evidenceHttpMs']:.2f} ms | lookup mean {means['lookupMs']:.2f} ms")
    return {
        "requests": REQUEST_COUNT,
        "modelCalls": calls,
        "scriptedInputTokens": tokens["input"]["sum"],
        "scriptedOutputTokens": tokens["output"]["sum"],
        "evidenceHttpFailures": evidence_http["count"] if evidence_http["attributes"]["http.response.status_code"] >= 500 else 0,
        "triageHttpFailures": triage_http["count"] if triage_http["attributes"]["http.response.status_code"] >= 500 else 0,
        "unavailableLookups": lookup["count"] if lookup["attributes"]["dotnet_guide.evidence.outcome"] == "unavailable" else 0,
        "meansMilliseconds": means,
    }


def verify(root):
    traces = {case: verify_case(root / case) for case in SCENARIOS}
    all_traces = [trace for pair in traces.values() for trace in pair]
    assert len({trace["Triage API"]["traceId"] for trace in all_traces}) == len(all_traces)
    assert all(topology(trace) == topology(all_traces[0]) for trace in all_traces)
    for trace in all_traces:
        assert not list(scan_fields(list(trace.values()))), "Unexpected payload marker in a captured span."

    summary = {case: verify_metrics(root / case) for case in SCENARIOS}
    healthy = summary["healthy"]["meansMilliseconds"]
    slow = summary["slow"]["meansMilliseconds"]
    assert slow["evidenceHttpMs"] >= DELAY_MS * 0.90
    assert slow["evidenceHttpMs"] - healthy["evidenceHttpMs"] >= DELAY_MS * 0.70
    assert slow["lookupMs"] - healthy["lookupMs"] >= DELAY_MS * 0.70
    assert slow["chatMs"] < slow["evidenceHttpMs"] * 0.25
    print("PASS slow delay visible in aggregate Evidence and lookup duration")
    print("PASS derived unavailable count: failed 2/2 lookups; all six Triage calls returned HTTP 200")
    print("PASS synthetic markers absent across all captured metrics and spans")
    if read_json(root / "healthy/triage/ready.json")["otlpEndpoint"]:
        print("PASS application HTTP GET and telemetry export POST metric series identified independently")
    return summary


def verify_capture_control(control_dll, root):
    exercise(control_dll, root, "healthy")
    traces = verify_case(root)
    for trace in traces:
        hits = {marker for marker, _ in scan_fields(list(trace.values()))}
        assert hits == set(MARKERS), ("capture control did not expose every canary", hits)
    print("PASS capture-enabled known-leak control exposed all five canary classes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("results", type=Path)
    parser.add_argument("--app", type=Path, required=True)
    parser.add_argument("--capture-control", type=Path)
    args = parser.parse_args()
    root = args.results.resolve()
    for scenario in SCENARIOS:
        exercise(args.app.resolve(), root / scenario, scenario)
    summary = verify(root)
    if args.capture_control:
        control = root / "capture-control"
        control.mkdir()
        verify_capture_control(args.capture_control.resolve(), control / "healthy")

    (root / "metrics-summary.json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    print("PASS deterministic topology, slow path, Evidence 503 fallback, metrics, and privacy")
