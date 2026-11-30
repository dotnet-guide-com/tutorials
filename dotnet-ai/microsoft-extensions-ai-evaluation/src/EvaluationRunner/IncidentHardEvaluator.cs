using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace EvaluationRunner;

public abstract class IncidentHardEvaluator(string metricName) : IEvaluator
{
    public const string SeverityMetadataKey = "dotnet-guide.severity";

    public IReadOnlyCollection<string> EvaluationMetricNames { get; } = [metricName];

    public ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        (IncidentResponse? response, string? error) = IncidentResponse.Parse(modelResponse.Text);
        CheckResult result = Evaluate(response, error, additionalContext);
        var metric = new BooleanMetric(metricName, result.Passed, result.Reason)
        {
            Interpretation = new EvaluationMetricInterpretation(
                result.Passed switch
                {
                    true => EvaluationRating.Good,
                    false => EvaluationRating.Unacceptable,
                    null => EvaluationRating.Unknown
                },
                failed: result.Passed is false, reason: result.Reason)
        };

        if (result.Passed is false)
        {
            metric.AddOrUpdateMetadata(SeverityMetadataKey, result.Critical ? "critical" : "noncritical");
        }

        return ValueTask.FromResult(new EvaluationResult(metric));
    }

    private protected virtual CheckResult Evaluate(
        IncidentResponse? response, string? error, IEnumerable<EvaluationContext>? additionalContext)
    {
        IncidentCase incident = additionalContext?.OfType<IncidentEvaluationContext>().SingleOrDefault()?.Incident
            ?? throw new ArgumentException("Provide an IncidentEvaluationContext for the case.", nameof(additionalContext));

        return response is null
            ? new CheckResult(null, "Not evaluated because the response failed its contract.")
            : EvaluateIncident(response, incident);
    }

    private protected virtual CheckResult EvaluateIncident(IncidentResponse response, IncidentCase incident) =>
        throw new NotSupportedException("This evaluator does not perform a case-specific check.");

    private protected readonly record struct CheckResult(bool? Passed, string Reason, bool Critical = false);
}
