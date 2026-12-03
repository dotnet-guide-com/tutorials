# Verified environment

| Component | Verified version |
| --- | --- |
| .NET SDK and target | 10.0.404, `net10.0` |
| Microsoft.Extensions.AI | 11.0.1 |
| OpenTelemetry .NET | 1.21.0 |
| Jaeger | 2.23.0, Linux amd64 |
| Optional local inference | llama.cpp b7124, Qwen3-0.6B Q8_0 |

The offline tests exercise actual loopback HTTP between two processes. They require Bash and Python and use no model API key or telemetry backend. The Jaeger and live modes are separate integration checks. Jaeger queries compare stored trace and span IDs, parents, service names, statuses, times, and selected attributes with the application's local captures.

The sample is designed to teach trace topology and operational diagnosis. Treat the artificial delay, token counts from the scripted model, and demonstration privacy canaries as test fixtures.
