# Observe .NET AI Apps with OpenTelemetry

Follow one request through ASP.NET Core, `IChatClient`, tool invocation, a custom evidence lookup span, and a downstream HTTP service. This .NET 10 companion runs Triage and Evidence as two separate Kestrel processes from one executable.

| Scenario | Evidence API | Triage API | What to inspect |
| --- | --- | --- | --- |
| Healthy | 200 | 200 | Eight connected spans across two services |
| Slow | 200 after a 1.2 s delay | 200 | Evidence accounts for the extra dependency and tool time |
| Failed | 503 | 200 with `evidenceAvailable: false` | Trace shows the downstream failure and the controlled response |

## Run the offline verification

Use .NET SDK 10.0.404, Bash, and Python 3.10+ on Linux. Package restore uses NuGet. The run uses a scripted chat client and a local SDK exporter.

```bash
cd dotnet-ai/opentelemetry-ai-observability
bash verify.sh --offline
```

The verifier runs two requests per scenario, checks the trace structure and metrics, scans both signals for synthetic payload markers, and runs a separate capture-enabled build to prove the scanner can detect known content. Look for `results.*/verification.log`.

## Inspect the traces in Jaeger

```bash
docker compose -f docker/compose.yaml up -d
bash verify.sh --jaeger http://127.0.0.1:16686 http://127.0.0.1:4318/v1/traces
```

Open [Jaeger](http://127.0.0.1:16686) and use the trace IDs in the generated `jaeger-summary.json`. Open the slow trace and follow **Execute Tool → Evidence Lookup → HTTP GET → Evidence API**. In the failed trace, compare the Evidence 503 with the Triage 200. Both are part of one trace.

The Jaeger backend stores traces in memory. Use `docker compose -f docker/compose.yaml down` when you finish browsing.

## Optional live run

Start [llama.cpp b7124](https://github.com/ggml-org/llama.cpp/releases/tag/b7124) with the [Qwen3-0.6B Q8_0 model](https://huggingface.co/Qwen/Qwen3-0.6B-GGUF/tree/23749fefcc72300e3a2ad315e1317431b06b590a). Keep Jaeger running and use a second terminal for the verifier.

```bash
llama-server --host 127.0.0.1 --port 8080 --model /path/to/Qwen3-0.6B-Q8_0.gguf \
  --alias qwen3-0.6b --ctx-size 2048 --threads 4 --parallel 1 \
  --jinja --chat-template-kwargs '{"enable_thinking":false}'
```

```bash
bash verify.sh --live http://127.0.0.1:16686 http://127.0.0.1:4318/v1/traces \
  http://127.0.0.1:8080/v1/chat/completions qwen3-0.6b
```

The live adapter maps the first model's schema-constrained action to a .NET function call and supplies the resulting evidence to a second model request. Its two model HTTP calls add two spans per trace. Token counts in the live probe come from the provider.

## Further reading

- [Trace contract](docs/trace-contract.md)
- [Metrics and telemetry privacy](docs/metrics-and-privacy.md)
- [Verified environment](docs/verified-environment.md)
- [.NET AI tutorials on DOTNET GUIDE](https://www.dotnet-guide.com/tutorials/dotnet-ai/)
