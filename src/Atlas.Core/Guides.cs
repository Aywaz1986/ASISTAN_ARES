namespace Atlas.Core;

/// <summary>The setup and trouble guides, kept inside the program so they are at hand wherever it is installed. Source: docs/guides.</summary>
public static class Guides
{
    public sealed record Guide(string Id, string Title, string Text);

    public static IReadOnlyList<Guide> All { get; } = Read();

    static List<Guide> Read()
    {
        var a = typeof(Guides).Assembly; var found = new List<Guide>();
        foreach (var name in a.GetManifestResourceNames().Where(n => n.StartsWith("guides/", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var r = new StreamReader(a.GetManifestResourceStream(name)!);
            var text = r.ReadToEnd().Replace("\r", ""); var end = text.IndexOf('\n');
            // "guides/1-google-drive.md": the number only orders them.
            var id = name["guides/".Length..^".md".Length]; found.Add(new(id[(id.IndexOf('-') + 1)..], text[..end].TrimStart('#', ' '), text[(end + 1)..].Trim()));
        }
        return found;
    }
}
