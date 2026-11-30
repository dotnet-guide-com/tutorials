using System.ClientModel;
using LiveEvaluation;
using Microsoft.Extensions.AI;
using OpenAI;

if (args.Length is < 2 or > 3)
{
    Console.Error.WriteLine("Usage: LiveEvaluation <sample-root> <output-parent> [incident-id]");
    return 2;
}

string? endpoint = Environment.GetEnvironmentVariable("DOTNET_EVAL_ENDPOINT");
string? model = Environment.GetEnvironmentVariable("DOTNET_EVAL_MODEL");
if (!Uri.TryCreate(endpoint, UriKind.Absolute, out Uri? uri) || string.IsNullOrWhiteSpace(model)
    || (uri.Scheme != Uri.UriSchemeHttps && !(uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)))
{
    Console.Error.WriteLine("Set DOTNET_EVAL_ENDPOINT to the provider's HTTPS API base URL or an HTTP loopback URL, and set DOTNET_EVAL_MODEL.");
    return 2;
}

string? key = Environment.GetEnvironmentVariable("DOTNET_EVAL_API_KEY");
if (string.IsNullOrWhiteSpace(key))
{
    if (!uri.IsLoopback)
    {
        Console.Error.WriteLine("Set DOTNET_EVAL_API_KEY to use an external model endpoint.");
        return 2;
    }

    key = "local";
}

string? judgeModel = Environment.GetEnvironmentVariable("DOTNET_EVAL_JUDGE_MODEL");
using IChatClient generator = CreateClient(uri, key, model);
using IChatClient? judge = string.IsNullOrWhiteSpace(judgeModel) ? null : CreateClient(uri, key, judgeModel);

try
{
    LiveEvaluationSummary result = await LiveEvaluationRun.RunAsync(
        args[0], args[1], generator, model, judge, args.Length == 3 ? args[2] : null);
    Console.WriteLine($"Fresh responses: {result.FreshResponses}. Verified cache hits: {result.CacheHits}.");
    Console.WriteLine($"Coherence scores: {result.CoherenceScores}/{result.CoherenceEvaluations}.");
    Console.WriteLine($"Output: {result.OutputDirectory}");
    return 0;
}
catch (Exception error) when (error is ClientResultException or IOException or InvalidDataException or InvalidOperationException
    || error is AggregateException aggregate && aggregate.Flatten().InnerExceptions.All(inner => inner is ClientResultException))
{
    Console.Error.WriteLine($"Live evaluation failed ({error.GetType().Name}). Check the endpoint, model, and run output.");
    return 1;
}

static IChatClient CreateClient(Uri endpoint, string key, string model) =>
    new OpenAIClient(new ApiKeyCredential(key), new OpenAIClientOptions { Endpoint = endpoint })
        .GetChatClient(model).AsIChatClient();
