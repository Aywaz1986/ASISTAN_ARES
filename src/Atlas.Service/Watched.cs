using System.Text.RegularExpressions;
using Atlas.Hands;

namespace Atlas.Service;

/// <summary>
/// One step learned by watching, written so the owner can read and change it: “program: X”, “klasör: yol”,
/// “dosya: yol”, “bas [program]: ad”, “yaz [program] &lt;alan&gt;: metin”, “ekle [program] &lt;alan&gt;: metin”,
/// “tuş [program]: ctrl+s”. A line break in a text is written ↵.
/// </summary>
public sealed partial record WatchedStep(string Verb, string App, string Field, string Text)
{
    public const int Most = 30, MostLetters = 500;

    [GeneratedRegex(@"^(?<v>program|klasör|dosya)\s*:\s*(?<t>.+)$", RegexOptions.IgnoreCase)] private static partial Regex Plain();
    [GeneratedRegex(@"^(?<v>bas|tuşla|tuş)\s*\[(?<a>[^\]]+)\]\s*:\s*(?<t>.+)$", RegexOptions.IgnoreCase)] private static partial Regex In();
    [GeneratedRegex(@"^(?<v>yaz|ekle)\s*\[(?<a>[^\]]+)\]\s*(?:<(?<f>[^>]*)>)?\s*:\s?(?<t>.*)$", RegexOptions.IgnoreCase)] private static partial Regex Write();

    public static WatchedStep? Parse(string step)
    {
        var s = step.Trim();
        if (Plain().Match(s) is { Success: true } p) return new(p.Groups["v"].Value.ToLowerInvariant(), "", "", p.Groups["t"].Value.Trim());
        if (In().Match(s) is { Success: true } i) return new(i.Groups["v"].Value.ToLowerInvariant(), i.Groups["a"].Value.Trim(), "", i.Groups["t"].Value.Trim());
        if (Write().Match(s) is { Success: true } w) return new(w.Groups["v"].Value.ToLowerInvariant(), w.Groups["a"].Value.Trim(), w.Groups["f"].Value.Trim(), w.Groups["t"].Value.Replace("↵", "\n"));
        return null;
    }

    static string App_(string app) => app.Replace('[', '(').Replace(']', ')').Trim();
    public string Step => Verb switch
    {
        "bas" or "tuş" or "tuşla" => $"{Verb} [{App_(App)}]: {Text}",
        "yaz" or "ekle" => $"{Verb} [{App_(App)}]{(Field.Length > 0 ? $" <{Field.Replace('<', '(').Replace('>', ')')}>" : "")}: {Text.Replace("\r", "").Replace("\n", "↵")}",
        _ => $"{Verb}: {Text}",
    };

    /// <summary>Why this step can't be part of a skill, or null.</summary>
    public string? Refusal => Verb switch
    {
        "program" when Text.Length > 100 => "Program adı çok uzun.",
        "klasör" or "dosya" when !Path.IsPathFullyQualified(Text) => $"“{Text}” tam bir yol değil.",
        "yaz" or "ekle" when Text.Length is 0 or > MostLetters => $"Yazılacak metin boş ya da {MostLetters} harften uzun.",
        "tuş" when !Combo().IsMatch(Text) => $"“{Text}” basabileceğim bir kısayol değil.",
        "tuşla" when Text.Length > 100 || !Text.All(HandsService.Tappable) => $"“{Text}” yalnız rakam ve işlem tuşları olmalı.",
        _ => null,
    };
    [GeneratedRegex(@"^(?!(?:.*\+)?ctrl\+(?:.*\+)?alt\+)(?!(?:.*\+)?alt\+(?:.*\+)?ctrl\+)(?:(?:ctrl|alt|shift)\+)*(?:[a-z0-9]|f[1-9]|enter|tab|esc|space|backspace|delete|home|end|up|down|left|right|pageup|pagedown|plus|minus)$", RegexOptions.IgnoreCase)] private static partial Regex Combo();
}

/// <summary>Turns what was seen into steps: one step for each thing done, not one for each click or letter.</summary>
public sealed partial class Recorder
{
    readonly List<WatchedStep> _steps = [];
    readonly List<string> _missed = [];
    string _app = "";
    /// <summary>The program that will come up because a file was just opened; opening the file already says so.</summary>
    bool _fromFile;

