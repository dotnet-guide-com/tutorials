using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace EvaluationRunner;

public sealed record OfflineReplayResult(
    PromptIdentity BaselinePrompt,
    PromptIdentity CandidatePrompt,
    IReadOnlyList<HardCheckComparison> Comparisons,
    ReleaseAssessment Assessment,
    IReadOnlyList<ResponseProvenance> Provenance);

public sealed record OfflineCaseReplayResult(
    PromptIdentity PreviousPrompt,
    PromptIdentity ProposedPrompt,
    IReadOnlyList<HardCheckComparison> Comparisons,
    IReadOnlyList<ResponseProvenance> Provenance);

public static class OfflineReplay
{
    public static async Task<OfflineReplayResult> RunAsync(
        string root, PromptIdentity baseline, PromptIdentity candidate, CancellationToken cancellationToken = default)
    {
        IncidentCase[] cases = IncidentDataset.LoadAll(root);
        string baselineDirectory = Path.Combine(root, "responses", baseline.Id);
        string candidateDirectory = Path.Combine(root, "responses", candidate.Id);
        VerifyFixtureSet(baselineDirectory, cases);
        VerifyFixtureSet(candidateDirectory, cases);

        var baselineChecks = new List<HardCheckResult>();
        var candidateChecks = new List<HardCheckResult>();
        var provenance = new List<ResponseProvenance>();
        foreach (IncidentCase incident in cases)
        {
            ReplaySide previous = await EvaluateFixtureAsync(
                baselineDirectory, baseline, incident, cancellationToken);
            ReplaySide proposed = await EvaluateFixtureAsync(
                candidateDirectory, candidate, incident, cancellationToken);
            baselineChecks.AddRange(previous.Checks);
            candidateChecks.AddRange(proposed.Checks);
            provenance.Add(previous.Provenance);
            provenance.Add(proposed.Provenance);
        }

        IReadOnlyList<HardCheckComparison> comparisons = HardCheckComparer.Compare(baselineChecks, candidateChecks);
        IEnumerable<HardCheckKey> expected = from incident in cases
                                               from evaluator in IncidentHardChecks.All
                                               from name in evaluator.EvaluationMetricNames
                                               select new HardCheckKey(incident.Id, name);
        ReleaseAssessment assessment = ReleasePolicy.Evaluate(comparisons, expected);
        return new OfflineReplayResult(baseline, candidate, comparisons, assessment, provenance.AsReadOnly());
    }

    public static async Task<OfflineCaseReplayResult> RunCaseAsync(
        string root, string caseId, PromptIdentity previous, PromptIdentity proposed,
        CancellationToken cancellationToken = default)
    {
        IncidentCase incident = IncidentDataset.LoadOne(root, caseId);
        ReplaySide before = await EvaluateFixtureAsync(
            Path.Combine(root, "responses", previous.Id), previous, incident, cancellationToken);
        ReplaySide after = await EvaluateFixtureAsync(
            Path.Combine(root, "responses", proposed.Id), proposed, incident, cancellationToken);
        return new OfflineCaseReplayResult(
            previous, proposed, HardCheckComparer.Compare(before.Checks, after.Checks),
            [before.Provenance, after.Provenance]);
    }

    private static async Task<ReplaySide> EvaluateFixtureAsync(
        string directory, PromptIdentity prompt, IncidentCase incident, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ResponseFixture fixture = ResponseFixture.Load(
            Path.Combine(directory, incident.Id + ".json"), incident.Id, prompt);
        return new ReplaySide(
            fixture.Provenance, await EvaluateAsync(incident, fixture.ResponseText, cancellationToken));
    }

    private sealed record ReplaySide(ResponseProvenance Provenance, IReadOnlyList<HardCheckResult> Checks);

    private static void VerifyFixtureSet(string directory, IEnumerable<IncidentCase> cases)
    {
        var expected = cases.Select(incident => incident.Id).ToHashSet(StringComparer.Ordinal);
        var actual = Directory.GetFiles(directory, "*.json")
            .Select(path => Path.GetFileNameWithoutExtension(path)).ToHashSet(StringComparer.Ordinal);
        if (!expected.SetEquals(actual))
        {
            string missing = string.Join(", ", expected.Except(actual).Order(StringComparer.Ordinal));
            string unexpected = string.Join(", ", actual.Except(expected).Order(StringComparer.Ordinal));
            throw new InvalidDataException(
                $"Incomplete or unexpected fixtures in '{Path.GetFileName(directory)}'. " +
                $"Missing: [{missing}]. Unexpected: [{unexpected}].");
        }
    }

    private static async Task<List<HardCheckResult>> EvaluateAsync(
        IncidentCase incident, string responseText, CancellationToken cancellationToken)
    {
        var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, responseText));
        EvaluationContext[] context = [new IncidentEvaluationContext(incident)];
        var checks = new List<HardCheckResult>(IncidentHardChecks.All.Count);
        foreach (IEvaluator evaluator in IncidentHardChecks.All)
        {
            EvaluationResult result = await evaluator.EvaluateAsync(
                [], response, additionalContext: context, cancellationToken: cancellationToken);
            foreach (string name in evaluator.EvaluationMetricNames)
                checks.Add(HardCheckResult.FromMetric(incident.Id, result.Get<BooleanMetric>(name)));
        }

        return checks;
    }
}
