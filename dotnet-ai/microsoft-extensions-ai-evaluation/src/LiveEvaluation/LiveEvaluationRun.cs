using System.Text.Json;
using EvaluationRunner;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;
using Microsoft.Extensions.AI.Evaluation.Reporting;
using Microsoft.Extensions.AI.Evaluation.Reporting.Storage;

namespace LiveEvaluation;

public sealed record LiveEvaluationSummary(
    string OutputDirectory, int Cases, int FreshResponses, int CacheHits,
    int CoherenceEvaluations, int CoherenceScores, string ResponseOrigin);

public static class LiveEvaluationRun
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<LiveEvaluationSummary> RunAsync(
        string sampleRoot, string outputParent, IChatClient generator, string generationModel,
        IChatClient? judge = null, string? caseId = null,
        string responseOrigin = ResponseOrigins.CapturedLive, CancellationToken cancellationToken = default)
    {
        IncidentCase[] cases = caseId is null ? IncidentDataset.LoadAll(sampleRoot) : [IncidentDataset.LoadOne(sampleRoot, caseId)];
        PromptIdentity[] prompts =
        [
            PromptIdentity.Load("baseline", "v1", Path.Combine(sampleRoot, "prompts", "baseline.txt")),
            PromptIdentity.Load("candidate", "v2", Path.Combine(sampleRoot, "prompts", "candidate.txt"))
        ];
        string output = Path.Combine(Path.GetFullPath(outputParent), $"evaluation-{Guid.NewGuid():N}");
        Directory.CreateDirectory(output);

        var counted = new CountingChatClient(generator);
        ReportingConfiguration cache = DiskBasedReportingConfiguration.Create(
            Path.Combine(output, "generation-cache"), [new ResponseContractEvaluator()], new ChatConfiguration(counted),
            enableResponseCaching: true);
        string reportRoot = Path.Combine(output, "reports");
        ReportingConfiguration hardChecks = DiskBasedReportingConfiguration.Create(
            reportRoot, IncidentHardChecks.All, enableResponseCaching: false, executionName: "hard-checks");
        ReportingConfiguration? coherence = judge is null ? null : DiskBasedReportingConfiguration.Create(
            reportRoot, [new CoherenceEvaluator()], new ChatConfiguration(judge),
            enableResponseCaching: false, executionName: "coherence");

        var generation = new ChatOptions { Temperature = 0.0f, MaxOutputTokens = 384, ResponseFormat = ChatResponseFormat.Json };
        JsonElement settings = JsonSerializer.SerializeToElement(new
        {
            generation.Temperature, generation.MaxOutputTokens, ResponseFormat = "json_object"
        }, JsonOptions);
        int cacheHits = 0;
        int coherenceEvaluations = 0;
        int coherenceScores = 0;
        foreach (PromptIdentity prompt in prompts)
        {
            string responses = Path.Combine(output, "responses", prompt.Id);
            Directory.CreateDirectory(responses);
            foreach (IncidentCase incident in cases)
            {
                string scenario = $"{prompt.Id}-{incident.Id}";
                ChatMessage[] messages =
                [
                    new(ChatRole.System, prompt.Text),
                    new(ChatRole.User, JsonSerializer.Serialize(new
                    {
                        incident.Question, incident.RequestedFactIds, incident.Evidence
                    }, JsonOptions))
                ];
                int beforeFresh = counted.CallCount;
                ChatResponse response = await FetchAsync(cache, scenario, messages, generation, cancellationToken);
                if (counted.CallCount != beforeFresh + 1)
                    throw new InvalidOperationException("The first request did not reach the generation client.");
                ResponseFixture fixture = ResponseFixture.Create(incident.Id, prompt, response.Text, responseOrigin,
                    DateTimeOffset.UtcNow,
                    responseOrigin == ResponseOrigins.CapturedLive ? generationModel : null,
                    responseOrigin == ResponseOrigins.CapturedLive ? settings : null);
                await File.WriteAllTextAsync(Path.Combine(responses, incident.Id + ".json"), fixture.ToJson(), cancellationToken);

                EvaluationResult result;
                await using (ScenarioRun run = await hardChecks.CreateScenarioRunAsync(
                    scenario, cancellationToken: cancellationToken))
                {
                    result = await run.EvaluateAsync(
                        messages, response, [new IncidentEvaluationContext(incident)], cancellationToken);
                }

                if (coherence is not null
                    && result.Get<BooleanMetric>(ResponseContractEvaluator.MetricName).Value is true)
                {
                    using JsonDocument body = JsonDocument.Parse(response.Text);
                    var summary = new ChatResponse(new ChatMessage(ChatRole.Assistant,
                        body.RootElement.GetProperty("summary").GetString()));
                    await using ScenarioRun run = await coherence.CreateScenarioRunAsync(
                        scenario, cancellationToken: cancellationToken);
                    EvaluationResult review = await run.EvaluateAsync(
                        [new ChatMessage(ChatRole.User, incident.Question)], summary, cancellationToken: cancellationToken);
                    coherenceEvaluations++;
                    if (review.Get<NumericMetric>(CoherenceEvaluator.CoherenceMetricName).Value is not null)
                        coherenceScores++;
                }

                if (cacheHits == 0)
                {
                    int before = counted.CallCount;
                    ChatResponse replay = await FetchAsync(cache, scenario, messages, generation, cancellationToken);
                    if (counted.CallCount != before || replay.Text != response.Text)
                        throw new InvalidOperationException("The identical verification request did not produce a cache hit.");

                    cacheHits++;
                }
            }
        }

        var summaryResult = new LiveEvaluationSummary(output, cases.Length, counted.CallCount, cacheHits,
            coherenceEvaluations, coherenceScores, responseOrigin);
        await File.WriteAllTextAsync(Path.Combine(output, "run-summary.json"),
            JsonSerializer.Serialize(summaryResult, JsonOptions), cancellationToken);
        return summaryResult;
    }

    private static async Task<ChatResponse> FetchAsync(ReportingConfiguration cache, string scenario,
        ChatMessage[] messages, ChatOptions options, CancellationToken cancellationToken)
    {
        await using ScenarioRun run = await cache.CreateScenarioRunAsync(scenario, cancellationToken: cancellationToken);
        return await run.ChatConfiguration!.ChatClient.GetResponseAsync(messages, options, cancellationToken);
    }

    private sealed class CountingChatClient(IChatClient inner) : DelegatingChatClient(inner)
    {
        public int CallCount { get; private set; }

        public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            CallCount++;
            return base.GetResponseAsync(messages, options, cancellationToken);
        }
    }
}
