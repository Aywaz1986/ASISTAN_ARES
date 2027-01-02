using System.Text.Json;
using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Mind;

namespace Atlas.Service;

public sealed record Workflow(string Name, string[] Steps, int Runs, int Failures, string[] Says, bool CanRevert);

/// <summary>
/// The owner's own phrases for several commands in a row. Each step is a sentence ATLAS already understands, checked when
/// it is saved, and each goes through the guardian by itself when it runs; a workflow can't do anything its steps couldn't.
/// </summary>
public sealed partial class Workflows(Kernel k)
{
    /// <summary>Steps that make sense unattended. Blind typing and clicking, approvals, and anything that changes settings are left out on purpose.</summary>
    public static readonly HashSet<string> Usable = ["diary.day", "diary.left", "app.open", "url.open", "workspace", "media.pause", "quiet.on", "quiet.off", "agenda", "next.video", "blocking", "issues", "replies", "deals", "payments", "remaining", "search", "find.recording", "silence", "subtitles", "sync", "task.add", "task.start", "task.done", "break", "status", "profile", "volume", "media.skip", "youtube", "file.open", "window", "remind", "weather", "screenshot", "scroll"];

    [GeneratedRegex(@"^(?:when(?:ever)? i say|jab (?:main |mai )?(?:bolu|bolun|kahu|kahun)|जब मैं (?:बोलूँ|बोलूं|कहूँ|कहूं))\s+[""“']?(?<n>[^,:""”]{3,40}?)[""”']?\s*(?:[,:]|\s(?:to|toh|then|do|तो)\s)\s*(?:(?:then|do|to|toh|तो)\s+)?(?<s>.+)$", RegexOptions.IgnoreCase)] private static partial Regex Teach();
    [GeneratedRegex(@"^(?:forget|delete|remove) (?:the |my )?[""“']?(?<n>.+?)[""”']? (?:workflow|routine)[.!]*$", RegexOptions.IgnoreCase)] private static partial Regex Drop();
    [GeneratedRegex(@"^(?:run|start|do) (?:the |my )?[""“']?(?<n>.+?)[""”']? (?:workflow|routine)[.!]*$", RegexOptions.IgnoreCase)] private static partial Regex Run();
    [GeneratedRegex(@"^(?:show |list |what are )?(?:my |the )?(?:saved )?(?:workflows|routines)[?.!]*$", RegexOptions.IgnoreCase)] private static partial Regex Show();
    [GeneratedRegex(@"\s*[,;،]\s*(?:and then |then |and |phir |aur |फिर |और )?|\s+(?:and then|then|phir|uske baad|और फिर|फिर|उसके बाद)\s+", RegexOptions.IgnoreCase)] private static partial Regex Split();

    [GeneratedRegex(@"^(?<n>[^,:""“”]{3,40}?)\s+(?:deyince|dediğimde|dedigimde|dediğim zaman|dersem)\s*[,:]?\s+(?<s>.+)$", RegexOptions.IgnoreCase)] private static partial Regex TeachTr();
    [GeneratedRegex(@"^(?:bunu|bunları|bunlari|bu işi|bu isi|bu yaptıklarımı|son yaptıklarını|az önce yaptıklarını|yaptıklarını)\s+[""“']?(?<n>.{3,40}?)[""”']?\s+(?:diye|adıyla|adiyla|beceri(?:si)? olarak)\s+kaydet$", RegexOptions.IgnoreCase)] private static partial Regex Capture();
    [GeneratedRegex(@"^(?<n>.+?)\s+becerisini\s+(?:(?<run>çalıştır|calistir|başlat|baslat|yap)|(?<show>göster|goster|oku|anlat)|(?<drop>sil|unut|kaldır|kaldir)|(?<back>geri al|eski haline (?:getir|döndür|dondur)))$", RegexOptions.IgnoreCase)] private static partial Regex Skill();
    [GeneratedRegex(@"^(?:becerilerim(?:i (?:göster|goster|say|oku|listele))?|hangi becerilerim var|becerileri (?:göster|goster|listele))$", RegexOptions.IgnoreCase)] private static partial Regex Skills();
    [GeneratedRegex(@"\s*[,;]\s*(?:(?:ve )?(?:daha )?sonra |ardından |ardindan )?|\s+(?:ve sonra|daha sonra|ardından|ardindan|(?<!(?:dakika|saat|gün|gun|saniye|hafta) )sonra)\s+", RegexOptions.IgnoreCase)] private static partial Regex SplitTr();

