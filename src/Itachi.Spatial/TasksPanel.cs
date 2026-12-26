using Itachi.Core;
using Itachi.Shell;
using System.Numerics;
using System.Text.Json;

namespace Itachi.Spatial;

public sealed record TaskRow(string Id, string Title, DateTimeOffset? Due, bool Late, int Count);

/// <summary>Open tasks, each with its own done, later and delete. The title renames it; the foot adds one.</summary>
public sealed class TasksPanel(Engine e, Words w) : Panel(e, w)
{
    public override string Id => "tasks"; public override string Name => "Tasks"; public TaskRow[] Items = []; public string? Later; public string Said = ""; public bool Read; public int Page; public float Room = 600;
    const float Edge_ = 26, Round = 34, Apart = 44; readonly List<(float Y, float H)> _rows = [];
    float Wide => W - Edge_ * 2 - Apart * 3 - 8;
    int PerPage => Math.Clamp((int)((Room - 190) / 66), 3, 8);
    public TaskRow[] Shown => [.. Items.Skip(Page * PerPage).Take(PerPage)];

    public override void Build()
    {
        W = 520; if (Page * PerPage >= Items.Length) Page = 0; _rows.Clear(); float y = 54;
        foreach (var t in Shown) { var h = 21 + T.Set(t.Title, Role.Title, 17.5f, Wide, 2).H + 12 + (t.Id == Later ? 42 : 0); _rows.Add((y, h)); y += h + 8; }
        if (Items.Length == 0) y += 34; H = y + 56 + (Said.Length > 0 ? 24 : 0);
    }

    protected override void Paint()
    {
        Head(L.T("TASKS"), Read ? L.F("{0} open", Items.Length) : null); var shown = Shown;
        if (Read && Items.Length == 0) Text(L.T("No open tasks."), Role.Body, 16, Edge_, 58, W - Edge_ * 2, Tone.Mist, .1f, 1);
        for (int i = 0; i < shown.Length && i < _rows.Count; i++)
        {
            var t = shown[i]; var (y, h) = _rows[i]; var d = .08f + i * .06f;
            var due = t.Due is { } at ? at.LocalDateTime.ToString(at.LocalDateTime.TimeOfDay == TimeSpan.Zero ? "d MMM ddd" : "d MMM ddd  HH:mm", L.Culture) : L.T("No date");
            Text(t.Late ? $"{L.T("Late")}  ·  {due}" : due, Role.Numeral, 13.5f, Edge_, y, Wide, t.Late ? Tone.Amber : Tone.Faint, d, 1, hot: 0);
            var over = Hover && In(Edge_, y + 18, Wide, h - (t.Id == Later ? 60 : 18)); Touches.Add(new($"rename.{t.Id}", Edge_, y + 18, Wide, h - (t.Id == Later ? 60 : 18)));
            Text(t.Title, Role.Title, 17.5f, Edge_, y + 20, Wide, over ? Ink : Tone.Ice, d + .03f, 2);
            var x = W - Edge_ - Apart * 3 + 6;
            Mark($"done.{t.Id}", "\uE73E", x, y + 8, Tone.Good, d); Mark($"later.{t.Id}", "\uE823", x + Apart, y + 8, Accent, d + .02f, t.Id == Later); Mark($"delete.{t.Id}", "\uE74D", x + Apart * 2, y + 8, Tone.Amber, d + .04f);
            if (t.Id == Later)
            {
                (string Op, string Name)[] when = [("hour", "1 hour"), ("tonight", "Tonight"), ("tomorrow", "Tomorrow"), ("week", "Next week"), ("when", "Other…")]; var bw = (W - Edge_ * 2 - 4 * 6) / 5;
                for (int j = 0; j < when.Length; j++) Button($"{when[j].Op}.{t.Id}", L.T(when[j].Name), Edge_ + j * (bw + 6), y + h - 36, bw, 30, .02f * j);
            }
            var rule = Show(d, .4f); Line(Edge_, y + h + 3, W - Edge_, y + h + 3, 1, Accent.Al(.18f * rule), 0, rule);
        }
        var foot = H - 46 - (Said.Length > 0 ? 24 : 0); var more = Items.Length - shown.Length;
        Button("add", "+ " + L.T("Add task"), Edge_, foot, more > 0 ? 230 : W - Edge_ * 2, 32, .2f); if (more > 0) Button("more", L.F("More ({0})", more), W - Edge_ - 230, foot, 230, 32, .22f);
        if (Said.Length > 0) Text(Said, Role.Body, 13.5f, Edge_, H - 30, W - Edge_ * 2, Tone.Mist, 0, 1, hot: 0);
    }

