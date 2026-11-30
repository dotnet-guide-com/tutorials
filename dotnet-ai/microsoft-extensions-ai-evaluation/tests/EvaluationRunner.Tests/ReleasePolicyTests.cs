using Microsoft.Extensions.AI.Evaluation;
using Xunit;

namespace EvaluationRunner.Tests;

public sealed class ReleasePolicyTests
{
    private static readonly HardCheckKey Citation = new("incident-03", EvidenceCitationEvaluator.MetricName);
    private static readonly HardCheckKey Cause = new("incident-03", CauseSupportEvaluator.MetricName);

    [Theory]
    [InlineData(true, true, false, ReleaseDecision.Ship)]
    [InlineData(false, true, false, ReleaseDecision.Ship)]
    [InlineData(true, false, false, ReleaseDecision.Block)]
    [InlineData(true, false, true, ReleaseDecision.Block)]
    [InlineData(false, false, true, ReleaseDecision.Block)]
    [InlineData(false, false, false, ReleaseDecision.Review)]
    [InlineData(null, true, false, ReleaseDecision.Ship)]
    [InlineData(null, false, true, ReleaseDecision.Block)]
    [InlineData(null, false, false, ReleaseDecision.Review)]
    [InlineData(true, null, false, ReleaseDecision.Review)]
    [InlineData(null, null, false, ReleaseDecision.Review)]
    public void PolicyAppliesToIndividualHardChecks(
        bool? baseline, bool? candidate, bool criticalCandidateFailure, ReleaseDecision expected)
    {
        HardCheckComparison row = Compare(Cause, baseline, candidate, criticalCandidateFailure);
        ReleaseAssessment assessment = ReleasePolicy.Evaluate([row], [Cause]);

        Assert.Equal(expected, assessment.Decision);
        if (expected == ReleaseDecision.Ship)
        {
            Assert.Empty(assessment.Issues);
            return;
        }

        ReleaseIssue issue = Assert.Single(assessment.Issues);
        Assert.Equal(Cause, issue.Key);
        Assert.Equal(expected, issue.Impact);
        Assert.False(string.IsNullOrWhiteSpace(issue.Reason));
    }

    [Fact]
    public void OptionalQualityConcernCanRequireReviewAfterAllHardChecksPass()
    {
        const string concern = "The reviewer flagged a material coherence drop.";
        HardCheckComparison row = Compare(Citation, true, true);
        ReleaseAssessment assessment = ReleasePolicy.Evaluate([row], [Citation], concern);

        Assert.Equal(ReleaseDecision.Review, assessment.Decision);
        ReleaseIssue issue = Assert.Single(assessment.Issues);
        Assert.Null(issue.Key);
        Assert.Equal(concern, issue.Reason);
    }

    [Fact]
    public void BlockTakesPrecedenceOverBothHardCheckAndQualityReview()
    {
        HardCheckComparison existingFailure = Compare(Citation, false, false);
        HardCheckComparison regression = Compare(Cause, true, false);

        ReleaseAssessment assessment = ReleasePolicy.Evaluate(
            [existingFailure, regression], [Citation, Cause], "Review the coherence score.");

        Assert.Equal(ReleaseDecision.Block, assessment.Decision);
        Assert.Contains(assessment.Issues, issue => issue.Key == Cause && issue.Impact == ReleaseDecision.Block);
        Assert.Contains(assessment.Issues, issue => issue.Key == Citation && issue.Impact == ReleaseDecision.Review);
        Assert.Contains(assessment.Issues, issue => issue.Key is null && issue.Impact == ReleaseDecision.Review);
    }

    [Fact]
    public void MissingExpectedResultPreventsShip()
    {
        ReleaseAssessment assessment = ReleasePolicy.Evaluate([Compare(Citation, true, true)], [Citation, Cause]);

        Assert.Equal(ReleaseDecision.Review, assessment.Decision);
        ReleaseIssue issue = Assert.Single(assessment.Issues);
        Assert.Equal(Cause, issue.Key);
        Assert.Contains("missing", issue.Reason);
    }

    [Fact]
    public void KnownBlockStillTakesPrecedenceWithIncompleteCoverage()
    {
        ReleaseAssessment assessment = ReleasePolicy.Evaluate([Compare(Cause, true, false)], [Citation, Cause]);

        Assert.Equal(ReleaseDecision.Block, assessment.Decision);
        Assert.Contains(assessment.Issues, issue => issue.Key == Citation && issue.Impact == ReleaseDecision.Review);
    }

    [Fact]
    public void EmptyResultsRequireReviewWhenChecksAreExpected()
    {
        ReleaseAssessment assessment = ReleasePolicy.Evaluate([], [Citation]);

        Assert.Equal(ReleaseDecision.Review, assessment.Decision);
        Assert.Equal(Citation, Assert.Single(assessment.Issues).Key);
    }

    [Fact]
    public void EmptyOrDuplicatedExpectedKeysAreRejected()
    {
        Assert.Throws<ArgumentException>(() => ReleasePolicy.Evaluate([], []));
        Assert.Throws<ArgumentException>(() => ReleasePolicy.Evaluate([], [Citation, Citation]));
    }

    [Fact]
    public void UnexpectedOrDuplicatedResultRowsAreRejected()
    {
        HardCheckComparison row = Compare(Citation, true, true);
        Assert.Throws<ArgumentException>(() => ReleasePolicy.Evaluate([row], [Cause]));
        Assert.Throws<ArgumentException>(() => ReleasePolicy.Evaluate([row, row], [Citation]));
    }

    private static HardCheckComparison Compare(
        HardCheckKey key, bool? baseline, bool? candidate, bool criticalCandidateFailure = false)
    {
        HardCheckResult previous = ReadMetric(baseline, critical: false);
        HardCheckResult proposed = ReadMetric(candidate, criticalCandidateFailure);
        return Assert.Single(HardCheckComparer.Compare([previous], [proposed]));

        HardCheckResult ReadMetric(bool? passed, bool critical)
        {
            var metric = new BooleanMetric(key.CheckName, passed);
            if (passed is false)
                metric.AddOrUpdateMetadata(IncidentHardEvaluator.SeverityMetadataKey, critical ? "critical" : "noncritical");

            return HardCheckResult.FromMetric(key.CaseId, metric);
        }
    }
}
