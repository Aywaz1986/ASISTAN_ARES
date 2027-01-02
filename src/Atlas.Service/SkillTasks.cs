using System.Text.Json;
using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;

namespace Atlas.Service;

/// <summary>The skill book: remembering what was just done so that it can be saved, and answering about saved skills.</summary>
public sealed partial class Assistant
{
    /// <summary>What was done lately, each as a sentence that does it again.</summary>
    readonly List<(DateTimeOffset At, string Step)> _done = [];
    /// <summary>The turn being worked on is one of the known commands, whose own words are kept instead of what it did.</summary>
    volatile bool _command;

    /// <summary>The skill command in a sentence, if it is one.</summary>
    public Intent? Skill(string text, bool typed = false) => WatchSaid(text, typed) ?? Relisted(text) ?? k.Workflows.Read(text);

    // ------------------------------------------------------------------ commands

    const string ShellCapability = "command.run";

    /// <summary>What the card shows: where, in which shell, and every letter of the command.</summary>
    static string CardDetail(string shell, string folder, string command) =>
        (Commands.Destructive(command) ? "DİKKAT: bu komut silebilir, kapatabilir ya da taşıyabilir.\n" : "") + $"Klasör: {folder}\n{shell}:\n{command}";

    /// <summary>The same card again, from what was bound to the approval.</summary>
    static string Shown(string args)
    {
        var a = Json.Read<JsonElement>(args);
        return CardDetail(a.Str("shell") ?? "", a.Str("folder") ?? "", a.Str("command") ?? "");
    }

    async Task<Reply> RunCommand(ShellCommand command, string trigger, CancellationToken c)
    {
        Reply No(string t) => new(t, Note(t, "warn", 20), "tr", Ok: false);
        _private = true;
        if (k.Elevated()) return No("ATLAS yönetici olarak çalışıyor. Bu durumda komut çalıştırmıyorum; ATLAS'ı normal açın.");
        if (command.Text.Length == 0)
        {
            if (Commands.Clean(k.Clipboard() ?? "") is not { Length: > 0 } copied) return No("Panoda metin yok. Komutu kopyalayıp tekrar söyleyin.");
            command = command with { Text = copied };
        }
        if (Commands.Refusal(command.Text) is { } why) return No(why);
        var places = await Task.Run(() => Commands.Places(command.Folder, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), c);
        if (places.Count == 0) return No($"“{command.Folder}” adında bir klasör bulamadım. Tam yolunu yazın.");
        if (places.Count > 1) return No($"“{command.Folder}” birden fazla yerde var, hangisi olduğunu tam yoluyla söyleyin:\n{string.Join("\n", places.Take(5))}");
        var folder = places[0];
        var detail = CardDetail(command.Shell, folder, command.Text);
        if (detail.Length > 1390) return No("Komut ve klasör yolu kartta tamamen görünmeyecek kadar uzun, çalıştırmadım.");
        var run = command with { Folder = command.Folder == null ? null : folder };
        return await Act(ShellCapability, new { shell = command.Shell, folder, command = command.Text }, $"Komutu çalıştır ({command.Shell})", trigger, async x =>
        {
            _private = true;
            var (code, output, late) = await Commands.Run(run, folder, TimeSpan.FromSeconds(120), x);
            Log.Info($"command ended with {code}{(late ? ", time limit" : "")}");
            var tail = Tail(output);
            if (late) return new(false, $"Komut 2 dakikada bitmedi, durdurdum.{tail}");
            if (code != 0) { var hint = Commands.Hint(output); return new(false, $"Komut hata verdi (kod {code}).{(hint.Length > 0 ? "\n" + hint : "")}{tail}"); }
            lock (_done) { _done.Add((k.Clock.Now, run.Step)); if (_done.Count > 40) _done.RemoveAt(0); }
            return new(true, tail.Length == 0 ? "Komut bitti, çıktı vermedi." : "Komut bitti." + tail, true);
        }, "tr", detail: detail, c: c);
    }

    /// <summary>The end of the output, which is where the result and the errors are.</summary>
    static string Tail(string output)
    {
        if (output.Length == 0) return "";
        var lines = output.Replace("\r", "").Split('\n'); var t = string.Join("\n", lines.TakeLast(14));
        if (t.Length > 650) t = t[^650..];
        return "\n" + (t.Length < output.Replace("\r", "").Length ? "…" : "") + t;
    }

    // ------------------------------------------------------------------ values a skill asks for

    (string Name, string[] Steps, DateTimeOffset At)? _asking;
    /// <summary>Whether the next thing the owner says is the value that was just asked for.</summary>
    public bool Asking => _asking is { } a && k.Clock.Now - a.At < TimeSpan.FromMinutes(2);

    /// <summary>Runs a saved skill, asking first for each value its steps leave open.</summary>
    async Task<Reply> RunSkill(string name, string[] steps, string lang, CancellationToken c)
    {
        _asking = null;
        if (steps.Select(x => Workflows.Value().Match(x)).FirstOrDefault(m => m.Success) is not { } open) return await Steps(name, steps, 0, lang, c);
        _asking = (name, steps, k.Clock.Now);
        var t = $"“{name}” için {open.Groups["n"].Value} ne olsun? Vazgeçmek için “vazgeç” deyin.";
        return new(t, Note(t, s: 60), "tr");
    }

