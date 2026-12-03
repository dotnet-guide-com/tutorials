using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net;

internal static class EvidenceLookup
{
    public const string SourceName = "DotnetGuide.Triage";
    public const string ActivityName = "dotnet-guide.triage.evidence_lookup";

    public const string DurationInstrumentName = "dotnet_guide.evidence.lookup.duration";
    private const string OutcomeKey = "dotnet_guide.evidence.outcome";

    private static readonly ActivitySource Source = new(SourceName);
    private static readonly Meter Meter = new(SourceName);
    private static readonly Histogram<double> LookupDuration =
        Meter.CreateHistogram<double>(DurationInstrumentName, unit: "s", description: "Time spent looking up incident evidence.");

    public static async Task<EvidenceReply?> GetAsync(
        HttpClient client, string incidentId, CancellationToken cancellation)
    {
        using Activity? lookup = Source.StartActivity(ActivityName, ActivityKind.Internal);
        long started = Stopwatch.GetTimestamp();
        string? outcome = null;
        try
        {
            using var response = await client.GetAsync($"evidence/{Uri.EscapeDataString(incidentId)}", cancellation);
            lookup?.SetTag("dotnet_guide.evidence.http_status_code", (int)response.StatusCode);
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                outcome = "unavailable";
                lookup?.SetTag(OutcomeKey, outcome);
                lookup?.SetTag("error.type", "evidence_unavailable");
                lookup?.SetStatus(ActivityStatusCode.Error);
                return null;
            }

            response.EnsureSuccessStatusCode();
            EvidenceReply reply = await response.Content.ReadFromJsonAsync<EvidenceReply>(cancellation)
                ?? throw new InvalidOperationException("Missing Evidence response.");
            outcome = "available";
            lookup?.SetTag(OutcomeKey, outcome);
            lookup?.SetStatus(ActivityStatusCode.Ok);
            return reply;
        }
        catch (Exception) when (!cancellation.IsCancellationRequested)
        {
            outcome = "unavailable";
            lookup?.SetTag(OutcomeKey, outcome);
            lookup?.SetTag("error.type", "lookup_failed");
            lookup?.SetStatus(ActivityStatusCode.Error);
            throw;
        }
        finally
        {
            if (outcome is not null)
            {
                LookupDuration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds,
                    new KeyValuePair<string, object?>(OutcomeKey, outcome));
            }
        }
    }
}
