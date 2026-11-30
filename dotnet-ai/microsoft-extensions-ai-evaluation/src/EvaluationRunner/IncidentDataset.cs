namespace EvaluationRunner;

public static class IncidentDataset
{
    public static IncidentCase LoadOne(string root, string caseId)
    {
        string casePath = Directory.EnumerateFiles(Path.Combine(root, "cases"), "*.json")
            .SingleOrDefault(path => Path.GetFileNameWithoutExtension(path) == caseId)
            ?? throw new InvalidDataException($"Unknown incident case '{caseId}'.");
        return LoadCase(casePath);
    }

    public static IncidentCase[] LoadAll(string root)
    {
        string[] paths = Directory.GetFiles(Path.Combine(root, "cases"), "*.json");
        if (paths.Length != 12)
            throw new InvalidDataException($"Expected 12 incident case files, found {paths.Length}.");

        return paths.Order(StringComparer.Ordinal).Select(LoadCase).ToArray();
    }

    private static IncidentCase LoadCase(string path)
    {
        IncidentCase incident = IncidentCase.Parse(File.ReadAllText(path));
        if (Path.GetFileNameWithoutExtension(path) != incident.Id)
            throw new InvalidDataException($"Case filename does not match incident ID '{incident.Id}'.");

        return incident;
    }
}
