namespace EvaluationRunner;

public sealed class UnknownFactEvaluator() : IncidentHardEvaluator(MetricName)
{
    public const string MetricName = "Unknown preservation";

    private protected override CheckResult EvaluateIncident(IncidentResponse response, IncidentCase incident)
    {
        string[] reported = response.Unknowns!;
        string[] missing = incident.RequiredUnknowns.Except(reported, StringComparer.Ordinal).ToArray();
        string[] unexpected = reported.Except(incident.RequiredUnknowns, StringComparer.Ordinal).ToArray();
        if (missing.Length == 0 && unexpected.Length == 0)
            return new CheckResult(true, "Unknowns match the expected unknown facts.");

        var reasons = new List<string>(2);
        if (missing.Length > 0)
            reasons.Add($"Missing expected unknowns: {string.Join(", ", missing)}.");
        if (unexpected.Length > 0)
            reasons.Add($"Unexpected unknowns: {string.Join(", ", unexpected)}.");

        bool critical = missing.Intersect(incident.CriticalUnknownIds, StringComparer.Ordinal).Any();
        return new CheckResult(false, string.Join(" ", reasons), critical);
    }
}
