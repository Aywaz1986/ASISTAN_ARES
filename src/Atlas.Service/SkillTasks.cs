using System.Text.Json;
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
    public Intent? Skill(string text) => k.Workflows.Read(text);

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
