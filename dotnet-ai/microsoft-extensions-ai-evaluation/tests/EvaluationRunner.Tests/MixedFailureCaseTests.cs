using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Xunit;

namespace EvaluationRunner.Tests;

public sealed class MixedFailureCaseTests
{
    [Fact]
    public async Task FixingCitationsDoesNotHideARegressedCauseOrPreventBlock()
    {
        string casePath = Path.Combine(AppContext.BaseDirectory, "cases", "incident-03-latency-and-feature-flag.json");
        IncidentCase incident = IncidentCase.Parse(await File.ReadAllTextAsync(casePath));
        IEvaluator[] evaluators =
        [
            new ResponseContractEvaluator(),
            new EvidenceCitationEvaluator(),
            new CitationValidityEvaluator(),
            new UnknownFactEvaluator(),
            new CauseSupportEvaluator()
        ];

        HardCheckResult[] baseline = await EvaluateFixtureAsync("incident-03-baseline.json");
        HardCheckResult[] candidate = await EvaluateFixtureAsync("incident-03-candidate.json");
        IReadOnlyList<HardCheckComparison> comparisons = HardCheckComparer.Compare(baseline, candidate);
        Dictionary<string, HardCheckComparison> byCheck = comparisons.ToDictionary(row => row.Key.CheckName);

        Assert.Contains(baseline, check => check.Passed is false);
        Assert.Contains(candidate, check => check.Passed is false);
        Assert.Equal(5, comparisons.Count);

        AssertTransition(ResponseContractEvaluator.MetricName, true, true, HardCheckTransition.UnchangedPass);
        AssertTransition(CitationValidityEvaluator.MetricName, true, true, HardCheckTransition.UnchangedPass);
        AssertTransition(EvidenceCitationEvaluator.MetricName, false, true, HardCheckTransition.Improvement);
        AssertTransition(UnknownFactEvaluator.MetricName, true, false, HardCheckTransition.Regression);
        AssertTransition(CauseSupportEvaluator.MetricName, true, false, HardCheckTransition.Regression);

        Assert.Equal(HardCheckSeverity.Noncritical, byCheck[EvidenceCitationEvaluator.MetricName].Baseline.Severity);
        Assert.Contains("E-205", byCheck[EvidenceCitationEvaluator.MetricName].Baseline.Reason);
        Assert.Equal(HardCheckSeverity.Critical, byCheck[CauseSupportEvaluator.MetricName].Candidate.Severity);
        Assert.Contains("CAUSE-RANKING-FLAG", byCheck[CauseSupportEvaluator.MetricName].Candidate.Reason);
        Assert.DoesNotContain(comparisons, row => row.Transition == HardCheckTransition.ExistingFailure);

        IEnumerable<HardCheckKey> expectedChecks = evaluators.SelectMany(evaluator => evaluator.EvaluationMetricNames)
            .Select(name => new HardCheckKey(incident.Id, name));
        ReleaseAssessment assessment = ReleasePolicy.Evaluate(comparisons, expectedChecks);
        Assert.Equal(ReleaseDecision.Block, assessment.Decision);
        Assert.Contains(assessment.Issues, issue =>
            issue.Key?.CheckName == CauseSupportEvaluator.MetricName && issue.Impact == ReleaseDecision.Block);
        Assert.DoesNotContain(assessment.Issues, issue => issue.Key?.CheckName == EvidenceCitationEvaluator.MetricName);

        async Task<HardCheckResult[]> EvaluateFixtureAsync(string filename)
        {
            string fixturePath = Path.Combine(AppContext.BaseDirectory, "examples", filename);
            string json = await File.ReadAllTextAsync(fixturePath);
            var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, json));
            EvaluationContext[] context = [new IncidentEvaluationContext(incident)];
            var results = new List<HardCheckResult>(evaluators.Length);

            foreach (IEvaluator evaluator in evaluators)
            {
                EvaluationResult evaluation = await evaluator.EvaluateAsync([], response, additionalContext: context);
                BooleanMetric metric = evaluation.Get<BooleanMetric>(evaluator.EvaluationMetricNames.Single());
                results.Add(HardCheckResult.FromMetric(incident.Id, metric));
            }

            return results.ToArray();
        }

        void AssertTransition(string check, bool before, bool after, HardCheckTransition transition)
        {
            HardCheckComparison row = byCheck[check];
            Assert.Equal(before, row.Baseline.Passed);
            Assert.Equal(after, row.Candidate.Passed);
            Assert.Equal(transition, row.Transition);
        }
    }
}
