using System.Text.Json;
using System.Text.RegularExpressions;

namespace EvaluationRunner;

public static class ResponseOrigins
{
    public const string CapturedLive = "captured-live";
    public const string HandAuthoredFixture = "hand-authored-fixture";
}

public sealed record ResponseProvenance(
    string CaseId,
    string PromptId,
    string PromptVersion,
    string PromptHash,
    string ResponseOrigin,
    DateTimeOffset CreatedAt,
    string? Model = null,
    JsonElement? GenerationSettings = null);

public sealed class ResponseFixture
{
    private static readonly Regex Sha256Hex = new(@"\A[a-f0-9]{64}\z");
    private static readonly JsonSerializerOptions OutputOptions = new(IncidentJson.Options) { WriteIndented = true };

    private ResponseFixture(ResponseProvenance provenance, string responseText)
    {
        Provenance = provenance;
        ResponseText = responseText;
    }

    public ResponseProvenance Provenance { get; }
    public string ResponseText { get; }

    public static ResponseFixture Create(
        string caseId, PromptIdentity prompt, string responseText, string responseOrigin,
        DateTimeOffset createdAt, string? model = null, JsonElement? generationSettings = null)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(responseText);
        var provenance = new ResponseProvenance(
            caseId, prompt.Id, prompt.Version, prompt.Hash, responseOrigin, createdAt,
            model, generationSettings?.Clone());
        ValidateMetadata(provenance);
        return new ResponseFixture(provenance, responseText);
    }

    public string ToJson() => JsonSerializer.Serialize(new FixtureDocument(Provenance, ResponseText), OutputOptions);

    public static ResponseFixture Load(string path, string expectedCaseId, PromptIdentity expectedPrompt) =>
        Parse(File.ReadAllText(path), expectedCaseId, expectedPrompt);

    public static ResponseFixture Parse(string json, string expectedCaseId, PromptIdentity expectedPrompt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedCaseId);
        ArgumentNullException.ThrowIfNull(expectedPrompt);
        FixtureDocument? fixture = JsonSerializer.Deserialize<FixtureDocument>(json, IncidentJson.Options);
        if (fixture?.Provenance is null || fixture.ResponseText is null)
            throw new InvalidDataException("A response fixture requires metadata and a responseText string.");

        ResponseProvenance provenance = fixture.Provenance;
        ValidateMetadata(provenance);
        if (provenance.CaseId != expectedCaseId)
            throw new InvalidDataException($"Fixture belongs to case '{provenance.CaseId}', expected '{expectedCaseId}'.");

        if (provenance.PromptId != expectedPrompt.Id || provenance.PromptVersion != expectedPrompt.Version)
            throw new InvalidDataException(
                $"Fixture belongs to prompt '{provenance.PromptId}' ({provenance.PromptVersion}), " +
                $"expected '{expectedPrompt.Id}' ({expectedPrompt.Version}).");

        if (provenance.PromptHash != expectedPrompt.Hash)
            throw new InvalidDataException($"Stale fixture for case '{expectedCaseId}': prompt content has changed.");

        return new ResponseFixture(provenance, fixture.ResponseText);
    }

    private static void ValidateMetadata(ResponseProvenance metadata)
    {
        if (string.IsNullOrWhiteSpace(metadata.CaseId) || string.IsNullOrWhiteSpace(metadata.PromptId)
            || string.IsNullOrWhiteSpace(metadata.PromptVersion)
            || metadata.PromptHash is null || !Sha256Hex.IsMatch(metadata.PromptHash)
            || metadata.CreatedAt == default)
            throw new InvalidDataException("Expected case and prompt identity, a lowercase SHA-256 hash, and a creation timestamp.");

        switch (metadata.ResponseOrigin)
        {
            case ResponseOrigins.CapturedLive:
                if (string.IsNullOrWhiteSpace(metadata.Model) || metadata.GenerationSettings?.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException("A captured-live fixture requires a model and a generation-settings object.");
                break;
            case ResponseOrigins.HandAuthoredFixture:
                if (metadata.Model is not null || metadata.GenerationSettings is not null)
                    throw new InvalidDataException("A hand-authored fixture cannot claim a model or generation settings.");
                break;
            default:
                throw new InvalidDataException($"Unsupported response origin '{metadata.ResponseOrigin}'.");
        }
    }

    private sealed record FixtureDocument(ResponseProvenance Provenance, string ResponseText);
}