    public IReadOnlyList<string> Steps => [.. _steps.Select(x => x.Step)];
    public IReadOnlyList<string> Missed => _missed;

    public void Add(Observed seen)
    {
        switch (seen)
        {
            case Missed m: Note(m.Why); break;
            case InApp a: Enter(a.App); break;
            case InFolder f:
                // Only where one ended up matters, not every folder gone through on the way.
                if (_steps.Count > 0 && (_steps[^1].Verb == "klasör" || _steps[^1] is { Verb: "program" } p && p.Text == _app && _fromExplorer)) _steps.RemoveAt(_steps.Count - 1);
                Put(new("klasör", "", "", f.Path)); _app = ""; _fromFile = false; _inFolder = true; break;
            case OpenedFile f: Put(new("dosya", "", "", f.Path)); _app = ""; _fromFile = true; break;
            case Clicked c: Enter(c.App); Put(new("bas", c.App, "", Tidy(c.Name))); break;
            case Typed t: Type(t); break;
            case Tapped t: Tap(t); break;
            case Shortcut k: Enter(k.App); Put(new("tuş", k.App, "", k.Combo)); break;
        }
    }

    bool _inFolder, _fromExplorer;

    void Enter(string app)
    {
        if (app == _app) return;
        _app = app;
        if (_fromFile) { _fromFile = false; return; }
        // The folder step has already brought the file window to the front.
        if (_inFolder && app is "File Explorer" or "Windows Gezgini" or "Dosya Gezgini" or "Windows Explorer") return;
        _inFolder = false; _fromExplorer = app.Contains("Explorer", StringComparison.OrdinalIgnoreCase) || app.Contains("Gezgin", StringComparison.OrdinalIgnoreCase);
        Put(new("program", "", "", app));
    }

    /// <summary>Digits and signs pressed one after another, as on a calculator, are one step.</summary>
    void Tap(Tapped t)
    {
        Enter(t.App);
        var at = _steps.Count > 0 && _steps[^1] is { Verb: "tuşla" } last && last.App == t.App ? _steps.Count - 1 : -1;
        var all = (at >= 0 ? _steps[at].Text : "") + t.Key;
        if (Secretive().IsMatch(all) || all.Length > 100) { if (at >= 0) _steps.RemoveAt(at); Note("Kart ya da kimlik numarasına benzeyen ya da çok uzun bir sayıyı kaydetmedim."); return; }
        var step = new WatchedStep("tuşla", t.App, "", all);
        if (at >= 0) _steps[at] = step; else Put(step);
    }

    void Type(Typed t)
    {
        var field = Tidy(t.Field); if (field.Length > 60) field = "";
        Enter(t.App);
        var verb = t.Document ? "ekle" : "yaz";
        var at = _steps.Count > 0 && _steps[^1] is { } last && last.Verb == verb && last.App == t.App && last.Field == field ? _steps.Count - 1 : -1;
        if (t.Value.Length == 0) { if (at >= 0) _steps.RemoveAt(at); return; }
        if (Secretive().IsMatch(t.Value)) { if (at >= 0) _steps.RemoveAt(at); Note("Kart ya da kimlik numarasına benzeyen bir metni kaydetmedim."); return; }
        if (t.Value.Length > WatchedStep.MostLetters) { if (at >= 0) _steps.RemoveAt(at); Note($"{WatchedStep.MostLetters} harften uzun bir metni kaydetmedim."); return; }
        var step = new WatchedStep(verb, t.App, field, t.Value.Replace("\r", ""));
        if (at >= 0) _steps[at] = step;
        else
        {
            // Clicking into a field before typing is part of typing into it.
            if (field.Length > 0 && _steps.Count > 0 && _steps[^1] is { Verb: "bas" } b && b.App == t.App && b.Text == field) _steps.RemoveAt(_steps.Count - 1);
            Put(step);
        }
    }

    [GeneratedRegex(@"(?<!\d)(?:\d[ -]?){13,19}(?!\d)|(?<!\d)[1-9]\d{10}(?!\d)")] private static partial Regex Secretive();
    static string Tidy(string s) => string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    void Note(string why) { if (!_missed.Contains(why) && _missed.Count < 8) _missed.Add(why); }
    void Put(WatchedStep s)
    {
        if (_steps.Count >= WatchedStep.Most) { Note($"{WatchedStep.Most} adımdan sonrasını kaydetmedim."); return; }
        _steps.Add(s);
    }
}
