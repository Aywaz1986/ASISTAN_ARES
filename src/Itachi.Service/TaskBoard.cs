using System.Collections.Concurrent;
using Itachi.Core;
using Itachi.Core.Guardian;
using Itachi.Core.Mind;
using Itachi.Core.Planning;
using Itachi.Core.Store;

namespace Itachi.Service;

/// <summary>One line of the tasks window. Tasks of the very same name share it, and whatever is done to it is done to all of them.</summary>
public sealed record BoardRow(string Id, string Title, DateTimeOffset? Due, bool Late, int Count);

/// <summary>Tasks, as managed by hand on screen. Each change goes the same way a spoken one does, so it can be undone.</summary>
public sealed partial class Assistant
{
    public List<BoardRow> Board() => [.. k.Work.All().GroupBy(t => Memory.Norm(t.Title))
        .Select(g => (First: g.OrderBy(t => t.Due ?? DateTimeOffset.MaxValue).First(), Count: g.Count()))
        .Select(x => new BoardRow(x.First.Id, x.First.Title, x.First.Due, x.First.Due < k.Clock.Now, x.Count))
        .OrderBy(r => r.Due == null).ThenBy(r => r.Due)];

    /// <param name="op">add, done, delete, rename, hour, tonight, tomorrow, week or when.</param>
    public async Task<string> Manage(string op, string? id, string? value)
    {
        var now = k.Clock.Now; var turkish = Itachi.Core.L.Culture;
        (DateTimeOffset? At, string Text, bool HasTime) Date(string s) => When.Parse(s, now, Routine.From(k.Settings).End);
        if (op == "add")
        {
            var d = Date(value ?? ""); var title = d.Text.Trim(); if (title.Length < 2) return Itachi.Core.L.T("Write what the task is.");
            title = char.ToUpper(title[0], turkish) + title[1..]; WorkTask? made = null; Reminder? bell = null;
            return (await Act("task.write", new { title, due = d.At }, $"Add “{title}”", "screen", _ =>
            {
                made = k.Work.Add(title, due: d.At, minutes: 30, source: "screen"); if (d.HasTime && d.At > now) bell = k.Reminders.Add(d.At!.Value, title, "note", "en");
                return Task.FromResult(new Outcome(true, Itachi.Core.L.T("Task added."), k.Work.Get(made.Id) != null));
            }, "en", undo: () => { k.Work.Set(made!.Id, Status.Dropped); if (bell != null) k.Reminders.Cancel(bell.Id); return Task.FromResult(new Outcome(true, "")); })).Text;
        }
        if (k.Work.Get(id ?? "") is not { Open: true } t) return Itachi.Core.L.T("That task is already gone.");
        var found = k.Work.All().Where(x => Memory.Norm(x.Title) == Memory.Norm(t.Title)).ToList();
        if (op is "done" or "delete") return (await Finish(found, op == "done" ? Status.Done : Status.Dropped, Reminding(found), t.Title, "screen", "en")).Text;
        if (op == "rename")
        {
            var title = (value ?? "").Trim(); if (title.Length < 2) return Itachi.Core.L.T("Write what the task is.");
            var bells = Reminding(found); var new_ = new List<Reminder>();
            return (await Act("task.write", new { t.Id, title }, $"Rename “{t.Title}”", "screen", _ =>
            {
                foreach (var x in found) k.Work.Rename(x.Id, title);
                foreach (var r in bells) { k.Reminders.Cancel(r.Id); new_.Add(k.Reminders.Add(r.At, title, r.Kind, r.Lang)); }
                return Task.FromResult(new Outcome(true, Itachi.Core.L.T("Task renamed."), k.Work.Get(t.Id)?.Title == title));
            }, "en", undo: () => { foreach (var x in found) k.Work.Rename(x.Id, x.Title); foreach (var r in new_) k.Reminders.Cancel(r.Id); foreach (var r in bells) k.Reminders.Add(r.At, r.Text, r.Kind, r.Lang); return Task.FromResult(new Outcome(true, "")); })).Text;
        }
        // A day later keeps the hour it already had; a task with no hour is put at nine in the morning.
        DateTimeOffset Day(int days) { var at = (t.Due?.LocalDateTime.TimeOfDay is { } h && h != TimeSpan.Zero ? h : TimeSpan.FromHours(9)); var day = now.LocalDateTime.Date.AddDays(days) + at; return new(day, TimeZoneInfo.Local.GetUtcOffset(day)); }
        DateTimeOffset? to = op switch
        {
            "hour" => now.AddHours(1),
            "tonight" => now.LocalDateTime.Hour < 20 ? new DateTimeOffset(now.LocalDateTime.Date.AddHours(20), now.Offset) : now.AddHours(1),
            "tomorrow" => Day(1),
            "week" => Day(7),
            "when" => Date(value ?? "").At,
            _ => throw new ArgumentException("Unknown change to a task."),
        };
        if (to is not { } due) return Itachi.Core.L.T("I couldn't read that date.");
        return (await Move(found, due, Reminding(found), Itachi.Core.L.T("Task moved."), "screen", "en")).Text;
    }

