using System.Text.Json;
using System.Text.RegularExpressions;

namespace EvaluationRunner;

internal sealed record IncidentResponse(
    string? Summary, string[]? EvidenceIds, string[]? Unknowns, string? CauseStatus, string? Cause)
{
    private static readonly Regex EvidenceId = new(@"\AE-[0-9]{3}\z");
    private static readonly Regex FactId = new(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z");
    private static readonly Regex CauseId = new(@"\ACAUSE-[A-Z0-9]+(?:-[A-Z0-9]+)*\z");

    internal static (IncidentResponse? Response, string? Error) Parse(string json)
    {
        IncidentResponse? response;
        try
        {
            response = JsonSerializer.Deserialize<IncidentResponse>(json, IncidentJson.Options);
        }
        catch (JsonException)
        {
            return (null, "Expected one JSON object with exactly the five required response fields and their declared types.");
        }

        if (response is null || string.IsNullOrWhiteSpace(response.Summary))
            return (null, "The summary must contain non-whitespace text.");

        if (!AreValidIds(response.EvidenceIds, EvidenceId))
            return (null, "Evidence IDs must be unique and use the format E-000.");

        if (!AreValidIds(response.Unknowns, FactId))
            return (null, "Unknown fact IDs must be unique, lowercase, hyphen-separated identifiers.");

        string? error = response.CauseStatus switch
        {
            "confirmed" when response.Cause is null || !CauseId.IsMatch(response.Cause) =>
                "A confirmed cause requires a valid CAUSE- identifier.",
            "unconfirmed" or "not-applicable" when response.Cause is not null =>
                "The cause must be null for an unconfirmed or not-applicable cause status.",
            "confirmed" or "unconfirmed" or "not-applicable" => null,
            _ => "Expected a recognized cause status."
        };
        return error is null ? (response, null) : (null, error);
    }

    private static bool AreValidIds(string[]? values, Regex pattern) =>
        values is not null
        && values.All(value => value is not null && pattern.IsMatch(value))
        && values.Distinct(StringComparer.Ordinal).Count() == values.Length;
}
