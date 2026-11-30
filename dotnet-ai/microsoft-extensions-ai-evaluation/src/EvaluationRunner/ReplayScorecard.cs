namespace EvaluationRunner;

public static class ReplayScorecard
{
    public static string Render(OfflineReplayResult replay)
    {
        string origins = string.Join(", ", replay.Provenance.GroupBy(item => item.ResponseOrigin)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => $"{group.Count()} `{group.Key}`"));
        var lines = new List<string>
        {
            "# Offline evaluation scorecard",
            "",
            $"Baseline: `{replay.BaselinePrompt.Id} {replay.BaselinePrompt.Version}`. " +
            $"Proposed: `{replay.CandidatePrompt.Id} {replay.CandidatePrompt.Version}`.",
            "",
            $"Evidence: offline fixture replay ({origins}).",
            "",
            $"**Release decision: {replay.Assessment.Decision.ToString().ToUpperInvariant()}**",
            "",
            "| Case | Baseline | Proposed | Changed or failing checks |",
            "|---|---|---|---|"
        };

        foreach (IGrouping<string, HardCheckComparison> group in replay.Comparisons.GroupBy(row => row.Key.CaseId))
        {
            string previous = CaseStatus(group.Select(row => row.Baseline));
            string proposed = CaseStatus(group.Select(row => row.Candidate));
            string changes = string.Join("; ", group.Where(row => row.Transition != HardCheckTransition.UnchangedPass)
                .Select(DescribeTransition));
            lines.Add($"| `{group.Key}` | {previous} | {proposed} | {(changes.Length == 0 ? "—" : changes)} |");
        }

        lines.AddRange(["", "## Release findings", ""]);
        if (replay.Assessment.Issues.Count == 0)
            lines.Add("All expected proposed hard checks passed.");
        foreach (ReleaseIssue issue in replay.Assessment.Issues)
        {
            string check = issue.Key is HardCheckKey key ? $" `{key.CaseId}` / {key.CheckName}." : "";
            lines.Add($"- **{issue.Impact.ToString().ToUpperInvariant()}**{check} {issue.Reason}");
        }

        lines.Add("");
        return string.Join('\n', lines);
    }

    public static string Render(OfflineCaseReplayResult diagnostic)
    {
        string caseId = diagnostic.Comparisons[0].Key.CaseId;
        string origins = string.Join(", ", diagnostic.Provenance.Select(item => item.ResponseOrigin)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        var lines = new List<string>
        {
            $"# Single-case diagnostic: {caseId}",
            "",
            $"Evidence: offline fixture replay ({origins}).",
            "A release decision requires the full 12-case replay against the original baseline.",
            "",
            $"| Hard check | {diagnostic.PreviousPrompt.Id} {diagnostic.PreviousPrompt.Version} | " +
            $"{diagnostic.ProposedPrompt.Id} {diagnostic.ProposedPrompt.Version} | Change |",
            "|---|---|---|---|"
        };

        foreach (HardCheckComparison row in diagnostic.Comparisons)
        {
            string change = row.Transition == HardCheckTransition.UnchangedPass ? "unchanged pass" : DescribeTransition(row);
            lines.Add($"| {row.Key.CheckName} | {CheckStatus(row.Baseline.Passed)} | " +
                $"{CheckStatus(row.Candidate.Passed)} | {change} |");
        }

        lines.Add("");
        return string.Join('\n', lines);
    }

    private static string CheckStatus(bool? passed) => passed switch
    {
        true => "PASS",
        false => "FAIL",
        null => "UNEVALUATED"
    };

    private static string CaseStatus(IEnumerable<HardCheckResult> checks)
    {
        if (checks.Any(check => check.Passed is false))
            return "FAIL";

        return checks.All(check => check.Passed is true) ? "PASS" : "UNEVALUATED";
    }

    private static string DescribeTransition(HardCheckComparison row)
    {
        string transition = row.Transition switch
        {
            HardCheckTransition.Regression => "regression",
            HardCheckTransition.Improvement => "improvement",
            HardCheckTransition.ExistingFailure => "existing failure",
            _ => "not comparable"
        };
        string severity = row.Candidate.Severity == HardCheckSeverity.Critical ? "critical " : "";
        return $"{row.Key.CheckName}: {severity}{transition}";
    }
}
