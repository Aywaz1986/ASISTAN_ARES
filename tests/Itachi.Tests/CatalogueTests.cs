using System.Text.RegularExpressions;
using Itachi.Core;

namespace Itachi.Tests;

public sealed class CatalogueTests
{
    static string Root() { for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "itachi.root"))) return d.FullName; throw new DirectoryNotFoundException("itachi.root"); }
    static string Slots(string s) => string.Join(",", Regex.Matches(s, @"\{\d[^}]*\}").Select(m => m.Value).Order(StringComparer.Ordinal));

    [Fact] public void Every_sentence_the_windows_look_up_has_a_Turkish_one()
    {
        var missing = new[] { "Itachi.Control", "Itachi.Spatial", "Itachi.Shell" }.SelectMany(p => Directory.GetFiles(Path.Combine(Root(), "src", p), "*.cs", SearchOption.AllDirectories))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\bL\.[TF]\(""((?:[^""\\]|\\.)*)""").Select(m => Regex.Unescape(m.Groups[1].Value)))
            .Where(s => !L.Turkish.ContainsKey(s)).Distinct().ToList();
        Assert.Empty(missing);
    }

    [Fact] public void Every_permission_has_a_Turkish_name() => Assert.Empty(Itachi.Core.Guardian.Capabilities.All.Values.Where(c => !c.OwnerOnly && !L.Turkish.ContainsKey(c.What)).Select(c => c.What));

    [Fact] public void Every_service_sentence_on_the_AI_and_offline_pages_has_a_Turkish_one() => Assert.Empty(Itachi.Service.Parts.Standard.SelectMany(p => new[] { p.Name, p.What, p.Needs }).Concat(Itachi.Service.Provider.All.Select(p => p.Cost)).Where(s => s.Length > 0 && !L.Turkish.ContainsKey(s)));

    [Fact] public void Every_sentence_the_installer_shows_has_a_Turkish_one()
    {
        var code = File.ReadAllText(Path.Combine(Root(), "src", "Itachi.Setup", "Setup.cs"));
        var pairs = Regex.Matches(code, @"\{ ""((?:[^""\\]|\\.)*)"", ""((?:[^""\\]|\\.)*)"" \}");
        var known = pairs.Select(m => m.Groups[1].Value).ToHashSet();
        Assert.Empty(Regex.Matches(code, @"Setup\.T\(""((?:[^""\\]|\\.)*)""\)").Select(m => m.Groups[1].Value).Where(s => !known.Contains(s)));
        Assert.All(pairs, m => Assert.Equal(Slots(m.Groups[1].Value), Slots(m.Groups[2].Value)));
    }

    [Fact] public void Turkish_sentences_keep_the_same_blanks() => Assert.All(L.Turkish.Where(p => p.Key.Contains('{')), p => Assert.Equal(Slots(p.Key), Slots(p.Value)));

    [Fact] public void Turkish_comes_first_and_English_can_be_chosen()
    {
        try
        {
            L.Use(null); Assert.Equal("Kaydedildi.", L.T("Saved.")); Assert.Equal("2 eklendi, 1 güncellendi.", L.F("{0} added, {1} updated.", 2, 1));
            L.Use("en"); Assert.Equal("Saved.", L.T("Saved."));
            L.Use("tr"); Assert.Equal("No such sentence.", L.T("No such sentence."));
        }
        finally { L.Use(null); }
    }
}
