using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Hands;

namespace Atlas.Service;

/// <summary>“Beni izle”: the owner does the job once, and it becomes a skill.</summary>
public sealed partial class Assistant
{
    readonly object _watchLock = new();
    (Recorder Seen, IDisposable Source, Timer Limit, CancellationTokenRegistration Halt)? _watch;
    (string[] Steps, DateTimeOffset At)? _seen;

    public bool Watching => _watch != null;
    /// <summary>Whether what was watched is waiting for a name.</summary>
    public bool Naming => _seen is { } s && k.Clock.Now - s.At < TimeSpan.FromMinutes(5);

    static readonly Regex Finished = new(@"^(?:tamam[,]? )?(?:bitti|bitirdim|izleme(?:yi)? (?:bitti|bitir|durdur))$", RegexOptions.IgnoreCase);
    static readonly Regex GiveUp = new(@"^(?:vazgeç|vazgec|iptal(?: et)?|izlemeyi iptal et|boş ?ver)$", RegexOptions.IgnoreCase);
    static readonly Regex Called = new(@"^(?:(?:bunun )?ad[ıi]\s*[:]?\s+|bunu\s+)?[""“']?(?<n>.{3,40}?)[""”']?(?<said>\s+(?:diye|olarak|ad[ıi]yla)\s+kaydet|\s+olsun)?$", RegexOptions.IgnoreCase);
    static readonly Regex SmallTalk = new(@"^(?:tamam|peki|olur|evet|hayır|hayir|güzel|guzel|teşekkürler|tesekkurler|sağ ?ol|devam(?: et)?)$", RegexOptions.IgnoreCase);

    /// <summary>What a sentence means while watching, or while what was watched waits for its name.</summary>
    Intent? WatchSaid(string text, bool typed)
    {
        if (!Watching && !Naming) return null;
        var t = Router.Strip(text).Trim().TrimEnd('.', '!', '?');
        Intent I(string n, params (string, string)[] s) => new(n, "tr", s.ToDictionary(x => x.Item1, x => x.Item2));
        if (GiveUp.IsMatch(t)) return I("watch.cancel");
        if (Watching) return Finished.IsMatch(t) ? I("watch.done") : null;
        if (SmallTalk.IsMatch(t) || text.Contains('?')) return null;
        var other = k.Workflows.Read(text);
        if (other?.Name == "workflow.capture") return I("watch.name", ("name", other["name"]!));
        if (other != null || Router.Several(text) != null || Router.Read(text) is { Name: not "knowledge" }) return null;
        // Out loud, any sentence could be meant for something else, so the name has to be said to be one.
        return Called.Match(t) is { Success: true } m && (typed || m.Groups["said"].Success || t.StartsWith("ad", StringComparison.OrdinalIgnoreCase)) ? I("watch.name", ("name", m.Groups["n"].Value.Trim())) : null;
    }

    async Task<Reply> WatchCommand(Intent i, string text, CancellationToken c)
    {
        Reply Tell(string t, bool ok = true) => new(t, Note(t, ok ? "normal" : "warn", 20), "tr", Ok: ok);
        _private = true;
        switch (i.Name)
        {
            case "watch.start":
            {
                if (Watching) return Tell("Zaten izliyorum. Bitince “bitti” deyin.");
                var seen = new Recorder(); _seen = null;
                var source = k.Watch(o =>
                {
                    string[] steps;
                    lock (seen) { var before = seen.Steps.Count; var last = before > 0 ? seen.Steps[^1] : ""; seen.Add(o); steps = [.. seen.Steps]; if (steps.Length == before && (before == 0 || steps[^1] == last)) return; }
                    ShowWatch(steps, "working");
                });
                if (source == null) return Tell("İzlemeyi başlatamadım: Windows fare ve klavyeyi izlememe izin vermedi.", false);
                var limit = new Timer(_ => { if (FinishWatch() is { } late) k.Show(new("notice", [new Notice("10 dakika doldu, izlemeyi bitirdim.\n" + late.Text, "normal")], null, 120)); }, null, TimeSpan.FromMinutes(10), Timeout.InfiniteTimeSpan);
                lock (_watchLock) _watch = (seen, source, limit, k.Guardian.Stop.Register(DropWatch));
                Journal.Write("İZLEME", "“beni izle” başladı"); ShowWatch([], "working");
                return Tell("İzliyorum. İşi yapın; bitince “bitti”, iptal için “vazgeç” deyin.");
            }
            case "watch.done": return FinishWatch() ?? Tell("Şu an izlemiyorum.", false);
            case "watch.cancel":
            {
                var had = Watching || Naming; DropWatch();
                return Tell(had ? "Vazgeçtim, hiçbir şey kaydetmedim." : "Vazgeçilecek bir şey yok.");
            }
            case "watch.name":
            {
                if (_seen is not { } s) return Tell("Kaydedecek bir izleme yok.", false);
                var name = i["name"]!;
                if (k.Workflows.Check(name, s.Steps, true) is { } wrong) return Tell(wrong + " Başka bir ad söyleyin ya da “vazgeç” deyin.", false);
                _seen = null;
                return await SaveSkill(name, s.Steps, null, text, "tr", c);
            }
        }
        return Tell("Bunu anlamadım.", false);
    }

