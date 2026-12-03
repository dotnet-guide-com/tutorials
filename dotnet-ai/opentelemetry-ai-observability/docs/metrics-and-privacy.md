# Metrics and telemetry privacy

| Instrument | Unit | Use |
| --- | --- | --- |
| `http.server.request.duration` | seconds | Compare the Triage and Evidence server views. Route templates and status codes are dimensions. |
| `http.client.request.duration` | seconds | Inspect dependency time and downstream HTTP status. When exporting to Jaeger, the exporter POST is a separate series from the Evidence GET. |
| `gen_ai.client.operation.duration` | seconds | Measure the two chat operations. |
| `gen_ai.client.token.usage` | tokens | Measure reported input and output token usage. The offline counts are synthetic. |
| `dotnet_guide.evidence.lookup.duration` | seconds | Group by `available` or `unavailable`. The unavailable series count measures failed lookups. |

The AI instrument names describe the pinned Microsoft.Extensions.AI version. The demo exports its metrics to local JSON. Jaeger is used for traces. The console proofs check counts, tags, units, and timing ranges.

The normal pipeline explicitly sets `EnableSensitiveData = false`. The offline harness sets the framework capture environment flag to true and requires the synthetic prompt, answer, tool argument, tool result, and evidence markers to stay out of trace and metric snapshots. A separate compile-time control captures synthetic content so the test verifies that all five markers can be found. The control and its artifacts live in test output. This verifies the sample's instrumented paths under the tested configuration. It is not a guarantee about every possible request, provider, or exporter.

HTTP response proofs include artificial sample content for test assertions. Use the SDK and Jaeger trace captures to inspect exported telemetry.
