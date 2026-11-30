using Microsoft.Extensions.AI.Evaluation;

namespace EvaluationRunner;

public sealed class ResponseContractEvaluator() : IncidentHardEvaluator(MetricName)
{
    public const string MetricName = "Response contract";

    private protected override CheckResult Evaluate(
        IncidentResponse? response, string? error, IEnumerable<EvaluationContext>? additionalContext) =>
        response is not null
            ? new CheckResult(true, "The response satisfies the JSON contract.")
            : new CheckResult(false, error!, Critical: true);
}
