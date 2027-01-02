using System.Text.Json;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Core.Planning;
using Atlas.Core.Store;
using Atlas.Core.Wire;
using Atlas.Hands;

namespace Atlas.Service;

public interface IVoice
{
    /// <summary>Says something aloud. Completes when it has been said, interrupted or declined.</summary>
    Task Say(string text, string lang, CancellationToken c = default);
    void Hush();
    Task Listen();
    object Status();
    /// <summary>Whether what is said aloud now goes through an online service.</summary>
    bool Online => false;
    /// <summary>Speaks a sample in the chosen offline voice; returns what is wrong when it can't.</summary>
    string Preview() => "";
    /// <summary>Talks through the open explainer window, from one place to the end, pointing as it goes.</summary>
    Task Tour((int Tab, int Card) from, string lang) => Task.CompletedTask;
    /// <summary>Lets go of the offline voice and hearing, so their files can be changed.</summary>
    void Release() { }
    /// <summary>Stops talking through it; the window stays.</summary>
    void Pause() { }
    /// <summary>A question it raised has been answered.</summary>
    void Settled(string summary, bool yes, bool ok, string result) { }
}

/// <summary>Everything that exists once. Each part can be tested alone; this only introduces them to each other.</summary>
public sealed class Kernel : IDisposable
{
    public IClock Clock { get; }
    public Db Db { get; }
    public EventLog Events { get; }
    public Settings Settings { get; }
    public Memory Memory { get; }
    public Work Work { get; }
    public GuardianService Guardian { get; }
    public Briefer Briefer { get; }
    public Attention Attention { get; }
    public DisciplineKeeper Keeper { get; }
    public Predictor Predictor { get; }
    public Secrets Secrets { get; }
    /// <summary>The home cameras and the windows that show them.</summary>
    public CameraViewer Viewer => _viewer ??= new(Settings, Secrets);
    CameraViewer? _viewer;
    public Usage Usage { get; }
    public LocalMind Local { get; }
    public CloudMind Cloud { get; }
    public Parts Parts { get; } = new();
    public Cortex Cortex { get; }
    public HandsService Hands { get; }
    public Eyes Eyes { get; } = new();
    public PipeServer Pipe { get; }
    public Assistant Assistant { get; } public Explainer Explainer { get; }
    public IVoice? Voice { get; set; }
    public Chats Chats { get; }
    public Workflows Workflows { get; }
    /// <summary>What a command is read from when none is said. Tests put their own here.</summary>
    public Func<string?> Clipboard = Commands.Clipboard;
    /// <summary>Whether ATLAS itself runs as administrator, in which case it runs no commands at all.</summary>
    public Func<bool> Elevated = () => Environment.IsPrivilegedProcess;
    /// <summary>What reports the owner's own actions after “beni izle”. Tests put their own here.</summary>
    public Func<Action<Observed>, IDisposable?> Watch = Watcher.Start;
    /// <summary>How long a watched step waits for its window and button to show up.</summary>
    public TimeSpan UiWait = TimeSpan.FromSeconds(10);
    public Reminders Reminders { get; }
    /// <summary>What was asked and done, and how to find it again.</summary>
    public Diary Diary { get; }
    public Recall Recall { get; }
    /// <summary>How many of ATLAS's own windows can be closed right now, as the screen reports it; -1 when it doesn't say.</summary>
    public int Panels { get; set; } = -1;
    public Connectors? Connectors { get; set; }
    public Presence? Presence { get; set; }
    List<Core.Planning.Span> _busy = [];
    /// <summary>Busy hours from the company calendar; only the hours, never what they are for.</summary>
    public List<Core.Planning.Span> WorkBusy { get; set; } = [];
    /// <summary>The same from the personal Microsoft calendar.</summary>
    public List<Core.Planning.Span> PersonalBusy { get; set; } = [];
    public List<Core.Planning.Span> Busy { get => [.. _busy, .. WorkBusy, .. PersonalBusy]; set => _busy = value; }
    public List<Tool> MoreTools { get; } = [];
    public DateTimeOffset Started { get; }
    /// <summary>Until when the screen belongs to the conversation; nothing unprompted may replace an answer being read.</summary>
    public DateTimeOffset TalkingUntil { get; set; }
    /// <summary>When ATLAS itself last pressed or typed, so its own input isn't mistaken for the owner's presence.</summary>
    public DateTimeOffset ActedAt { get; set; }
    readonly Dictionary<string, Func<JsonElement, Task<object?>>> _calls = [];

    public Kernel(string data, IClock? clock = null, Func<Kernel, IEnumerable<IMind>>? minds = null)
    {
        Clock = clock ?? new SystemClock(); Started = Clock.Now; Paths.Data = data; Directory.CreateDirectory(data);
        Db = new(Paths.Database(data)); Events = new(Db, Clock); Settings = new(Db, Clock); Memory = new(Db, Events, Clock); Diary = new(Db, Settings, Clock); Recall = new(this); Work = new(Db, Events, Memory, Clock); Guardian = new(Db, Events, Settings, Clock);
        Briefer = new(Settings, Db, Clock); Attention = new(Db, Settings, Clock); Keeper = new(Settings, Attention, Clock); Predictor = new(Memory); Secrets = new(Path.Combine(data, "secrets")); Usage = new(Db, Settings, Clock);
        if (Settings.Get("models.folder") is { Length: > 0 } models && Directory.Exists(Paths.Moved(models))) Paths.Models = Paths.Moved(models); Cloud = new(Settings, Secrets, Usage); Local = new(Settings); Local.Loading += () => { if (Clock.Now < TalkingUntil) Core("step", "Loading the local model"); }; Cortex = new(minds?.Invoke(this) ?? [Local, Cloud], Settings, Usage);
        Pipe = new(Handle); Pipe.Failed += (w, e) => Log.Error("pipe " + w, e); Events.Failed += (w, e) => Log.Error("event " + w, e);
        Hands = new(new PipePointer(Pipe)); Assistant = new(this); Explainer = new(this); Chats = new(this); Workflows = new(this); Reminders = new(this); MoreTools.AddRange(Chats.Tools());
    }