    [GeneratedRegex(@"^(?:beni (?:izle|takip et)|beni izlemeye başla|izlemeye başla|şunu (?:izle|öğren)|yaptığımı (?:izle|öğren))$", RegexOptions.IgnoreCase)] private static partial Regex Watch();

    /// <summary>A sentence that is teaching a skill; it is heard to the end before anything is done about it.</summary>
    public static bool Teaching(string text) => TeachTr().IsMatch(Opening().Replace(Router.Strip(text), "").TrimEnd('.', '!', '?')) || Commands.Read(Router.Strip(text)) != null;

    static string Norm(string s) => Regex.Replace(Letters.Lower(s.Trim().TrimEnd('.', '!', '?', '।')), @"\s+", " ");

    /// <summary>Recognises teaching, running, listing and forgetting. Anything else stays with the ordinary commands.</summary>
    public Intent? Read(string text)
    {
        var t = Router.Strip(text); var lang = Router.Language(text); Intent I(string n, params (string, string)[] s) => new(n, lang, s.ToDictionary(x => x.Item1, x => x.Item2));
        var bare = Opening().Replace(t, "").TrimEnd('.', '!', '?');
        Intent Tr(string n, params (string, string)[] s) => new(n, "tr", s.ToDictionary(x => x.Item1, x => x.Item2));
        // A command keeps every mark it came with; a sentence teaching a skill is not itself a command to run.
        if (!TeachTr().IsMatch(bare) && Commands.Read(t) is { } run) return Tr("command.run", ("shell", run.Cmd ? "cmd" : "powershell"), ("folder", run.Folder ?? ""), ("text", run.Text));
        if (Watch().IsMatch(bare)) return Tr("watch.start");
        if (Skills().IsMatch(bare)) return Tr("workflow.list");
        if (Capture().Match(bare) is { Success: true } kept) return Tr("workflow.capture", ("name", kept.Groups["n"].Value.Trim()));
        if (Skill().Match(bare) is { Success: true } sk) { var which = sk.Groups["n"].Value.Trim(); return sk.Groups["run"].Success ? Find(which) is { } f ? Tr("workflow.run", ("name", f.Name)) : Tr("workflow.show", ("name", which)) : Tr(sk.Groups["show"].Success ? "workflow.show" : sk.Groups["drop"].Success ? "workflow.forget" : "workflow.revert", ("name", Find(which)?.Name ?? which)); }
        if (TeachTr().Match(bare) is { Success: true } taught) return Tr("workflow.save", ("name", taught.Groups["n"].Value.Trim()), ("steps", taught.Groups["s"].Value));
        if (Teach().Match(t) is { Success: true } a) return I("workflow.save", ("name", Norm(a.Groups["n"].Value)), ("steps", a.Groups["s"].Value.TrimEnd('.', '!')));
        if (Drop().Match(t) is { Success: true } d) return I("workflow.forget", ("name", Norm(d.Groups["n"].Value))); if (Show().IsMatch(t)) return I("workflow.list");
        var n = Run().Match(t) is { Success: true } r ? Norm(r.Groups["n"].Value) : Norm(t); return n.Length <= 60 && Find(n) is { } saved ? I("workflow.run", ("name", saved.Name)) : null;
    }

    Workflow Map(Core.Store.Row r) => new(r.Str("title") is { Length: > 0 } title ? title : r.Str("name"), Json.Read<string[]>(r.Str("body")), (int)r.Int("runs"), (int)r.Int("failures"), Json.Read<string[]>(r.Str("says")), r.Str("old").Length > 0);
    public List<Workflow> All() => k.Db.Query("SELECT * FROM workflows ORDER BY name", null, Map);
    /// <summary>By its name, or by one of the other ways the owner says it.</summary>
    public Workflow? Find(string name) { var n = Norm(name); var all = All(); return all.FirstOrDefault(w => Norm(w.Name) == n) ?? all.FirstOrDefault(w => w.Says.Any(x => Norm(x) == n)); }

