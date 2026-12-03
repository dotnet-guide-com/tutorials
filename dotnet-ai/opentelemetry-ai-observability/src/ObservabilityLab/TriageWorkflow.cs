using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.AI;

internal static class TriageWorkflow
{
    public const string AiSourceName = "Experimental.Microsoft.Extensions.AI";

    public static async Task<TriageReply> RunAsync(IChatClient chat, HttpClient client, string incidentId, string question,
        bool live, CancellationToken cancellation)
    {
        Activity serverSpan = Activity.Current ?? throw new InvalidOperationException("Missing Triage server activity.");
        var turn = new ScriptedTurn(incidentId);
        var liveTurn = live ? new LiveTurn(incidentId) : null;

        int toolCalls = 0;
        bool sawToolArgument = false;
        EvidenceReply? evidence = null;

        async Task<string> LookupAsync(string incident, string note, CancellationToken toolCancellation)
        {
            toolCalls++;
            sawToolArgument = note == ScriptedChatClient.ToolArgumentMarker;
            if (incident != incidentId || !sawToolArgument)
            {
                throw new InvalidOperationException("Unexpected arguments reached the scripted tool.");
            }

            evidence = await EvidenceLookup.GetAsync(client, incident, toolCancellation);
            // An unavailable result completes orchestration but represents a failed tool operation.
            // Only annotate the matching tool activity, even if tracing omits that activity.
            if (evidence is null && Activity.Current is { } tool
                && tool.Source.Name == AiSourceName
                && tool.GetTagItem("gen_ai.operation.name") is "execute_tool"
                && tool.GetTagItem("gen_ai.tool.name") is ScriptedChatClient.ToolName)
            {
                tool.SetTag("error.type", "evidence_unavailable");
                tool.SetStatus(ActivityStatusCode.Error);
            }

            return JsonSerializer.Serialize(new ToolEvidence(
                evidence is not null, evidence?.Evidence, ScriptedChatClient.ToolResultMarker));
        }

        var options = new ChatOptions
        {
            Tools = [AIFunctionFactory.Create(LookupAsync, ScriptedChatClient.ToolName)],
            AdditionalProperties = new(),
        };
        if (liveTurn is null)
        {
            options.AdditionalProperties[ScriptedChatClient.TurnKey] = turn;
        }
        else
        {
            options.AdditionalProperties[LiveChatClient.TurnKey] = liveTurn;
        }

        ChatMessage[] messages = live
            ? [new(ChatRole.System, "You summarize incident evidence. Use the tool result. State that the cause is unconfirmed. "
                + "If evidence is available, cite its evidence IDs and summarize the timeline in one short sentence. "
                + "If no evidence is available, say so and do not invent evidence. Do not repeat test markers."),
                new(ChatRole.User, question)]
            : [new(ChatRole.User, question)];
        ChatResponse response = await chat.GetResponseAsync(messages, options, cancellation);
        object probe = liveTurn is null
            ? new TurnProbe(turn.CallCount, toolCalls, turn.SawPrompt, sawToolArgument,
                turn.SawToolResult, turn.SawEvidence, turn.SawUnavailableEvidence)
            : new LiveProbe(liveTurn.Calls.ToArray(), toolCalls, liveTurn.SawPrompt, sawToolArgument,
                liveTurn.SawToolResult, liveTurn.SawEvidence, response.Text);
        string answer = live && evidence is null ? "Evidence is unavailable. The cause is unconfirmed." : response.Text;
        return new(evidence is not null, answer, probe,
            Environment.ProcessId, serverSpan.TraceId.ToString(), serverSpan.SpanId.ToString(), evidence);
    }
}

internal sealed record TurnProbe(int ModelCalls, int ToolCalls, bool SawPrompt, bool SawToolArgument, bool SawToolResult, bool SawEvidence, bool SawUnavailableEvidence);

internal sealed record LiveProbe(ProviderCall[] ProviderCalls, int ToolCalls, bool SawPrompt, bool SawToolArgument,
    bool SawToolResult, bool SawEvidence, string ModelText);
