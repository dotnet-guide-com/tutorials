using System.Security.Cryptography;
using System.Text;

namespace EvaluationRunner;

public sealed class PromptIdentity
{
    private static readonly UTF8Encoding Utf8 = new(false, true);

    private PromptIdentity(string id, string version, string text)
    {
        Id = id;
        Version = version;
        Text = text;
        Hash = Convert.ToHexStringLower(SHA256.HashData(Utf8.GetBytes(text)));
    }

    public string Id { get; }
    public string Version { get; }
    public string Text { get; }
    public string Hash { get; }

    public static PromptIdentity FromText(string id, string version, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return new PromptIdentity(id, version, text);
    }

    public static PromptIdentity Load(string id, string version, string path) =>
        FromText(id, version, Utf8.GetString(File.ReadAllBytes(path)));
}