    async Task<Reply> GiveValue(string said, CancellationToken c)
    {
        Reply Plain(string t, bool ok = true) => new(t, Note(t, ok ? "normal" : "warn"), "tr", Ok: ok);
        var asking = _asking!.Value; _asking = null;
        var value = Router.Strip(said).Trim().TrimEnd('.', '!', '?').Trim('"', '“', '”');
        if (Regex.IsMatch(value, @"^(?:vazgeç|vazgec|iptal(?: et)?|boş ?ver|hayır)$", RegexOptions.IgnoreCase)) return Plain("Vazgeçtim.");
        if (value.Length == 0 || value.Contains('{') || value.Contains('}')) return Plain("Bu değeri kullanamıyorum, beceriyi yeniden çalıştırın.", false);
        var name = Workflows.Value().Match(asking.Steps.First(x => Workflows.Value().IsMatch(x))).Groups["n"].Value;
        var steps = asking.Steps.Select(x => Workflows.Value().Replace(x, m => m.Groups["n"].Value == name ? value : m.Value)).ToArray();
        // With the value in, a step must still be one that may run.
        if (k.Workflows.Check(asking.Name, steps, true) is { } wrong) return Plain(wrong, false);
        return await RunSkill(asking.Name, steps, "tr", c);
    }

    void Done(string step)
    {
        step = step.Trim().TrimEnd('.', '!', '?');
        if (Router.Read(step) is not { } i || !Workflows.Usable.Contains(i.Name)) return;
        lock (_done) { _done.Add((k.Clock.Now, step)); if (_done.Count > 40) _done.RemoveAt(0); }
    }

    /// <summary>A program or page opened by the AI is written as the sentence that would open it.</summary>
    void Opened(object args)
    {
        var a = JsonSerializer.SerializeToElement(args);
        if ((a.Str("app") ?? a.Str("url")) is { Length: > 0 } what) Done(what + " aç");
    }

    /// <summary>The last stretch of work: steps close together, ending not long ago, each once.</summary>
    public string[] RecentSteps()
    {
        var last = k.Clock.Now; var far = TimeSpan.FromMinutes(15); var steps = new List<string>();
        lock (_done) for (var i = _done.Count - 1; i >= 0 && steps.Count < 10; i--)
        {
            if (last - _done[i].At > far) break;
            (last, far) = (_done[i].At, TimeSpan.FromMinutes(5));
            if (!steps.Contains(_done[i].Step, StringComparer.OrdinalIgnoreCase)) steps.Insert(0, _done[i].Step);
        }
        return [.. steps];
    }

    async Task<Reply> SaveSkill(string name, string[] steps, string? wrong, string text, string g, CancellationToken c)
    {
        if (wrong != null) return new(wrong, Note(wrong, "warn"), g, Ok: false);
        var was = k.Workflows.Find(name);
        var said = g == "tr" ? $"Kaydettim. “{name}” deyince sırayla şunları yapacağım: {string.Join(", sonra ", steps)}." : $"Saved. “{name}” now means: {string.Join(", then ", steps)}.";
        return await Act("settings.write", new { workflow = name, steps }, g == "tr" ? $"“{name}” becerisini kaydet: {string.Join(", ", steps)}" : $"Save “{name}”", text,
            _ => { k.Workflows.Save(name, steps); return Task.FromResult(new Outcome(true, said, k.Workflows.Find(name)?.Steps.SequenceEqual(steps) == true)); },
            g, undo: () => { if (was == null) k.Workflows.Forget(name); else k.Workflows.Save(name, was.Steps); return Task.FromResult(new Outcome(true, "")); }, c: c);
    }

    async Task<Reply> SkillCommand(Intent i, string text, string g, CancellationToken c)
    {
        Reply Plain(string t, bool ok = true) => new(t, Note(t, ok ? "normal" : "warn"), "tr", Ok: ok);
        var name = i["name"] ?? "";
        if (i.Name == "workflow.capture")
        {
            var steps = RecentSteps();
            if (steps.Length == 0) return Plain("Kaydedecek yeni bir iş bulamadım. Önce işi bana yaptırın, sonra “bunu … diye kaydet” deyin.", false);
            return await SaveSkill(name, steps, k.Workflows.Check(name, steps, true), text, "tr", c);
        }
        if (k.Workflows.Find(name) is not { } skill) return Plain($"“{name}” adında bir beceri yok. “becerilerim” derseniz hepsini sayarım.", false);
        _private = skill.Steps.Any(x => Commands.Parse(x) != null || WatchedStep.Parse(x) != null);
        if (i.Name == "workflow.revert") return k.Workflows.Revert(skill.Name) ? Plain($"“{skill.Name}” becerisini bir önceki haline döndürdüm.") : Plain($"“{skill.Name}” becerisinin eski bir hali yok.", false);
        var also = skill.Says.Length > 0 ? $" Bunu şöyle de söyleyebilirsiniz: {string.Join(", ", skill.Says)}." : "";
        var ran = skill.Runs == 0 ? " Henüz çalıştırılmadı." : $" {skill.Runs} kez çalıştı, {skill.Failures} kez takıldı.";
        var t = $"“{skill.Name}” becerisi sırayla şunları yapar: {string.Join(", sonra ", skill.Steps)}.{also}{ran}";
        return new(t, Note(t, s: 20), "tr");
    }

    /// <summary>The names of the saved skills, said in Turkish.</summary>
    Reply SkillList()
    {
        var all = k.Workflows.All();
        var t = all.Count == 0 ? "Henüz beceri yok. Bir işi yaptırıp “bunu … diye kaydet” deyin, ya da “… deyince … aç, sonra … aç” diye öğretin."
            : $"{all.Count} beceriniz var: {string.Join(", ", all.Select(x => x.Name))}.";
        return new(t, Note(t, s: 20), "tr");
    }
}
