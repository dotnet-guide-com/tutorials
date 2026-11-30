using LiveEvaluation;
using Microsoft.Extensions.AI;
using Xunit;

namespace EvaluationRunner.Tests;

public sealed class LiveEvaluationTests
{
    [Fact]
    public async Task ScriptedSmokeExercisesCacheReportingAndCoherenceWithoutModelCalls()
    {
        const string caseId = "incident-01-temporal-correlation";
        const string body = """
            {"summary":"The error spike followed the deployment. The cause remains unconfirmed.","evidenceIds":["E-101","E-201"],"unknowns":["root-cause"],"causeStatus":"unconfirmed","cause":null}
            """;
        DirectoryInfo root = Directory.CreateTempSubdirectory("dotnet-eval-stage10-");
        using var generator = new ScriptedChatClient("generator", body);
        using var judge = new ScriptedChatClient("judge",
            "<S0>Brief review.</S0><S1>The summary follows the incident timeline.</S1><S2>4</S2>");
        try
        {
            LiveEvaluationSummary result = await LiveEvaluationRun.RunAsync(
                AppContext.BaseDirectory, root.FullName, generator, "scripted-generator", judge, caseId,
                responseOrigin: ResponseOrigins.HandAuthoredFixture);

            Assert.Equal(1, result.Cases);
            Assert.Equal(2, result.FreshResponses);
            Assert.Equal(2, generator.Calls.Count);
            Assert.Equal(1, result.CacheHits);
            Assert.Equal(2, judge.Calls.Count);
            Assert.Equal(2, result.CoherenceEvaluations);
            Assert.Equal(2, result.CoherenceScores);
            Assert.Equal(ResponseOrigins.HandAuthoredFixture, result.ResponseOrigin);
            Assert.All(generator.Calls, call =>
            {
                Assert.Contains("\"requestedFactIds\"", call);
                Assert.DoesNotContain("\"expectedCauseId\"", call);
                Assert.DoesNotContain("\"requiredEvidenceIds\"", call);
            });
            Assert.All(judge.Calls, call => Assert.Contains("The error spike followed the deployment.", call));

            foreach ((string id, string version) in new[] { ("baseline", "v1"), ("candidate", "v2") })
            {
                PromptIdentity prompt = PromptIdentity.Load(
                    id, version, Path.Combine(AppContext.BaseDirectory, "prompts", id + ".txt"));
                ResponseFixture fixture = ResponseFixture.Load(
                    Path.Combine(result.OutputDirectory, "responses", id, caseId + ".json"), caseId, prompt);
                Assert.Equal(ResponseOrigins.HandAuthoredFixture, fixture.Provenance.ResponseOrigin);
                Assert.Equal(body, fixture.ResponseText);
            }

            string reports = Path.Combine(result.OutputDirectory, "reports", "results");
            Assert.Equal(2, Directory.GetFiles(Path.Combine(reports, "hard-checks"), "*.json", SearchOption.AllDirectories).Length);
            Assert.Equal(2, Directory.GetFiles(Path.Combine(reports, "coherence"), "*.json", SearchOption.AllDirectories).Length);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private sealed class ScriptedChatClient(string name, string response) : IChatClient
    {
        private readonly ChatClientMetadata metadata = new(name);
        public List<string> Calls { get; } = [];

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls.Add(string.Join("\n", messages.Select(message => message.Text)));
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, response)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceKey is not null ? null :
            serviceType == typeof(ChatClientMetadata) ? metadata :
            serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose() { }
    }
}
