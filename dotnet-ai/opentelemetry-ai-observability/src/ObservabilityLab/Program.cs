using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.AI;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

if (args.Length is < 2 or > 3 || args[0] is not ("triage" or "evidence")
    || (args[0] == "triage") != (args.Length == 3))
{
    throw new ArgumentException("Usage: ObservabilityLab evidence <output-dir> or ObservabilityLab triage <output-dir> <evidence-url>");
}

string role = args[0];
string outputDirectory = Path.GetFullPath(args[1]);
Directory.CreateDirectory(outputDirectory);
Uri? otlpEndpoint = ReadLoopbackEndpoint("DOTNET_GUIDE_OTLP_TRACES_ENDPOINT", "/v1/traces");
Uri? modelEndpoint = role == "triage"
    ? ReadLoopbackEndpoint("DOTNET_GUIDE_MODEL_ENDPOINT", "/v1/chat/completions") : null;
string modelId = Environment.GetEnvironmentVariable("DOTNET_GUIDE_MODEL_ID") ?? "qwen3-0.6b";
#if DG_SYNTHETIC_CAPTURE_CONTROL
if (otlpEndpoint is not null || modelEndpoint is not null)
{
    throw new InvalidOperationException("The synthetic capture control uses local captures and the scripted model.");
}
#endif

Activity.DefaultIdFormat = ActivityIdFormat.W3C;
Activity.ForceDefaultIdFormat = true;

WebApplicationBuilder builder = WebApplication.CreateBuilder([]);
builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
builder.Logging.ClearProviders();

var metricReader = new BaseExportingMetricReader(new MetricCapture(Path.Combine(outputDirectory, "metrics.json")));
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService($"dotnet-guide-{role}-api"))
    .WithTracing(tracing =>
    {
        tracing.SetSampler(new AlwaysOnSampler())
            .AddAspNetCoreInstrumentation()
            .AddProcessor(new SimpleActivityExportProcessor(
                new TelemetryCapture(Path.Combine(outputDirectory, "spans.jsonl"))));
        if (otlpEndpoint is not null)
        {
            tracing.AddOtlpExporter(exporter =>
            {
                exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
                exporter.Endpoint = otlpEndpoint;
            });
        }

        if (role == "triage")
        {
            tracing.AddSource(TriageWorkflow.AiSourceName, EvidenceLookup.SourceName).AddHttpClientInstrumentation();
        }
    })
    .WithMetrics(metrics =>
    {
        metrics.AddAspNetCoreInstrumentation()
            .SetExemplarFilter(ExemplarFilterType.AlwaysOff)
            .AddView(instrument => instrument.Name is
                "http.server.request.duration" or "http.client.request.duration"
                or "gen_ai.client.operation.duration" or "gen_ai.client.token.usage"
                or EvidenceLookup.DurationInstrumentName ? null : MetricStreamConfiguration.Drop)
            .AddReader(metricReader);

        if (role == "triage")
        {
            metrics.AddHttpClientInstrumentation().AddMeter(TriageWorkflow.AiSourceName, EvidenceLookup.SourceName);
        }
    });

if (role == "triage")
{
    builder.Services.AddSingleton<IChatClient>(_ =>
    {
        IChatClient inner = modelEndpoint is null ? new ScriptedChatClient() : new LiveChatClient(
            new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(90) },
            modelEndpoint, modelId);
        var pipeline = new ChatClientBuilder(inner).UseFunctionInvocation();
#if DG_SYNTHETIC_CAPTURE_CONTROL
        pipeline.UseOpenTelemetry(configure: telemetry => telemetry.EnableSensitiveData = true);
#else
        pipeline.UseOpenTelemetry(configure: telemetry => telemetry.EnableSensitiveData = false);
#endif
        return pipeline.Build();
    });
    builder.Services.AddHttpClient("evidence", client =>
    {
        client.BaseAddress = new Uri(args[2], UriKind.Absolute);
        client.Timeout = TimeSpan.FromSeconds(8);
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseProxy = false });
}

await using WebApplication app = builder.Build();
if (role == "evidence")
{
    string scenario = Environment.GetEnvironmentVariable("DOTNET_GUIDE_EVIDENCE_SCENARIO") ?? "healthy";
    TimeSpan delay = scenario switch
    {
        "healthy" or "failed" => TimeSpan.Zero,
        "slow" => TimeSpan.FromMilliseconds(1200),
        _ => throw new InvalidOperationException("Unknown Evidence probe scenario."),
    };
    app.MapGet("/evidence/{incidentId}", async (string incidentId, HttpContext context, CancellationToken cancellation) =>
    {
        if (scenario == "failed")
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        Activity serverSpan = Activity.Current ?? throw new InvalidOperationException("Missing Evidence server activity.");
        await Task.Delay(delay, cancellation);
        string evidence = "E-201: deployment at 14:02 UTC. E-101: checkout error spike at 14:09 UTC. "
            + ScriptedChatClient.EvidenceMarker;
        return Results.Ok(new EvidenceReply(incidentId, evidence, Environment.ProcessId,
            context.Request.Headers["traceparent"].ToString(), serverSpan.TraceId.ToString(),
            serverSpan.SpanId.ToString(), serverSpan.ParentSpanId.ToString()));
    });
}
else
{
    app.MapPost("/triage/{incidentId}", async (string incidentId, TriageRequest request,
        IHttpClientFactory clients, IChatClient chat, CancellationToken cancellation) =>
    {
        using HttpClient client = clients.CreateClient("evidence");
        return Results.Ok(await TriageWorkflow.RunAsync(chat, client, incidentId, request.Question, modelEndpoint is not null, cancellation));
    });
}

await app.StartAsync();
string url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
string readyFile = Path.Combine(outputDirectory, "ready.json");
await File.WriteAllTextAsync(readyFile + ".tmp", JsonSerializer.Serialize(new
{
    role,
    url,
    pid = Environment.ProcessId,
    otlpEndpoint = otlpEndpoint?.AbsoluteUri,
    captureEnvironment = Environment.GetEnvironmentVariable("OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT"),
}));
File.Move(readyFile + ".tmp", readyFile);
await app.WaitForShutdownAsync();
if (!app.Services.GetRequiredService<TracerProvider>().ForceFlush(10000))
{
    throw new InvalidOperationException("The trace processors did not complete their shutdown flush.");
}
if (!metricReader.Collect())
{
    throw new InvalidOperationException("The local metric exporter did not complete.");
}

static Uri? ReadLoopbackEndpoint(string variable, string path)
{
    string? value = Environment.GetEnvironmentVariable(variable);
    if (string.IsNullOrWhiteSpace(value))
    {
        return null;
    }
    if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttp
        || uri.Host != "127.0.0.1" || uri.AbsolutePath != path || uri.Query.Length != 0
        || uri.Fragment.Length != 0 || uri.UserInfo.Length != 0)
    {
        throw new InvalidOperationException($"Set {variable} to a loopback HTTP endpoint ending in {path}.");
    }
    return uri;
}

internal sealed record EvidenceReply(string IncidentId, string? Evidence, int ProcessId, string ReceivedTraceparent,
    string TraceId, string SpanId, string ParentSpanId);
internal sealed record TriageRequest(string Question);
internal sealed record TriageReply(bool EvidenceAvailable, string Answer, object Probe, int ProcessId,
    string TraceId, string SpanId, EvidenceReply? Evidence);