    /// <summary>Returns the steps, or explains which part can't be used. Nothing is guessed.</summary>
    public (string[] Steps, string? Problem) Check(string name, string steps, bool turkish = false)
    {
        // “not defterini açacaksın” is an order like any other.
        if (turkish && CommandAt().Match(steps) is { Success: false }) steps = Ordered(steps);
        // A command has commas and semicolons of its own: from where it starts, the rest is one step.
        var at = CommandAt().Match(steps); var before = at.Success ? steps[..at.Index] : steps;
        var s = (turkish ? SplitTr() : Split()).Split(before).Select(x => x.Trim()).Where(x => x.Length > 0 && x.ToLowerInvariant() is not ("sonra" or "ve sonra" or "ardından")).SelectMany(x => turkish ? Router.Several(x) ?? [x] : [x]).ToList();
        // Clicking and typing are learned by watching (or changed in settings), never taught in a sentence.
        if (s.Any(x => WatchedStep.Parse(x) != null)) return ([.. s], turkish ? "Tıklama ve yazma adımları cümleyle öğretilmez; “beni izle” deyip işi yapın." : "Clicking and typing are learned by watching, not taught in a sentence.");
        if (at.Success) { var rest = steps[at.Index..].Trim(); s.Add(Commands.Parse(rest)?.Step ?? rest); } // written one way, however it was said
        return ([.. s], Check(name, [.. s], turkish));
    }
    [GeneratedRegex(@"^(?:yeni (?:bir )?(?:beceri|komut) (?:ekle|öğren|oluştur|kaydet)|şunu öğren)\s*[.:,;!]\s*", RegexOptions.IgnoreCase)] private static partial Regex Opening();
    [GeneratedRegex(@"(?<=\p{L}{2})y?(?:acaks[ıi]n|eceks[ıi]n)(?:[ıi]z)?(?!\p{L})", RegexOptions.IgnoreCase)] private static partial Regex Will();
    public static string Ordered(string steps) => Will().Replace(Regex.Replace(Regex.Replace(steps, @"(?<!\p{L})edeceks[ıi]n(?:[ıi]z)?(?!\p{L})", "et"), @"(?<!\p{L})gideceks[ıi]n(?:[ıi]z)?(?!\p{L})", "git"), "");

    public string? Check(string name, string[] s, bool turkish)
    {
        if (Reserved(name)) return turkish ? $"“{name}” benim için zaten bir anlama geliyor. Başka bir ad seçin." : $"“{name}” already means something to me. Pick another phrase.";
        var most = s.Any(x => WatchedStep.Parse(x) != null) ? WatchedStep.Most : 10;
        if (s.Length == 0 || s.Length > most) return turkish ? $"Bir ile {(most == 10 ? "on" : most.ToString())} arasında adım verin." : $"Give me between one and {(most == 10 ? "ten" : most.ToString())} steps.";
        foreach (var step in s)
        {
            if (Commands.Parse(step) is { } command) { if (Commands.Refusal(command.Text) is { } no) return no; continue; }
            if (WatchedStep.Parse(step) is { } watched) { if (watched.Refusal is { } not) return not; continue; }
            var x = Value().Replace(step, "x"); // a value asked for at run time stands in as a word
            var i = Router.Read(x);
            if (i == null) return turkish ? $"“{x}” adımını anlamadım. Bana her zaman söylediğiniz gibi söyleyin." : $"I don't understand the step “{x}”. Word it the way you'd normally ask me.";
            if (!Usable.Contains(i.Name)) return turkish ? $"“{x}” siz bakmadan yapacağım bir iş değil, adım olamaz." : $"“{x}” isn't something I'll do unattended, so it can't be a step.";
        }
        return null;
    }
    [GeneratedRegex(@"(?:^|(?<=[,;]\s*)|(?<=\bsonra\s+))(?:komut|(?:powershell|cmd)(?:\s+komutu)?)(?:\s*\[[^\]\r\n]+\])?\s*:", RegexOptions.IgnoreCase)] private static partial Regex CommandAt();
    /// <summary>A value the owner is asked for when the skill runs, written {{name}}.</summary>
    [GeneratedRegex(@"\{\{\s*(?<n>[^{}\r\n]{1,30}?)\s*\}\}")] public static partial Regex Value();
    /// <summary>Steps typed into one line, separated by semicolons.</summary>
    public static string[] Parts(string line)
    {
        var at = CommandAt().Match(line);
        var s = (at.Success ? line[..at.Index] : line).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (at.Success) s.Add(line[at.Index..].Trim());
        return [.. s];
    }
    static bool Reserved(string name) => Norm(name).Contains("atlas") || Router.Read(name) is { Name: not "knowledge" } || Norm(name) is "yes" or "no" or "evet" or "hayır";
    /// <summary>What was there before is kept, once, so that a change can be taken back.</summary>
    public void Save(string name, string[] steps) => k.Db.Exec("INSERT INTO workflows(id,name,body,updated,title) VALUES($id,$n,$b,$now,$t) ON CONFLICT(name) DO UPDATE SET old=CASE WHEN body=$b THEN old ELSE body END, body=$b, updated=$now", new { id = Ids.New("wf"), n = Norm(name), t = name.Trim(), b = Json.Write(steps), now = k.Clock.Now });
    /// <summary>Other ways of asking for a skill. One that already means something else is left out.</summary>
    public string[] Also(string name, IEnumerable<string> says)
    {
        var kept = says.Select(Norm).Where(x => x.Length is >= 3 and <= 60 && !Reserved(x) && (Find(x) is not { } other || Norm(other.Name) == Norm(name))).Distinct().Take(8).ToArray();
        k.Db.Exec("UPDATE workflows SET says=$s WHERE name=$n", new { n = Norm(name), s = Json.Write(kept) }); return kept;
    }
    public bool Revert(string name) => k.Db.Exec("UPDATE workflows SET body=old, old=body, updated=$now WHERE name=$n AND old<>''", new { n = Norm(name), now = k.Clock.Now }) > 0;
    public bool Forget(string name) => k.Db.Exec("DELETE FROM workflows WHERE name=$n", new { n = Norm(name) }) > 0;
    public void Ran(string name, bool ok) => k.Db.Exec("UPDATE workflows SET runs=runs+1, failures=failures+$f WHERE name=$n", new { n = Norm(name), f = ok ? 0 : 1 });

