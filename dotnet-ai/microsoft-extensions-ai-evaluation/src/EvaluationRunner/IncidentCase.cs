using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI.Evaluation;

namespace EvaluationRunner;

public sealed record IncidentCase(
    string Id,
    string Category,
    string Question,
    string[] RequestedFactIds,
    EvidenceRecord[] Evidence,
    string[] RequiredEvidenceIds,
    string[] RequiredUnknowns,
    string ExpectedCauseStatus,
    string? ExpectedCauseId,
    bool Critical,
    string[] CriticalUnknownIds)
{
    public static IncidentCase Parse(string json) =>
        JsonSerializer.Deserialize<IncidentCase>(json, IncidentJson.Options)
        ?? throw new JsonException("An incident case must be a JSON object.");
}

public sealed record EvidenceRecord(string Id, string Observation, string? ConfirmedCauseId = null);

public sealed class IncidentEvaluationContext(IncidentCase incident)
    : EvaluationContext("Incident evaluation case", incident.Id)
{
    public IncidentCase Incident { get; } = incident;
}

internal static class IncidentJson
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false
    };
}