    sealed class PipePointer(PipeServer pipe) : IPointer
    {
        (int X, int Y)? _at;
        public int Move(int x, int y) { var d = _at is { } a ? Math.Sqrt(Math.Pow(a.X - x, 2) + Math.Pow(a.Y - y, 2)) : 900; _at = (x, y); var ms = (int)Math.Clamp(190 + d * .34, 190, 720); pipe.Broadcast("pointer.move", new { x, y, ms }); return pipe.Clients == 0 ? 0 : ms; }
        public void Press() { pipe.Broadcast("pointer.press"); pipe.Broadcast("sound", new { name = "tick" }); }
        public void Scroll(int x, int y, bool down) => pipe.Broadcast("pointer.scroll", new { x, y, down });
        public void Mark(string kind, Target t, string? label) => pipe.Broadcast("pointer.mark", new { kind, x = t.X, y = t.Y, w = t.W, h = t.H, label = string.Equals(label, t.Name, StringComparison.OrdinalIgnoreCase) ? null : label }); // a label that repeats the button says nothing
        public void Clear() { _at = null; pipe.Broadcast("pointer.clear"); }
    }

    public WorkTime Time => new(Routine.From(Settings), Busy);
    public Plan Plan() => Planner.Make(Clock.Now, Work.All(), Work.Deps(), Time);
    public Surroundings Around() { double? gb = null; try { gb = new DriveInfo(Path.GetPathRoot(Paths.Data)!).AvailableFreeSpace / 1e9; } catch (IOException) { } return new(gb, [.. Db.Query("SELECT id,detail FROM connectors WHERE state='broken'", null, r => (r.Str("id"), r.Str("detail")))]); }
    public List<Issue> Issues(Plan plan) => Predictor.Look(plan, Work.Deals(), Work.Payments(), Around());
    public string[] ProjectWords() => ActivityReader.Keywords(Work.All().Select(t => t.Title).Concat(Memory.Entities("video").Take(12).Select(e => e.Name)));

    // ---- presentation: the one place where things become visible or audible
    public void Show(Scene s) => Pipe.Broadcast("scene", new { scene = (Settings.Get("ui.language", "tr") != "en" ? Replies.Turkish(s) : s).Checked(Paths.In("media")) });
    public void Core(string state, string? step = null) => Pipe.Broadcast("core", new { state, step = step != null && TurkishUi ? Replies.Turkish(step) : step });
    bool TurkishUi => Settings.Get("ui.language", "tr") != "en";
    /// <summary>The steps of something being done, as they really happen. <paramref name="at"/> is the one in progress; past the end means finished.</summary>
    public void Steps(string title, IReadOnlyList<string> items, int at, string state = "working") => Pipe.Broadcast("task", new { title, items, at, state });
    public void Sound(string name) { if (Attention.Mode(Presence).Mode is Quiet.None or Quiet.Break) Pipe.Broadcast("sound", new { name }); }
    public void Mood(string mood) => Pipe.Broadcast("mood", new { mood });

    /// <summary>Speech the owner didn't ask for. It exists only if the attention gate agrees, and is remembered either way.</summary>
    public async Task Offer(string key, Severity severity, string text, Scene? scene, string sound = "reveal", TimeSpan? again = null, bool routine = false)
    {
        if (Clock.Now < TalkingUntil) return; // it will be offered again
        var (speak, show, why) = Attention.Allow(key, severity, Presence, again, routine);
        Events.Publish("attention.decided", new { key, severity, speak, show, why });
        if (!speak && !show) return;
        Attention.Said(key); if (speak) Sound(severity == Severity.Info ? sound : "warn"); Show(scene ?? new("notice", [new Notice(text, severity == Severity.Info ? "normal" : "warn")], null, 10));
        if (speak && Voice != null) await Voice.Say(TurkishUi ? Replies.Turkish(text) : text, TurkishUi ? "tr" : Settings.Get("lang", "en"));
    }

    // ---- requests from the overlay, the command line and the settings window
    public void On(string method, Func<JsonElement, Task<object?>> f) => _calls[method] = f;
    static readonly HashSet<string> Pressed = ["approve", "decline", "approve.site", "tasks.do", "settings.set", "grants.set", "stop", "resume", "dismissed", "quit", "listen", "continue", "guide", "secret.set", "memory.forget", "diary.forget", "workflows.save", "workflows.revert", "chats.forget", "google.signout"];
    async Task<object?> Handle(string method, JsonElement a)
    {
        if (Pressed.Contains(method)) Journal.Write("DÜĞME", method is "secret.set" or "memory.forget" ? method : $"{method} {(a.ValueKind == JsonValueKind.Undefined ? "" : a.ToString())}");
        return _calls.TryGetValue(method, out var f) ? await f(a) : throw new KeyNotFoundException($"Unknown request “{method}”.");
    }

    public void Dispose() { Assistant.DropWatch(); Pipe.Dispose(); Local.Dispose(); Recall.Dispose(); Db.Dispose(); }
}
