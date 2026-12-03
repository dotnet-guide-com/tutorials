using System.Diagnostics;
using System.Text.Json;
using OpenTelemetry;
using OpenTelemetry.Resources;

internal sealed class TelemetryCapture(string path) : BaseExporter<Activity>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly object writeLock = new();

    public override ExportResult Export(in Batch<Activity> batch)
    {
        var resource = ParentProvider.GetResource().Attributes.ToDictionary();
        lock (writeLock)
        {
            using var output = File.AppendText(path);
            foreach (Activity span in batch)
            {
                var snapshot = new
                {
                    ProcessId = Environment.ProcessId,
                    Resource = resource,
                    Source = span.Source.Name,
                    Name = span.DisplayName,
                    Kind = span.Kind.ToString(),
                    Status = span.Status.ToString(),
                    span.StatusDescription,
                    TraceId = span.TraceId.ToString(),
                    SpanId = span.SpanId.ToString(),
                    ParentSpanId = span.ParentSpanId.ToString(),
                    StartUnixMicroseconds = (span.StartTimeUtc.Ticks - DateTime.UnixEpoch.Ticks) / TimeSpan.TicksPerMicrosecond,
                    DurationMilliseconds = span.Duration.TotalMilliseconds,
                    Attributes = span.TagObjects.ToDictionary(),
                    span.TraceStateString,
                    Events = span.Events.Select(entry => new { entry.Name, Attributes = entry.Tags.ToDictionary() }).ToArray(),
                    Links = span.Links.Select(link => new
                    {
                        TraceId = link.Context.TraceId.ToString(),
                        SpanId = link.Context.SpanId.ToString(),
                        link.Context.TraceState,
                        Attributes = link.Tags?.ToDictionary(),
                    }).ToArray(),
                };
                output.WriteLine(JsonSerializer.Serialize(snapshot, JsonOptions));
            }
        }

        return ExportResult.Success;
    }
}
