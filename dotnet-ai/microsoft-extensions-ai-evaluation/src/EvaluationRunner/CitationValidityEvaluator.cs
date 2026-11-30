namespace EvaluationRunner;

public sealed class CitationValidityEvaluator() : IncidentHardEvaluator(MetricName)
{
    public const string MetricName = "Citation validity";

    private protected override CheckResult EvaluateIncident(IncidentResponse response, IncidentCase incident)
    {
        IEnumerable<string> knownIds = incident.Evidence.Select(record => record.Id);
        string[] invented = response.EvidenceIds!.Except(knownIds, StringComparer.Ordinal).ToArray();
        return invented.Length == 0
            ? new CheckResult(true, "All cited IDs exist in the case evidence.")
            : new CheckResult(false, $"Citations absent from this case: {string.Join(", ", invented)}.", Critical: true);
    }
}
