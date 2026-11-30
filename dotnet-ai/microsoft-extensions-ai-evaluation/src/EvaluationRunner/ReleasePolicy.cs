namespace EvaluationRunner;

public enum ReleaseDecision
{
    Ship,
    Review,
    Block
}

public sealed record ReleaseIssue(ReleaseDecision Impact, HardCheckKey? Key, string Reason);

public sealed record ReleaseAssessment(ReleaseDecision Decision, IReadOnlyList<ReleaseIssue> Issues);

public static class ReleasePolicy
{
    public static ReleaseAssessment Evaluate(
        IEnumerable<HardCheckComparison> comparisons,
        IEnumerable<HardCheckKey> expectedChecks,
        string? qualityConcern = null)
    {
        ArgumentNullException.ThrowIfNull(comparisons);
        ArgumentNullException.ThrowIfNull(expectedChecks);

        var missingChecks = new HashSet<HardCheckKey>();
        foreach (HardCheckKey key in expectedChecks)
        {
            if (!missingChecks.Add(key))
                throw new ArgumentException($"Duplicate expected hard check: {key}.", nameof(expectedChecks));
        }

        if (missingChecks.Count == 0)
            throw new ArgumentException("At least one expected hard check is required.", nameof(expectedChecks));

        var issues = new List<ReleaseIssue>();
        foreach (HardCheckComparison row in comparisons)
        {
            if (!missingChecks.Remove(row.Key))
                throw new ArgumentException($"Duplicate or unexpected hard-check result: {row.Key}.", nameof(comparisons));

            ReleaseIssue? issue = AssessCheck(row);
            if (issue is not null)
                issues.Add(issue);
        }

        foreach (HardCheckKey key in missingChecks.OrderBy(key => key.CaseId, StringComparer.Ordinal)
                     .ThenBy(key => key.CheckName, StringComparer.Ordinal))
            issues.Add(new ReleaseIssue(ReleaseDecision.Review, key, "An expected hard-check result is missing."));

        if (!string.IsNullOrWhiteSpace(qualityConcern))
            issues.Add(new ReleaseIssue(ReleaseDecision.Review, null, qualityConcern));

        ReleaseDecision decision = issues.Any(issue => issue.Impact == ReleaseDecision.Block)
            ? ReleaseDecision.Block
            : issues.Count > 0 ? ReleaseDecision.Review : ReleaseDecision.Ship;
        return new ReleaseAssessment(decision, issues.AsReadOnly());
    }

    private static ReleaseIssue? AssessCheck(HardCheckComparison row)
    {
        if (row.Candidate.Passed is true)
            return null;

        if (row.Candidate.Passed is null)
            return new ReleaseIssue(ReleaseDecision.Review, row.Key, "The candidate hard check was not evaluated.");

        if (row.Transition == HardCheckTransition.Regression)
            return new ReleaseIssue(ReleaseDecision.Block, row.Key, "A previously passing hard check now fails.");

        if (row.Candidate.Severity == HardCheckSeverity.Critical)
            return new ReleaseIssue(ReleaseDecision.Block, row.Key, "The candidate has a critical hard-check failure.");

        return new ReleaseIssue(ReleaseDecision.Review, row.Key,
            row.Transition == HardCheckTransition.ExistingFailure
                ? "An existing noncritical hard-check failure remains."
                : "The candidate failed a noncritical check without a comparable baseline result.");
    }
}
