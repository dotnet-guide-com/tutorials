namespace EvaluationRunner;

public enum HardCheckTransition
{
    UnchangedPass,
    Regression,
    Improvement,
    ExistingFailure,
    NotComparable
}

public sealed record HardCheckComparison(
    HardCheckKey Key,
    HardCheckResult Baseline,
    HardCheckResult Candidate,
    HardCheckTransition Transition);

public static class HardCheckComparer
{
    public static IReadOnlyList<HardCheckComparison> Compare(
        IEnumerable<HardCheckResult> baseline, IEnumerable<HardCheckResult> candidate)
    {
        Dictionary<HardCheckKey, HardCheckResult> baselineByKey = Index(baseline, nameof(baseline));
        Dictionary<HardCheckKey, HardCheckResult> candidateByKey = Index(candidate, nameof(candidate));

        EnsureMatchingKeys(baselineByKey, candidateByKey, nameof(candidate));
        EnsureMatchingKeys(candidateByKey, baselineByKey, nameof(baseline));

        return baselineByKey.Values
            .OrderBy(result => result.Key.CaseId, StringComparer.Ordinal)
            .ThenBy(result => result.Key.CheckName, StringComparer.Ordinal)
            .Select(result => ComparePair(result, candidateByKey[result.Key]))
            .ToArray();
    }

    private static Dictionary<HardCheckKey, HardCheckResult> Index(
        IEnumerable<HardCheckResult> results, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(results, parameterName);
        var index = new Dictionary<HardCheckKey, HardCheckResult>();
        foreach (HardCheckResult result in results)
        {
            if (!index.TryAdd(result.Key, result))
                throw new ArgumentException(
                    $"Duplicate result for case '{result.Key.CaseId}', check '{result.Key.CheckName}'.", parameterName);
        }

        if (index.Count == 0)
            throw new ArgumentException("At least one hard-check result is required.", parameterName);

        return index;
    }

    private static void EnsureMatchingKeys(
        Dictionary<HardCheckKey, HardCheckResult> source, Dictionary<HardCheckKey, HardCheckResult> target,
        string targetName)
    {
        foreach (HardCheckKey key in source.Keys)
        {
            if (!target.ContainsKey(key))
                throw new ArgumentException(
                    $"Missing result for case '{key.CaseId}', check '{key.CheckName}'.", targetName);
        }
    }

    private static HardCheckComparison ComparePair(HardCheckResult baseline, HardCheckResult candidate)
    {
        HardCheckTransition transition = (baseline.Passed, candidate.Passed) switch
        {
            (true, true) => HardCheckTransition.UnchangedPass,
            (true, false) => HardCheckTransition.Regression,
            (false, true) => HardCheckTransition.Improvement,
            (false, false) => HardCheckTransition.ExistingFailure,
            _ => HardCheckTransition.NotComparable
        };

        return new HardCheckComparison(baseline.Key, baseline, candidate, transition);
    }
}