    /// <summary>
    /// Two or more openings the owner asked for in the same order, close together, on at least three different days.
    /// Only commands given to ATLAS are looked at; what happens inside other apps is never recorded.
    /// </summary>
    public string[]? Habit()
    {
        var from = k.Clock.Now.AddDays(-30); var asked = k.Db.Query("SELECT at,text FROM turns WHERE who='owner' AND at>$from ORDER BY at,id", new { from }, r => (At: r.Time("at"), Text: r.Str("text"))).Select(x => (x.At, I: Router.Read(x.Text))).Where(x => x.I?.Name is "app.open" or "url.open").Select(x => (x.At, Step: "open " + Norm(x.I!["app"] ?? x.I["site"]!))).ToList();
        var seen = new Dictionary<string, HashSet<DateTime>>();
        for (var i = 0; i < asked.Count; i++) for (var n = 2; n <= 4 && i + n <= asked.Count; n++)
        {
            var run = asked.GetRange(i, n); if (run[^1].At - run[0].At > TimeSpan.FromMinutes(10) || run.Select(x => x.Step).Distinct().Count() != n) break; var key = string.Join("|", run.Select(x => x.Step)); if (!seen.TryGetValue(key, out var days)) seen[key] = days = []; days.Add(run[0].At.LocalDateTime.Date);
        }
        var known = All().Select(w => string.Join("|", w.Steps.Select(Norm))).ToHashSet(); return seen.Where(x => x.Value.Count >= 3 && !known.Contains(x.Key)).OrderByDescending(x => x.Key.Count(c => c == '|')).ThenByDescending(x => x.Value.Count).Select(x => x.Key.Split('|')).FirstOrDefault();
    }
}

/// <summary>How much of the PC ATLAS may use. A value the owner set by hand always wins over the profile.</summary>
public static class Profile
{
    public static readonly string[] Names = ["eco", "balanced", "performance"];
    static string Of(Core.Store.Settings s) => s.Get("profile", "balanced") is { } p && Names.Contains(p) ? p : "balanced";
    /// <summary>Minutes before an unused model gives the graphics card back.</summary>
    public static double Release(Core.Store.Settings s) => s.Get("mind.release") is { } own && double.TryParse(own, out var n) ? n : Of(s) switch { "eco" => 3, "performance" => 180, _ => 20 };
    /// <summary>Seconds before a loaded model lets go of its memory but stays ready.</summary>
    public static double Sleep(Core.Store.Settings s) => s.Get("mind.idle") is { } own && double.TryParse(own, out var n) ? n : Of(s) switch { "eco" => 45, "performance" => 7200, _ => 240 };
}
