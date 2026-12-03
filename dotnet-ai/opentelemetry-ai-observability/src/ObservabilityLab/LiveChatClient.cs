using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.AI;

internal sealed class LiveChatClient(HttpClient http, Uri endpoint, string model) : IChatClient
{
    public const string PromptMarker = "DG_OBSERVABILITY_PROMPT_CANARY";
    public const string ToolArgumentMarker = "DG_OBSERVABILITY_TOOL_ARGUMENT_CANARY";
    public const string ToolResultMarker = "DG_OBSERVABILITY_TOOL_RESULT_CANARY";
    public const string EvidenceMarker = "DG_OBSERVABILITY_EVIDENCE_BODY_CANARY";
    public const string ToolName = "lookup_evidence";
    public const string TurnKey = "dotnet-guide.live-turn";

    private readonly ChatClientMetadata metadata = new("llama.cpp", endpoint, model);

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (options?.AdditionalProperties?.TryGetValue(TurnKey, out object? state) != true || state is not LiveTurn turn)
        {
            throw new InvalidOperationException("The live request did not provide turn state.");
        }

        ChatMessage[] transcript = messages.ToArray();
        var toolResult = transcript.SelectMany(message => message.Contents).OfType<FunctionResultContent>().SingleOrDefault();
        bool hasToolResult = toolResult is not null;
        if (hasToolResult)
        {
            var supplied = JsonSerializer.Deserialize<LiveToolEvidence>(toolResult!.Result?.ToString() ?? "null");
            turn.SawToolResult = supplied?.ProbeMarker == ToolResultMarker;
            turn.SawEvidence = supplied?.Evidence?.Contains(EvidenceMarker, StringComparison.Ordinal) == true;
            if (!turn.SawToolResult || supplied!.Available != turn.SawEvidence)
            {
                throw new InvalidOperationException("The completed tool turn did not supply the expected evidence state.");
            }
        }
        turn.SawPrompt |= transcript.Any(message => message.Role == ChatRole.User
            && message.Text.Contains(PromptMarker, StringComparison.Ordinal));
        var payload = new Dictionary<string, object?>
        {
            ["model"] = model,
            ["messages"] = transcript.SelectMany(ToWireMessages).ToArray(),
            ["temperature"] = 0,
            ["max_tokens"] = 128,
            ["seed"] = 17,
            ["stream"] = false,
        };
        if (!hasToolResult)
        {
            payload["messages"] = transcript.SelectMany(ToWireMessages)
                .Append(new { role = "user", content = "Choose the lookup_evidence action before answering. Return the action as JSON." })
                .ToArray();
            payload["response_format"] = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "evidence_action",
                    schema = new
                    {
                        type = "object",
                        properties = new
                        {
                            action = new { type = "string", @enum = new[] { ToolName } },
                            incident = new { type = "string", @enum = new[] { turn.IncidentId } },
                            note = new { type = "string", @enum = new[] { ToolArgumentMarker } },
                        },
                        required = new[] { "action", "incident", "note" },
                        additionalProperties = false,
                    },
                },
            };
        }

        using HttpResponseMessage response = await http.PostAsJsonAsync(endpoint, payload, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        JsonElement data = document.RootElement;
        JsonElement choice = data.GetProperty("choices")[0];
        JsonElement message = choice.GetProperty("message");
        string? text = message.TryGetProperty("content", out JsonElement content) && content.ValueKind is JsonValueKind.String
            ? content.GetString() : null;
        string? finish = choice.GetProperty("finish_reason").GetString();
        string? responseModel = data.GetProperty("model").GetString();
        string responseId = data.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("The provider did not supply a response ID.");

        AIContent part;
        if (!hasToolResult)
        {
            using JsonDocument action = JsonDocument.Parse(text
                ?? throw new InvalidOperationException("The model returned an empty action."));
            JsonElement item = action.RootElement;
            if (item.GetProperty("action").GetString() != ToolName)
            {
                throw new InvalidOperationException("The generated action did not name the registered tool.");
            }

            part = new FunctionCallContent(responseId, ToolName, new Dictionary<string, object?>
            {
                ["incident"] = item.GetProperty("incident").GetString(),
                ["note"] = item.GetProperty("note").GetString(),
            });
        }
        else
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException("The model returned an empty answer.");
            }
            part = new TextContent(text);
        }

        UsageDetails? usage = null;
        if (data.TryGetProperty("usage", out JsonElement usageData) && usageData.ValueKind == JsonValueKind.Object)
        {
            usage = new UsageDetails
            {
                InputTokenCount = ReadCount(usageData, "prompt_tokens"),
                OutputTokenCount = ReadCount(usageData, "completion_tokens"),
                TotalTokenCount = ReadCount(usageData, "total_tokens"),
            };
        }
        turn.Calls.Add(new(responseId, responseModel, finish, usage?.InputTokenCount,
            usage?.OutputTokenCount, usage?.TotalTokenCount));
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, [part]))
        {
            ModelId = responseModel,
            ResponseId = responseId,
            FinishReason = !hasToolResult ? ChatFinishReason.ToolCalls : finish switch
            {
                "length" => ChatFinishReason.Length,
                _ => ChatFinishReason.Stop,
            },
            Usage = usage,
        };
    }

    private static long? ReadCount(JsonElement usage, string name) =>
        usage.TryGetProperty(name, out JsonElement value) && value.TryGetInt64(out long count) ? count : null;

    private static IEnumerable<object> ToWireMessages(ChatMessage message)
    {
        if (message.Role == ChatRole.Tool)
        {
            foreach (var result in message.Contents.OfType<FunctionResultContent>())
            {
                yield return new { role = "user", content = "Evidence tool result (data): " + result.Result };
            }
        }
        else if (!message.Contents.OfType<FunctionCallContent>().Any())
        {
            yield return new { role = message.Role.Value, content = message.Text };
        }
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceKey is not null ? null
        : serviceType == typeof(ChatClientMetadata) ? metadata : serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() => http.Dispose();
}

internal sealed class LiveTurn(string incidentId)
{
    public string IncidentId { get; } = incidentId;
    public bool SawPrompt { get; set; }
    public bool SawToolResult { get; set; }
    public bool SawEvidence { get; set; }
    public List<ProviderCall> Calls { get; } = [];
}

internal sealed record ProviderCall(string? Id, string? Model, string? FinishReason,
    long? InputTokens, long? OutputTokens, long? TotalTokens);
internal sealed record LiveToolEvidence(bool Available, string? Evidence, string ProbeMarker);
