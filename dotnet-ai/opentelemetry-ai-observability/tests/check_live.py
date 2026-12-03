"""Verify a live llama.cpp model, tool, and Evidence API in one distributed trace."""

import argparse
from contextlib import ExitStack
from functools import partial
import json
from pathlib import Path
import re
from urllib.request import Request

from check_jaeger import KINDS, OPENER, SERVICES, STATUSES, attributes, get, local_url, trace_spans, ui_title, wait_for
from verify_local_signals import read_json, service

live_spans = partial(trace_spans, expected_count=10)


SCENARIOS = ("healthy", "slow", "failed")
MARKERS = ("DG_OBSERVABILITY_PROMPT_CANARY", "DG_OBSERVABILITY_TOOL_ARGUMENT_CANARY", "DG_OBSERVABILITY_TOOL_RESULT_CANARY",
           "DG_OBSERVABILITY_EVIDENCE_BODY_CANARY")
AI = "Experimental.Microsoft.Extensions.AI"
PAYLOAD_TAGS = {"gen_ai.input.messages", "gen_ai.output.messages", "gen_ai.system_instructions",
                "gen_ai.tool.call.arguments", "gen_ai.tool.call.result"}


def exercise(app, root, scenario, otlp, model_endpoint, model_id):
    root.mkdir()
    with ExitStack() as stack:
        args = {"otlp_endpoint": otlp, "model_endpoint": model_endpoint, "model_id": model_id}
        evidence = stack.enter_context(service(app, root, "evidence", scenario=scenario, **args))
        triage = stack.enter_context(service(app, root, "triage", evidence["url"], **args))
        question = {"question": "What does the checkout-api evidence establish? " + MARKERS[0]}
        url = triage["url"] + "/triage/checkout-api"
        request = Request(url, data=json.dumps(question).encode(), method="POST",
                          headers={"Content-Type": "application/json"})
        with OPENER.open(request, timeout=120) as reply:
            payload = {"status": reply.status, "body": json.loads(reply.read())}
        (root / "http-response.json").write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")


def check_markers(value, path):
    serialized = json.dumps(value)
    assert not any(marker in serialized for marker in MARKERS), f"Synthetic marker escaped into {path}."


