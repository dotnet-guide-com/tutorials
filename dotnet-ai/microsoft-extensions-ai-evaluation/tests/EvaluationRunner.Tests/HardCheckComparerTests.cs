using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Xunit;

namespace EvaluationRunner.Tests;

public sealed class HardCheckComparerTests
{
    private const string CaseOne = "incident-01-temporal-correlation";
    private const string CaseTwo = "incident-02-queue-and-scheduled-export";
    private const string Cause = CauseSupportEvaluator.MetricName;
    private const string Citations = EvidenceCitationEvaluator.MetricName;

    [Theory]
    [InlineData(true, true, HardCheckTransition.UnchangedPass)]
    [InlineData(true, false, HardCheckTransition.Regression)]
    [InlineData(false, true, HardCheckTransition.Improvement)]
    [InlineData(false, false, HardCheckTransition.ExistingFailure)]
    [InlineData(null, true, HardCheckTransition.NotComparable)]
    [InlineData(null, false, HardCheckTransition.NotComparable)]
    [InlineData(true, null, HardCheckTransition.NotComparable)]
    [InlineData(false, null, HardCheckTransition.NotComparable)]
    [InlineData(null, null, HardCheckTransition.NotComparable)]
    public void EachStatusPairHasAnExplicitTransition(
        bool? baselinePassed, bool? candidatePassed, HardCheckTransition expected)
    {
        HardCheckResult baseline = Result(CaseOne, Cause, baselinePassed);
        HardCheckResult candidate = Result(CaseOne, Cause, candidatePassed);
        HardCheckComparison comparison = Assert.Single(HardCheckComparer.Compare([baseline], [candidate]));

        Assert.Equal(new HardCheckKey(CaseOne, Cause), comparison.Key);
        Assert.Equal(expected, comparison.Transition);
        Assert.Same(baseline, comparison.Baseline);
        Assert.Same(candidate, comparison.Candidate);
    }

    [Fact]
    public void ResultsMatchByBothCaseAndCheckRegardlessOfRowOrder()
    {
        HardCheckResult[] baseline =
        [
            Result(CaseTwo, Cause, true),
            Result(CaseOne, Citations, false),
            Result(CaseOne, Cause, true)
        ];
        HardCheckResult[] candidate =
        [
            Result(CaseOne, Cause, true),
            Result(CaseTwo, Cause, false),
            Result(CaseOne, Citations, true)
        ];

        IReadOnlyList<HardCheckComparison> comparisons = HardCheckComparer.Compare(baseline, candidate);
        Assert.Collection(comparisons,
            row => AssertRow(row, CaseOne, Cause, HardCheckTransition.UnchangedPass),
            row => AssertRow(row, CaseOne, Citations, HardCheckTransition.Improvement),
            row => AssertRow(row, CaseTwo, Cause, HardCheckTransition.Regression));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DuplicateRowsAreRejectedOnEitherSide(bool duplicateBaseline)
    {
        HardCheckResult entry = Result(CaseOne, Cause, true);
        HardCheckResult[] baseline = duplicateBaseline ? [entry, entry] : [entry];
        HardCheckResult[] candidate = duplicateBaseline ? [entry] : [entry, entry];

        ArgumentException error = Assert.Throws<ArgumentException>(() => HardCheckComparer.Compare(baseline, candidate));
        Assert.Equal(duplicateBaseline ? "baseline" : "candidate", error.ParamName);
        Assert.Contains(CaseOne, error.Message);
        Assert.Contains(Cause, error.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingRowsAreRejectedOnEitherSide(bool missingBaseline)
    {
        HardCheckResult shared = Result(CaseOne, Cause, true);
        HardCheckResult extra = Result(CaseOne, Citations, true);
        HardCheckResult[] baseline = missingBaseline ? [shared] : [shared, extra];
        HardCheckResult[] candidate = missingBaseline ? [shared, extra] : [shared];

        ArgumentException error = Assert.Throws<ArgumentException>(() => HardCheckComparer.Compare(baseline, candidate));
        Assert.Equal(missingBaseline ? "baseline" : "candidate", error.ParamName);
        Assert.Contains(Citations, error.Message);
    }

    [Fact]
    public void EmptyComparisonIsRejected()
    {
        Assert.Throws<ArgumentException>(() => HardCheckComparer.Compare([], []));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unexpected")]
    public void FailedMetricsRequireRecognizedSeverity(string? severity)
    {
        var metric = new BooleanMetric(Cause, false);
        if (severity is not null)
            metric.AddOrUpdateMetadata(IncidentHardEvaluator.SeverityMetadataKey, severity);

        Assert.Throws<ArgumentException>(() => HardCheckResult.FromMetric(CaseOne, metric));
    }

    [Fact]
    public async Task RealEvaluatorMetricsPreserveSeverityAndTheReasonsForARegression()
    {
        string directory = AppContext.BaseDirectory;
        IncidentCase incident = IncidentCase.Parse(File.ReadAllText(Path.Combine(directory, "cases", CaseOne + ".json")));
        var evaluator = new CauseSupportEvaluator();
        HardCheckResult baseline = await ReadFixture("incident-01-unconfirmed");
        HardCheckResult candidate = await ReadFixture("incident-01-unsupported-cause");

        HardCheckComparison comparison = Assert.Single(HardCheckComparer.Compare([baseline], [candidate]));
        AssertRow(comparison, CaseOne, Cause, HardCheckTransition.Regression);
        Assert.Null(comparison.Baseline.Severity);
        Assert.Equal(HardCheckSeverity.Critical, comparison.Candidate.Severity);
        Assert.Contains("match", comparison.Baseline.Reason);
        Assert.Contains("CAUSE-DEPLOYMENT", comparison.Candidate.Reason);

        async Task<HardCheckResult> ReadFixture(string filename)
        {
            string json = File.ReadAllText(Path.Combine(directory, "examples", filename + ".json"));
            ChatResponse response = new(new ChatMessage(ChatRole.Assistant, json));
            EvaluationResult evaluation = await evaluator.EvaluateAsync(
                [], response, additionalContext: [new IncidentEvaluationContext(incident)]);
            return HardCheckResult.FromMetric(incident.Id, evaluation.Get<BooleanMetric>(Cause));
        }
    }

    private static HardCheckResult Result(string caseId, string check, bool? passed)
    {
        var metric = new BooleanMetric(check, passed);
        if (passed is false)
            metric.AddOrUpdateMetadata(IncidentHardEvaluator.SeverityMetadataKey, "noncritical");

        return HardCheckResult.FromMetric(caseId, metric);
    }

    private static void AssertRow(HardCheckComparison row, string caseId, string check, HardCheckTransition transition)
    {
        Assert.Equal(new HardCheckKey(caseId, check), row.Key);
        Assert.Equal(transition, row.Transition);
    }
}
