using System.Text.Json;
using Microsoft.Extensions.AI;

internal sealed class ScriptedChatClient : IChatClient
{
    public const string PromptMarker = "DG_OBSERVABILITY_PROMPT_CANARY";
    public const string ToolArgumentMarker = "DG_OBSERVABILITY_TOOL_ARGUMENT_CANARY";
    public const string ToolResultMarker = "DG_OBSERVABILITY_TOOL_RESULT_CANARY";
    public const string EvidenceMarker = "DG_OBSERVABILITY_EVIDENCE_BODY_CANARY";
    public const string ResponseMarker = "DG_OBSERVABILITY_RESPONSE_CANARY";

    public const string ToolName = "lookup_evidence";
    public const string TurnKey = "dotnet-guide.scripted-turn";
    private const string ToolCallId = "telemetry-evidence-call";

    private readonly ChatClientMetadata metadata = new("dotnet-guide-scripted", null, "scripted-model");

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (options?.AdditionalProperties?.TryGetValue(TurnKey, out object? state) != true
            || state is not ScriptedTurn turn)
        {
            throw new InvalidOperationException("The request did not provide scripted turn state.");
        }

        turn.CallCount++;
        ChatMessage[] transcript = messages.ToArray();
        turn.SawPrompt = transcript.Any(message => message.Role == ChatRole.User
            && message.Text.Contains(PromptMarker, StringComparison.Ordinal));
        if (!turn.SawPrompt)
        {
            throw new InvalidOperationException("The scripted model did not receive the incoming prompt.");
        }

        if (turn.CallCount == 1 && options?.Tools?.Count == 1)
        {
            return Task.FromResult(CreateResponse(new ChatMessage(ChatRole.Assistant,
                [new FunctionCallContent(ToolCallId, ToolName, new Dictionary<string, object?>
                {
                    ["incident"] = turn.IncidentId,
                    ["note"] = ToolArgumentMarker,
                })]), ChatFinishReason.ToolCalls, turn.CallCount));
        }

        var result = transcript.SelectMany(message => message.Contents).OfType<FunctionResultContent>()
            .Single(content => content.CallId == ToolCallId);
        var payload = JsonSerializer.Deserialize<ToolEvidence>(result.Result?.ToString() ?? "null");
        turn.SawToolResult = payload?.ProbeMarker == ToolResultMarker;
        turn.SawEvidence = payload?.Available == true && payload.Evidence?.Contains(EvidenceMarker, StringComparison.Ordinal) == true;
        turn.SawUnavailableEvidence = payload is { Available: false, Evidence: null };
        if (turn.CallCount != 2 || !turn.SawToolResult || !(turn.SawEvidence || turn.SawUnavailableEvidence))
        {
            throw new InvalidOperationException("The scripted turn requires valid evidence or an explicit unavailable result.");
        }

        string answer = turn.SawEvidence
            ? "E-201 records the deployment before the error spike in E-101. The cause is unconfirmed."
            : "Evidence is unavailable. The cause is unconfirmed.";
        return Task.FromResult(CreateResponse(new ChatMessage(ChatRole.Assistant, $"{answer} {ResponseMarker}"),
            ChatFinishReason.Stop, turn.CallCount));
    }

    private ChatResponse CreateResponse(ChatMessage message, ChatFinishReason reason, int callNumber) => new(message)
    {
        FinishReason = reason,
        ModelId = metadata.DefaultModelId,
        ResponseId = $"scripted-response-{callNumber}",
        Usage = new UsageDetails { InputTokenCount = 11, OutputTokenCount = 7, TotalTokenCount = 18 },
    };

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This probe uses non-streaming calls.");

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        if (serviceKey is not null)
        {
            return null;
        }

        return serviceType == typeof(ChatClientMetadata) ? metadata
            : serviceType.IsInstanceOfType(this) ? this : null;
    }

    public void Dispose() { }
}

internal sealed record ToolEvidence(bool Available, string? Evidence, string ProbeMarker);

internal sealed class ScriptedTurn(string incidentId)
{
    public string IncidentId { get; } = incidentId;
    public int CallCount { get; set; }
    public bool SawPrompt { get; set; }
    public bool SawToolResult { get; set; }
    public bool SawEvidence { get; set; }
    public bool SawUnavailableEvidence { get; set; }
}