    /// <summary>A round control like the ones along the bottom, small enough to sit in a row.</summary>
    void Mark(string id, string icon, float x, float y, Vector4 tone, float delay, bool on = false)
    {
        var q = Show(delay, .35f); if (q <= 0) return; var hot = Hover && In(x, y, Round, Round); Touches.Add(new(id, x, y, Round, Round)); float cx = x + Round / 2, cy = y + Round / 2;
        E.Quad(Fx.Disc, cx - 18, cy - 18, 36, 36, new Vector4(.010f, .080f, .190f, .9f).Al(q), new(16, 0, 0, 0), new(36, 0, 0, 0), z: hot ? -8 : -3);
        Arc(cx, cy, 16, hot || on ? 2.2f : 1.2f, 0, Mo.Out(q), tone.Al(hot || on ? q : .65f * q), hot ? .3f : .08f, z: hot ? -9 : -4);
        Text(icon, Role.Icon, 14, x - 10, y + 9, Round + 20, hot || on ? Tone.Ice : tone, delay, 1, hot ? -10 : -5, center: true, hot: 0);
    }
}

public sealed partial class App
{
    /// <summary>While the window is up it is read again every few seconds, so tasks changed by voice show too.</summary>
    async Task WatchTasks(TasksPanel p)
    {
        while (!_stop && p.Leaving < 0 && _online) { await ReadTasks(p); await Task.Delay(3000); if (!_panels.Contains(p)) break; }
    }
    async Task ReadTasks(TasksPanel p)
    {
        try
        {
            var r = await _core.Call("tasks"); var rows = r.EnumerateArray().Select(x => new TaskRow(x.Str("id") ?? "", x.Str("title") ?? "", x.TryGetProperty("due", out var d) && d.ValueKind == JsonValueKind.String ? d.GetDateTimeOffset() : null, x.Bool("late") == true, (int)(x.Num("count") ?? 1))).ToArray();
            Draw(() => { if (p.Leaving >= 0 || (p.Read && p.Items.SequenceEqual(rows))) return; p.Items = rows; p.Read = true; Refit(p); });
        }
        catch (Exception e) { Log.Error("tasks", e); }
    }
    void Refit(TasksPanel p) { p.Build(); p.Y.To = Math.Clamp(p.Y.To, 54, Math.Max(54, Bottom - 140 - p.H)); Touch(p); Rects(); Home(); }
    void TaskChange(TasksPanel p, string op, string? id, string? value)
    {
        if (!_online) return;
        _ = Task.Run(async () => { try { var r = await _core.Call("tasks.do", new { op, id, value }); var said = r.Str("said") ?? ""; Draw(() => { p.Said = said; p.Later = null; Refit(p); }); await ReadTasks(p); } catch (Exception e) { Log.Error("tasks.do", e); } });
    }
    void TaskPressed(TasksPanel p, string pressed)
    {
        if (pressed == "add") { TypeFor("", L.T("Write the new task. A time may be given."), v => TaskChange(p, "add", null, v)); return; }
        if (pressed == "more") { p.Page++; p.Later = null; Refit(p); return; }
        var dot = pressed.IndexOf('.'); if (dot < 0) return; var (op, id) = (pressed[..dot], pressed[(dot + 1)..]);
        switch (op)
        {
            case "later": p.Later = p.Later == id ? null : id; Refit(p); break;
            case "rename": if (p.Items.FirstOrDefault(t => t.Id == id) is { } t) TypeFor(t.Title, L.T("Change the name, then press Enter."), v => TaskChange(p, "rename", id, v)); break;
            case "when": TypeFor("", L.T("Write the new date, then press Enter."), v => TaskChange(p, "when", id, v)); break;
            default: TaskChange(p, op, id, null); break;
        }
    }
}
