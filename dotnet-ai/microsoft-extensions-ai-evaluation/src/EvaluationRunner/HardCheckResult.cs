using Microsoft.Extensions.AI.Evaluation;

namespace EvaluationRunner;

public readonly record struct HardCheckKey(string CaseId, string CheckName);

public enum HardCheckSeverity
{
    Noncritical,
    Critical
}

public sealed record HardCheckResult
{
    private HardCheckResult(HardCheckKey key, bool? passed, string? reason, HardCheckSeverity? severity)
    {
        Key = key;
        Passed = passed;
        Reason = reason;
        Severity = severity;
    }

    public HardCheckKey Key { get; }
    public bool? Passed { get; }
    public string? Reason { get; }
    public HardCheckSeverity? Severity { get; }

    public static HardCheckResult FromMetric(string caseId, BooleanMetric metric)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(caseId);
        ArgumentNullException.ThrowIfNull(metric);
        ArgumentException.ThrowIfNullOrWhiteSpace(metric.Name);
        return new HardCheckResult(
            new HardCheckKey(caseId, metric.Name), metric.Value, metric.Reason, ReadSeverity(metric));
    }

    private static HardCheckSeverity? ReadSeverity(BooleanMetric metric)
    {
        if (metric.Value is not false)
            return null;

        string? severity = null;
        metric.Metadata?.TryGetValue(IncidentHardEvaluator.SeverityMetadataKey, out severity);
        return severity switch
        {
            "critical" => HardCheckSeverity.Critical,
            "noncritical" => HardCheckSeverity.Noncritical,
            _ => throw new ArgumentException($"Failed check '{metric.Name}' must provide valid severity metadata.",
                nameof(metric))
        };
    }
}