    public async Task<Reply> UndoLast(string g)
    {
        if (!_undo.TryPop(out var u)) return new(g == "tr" ? "Geri alınacak bir şey yok." : L(g, "There's nothing to undo.", "Undo karne ko kuch nahi hai.", "वापस करने के लिए कुछ नहीं है।"), null, g);
        var o = await u.Do(); return new(o.Ok ? g == "tr" ? "Geri aldım." : L(g, $"Undone: {u.What}.", $"Wapas kar diya: {u.What}.", $"वापस कर दिया: {u.What}।") : o.Message, null, g, Ok: o.Ok);
    }

    /// <summary>The reminders that ended when a task was deleted, so that bringing the task back brings them back too.</summary>
    readonly ConcurrentDictionary<string, List<Reminder>> _ended = new();

    public void Ended(string task, List<Reminder> bells) => _ended[task] = bells;

    /// <summary>Brings a deleted task back: the one named, or else the one deleted last. It works however long ago it was deleted.</summary>
    public async Task<Reply> Restore(string? asked, string g, string text, CancellationToken c = default)
    {
        var gone = k.Work.All(open: false).Where(t => t.Status == Status.Dropped).OrderByDescending(t => t.Updated).ToList();
        var want = Memory.Norm(asked ?? "");
        var last = gone.FirstOrDefault(t => want.Length == 0 || Memory.Norm(t.Title) == want) ?? gone.FirstOrDefault(t => want.Length > 0 && Memory.Norm(t.Title).Contains(want));
        if (last == null) return new(g == "tr" ? "Geri getirilecek silinmiş bir görev bulamadım." : "I can't find a deleted task to bring back.", null, g, Ok: false);
        if (k.Work.All().Any(t => Memory.Norm(t.Title) == Memory.Norm(last.Title))) return new(g == "tr" ? $"“{last.Title}” zaten listede." : $"“{last.Title}” is already on the list.", null, g);
        // Twins that were deleted together come back together; ones deleted long before stay deleted.
        var found = gone.Where(t => Memory.Norm(t.Title) == Memory.Norm(last.Title) && (last.Updated - t.Updated).Duration() < TimeSpan.FromSeconds(2)).ToList();
        var bells = found.SelectMany(t => _ended.TryGetValue(t.Id, out var r) ? r : []).DistinctBy(r => r.Id).Where(r => r.At > k.Clock.Now).ToList(); var rung = new List<Reminder>();
        return await Act("task.write", new { ids = found.Select(x => x.Id).ToArray(), to = Status.Todo }, $"Bring back “{last.Title}”", text, _ =>
        {
            foreach (var x in found) k.Work.Set(x.Id, Status.Todo);
            foreach (var r in bells) rung.Add(k.Reminders.Add(r.At, r.Text, r.Kind, r.Lang));
            return Task.FromResult(new Outcome(true, g == "tr" ? $"Geri getirildi: {last.Title}." : $"Brought back: {last.Title}.", found.All(x => k.Work.Get(x.Id)?.Open == true)));
        }, g, undo: () => { foreach (var x in found) k.Work.Set(x.Id, Status.Dropped); foreach (var r in rung) k.Reminders.Cancel(r.Id); return Task.FromResult(new Outcome(true, "")); }, c: c);
    }

    Task<Reply> Finish(List<WorkTask> found, Status end, List<Reminder> ringing, string said, string text, string g, CancellationToken c = default) =>
        Act("task.write", new { ids = found.Select(x => x.Id).ToArray(), to = end }, end == Status.Done ? $"Mark “{said}” done" : $"Delete “{said}”", text, _ =>
        {
            foreach (var x in found) { k.Work.Set(x.Id, end); if (end == Status.Dropped) _ended[x.Id] = ringing; }
            // Its reminders go with it, or they would keep ringing for something that is finished.
            foreach (var r in ringing) k.Reminders.Cancel(r.Id);
            return Task.FromResult(new Outcome(true, $"{(g == "tr" ? end == Status.Done ? "Tamamlandı" : "Silindi" : end == Status.Done ? "Done" : "Deleted")}: {said}.", found.All(x => k.Work.Get(x.Id)?.Open == false)));
        }, g, undo: () => { foreach (var x in found) k.Work.Set(x.Id, x.Status); foreach (var r in ringing) k.Reminders.Add(r.At, r.Text, r.Kind, r.Lang); return Task.FromResult(new Outcome(true, "")); }, c: c);

    Task<Reply> Move(List<WorkTask> found, DateTimeOffset to, List<Reminder> old, string said, string text, string g, CancellationToken c = default)
    {
        Reminder? moved = null;
        return Act("task.write", new { ids = found.Select(x => x.Id).ToArray(), due = to }, $"Move “{found[0].Title}”", text, _ =>
        {
            foreach (var x in found) k.Work.Move(x.Id, to);
            foreach (var r in old) k.Reminders.Cancel(r.Id);
            if (old.Count > 0 && to > k.Clock.Now) moved = k.Reminders.Add(to, old[0].Text, old[0].Kind, old[0].Lang);
            return Task.FromResult(new Outcome(true, said, k.Work.Get(found[0].Id)?.Due == to));
        }, g, undo: () => { foreach (var x in found) k.Work.Move(x.Id, x.Due); if (moved != null) k.Reminders.Cancel(moved.Id); foreach (var r in old) k.Reminders.Add(r.At, r.Text, r.Kind, r.Lang); return Task.FromResult(new Outcome(true, "")); }, c: c);
    }
}
