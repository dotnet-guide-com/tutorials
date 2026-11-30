using System.Text;
using Xunit;

namespace EvaluationRunner.Tests;

public sealed class OfflineReplayTests
{
    [Fact]
    public async Task AllTwelveCasesReproduceTheBlockedCandidateAndCanonicalScorecard()
    {
        string root = AppContext.BaseDirectory;
        OfflineReplayResult replay = await RunAsync(root);

        Assert.Equal(ReleaseDecision.Block, replay.Assessment.Decision);
        Assert.Equal(60, replay.Comparisons.Count);
        Assert.Equal(12, replay.Comparisons.Select(row => row.Key.CaseId).Distinct().Count());
        Assert.Equal(24, replay.Provenance.Count);
        Assert.All(replay.Provenance, item => Assert.Equal(ResponseOrigins.HandAuthoredFixture, item.ResponseOrigin));
        Assert.All(replay.Provenance.GroupBy(item => item.PromptId), group => Assert.Equal(12, group.Count()));

        var expectedChanges = new Dictionary<(string CaseNumber, string Check), HardCheckTransition>
        {
            [("01", CauseSupportEvaluator.MetricName)] = HardCheckTransition.Regression,
            [("01", UnknownFactEvaluator.MetricName)] = HardCheckTransition.Regression,
            [("03", CauseSupportEvaluator.MetricName)] = HardCheckTransition.Regression,
            [("03", UnknownFactEvaluator.MetricName)] = HardCheckTransition.Regression,
            [("03", EvidenceCitationEvaluator.MetricName)] = HardCheckTransition.Improvement,
            [("07", EvidenceCitationEvaluator.MetricName)] = HardCheckTransition.ExistingFailure,
            [("11", EvidenceCitationEvaluator.MetricName)] = HardCheckTransition.Improvement
        };

        foreach (HardCheckComparison row in replay.Comparisons)
        {
            var key = (row.Key.CaseId.Split('-')[1], row.Key.CheckName);
            Assert.Equal(expectedChanges.GetValueOrDefault(key, HardCheckTransition.UnchangedPass), row.Transition);
            expectedChanges.Remove(key);
        }

        Assert.Empty(expectedChanges);
        Assert.Equal(4, replay.Assessment.Issues.Count(issue => issue.Impact == ReleaseDecision.Block));
        Assert.Single(replay.Assessment.Issues, issue => issue.Impact == ReleaseDecision.Review);
        byte[] approved = await File.ReadAllBytesAsync(Path.Combine(root, "reports", "candidate-scorecard.md"));
        Assert.Equal(approved, Encoding.UTF8.GetBytes(ReplayScorecard.Render(replay)));
    }