def verify_case(folder, model_id, model_endpoint):
    response = read_json(folder / "http-response.json")
    reply = response["body"]
    probe = reply["probe"]
    calls = probe["providerCalls"]
    failed = folder.name == "failed"
    assert response["status"] == 200 and len(calls) == 2 and probe["toolCalls"] == 1
    assert probe["sawPrompt"] and probe["sawToolArgument"] and probe["sawToolResult"] and probe["modelText"].strip()
    assert probe["sawEvidence"] is (not failed)
    assert reply["evidenceAvailable"] is (not failed)
    if failed:
        assert reply["evidence"] is None and reply["answer"] == "Evidence is unavailable. The cause is unconfirmed."
    else:
        assert MARKERS[3] in reply["evidence"]["evidence"] and reply["answer"] == probe["modelText"]

    trace_file = folder / "jaeger-trace.jsonl"
    docs, jaeger_spans = live_spans(trace_file.read_bytes())
    check_markers(docs, trace_file)
    local = []
    for role in ("triage", "evidence"):
        local += [json.loads(line) for line in (folder / role / "spans.jsonl").read_text().splitlines()]
        check_markers(read_json(folder / role / "metrics.json"), f"{role} metrics")
    check_markers(local, "local spans")
    assert len(local) == 10
    assert probe["modelText"] not in json.dumps(docs, ensure_ascii=False)
    assert {span["spanId"] for span in local} == jaeger_spans.keys()
    assert {span["traceId"] for span in local} == {reply["traceId"]}
    assert {span["resource"]["service.name"] for span in local} == SERVICES
    for span in local:
        name, scope, remote = jaeger_spans[span["spanId"]]
        assert name == span["resource"]["service.name"] and scope == span["source"]
        assert remote["traceId"] == reply["traceId"] and remote["name"] == span["name"]
        assert remote.get("parentSpanId", "0" * 16) == span["parentSpanId"]
        assert remote["kind"] == KINDS[span["kind"]]
        assert remote.get("status", {}).get("code", 0) == STATUSES[span["status"]]
        remote_tags = attributes(remote.get("attributes", []))
        assert not (PAYLOAD_TAGS & remote_tags.keys()) and not (PAYLOAD_TAGS & span["attributes"].keys())
        for key in ("http.response.status_code", "gen_ai.provider.name", "gen_ai.request.model",
                    "gen_ai.response.model", "gen_ai.response.id", "gen_ai.usage.input_tokens",
                    "gen_ai.usage.output_tokens", "error.type"):
            assert remote_tags.get(key) == span["attributes"].get(key), (span["name"], key)
        raw_response = probe["modelText"]
        assert raw_response not in json.dumps(span, ensure_ascii=False)

    root, = [span for span in local if span["name"] == "POST /triage/{incidentId}"]
    receiver, = [span for span in local if span["name"] == "GET /evidence/{incidentId}"]
    orchestration, = [span for span in local if span["name"] == "orchestrate_tools"]
    tool, = [span for span in local if span["name"] == "execute_tool lookup_evidence"]
    lookup, = [span for span in local if span["name"] == "dotnet-guide.triage.evidence_lookup"]
    evidence_client, = [span for span in local if span["source"] == "System.Net.Http" and span["name"] == "GET"]
    provider_http = [span for span in local if span["source"] == "System.Net.Http" and span["name"] == "POST"]
    ai = [span for span in local if span["source"] == AI and span["name"].startswith("chat ")]
    assert len(provider_http) == len(ai) == 2
    assert root["spanId"] == reply["spanId"] and root["parentSpanId"] == "0" * 16
    for parent, child in [(root, orchestration), (orchestration, tool), (tool, lookup), (lookup, evidence_client),
                          (evidence_client, receiver), *((orchestration, span) for span in ai)]:
        assert child["parentSpanId"] == parent["spanId"]
    assert root["attributes"]["http.response.status_code"] == 200
    assert root["status"] == "Unset"
    assert receiver["attributes"]["http.response.status_code"] == (503 if failed else 200)
    assert evidence_client["attributes"]["http.response.status_code"] == (503 if failed else 200)
    assert {span["spanId"] for span in local if span["status"] == "Error"} == (
        {receiver["spanId"], evidence_client["spanId"], tool["spanId"], lookup["spanId"]} if failed else set())
    if folder.name == "slow":
        assert receiver["durationMilliseconds"] >= 1080

    assert calls[0]["finishReason"] == "stop"
    for index, call in enumerate(calls):
        assert call["id"] and call["model"] == model_id
        span, = [span for span in ai if span["attributes"].get("gen_ai.response.id") == call["id"]]
        http, = [candidate for candidate in provider_http if candidate["parentSpanId"] == span["spanId"]]
        assert http["attributes"]["url.full"] == model_endpoint and http["attributes"]["http.response.status_code"] == 200
        tags = span["attributes"]
        finish_reasons = json.loads(tags["gen_ai.response.finish_reasons"])
        assert finish_reasons == (["tool_calls"] if index == 0 else [call["finishReason"]])
        assert tags["gen_ai.provider.name"] == "llama.cpp"
        assert tags["gen_ai.request.model"] == tags["gen_ai.response.model"] == model_id
        if call["inputTokens"] is not None:
            assert tags["gen_ai.usage.input_tokens"] == call["inputTokens"]
        if call["outputTokens"] is not None:
            assert tags["gen_ai.usage.output_tokens"] == call["outputTokens"]
        if call["totalTokens"] is not None:
            assert call["totalTokens"] == call["inputTokens"] + call["outputTokens"]
    assert len({call["id"] for call in calls}) == 2
    metrics = read_json(folder / "triage" / "metrics.json")["metrics"]
    token_metric, = (metric for metric in metrics if metric["name"] == "gen_ai.client.token.usage")
    assert token_metric["unit"] == "{token}" and token_metric["meterName"] == AI
    tokens = {point["attributes"]["gen_ai.token.type"]: point for point in token_metric["points"]}
    assert set(tokens) == {"input", "output"}
    token_totals = {}
    for direction, point in tokens.items():
        actual = [call[f"{direction}Tokens"] for call in calls]
        assert all(isinstance(value, int) and value > 0 for value in actual)
        assert point["count"] == len(actual) and point["sum"] == sum(actual)
        token_totals[direction] = sum(actual)

    print(f"PASS {folder.name}: 10 spans, 2 actual model HTTP calls, tool/Evidence chain, Triage 200, "
          f"Evidence {receiver['attributes']['http.response.status_code']}, trace {reply['traceId']}")
    return {"traceId": reply["traceId"], "spanCount": len(local), "model": model_id, "providerCalls": calls,
            "evidenceStatus": receiver["attributes"]["http.response.status_code"], "tokenTotals": token_totals,
            "evidenceDurationMs": receiver["durationMilliseconds"], "errorSpans": sum(s["status"] == "Error" for s in local)}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--app", type=Path)
    parser.add_argument("--otlp")
    parser.add_argument("--query")
    parser.add_argument("--model-endpoint")
    parser.add_argument("--model-id", default="qwen3-0.6b")
    args = parser.parse_args()
    root_path = args.directory.resolve()
    metadata_path = root_path / "run-endpoints.json"

    if args.app:
        otlp = local_url(args.otlp, {"/v1/traces"})
        query = local_url(args.query, {"", "/"})
        model_endpoint = local_url(args.model_endpoint, {"/v1/chat/completions"})
        assert args.model_id in {model["id"] for model in json.loads(get(model_endpoint.split("/chat/completions", 1)[0] + "/models"))["data"]}
        wait_for(query + "/", ui_title)
        metadata_path.write_text(json.dumps({"modelEndpoint": model_endpoint, "modelId": args.model_id}, indent=2) + "\n")
        for case in SCENARIOS:
            folder = root_path / case
            exercise(args.app.resolve(), folder, case, otlp, model_endpoint, args.model_id)
            trace_id = read_json(folder / "http-response.json")["body"]["traceId"]
            assert re.fullmatch(r"[0-9a-f]{32}", trace_id)
            content, _ = wait_for(f"{query}/api/v3/traces/{trace_id}", live_spans)
            (folder / "jaeger-trace.jsonl").write_bytes(content)

    metadata = read_json(metadata_path)
    summary = {case: verify_case(root_path / case, metadata["modelId"], metadata["modelEndpoint"]) for case in SCENARIOS}
    result = root_path / "live-summary.json"
    if args.app:
        result.write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    else:
        assert read_json(result) == summary
    assert len({entry["traceId"] for entry in summary.values()}) == len(SCENARIOS)
    print("PASS live model, provider usage, cross-service trace, and payload checks verified")