    void ShowWatch(string[] steps, string state)
    {
        var shown = steps.TakeLast(7).Select(x => x.Length > 44 ? x[..42] + "…" : x).ToList();
        if (state == "working") shown.Add("… sizi izliyorum");
        if (shown.Count > 0) k.Steps("İzliyorum", shown, state == "working" ? shown.Count - 1 : shown.Count, state);
    }

    /// <summary>Stops watching and shows what was seen. Null when not watching.</summary>
    Reply? FinishWatch()
    {
        var w = Take(); if (w is not { } watch) return null;
        watch.Source.Dispose(); // what was still on its way arrives during this
        string[] steps; string[] missed;
        lock (watch.Seen) { steps = [.. watch.Seen.Steps]; missed = [.. watch.Seen.Missed]; }
        ShowWatch(steps, "done"); Journal.Write("İZLEME", $"bitti, {steps.Length} adım");
        var not = missed.Length == 0 ? "" : "\nKaydedemediklerim: " + string.Join(" ", missed);
        string t;
        if (steps.Length == 0) t = "Kaydedecek bir şey görmedim." + not;
        else
        {
            _seen = (steps, k.Clock.Now);
            t = $"Şunları gördüm:\n{string.Join("\n", steps.Select((x, n) => $"{n + 1}. {x}"))}{not}\nKaydetmek için “adı sabah işi” ya da “bunu sabah işi diye kaydet” deyin (yazıyorsanız yalnız adı yeter); vazgeçmek için “vazgeç”. Adımları sonra ayarlardan düzeltebilirsiniz.";
        }
        return new(t, Note(t, missed.Length > 0 ? "warn" : "normal", 120), "tr", Ok: steps.Length > 0, Private: true);
    }

    (Recorder Seen, IDisposable Source, Timer Limit, CancellationTokenRegistration Halt)? Take()
    {
        lock (_watchLock) { var w = _watch; _watch = null; if (w is { } x) { x.Limit.Dispose(); x.Halt.Unregister(); } return w; }
    }

    /// <summary>Forgets what is being watched, and what was watched and not yet named.</summary>
    public void DropWatch()
    {
        _seen = null;
        if (Take() is not { } w) return;
        w.Source.Dispose(); k.Pipe.Broadcast("clear"); Journal.Write("İZLEME", "vazgeçildi");
    }

    // ------------------------------------------------------------------ doing it again

    /// <summary>One watched step. Where the place can't be found again, nothing is pressed or typed and the skill stops.</summary>
    async Task<Reply> RunWatched(WatchedStep w, string step, CancellationToken c)
    {
        Reply No(string t) => new(t, Note(t, "warn", 20), "tr", Ok: false);
        _private = true;
        if (w.Refusal is { } why) return No(why);
        switch (w.Verb)
        {
            case "program": return await Act("app.launch", new { app = w.Text }, $"{w.Text} aç", step, x => k.Hands.Open(w.Text, x), "tr", c: c);
            case "klasör" or "dosya": return await Act("file.open", new { path = w.Text }, $"Aç: {w.Text}", step, x => k.Hands.OpenFile(w.Text, x), "tr", c: c);
        }
        var field = w.Verb is "yaz" or "ekle";
        var (window, target, not) = await k.Hands.Seek(w.App, w.Verb == "bas" ? w.Text : null, k.UiWait, c);
        if (window == 0) return No(not ?? $"{w.App} açık değil, durdum.");
        // What sends, pays or deletes still asks, as it would any other time.
        if (w.Verb == "bas")
        {
            var t = target!; var risky = Onscreen.Risky(t.Name, t.Kind);
            return await Act("input.act", new { app = w.App, press = t.Name, kind = t.Kind }, $"“{t.Name}” düğmesine bas ({w.App})", step, x => k.Hands.Press(t, x), "tr", risky ? Origin.Model : Origin.Owner, c: c, on: window);
        }
        await Desk.Focus(window, c);
        if (w.Verb == "tuşla") return await Act("input.act", new { app = w.App, type = w.Text }, $"{w.App} içinde tuşlara bas: {w.Text}", step, x => k.Hands.Tap(w.Text, window, x), "tr", c: c, on: window);
        if (field) return await Act("input.act", new { app = w.App, type = w.Text, field = w.Field }, $"{w.App} içine yaz: “{(w.Text.Length > 50 ? w.Text[..50] + "…" : w.Text)}”", step,
            x => k.Hands.Type(w.Text, w.Field.Length > 0 ? w.Field : null, window, x, replace: w.Verb == "yaz"), "tr", w.Text.Contains('\n') ? Origin.Model : Origin.Owner, c: c, on: window);
        var keys = w.Text.ToLowerInvariant(); var weighty = keys.Split('+').Any(x => x is "enter" or "delete");
        return await Act("input.act", new { app = w.App, keys }, $"{w.App} içinde {keys} tuşuna bas", step, x => k.Hands.Keys(keys, window, x), "tr", weighty ? Origin.Model : Origin.Owner, c: c, on: window);
    }
}
