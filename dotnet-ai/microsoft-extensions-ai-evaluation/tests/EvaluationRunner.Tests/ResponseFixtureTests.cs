using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Xunit;

namespace EvaluationRunner.Tests;

public sealed class ResponseFixtureTests
{
    private const string CaseId = "incident-01-temporal-correlation";
    private const string PromptText = "abc";
    private static readonly DateTimeOffset CreatedAt = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly PromptIdentity Prompt = PromptIdentity.FromText("candidate", "v2", PromptText);

    [Fact]
    public void HashIsLowercaseSha256OfTheExactUtf8Text()
    {
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Prompt.Hash);
        Assert.NotEqual(Prompt.Hash, PromptIdentity.FromText(Prompt.Id, Prompt.Version, PromptText + "\n").Hash);
    }

    [Fact]
    public async Task PackagedFixtureLoadsAndItsRawResponseReachesTheEvaluator()
    {
        string sample = Path.Combine(AppContext.BaseDirectory, "examples", "provenance");
        PromptIdentity expected = PromptIdentity.Load("provenance-demo", "v1", Path.Combine(sample, "prompt.txt"));
        ResponseFixture fixture = ResponseFixture.Load(Path.Combine(sample, "incident-01-fixture.json"), CaseId, expected);
        Assert.Equal(ResponseOrigins.HandAuthoredFixture, fixture.Provenance.ResponseOrigin);
        Assert.Equal(expected.Hash, fixture.Provenance.PromptHash);
        Assert.Equal(expected.Id, fixture.Provenance.PromptId);
        Assert.Equal(expected.Version, fixture.Provenance.PromptVersion);
        Assert.Equal(CaseId, fixture.Provenance.CaseId);

        IncidentCase incident = IncidentCase.Parse(await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "cases", CaseId + ".json")));
        IEvaluator evaluator = new CauseSupportEvaluator();
        var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, fixture.ResponseText));
        EvaluationResult result = await evaluator.EvaluateAsync(
            [], response, additionalContext: [new IncidentEvaluationContext(incident)]);
        Assert.True(result.Get<BooleanMetric>(CauseSupportEvaluator.MetricName).Value);
    }

    [Theory]
    [InlineData("not even JSON")]
    [InlineData("")]
    [InlineData("\r\n")]
    public void RawResponseIsPreservedEvenWhenTheResponseContractWouldFail(string body)
    {
        ResponseFixture original = ResponseFixture.Create(
            CaseId, Prompt, body, ResponseOrigins.HandAuthoredFixture, CreatedAt);
        ResponseFixture parsed = ResponseFixture.Parse(original.ToJson(), CaseId, Prompt);

        Assert.Equal(body, parsed.ResponseText);
        Assert.Equal(CreatedAt, parsed.Provenance.CreatedAt);
        Assert.Null(parsed.Provenance.Model);
        Assert.Null(parsed.Provenance.GenerationSettings);
    }

    [Fact]
    public void CapturedFixtureRoundTripsModelAndSettingsAfterTheOriginalJsonIsDisposed()
    {
        ResponseFixture original;
        using (JsonDocument document = JsonDocument.Parse("""{"temperature":0.2,"maxOutputTokens":400}"""))
        {
            original = ResponseFixture.Create(CaseId, Prompt, "sample body",
                ResponseOrigins.CapturedLive, CreatedAt, "example-model", document.RootElement);
        }

        ResponseFixture parsed = ResponseFixture.Parse(original.ToJson(), CaseId, Prompt);
        Assert.Equal(ResponseOrigins.CapturedLive, parsed.Provenance.ResponseOrigin);
        Assert.Equal("example-model", parsed.Provenance.Model);
        Assert.Equal(0.2, parsed.Provenance.GenerationSettings?.GetProperty("temperature").GetDouble());
        Assert.Equal(400, parsed.Provenance.GenerationSettings?.GetProperty("maxOutputTokens").GetInt32());
    }

    [Fact]
    public void EditedPromptWithUnchangedIdAndVersionMakesFixtureStale()
    {
        PromptIdentity edited = PromptIdentity.FromText(Prompt.Id, Prompt.Version, PromptText + "!");
        InvalidDataException error = Assert.Throws<InvalidDataException>(() =>
            ResponseFixture.Parse(CreateExample().ToJson(), CaseId, edited));
        Assert.Contains("Stale fixture", error.Message);
    }

    [Theory]
    [InlineData("baseline", "v2")]
    [InlineData("candidate", "v3")]
    public void DifferentPromptIdentityIsRejectedEvenIfTextMatches(string id, string version)
    {
        PromptIdentity other = PromptIdentity.FromText(id, version, PromptText);
        Assert.Equal(Prompt.Hash, other.Hash);

        InvalidDataException error = Assert.Throws<InvalidDataException>(() =>
            ResponseFixture.Parse(CreateExample().ToJson(), CaseId, other));
        Assert.Contains("belongs to prompt", error.Message);
    }

    [Fact]
    public void WrongCaseIsRejectedEvenWithTheExpectedPrompt()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() =>
            ResponseFixture.Parse(CreateExample().ToJson(), "incident-02", Prompt));
        Assert.Contains("belongs to case", error.Message);
    }

    [Theory]
    [InlineData("cached")]
    [InlineData("fixture")]
    [InlineData("")]
    public void ReplayModesAndUnknownValuesCannotBeRecordedAsOrigins(string origin)
    {
        Assert.Throws<InvalidDataException>(() => ResponseFixture.Create(CaseId, Prompt, "body", origin, CreatedAt));
    }

    [Theory]
    [InlineData(null, "{}")]
    [InlineData("example-model", null)]
    [InlineData("example-model", "[]")]
    public void CapturedOriginRequiresModelAndObjectSettings(string? model, string? settings)
    {
        using JsonDocument? document = settings is null ? null : JsonDocument.Parse(settings);
        Assert.Throws<InvalidDataException>(() => ResponseFixture.Create(
            CaseId, Prompt, "body", ResponseOrigins.CapturedLive, CreatedAt, model, document?.RootElement));
    }

    [Fact]
    public void LoaderRejectsHandAuthoredFixtureClaimingAModel()
    {
        JsonNode document = JsonNode.Parse(CreateExample().ToJson())!;
        document["provenance"]!["model"] = "example-model";
        Assert.Throws<InvalidDataException>(() => ResponseFixture.Parse(document.ToJsonString(), CaseId, Prompt));
    }

    [Theory]
    [InlineData("caseId")]
    [InlineData("promptId")]
    [InlineData("promptVersion")]
    [InlineData("promptHash")]
    [InlineData("responseOrigin")]
    [InlineData("createdAt")]
    public void RequiredMetadataCannotBeOmitted(string field)
    {
        JsonNode document = JsonNode.Parse(CreateExample().ToJson())!;
        document["provenance"]!.AsObject().Remove(field);
        Assert.Throws<JsonException>(() => ResponseFixture.Parse(document.ToJsonString(), CaseId, Prompt));
    }

    [Fact]
    public void LoaderRejectsAnInvalidHash()
    {
        JsonNode document = JsonNode.Parse(CreateExample().ToJson())!;
        document["provenance"]!["promptHash"] = "not-a-sha256";
        Assert.Throws<InvalidDataException>(() => ResponseFixture.Parse(document.ToJsonString(), CaseId, Prompt));
    }

    private static ResponseFixture CreateExample() => ResponseFixture.Create(
        CaseId, Prompt, "test body", ResponseOrigins.HandAuthoredFixture, CreatedAt);
}
