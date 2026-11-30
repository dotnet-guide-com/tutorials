using Microsoft.Extensions.AI.Evaluation;

namespace EvaluationRunner;

public static class IncidentHardChecks
{
    public static IReadOnlyList<IEvaluator> All { get; } = Array.AsReadOnly<IEvaluator>(
    [
        new ResponseContractEvaluator(),
        new EvidenceCitationEvaluator(),
        new CitationValidityEvaluator(),
        new UnknownFactEvaluator(),
        new CauseSupportEvaluator()
    ]);
}
