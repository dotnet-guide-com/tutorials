using System.Text.Json;
using EvaluationRunner;

try
{
    if (args.FirstOrDefault() == "--case")
    {
        if (args.Length is < 2 or > 3)
            return Usage();

        string root = Path.GetFullPath(args.Length == 3 ? args[2] : ".");
        PromptIdentity candidate = LoadPrompt(root, "candidate", "v2");
        PromptIdentity repaired = LoadPrompt(root, "repaired", "v3");
        OfflineCaseReplayResult diagnostic = await OfflineReplay.RunCaseAsync(root, args[1], candidate, repaired);
        Console.Write(ReplayScorecard.Render(diagnostic));
        return 0;
    }

    bool compareRepaired = args.FirstOrDefault() == "--repaired";
    string[] paths = compareRepaired ? args[1..] : args;
    if (paths.Length > 2 || paths.FirstOrDefault()?.StartsWith("--", StringComparison.Ordinal) == true)
        return Usage();

    string sampleRoot = Path.GetFullPath(paths.Length == 0 ? "." : paths[0]);
    PromptIdentity baseline = LoadPrompt(sampleRoot, "baseline", "v1");
    PromptIdentity proposed = compareRepaired
        ? LoadPrompt(sampleRoot, "repaired", "v3")
        : LoadPrompt(sampleRoot, "candidate", "v2");
    OfflineReplayResult result = await OfflineReplay.RunAsync(sampleRoot, baseline, proposed);
    string scorecard = ReplayScorecard.Render(result);
    if (paths.Length == 2)
        File.WriteAllText(paths[1], scorecard);
    else
        Console.Write(scorecard);

    return 0;
}
catch (Exception error) when (error is IOException or InvalidDataException or JsonException or ArgumentException)
{
    Console.Error.WriteLine($"Offline replay failed: {error.Message}");
    return 1;
}

static PromptIdentity LoadPrompt(string root, string id, string version) =>
    PromptIdentity.Load(id, version, Path.Combine(root, "prompts", id + ".txt"));

static int Usage()
{
    Console.Error.WriteLine("Usage: EvaluationRunner [--repaired] [sample-root] [scorecard-output]");
    Console.Error.WriteLine("       EvaluationRunner --case <incident-id> [sample-root]");
    return 2;
}
