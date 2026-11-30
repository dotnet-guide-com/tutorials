namespace EvaluationRunner;

public sealed class EvidenceCitationEvaluator() : IncidentHardEvaluator(MetricName)
{
    public const string MetricName = "Required citations";

    private protected override CheckResult EvaluateIncident(IncidentResponse response, IncidentCase incident)
    {
        string[] missing = incident.RequiredEvidenceIds.Except(response.EvidenceIds!, StringComparer.Ordinal).ToArray();
        return missing.Length == 0
            ? new CheckResult(true, "All required evidence IDs were cited.")
            : new CheckResult(false, $"Missing required citations: {string.Join(", ", missing)}.", incident.Critical);
    }
}
