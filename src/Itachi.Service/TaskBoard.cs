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

    Task<Reply> Finish(List<WorkTask> found, Status end, List<Reminder> ringing, string said, string text, string g, CancellationToken c = default) =>
        Act("task.write", new { ids = found.Select(x => x.Id).ToArray(), to = end }, end == Status.Done ? $"Mark “{said}” done" : $"Delete “{said}”", text, _ =>
        {
            foreach (var x in found) k.Work.Set(x.Id, end);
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