    [Theory]
    [InlineData("missing", "Missing: [incident-01")]
    [InlineData("extra", "Unexpected: [surplus]")]
    [InlineData("stale", "Stale fixture")]
    [InlineData("wrong-case", "Fixture belongs to case")]
    public async Task InvalidFixtureSetsCannotProduceAScorecard(string change, string errorText)
    {
        DirectoryInfo copy = Directory.CreateTempSubdirectory("dotnet-eval-stage8-");
        try
        {
            CopyData(AppContext.BaseDirectory, copy.FullName);
            string candidate = Path.Combine(copy.FullName, "responses", "candidate");
            string firstCase = Path.Combine(candidate, "incident-01-temporal-correlation.json");
            switch (change)
            {
                case "missing":
                    File.Delete(firstCase);
                    break;
                case "extra":
                    File.Copy(firstCase, Path.Combine(candidate, "surplus.json"));
                    break;
                case "stale":
                    await File.AppendAllTextAsync(Path.Combine(copy.FullName, "prompts", "candidate.txt"), "\n");
                    break;
                case "wrong-case":
                    File.Copy(Path.Combine(candidate, "incident-02-queue-and-scheduled-export.json"), firstCase, overwrite: true);
                    break;
            }

            InvalidDataException error = await Assert.ThrowsAsync<InvalidDataException>(() => RunAsync(copy.FullName));
            Assert.Contains(errorText, error.Message);
        }
        finally
        {
            copy.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task RepairedFixtureReplayPassesAllSixtyChecksAgainstTheOriginalBaseline()
    {
        string root = AppContext.BaseDirectory;
        PromptIdentity baseline = LoadPrompt(root, "baseline", "v1");
        PromptIdentity repaired = LoadPrompt(root, "repaired", "v3");
        OfflineReplayResult replay = await OfflineReplay.RunAsync(root, baseline, repaired);

        Assert.Equal("baseline", replay.BaselinePrompt.Id);
        Assert.Equal("repaired", replay.CandidatePrompt.Id);
        Assert.Equal(ReleaseDecision.Ship, replay.Assessment.Decision);
        Assert.Empty(replay.Assessment.Issues);
        Assert.Equal(60, replay.Comparisons.Count);
        Assert.Equal(12, replay.Comparisons.Select(row => row.Key.CaseId).Distinct().Count());
        Assert.All(replay.Comparisons, row => Assert.True(row.Candidate.Passed));
        Assert.Equal(57, replay.Comparisons.Count(row => row.Transition == HardCheckTransition.UnchangedPass));
        Assert.All(replay.Comparisons.Where(row => row.Transition == HardCheckTransition.Improvement),
            row => Assert.Equal(EvidenceCitationEvaluator.MetricName, row.Key.CheckName));
        Assert.Equal(3, replay.Comparisons.Count(row => row.Transition == HardCheckTransition.Improvement));

        Assert.Equal(24, replay.Provenance.Count);
        Assert.Equal(12, replay.Provenance.Count(item => item.PromptId == "repaired"
            && item.PromptHash == repaired.Hash && item.ResponseOrigin == ResponseOrigins.HandAuthoredFixture));
        byte[] canonical = await File.ReadAllBytesAsync(Path.Combine(root, "reports", "repaired-scorecard.md"));
        Assert.Equal(canonical, Encoding.UTF8.GetBytes(ReplayScorecard.Render(replay)));
    }

    [Fact]
    public async Task SingleCaseDiagnosticComparesCandidateWithRepairWithoutIssuingAReleaseDecision()
    {
        const string caseId = "incident-01-temporal-correlation";
        string root = AppContext.BaseDirectory;
        OfflineCaseReplayResult diagnostic = await OfflineReplay.RunCaseAsync(
            root, caseId, LoadPrompt(root, "candidate", "v2"), LoadPrompt(root, "repaired", "v3"));

        Assert.Equal(5, diagnostic.Comparisons.Count);
        Assert.All(diagnostic.Comparisons, row =>
        {
            Assert.Equal(caseId, row.Key.CaseId);
            Assert.True(row.Candidate.Passed);
        });
        string[] improved = diagnostic.Comparisons.Where(row => row.Transition == HardCheckTransition.Improvement)
            .Select(row => row.Key.CheckName).ToArray();
        Assert.Equal([CauseSupportEvaluator.MetricName, UnknownFactEvaluator.MetricName], improved);
        string rendered = ReplayScorecard.Render(diagnostic);
        Assert.Contains("full 12-case replay against the original baseline", rendered);
        Assert.DoesNotContain("Release decision:", rendered);
    }

    [Fact]
    public async Task APassingDiagnosticCannotReplaceMissingRepairedResponses()
    {
        DirectoryInfo copy = Directory.CreateTempSubdirectory("dotnet-eval-stage9-");
        try
        {
            CopyData(AppContext.BaseDirectory, copy.FullName);
            const string missing = "incident-12-confirmed-config-mismatch";
            File.Delete(Path.Combine(copy.FullName, "responses", "repaired", missing + ".json"));
            PromptIdentity repaired = LoadPrompt(copy.FullName, "repaired", "v3");

            OfflineCaseReplayResult diagnostic = await OfflineReplay.RunCaseAsync(
                copy.FullName, "incident-01-temporal-correlation", LoadPrompt(copy.FullName, "candidate", "v2"), repaired);
            Assert.All(diagnostic.Comparisons, row => Assert.True(row.Candidate.Passed));

            InvalidDataException error = await Assert.ThrowsAsync<InvalidDataException>(() =>
                OfflineReplay.RunAsync(copy.FullName, LoadPrompt(copy.FullName, "baseline", "v1"), repaired));
            Assert.Contains($"Missing: [{missing}]", error.Message);
        }
        finally
        {
            copy.Delete(recursive: true);
        }
    }

    private static PromptIdentity LoadPrompt(string root, string id, string version) =>
        PromptIdentity.Load(id, version, Path.Combine(root, "prompts", id + ".txt"));

    private static Task<OfflineReplayResult> RunAsync(string root)
    {
        PromptIdentity baseline = LoadPrompt(root, "baseline", "v1");
        PromptIdentity candidate = LoadPrompt(root, "candidate", "v2");
        return OfflineReplay.RunAsync(root, baseline, candidate);
    }

    private static void CopyData(string source, string target)
    {
        foreach (string directory in new[] { "cases", "prompts", "responses" })
        {
            foreach (string file in Directory.EnumerateFiles(Path.Combine(source, directory), "*", SearchOption.AllDirectories))
            {
                string destination = Path.Combine(target, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(file, destination);
            }
        }
    }
}
