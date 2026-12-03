# Trace contract

Triage receives `POST /triage/{incidentId}` and uses `UseFunctionInvocation().UseOpenTelemetry(...)` to observe the two model calls and the evidence tool. The custom `dotnet-guide.triage.evidence_lookup` span wraps the HTTP dependency call. Evidence handles `GET /evidence/{incidentId}` in its own process.

```mermaid
flowchart TD
    Triage["Triage API"] --> Flow["orchestrate_tools"]
    Flow --> First["First model call"]
    Flow --> Tool["Evidence tool"]
    Flow --> Last["Final model call"]
    Tool --> Lookup["Evidence lookup"]
    Lookup --> Client["Outbound HTTP"]
    Client --> Evidence["Evidence API"]
```

All eight scripted spans have one trace ID and distinct span IDs. The two services report independent service names. Evidence's server span has the outbound HTTP span ID as its parent. The live probe adds an HTTP client child below each model call.

| Scenario | Expected behavior |
| --- | --- |
| Healthy | Evidence records E-201 and E-101. The scripted answer states the cause is unconfirmed. The custom lookup has status `Ok`. |
| Slow | The Evidence API waits 1.2 s and returns the healthy evidence. The duration increase is visible in the downstream span and aggregate metrics. |
| Failed | An empty HTTP 503 marks the Evidence server, outbound client, lookup, and tool spans as errors. Triage returns HTTP 200 with no evidence and the cause unconfirmed. The root span has status `Unset`. |

Nested span durations can overlap. Use their position within a trace to locate the delay. The trace verifier checks exact span counts so duplicate instrumentation is visible.
