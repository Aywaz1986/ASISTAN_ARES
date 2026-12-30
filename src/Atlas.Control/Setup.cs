using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Atlas.Core;
using static Atlas.Control.Kit;

namespace Atlas.Control;

/// <summary>The pages that make a new copy of ATLAS usable: the first steps, the AI it thinks with, and what can run on this PC.</summary>
sealed partial class Window_
{
    static void Web(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
    static Button Link(string word, string url) => Do(word, () => { Web(url); return Task.CompletedTask; });
    /// <summary>Windows' own installer, in a window the owner can watch and answer.</summary>
    static void Winget(params string[] ids) => Process.Start(new ProcessStartInfo("cmd.exe", "/k " + string.Join(" & ", ids.Select(i => "winget install -e --id " + i))) { UseShellExecute = true })?.Dispose();
    /// <summary>The written guide that came with this copy.</summary>
    static void Guide(string name) { for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) { var f = Path.Combine(d.FullName, "docs", name); if (File.Exists(f)) { Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { f }, UseShellExecute = false })?.Dispose(); return; } } Say?.Invoke(L.T("The guide isn't next to this copy. It is in the docs folder of the source code.")); }
    static StackPanel Side(params UIElement[] e) { var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; foreach (var x in e) { if (p.Children.Count > 0 && x is FrameworkElement f) f.Margin = new(20, 0, 0, 0); if (x is FrameworkElement m) m.VerticalAlignment = VerticalAlignment.Center; p.Children.Add(x); } return p; }
    static string Gb(double n) => n >= 1e9 ? $"{n / 1e9:0.0} GB" : $"{n / 1e6:0} MB";

    // ------------------------------------------------------------------ first steps

    async Task Start()
    {
        var ai = await Call("ai"); var ready = ai.Bool("ready") == true; var voice = ai.Str("voice") == "gemini";
        Put(Text(L.T("Welcome. Three short steps and I'm ready."), 19, Mist));
        Put(Head("1.  " + L.T("Something to think with")));
        if (ready) Put(Row(L.T("Ready"), ai.Bool("on") == true ? L.F("I think with {0}.", L.T(ai.GetProperty("providers").EnumerateArray().First(p => p.Str("id") == ai.Str("chosen")).Str("name")!)) : L.T("I think on this PC."), Do(L.T("Change"), () => Go("AI"))));
        else Put(Row(L.T("The quickest way: a free Gemini key"), L.T("Sign in with a Google account, press Create API key, copy it and paste it here. The same key gives me my natural voice. On the free tier Google may use what you say and write to improve its products."), Link(L.T("Get a free key"), "https://aistudio.google.com/apikey")),
            Row(L.T("Paste the key"), L.T("Press Enter. It is encrypted for your Windows account and never leaves this PC except to reach Google."), Secret("gemini", async () => { Say?.Invoke(L.T("Checking the key.")); await Use("gemini"); await Go("Start"); Say?.Invoke(L.T("The key works. Try me: press Ctrl+Alt+V and say hello.")); })),
            Row(L.T("Or another way"), L.T("ChatGPT, Claude, OpenRouter, Groq, or a server of your own."), Do(L.T("Choose another AI"), () => Go("AI"))), Row(L.T("Or without the internet"), L.T("Needs a strong NVIDIA graphics card and a large download."), Do(L.T("Run it on this PC"), () => Go("Offline"))));
        if (ready && !voice) Put(Row(L.T("Natural voice"), L.T("Without a Gemini key I speak and listen with what is on this PC."), Do(L.T("Set up the voice"), () => Go("Voice"))));
        Put(Head("2.  " + L.T("About you"))); You_(true);
        Put(Head("3.  " + L.T("How to call me")), Keys("Ctrl+Alt+V", L.T("Talk to me. Press it again to stop.")), Keys("Ctrl+Alt+Space", L.T("Type to me. If another program uses that key, it is Ctrl+Alt+I.")), Keys("Ctrl+Alt+H", L.T("Open or close the cockpit.")), Keys("Ctrl+Alt+X", L.T("Close everything and stop speaking.")), Keys(L.T("Ctrl+Alt+Y  or  N"), L.T("Say yes or no when I ask for permission.")), Keys("Ctrl+Alt+End", L.T("Emergency stop, until you type “resume”.")));
        Put(Row(L.T("Call me by name"), L.T("The microphone then stays open on this PC, waiting for “Hey Atlas”."), Switch(L.T("Call me by name"), On("voice.wake"), Keep("voice.wake"))), Row(L.T("Start with Windows"), null, Switch(L.T("Start with Windows"), Startup.On, v => { Startup.Set(v == "true"); Say?.Invoke(L.T("Saved.")); return Task.CompletedTask; })));
        Put(Text(L.T("Everything here can be changed later. Type “settings” to me to come back."), 15, Mist).Gap(t: 24), Do(L.T("Done"), () => { Close(); return Task.CompletedTask; }, size: 19).Gap(t: 10, b: 30));
    }
    static FrameworkElement Keys(string key, string what) => Row(key, null, Text(what, 15, Mist));

    void You_(bool brief)
    {
        Put(Row(L.T("Call you"), L.T("How I address you."), Field(L.T("Call you"), V("address", "sir"), Keep("address"), 160)), Row(L.T("What you do"), L.T("One sentence, such as “a photographer who runs a small shop”. I use it to give better answers. It goes to the AI you choose."), Field(L.T("What you do"), V("about", ""), Keep("about"), 340)), Row(L.T("Your city"), L.T("For the weather."), Field(L.T("Your city"), V("city", ""), Keep("city"), 200)));
        if (brief) return;
        Put(Row(L.T("A little humour"), L.T("At most once a day, and never about something serious."), Switch(L.T("A little humour"), V("humour", "true") == "true", Keep("humour"))), Row(L.T("Favourite YouTube channel"), L.T("For “play the latest video from my favourite channel”."), Field(L.T("Favourite channel"), V("youtube.favorite", ""), Keep("youtube.favorite"), 260)));
        Put(Head(L.T("Where your files are")), Row(L.T("Folders I may search"), L.T("Separated by semicolons. Empty means Desktop, Documents, Downloads and your media folders."), Field(L.T("Folders I may search"), V("files.folders", ""), Keep("files.folders"), 340)), Row(L.T("Recording folders"), L.T("Separated by semicolons. Empty means Videos."), Field(L.T("Recording folders"), V("recordings.folders", ""), Keep("recordings.folders"), 340)));
    }
    Task You() { You_(false); return Task.CompletedTask; }

    // ------------------------------------------------------------------ the AI

    /// <summary>Checks the key, takes the suggested model if none was chosen, and switches this service on.</summary>
    async Task Use(string id)
    {
        var r = await Call("ai.models", new { id }); if (V("cloud.model." + id, "").Length == 0) { var best = r.Str("suggested") ?? throw new InvalidOperationException(L.T("The key works, but no suitable model is offered. Type a model name yourself.")); await Call("settings.set", new { key = "cloud.model." + id, value = best }); }
        await Call("settings.set", new { key = "cloud.provider", value = id }); await Call("settings.set", new { key = "mind.cloud", value = "true" });
    }

    async Task Ai()
    {
        var ai = await Call("ai"); var on = ai.Bool("on") == true; var local = ai.Bool("local") == true; var chosen = ai.Str("chosen");
        Put(Row(L.T("Thinking right now with"), on && local ? L.T("Both are set up. If the first can't answer, the other one does.") : null, Text(ai.Bool("ready") != true ? L.T("Nothing yet") : on && ai.GetProperty("providers").EnumerateArray().Any(p => p.Str("id") == chosen && p.Bool("ready") == true) && (!local || V("mind.prefer", "local") == "cloud") ? ai.GetProperty("providers").EnumerateArray().First(p => p.Str("id") == chosen).Str("name")! : local ? L.T("This PC") : L.T("Nothing yet"), 16, ai.Bool("ready") == true ? Good : Amber)));
        if (local) Put(Row(L.T("Ask first"), null, Pick(L.T("Ask first"), [("local", L.T("This PC")), ("cloud", L.T("Online AI"))], V("mind.prefer", "local"), Keep("mind.prefer"))));
        Put(Row(L.T("Use an online AI"), L.T("Your questions then go to the service below, under your own key."), Switch(L.T("Use an online AI"), on, async v => { await Keep("mind.cloud")(v); await Go("AI"); })));
        Put(Head(L.T("Service")));
        foreach (var p in ai.GetProperty("providers").EnumerateArray())
        {
            var id = p.Str("id")!; var name = p.Str("name")!; var mine = id == chosen; var key = p.Bool("key") == true; var open = _open == id || _open == null && mine;
            Put(Row(L.T(name), L.T(p.Str("cost") ?? ""), Side(Text(mine && on && p.Bool("ready") == true ? L.T("In use") : key ? L.T("Key saved") : "", 16, mine && on ? Good : Mist), Do(open ? L.T("Close") : L.T("Set up"), async () => { _open = open ? "" : id; await Go("AI"); })), mine ? Ice : null)); if (!open) continue;
            var inside = new StackPanel { Margin = new(28, 0, 0, 14) }; Put(inside); void In(params UIElement[] e) { foreach (var x in e) inside.Children.Add(x); }
            if (id == "custom") In(Row(L.T("Address"), L.T("For Ollama: http://localhost:11434/v1   For LM Studio: http://localhost:1234/v1"), Field(L.T("Address"), V("cloud.url", ""), Keep("cloud.url"), 320)));
            In(Row(id == "custom" ? L.T("Key, if it needs one") : L.T("Key"), key ? L.T("A key is saved. Paste a new one to replace it. Press Enter.") : L.T("Paste it and press Enter. It is encrypted for your Windows account and never shown again."), p.Str("keyPage") is { Length: > 0 } page ? Side(Secret(p.Str("id") == "gemini" ? "gemini" : "ai." + id, async () => { Say?.Invoke(L.T("Checking the key.")); await Use(id); _open = id; await Go("AI"); Say?.Invoke(L.T("The key works, and this service is in use.")); }), Link(L.T("Get a key"), page)) : Secret("ai." + id, () => Go("AI"))));
            var list = new StackPanel(); In(Row(L.T("Model"), L.T("Press “Show models” to pick from what your key offers."), Side(Field(L.T("Model"), p.Str("model") ?? "", Keep("cloud.model." + id), 260), Do(L.T("Show models"), async () => { Say?.Invoke(L.T("Asking for the list.")); var r = await Call("ai.models", new { id }); Say?.Invoke(L.T("The key works.")); Offer(list, r.GetProperty("models").EnumerateArray().Select(m => (m.ToString(), m.ToString())).ToArray(), p.Str("model"), async v => { await Keep("cloud.model." + id)(v); _open = id; await Go("AI"); Say?.Invoke(L.T("Saved.")); }); }))), list);
            var acts = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 12, 0, 0) }; if (!mine || !on) acts.Children.Add(Do(L.T("Use this one"), async () => { Say?.Invoke(L.T("Checking.")); await Use(id); _open = id; await Go("AI"); Say?.Invoke(L.F("{0} is in use.", L.T(name))); }).Gap(r: 26));
            acts.Children.Add(Do(L.T("Test it"), async () => { Say?.Invoke(L.T("Asking it one question.")); var r = await Call("ai.try", new { id }); Say?.Invoke(r.Bool("tools") == true ? L.F("{0} answered in {1:0.0} seconds and can use my tools.", r.Str("model"), r.Num("ms") / 1000) : L.F("{0} answers, but it didn't use a tool when asked. It can talk, but not do things. Choose another model.", r.Str("model"))); }).Gap(r: 26));
            if (key) acts.Children.Add(Do(L.T("Remove the key"), async () => { await Call("secret.set", new { name = id == "gemini" ? "gemini" : "ai." + id, value = "" }); _open = id; await Go("AI"); Say?.Invoke(L.T("Removed.")); }, Mist)); In(acts);
        }
        Put(Head(L.T("Trace log")), Row(L.T("Keep a detailed trace log"), L.T("What you say and press and what I do and answer, kept on this PC for 14 days, to find faults. No keystrokes or passwords. Turn it off on pages you wouldn't share."), Switch(L.T("Keep a detailed trace log"), V("journal.on", "true") is "true", Keep("journal.on"))), Do(L.T("Pack the log"), async () => { var r = await Call("journal.pack", new { }); Say?.Invoke(r.Str("file") is { } f ? L.F("Saved as {0}", f) : L.T("There is no trace log yet.")); }));
        Put(Head(L.T("Privacy and limits")), Row(L.T("Let the online AI see private things"), L.T("Off: mail, the calendar, memory, earlier chats and Drive file names are kept from it, so it can't help with those. On: they are sent to the service when a question needs them. A server on this PC may always see them."), Switch(L.T("Let the online AI see private things"), On("cloud.private"), Keep("cloud.private"))), Row(L.T("Approve by voice what can't be undone"), L.T("Off: these are approved on screen only. On: saying “evet onaylıyorum” is enough for sending mail, publishing, sharing and installing. Payment, deletion, commands and permissions stay on screen. Anyone near the microphone, or a recording, could say it."), Switch(L.T("Approve by voice what can't be undone"), On("approve.voice"), Keep("approve.voice"))), Row(L.T("Most requests in a day"), L.T("I stop asking the online AI after this many. One question can take several requests."), Field(L.T("Most requests in a day"), V("cloud.day", "200"), Keep("cloud.day"), 80)));
    }
    string? _open;

    // ------------------------------------------------------------------ everything ATLAS needs, on one page

    async Task Checks()
    {
        Put(Text(L.T("Checking."), 15, Mist)); var turn = _turn; var list = await Call("check"); if (turn != _turn) return; _page.Children.Clear();
        var missing = list.EnumerateArray().Count(c => c.Str("state") == "missing");
        Put(Text(missing == 0 ? L.T("Everything ATLAS needs is here.") : L.F("{0} things need your attention.", missing), 19, missing == 0 ? Good : Amber));
        Put(Do(L.T("Check again"), () => Go("System check")).Gap(t: 8));
        // One press for everything that can be installed or downloaded by itself; a setting of Windows is only opened.
        var wanting = list.EnumerateArray().Where(c => c.Str("state") == "missing").Select(c => c.Str("action") ?? "").Where(a => a.Length > 0).ToArray();
        if (wanting.Length > 0) Put(Do(L.T("Fix what's missing"), async () =>
        {
            var programs = wanting.Where(a => a.StartsWith("winget:")).Select(a => a[7..]).ToArray(); if (programs.Length > 0) Winget(programs);
            foreach (var p in wanting.Where(a => a.StartsWith("part:"))) await Call("parts.get", new { id = p[5..] });
            if (wanting.FirstOrDefault(a => a.StartsWith("ms-settings:") || a.StartsWith("https:")) is { } open) Web(open);
            Say?.Invoke(L.T("Follow the windows that opened, then press “Check again”."));
        }).Gap(t: 8));
        var group = "";
        foreach (var c in list.EnumerateArray())
        {
            if (c.Str("group") != group) { group = c.Str("group")!; Put(Head(L.T(group))); }
            var (word, ink) = c.Str("state") switch { "ok" => (L.T("Ready"), Good), "missing" => (L.T("Missing"), Amber), _ => (L.T("Not installed, optional"), Faint) };
            var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; right.Children.Add(Text(word, 16, ink));
            if (c.Str("action") is { Length: > 0 } action) right.Children.Add(Do(L.T(c.Str("button")!), () => Act(action)).Gap(20));
            var about = string.Join("\n", new[] { L.T(c.Str("value") ?? ""), L.T(c.Str("note") ?? "") }.Where(x => x.Length > 0));
            Put(Row(L.T(c.Str("name")!), about.Length > 0 ? about : null, right));
        }
        async Task Act(string action)
        {
            if (action.StartsWith("page:")) await Go(action[5..]);
            else if (action.StartsWith("winget:")) Winget(action[7..]);
            else if (action == "try:gemini") { Say?.Invoke(L.T("Asking it one question.")); var r = await Call("ai.try", new { id = "gemini" }); Say?.Invoke(L.F("The key works: answered in {0:0.0} seconds.", r.Num("ms") / 1000)); }
            else if (action.StartsWith("part:")) { await Call("parts.get", new { id = action[5..] }); await Go("Offline"); }
            else Web(action);
        }
    }

    // ------------------------------------------------------------------ what runs on this PC

    async Task Offline()
    {
        var r = await Call("parts"); var gpu = r.TryGetProperty("gpu", out var g) && g.ValueKind == JsonValueKind.Object ? g : default; var gb = gpu.Num("gb") ?? 0;
        Put(Text(L.T("These pieces let me work without the internet, and keep everything on this PC. Each is optional. They come from their publishers, and I check every file before using it."), 15, Mist));
        Put(Row(L.T("Graphics card"), gb == 0 ? L.T("No NVIDIA card was found. Offline hearing can run on the processor; the offline AI can't be expected to run here.") : null, Text(gb == 0 ? L.T("None") : $"{gpu.Str("name")}, {gb:0} GB", 16, Mist)), Row(L.T("Folder"), r.Str("folder") + "\n" + L.F("{0} free on that drive. Files that are already downloaded aren't moved.", Gb(r.Num("free") ?? 0)), Do(L.T("Change"), async () => { var d = new Microsoft.Win32.OpenFolderDialog { Title = L.T("Where should the large files go?") }; if (d.ShowDialog(this) != true) return; await Call("parts.folder", new { folder = d.FolderName }); await Go("Offline"); }))); if (r.Bool("runtime") == false) Put(Row(L.T("Microsoft Visual C++ runtime"), L.T("The offline AI and offline hearing need this free part of Windows, and it isn't on this PC. The voice works without it."), Do(L.T("Get it from Microsoft"), () => { Web("https://aka.ms/vs/17/release/vc_redist.x64.exe"); return Task.CompletedTask; }))); Put(Head(L.T("Your graphics card: what to expect")));
        // The one that applies to this PC is marked.
        TextBlock Mine(bool here) => Text(here ? L.T("This PC") : "", 16, Good);
        Put(Row(L.T("NVIDIA cards"), L.T("Offline hearing uses the card when it has 4 GB or more, with the large, more exact model (about 1.3 GB to download). The offline AI needs 6 GB (small), 8 GB (medium) or 12 GB (large). The NVIDIA driver must be installed. With less than 4 GB, hearing runs on the processor, as on other cards."), Mine(gb >= 3.5)),
            Row(L.T("AMD, Intel and other cards"), L.T("ATLAS doesn't use these cards. Offline hearing runs on the processor with a small model (about 0.2 GB): answers come later, and Turkish is understood less well. The offline AI downloads here are made for NVIDIA; use an online AI, or your own server such as Ollama or LM Studio through “Another address”."), Mine(gb < 3.5)),
            Row(L.T("On every PC"), L.T("With a Gemini key and the internet, talking works the same with any card. Offline hearing needs the Microsoft Visual C++ runtime. Without the internet, I speak Turkish only if Windows has a Turkish voice installed."), Text("", 16, Mist)));
        Put(Head(L.T("Pieces")));
        var rows = new Dictionary<string, (StackPanel Right, TextBlock Note)>();
        foreach (var p in r.GetProperty("parts").EnumerateArray()) { var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; var note = Text("", 14.5, Mist); Put(Row(L.T(p.Str("name")!), $"{L.T(p.Str("what") ?? "")} {L.T(p.Str("needs") ?? "")}".Trim(), right), note); rows[p.Str("id")!] = (right, note); }
        void Fill(JsonElement now)
        {
            var busy = now.Bool("busy") == true;
            foreach (var p in now.GetProperty("parts").EnumerateArray())
            {
                var id = p.Str("id")!; var (right, note) = rows[id]; var have = p.Bool("installed") == true; var mine = p.Bool("busy") == true; var state = $"{have}{mine}{busy}"; var total = p.Num("total") ?? 0;
                note.Text = mine ? L.F("{0}, {1} of {2}", L.T(p.Str("doing") ?? ""), Gb(p.Num("got") ?? 0), Gb(total)) : p.Str("failed") ?? ""; note.Foreground = mine ? Signal : Amber; note.Visibility = note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; if ((string?)right.Tag == state) continue; right.Tag = state; right.Children.Clear();
                if (mine) right.Children.Add(Do(L.T("Stop"), async () => await Call("parts.stop"), Mist));
                else if (have) { right.Children.Add(Text(L.T("Installed"), 16, Good)); if (!busy) right.Children.Add(Do(L.T("Remove"), async () => { if (_sure != id) { _sure = id; Say?.Invoke(L.T("Press Remove again to delete its files from this PC.")); return; } _sure = null; Fill(await Call("parts.remove", new { id })); Say?.Invoke(L.T("Removed.")); }, Mist).Gap(20)); }
                else if (!busy) right.Children.Add(Do(L.F("Download {0}", Gb(p.Num("left") ?? 0)), async () => { var need = p.Num("gpuGb") ?? 0; if (gb + .6 < need && _sure != id) { _sure = id; Say?.Invoke(gb == 0 ? L.F("This wants a card with {0:0} GB, and none was found. It probably won't work. Press again to download anyway.", need) : L.F("This wants a card with {0:0} GB, and yours has {1:0}. It probably won't work. Press again to download anyway.", need, gb)); return; } _sure = null; await Call("parts.get", new { id }); Fill(await Call("parts")); }));
            }
        }
        Fill(r); var turn = _turn; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; t.Tick += async (_, _) => { if (turn != _turn || !IsLoaded) { t.Stop(); return; } try { Fill(await Call("parts")); } catch (Exception e) when (e is IOException or InvalidOperationException or TimeoutException) { t.Stop(); } }; t.Start();
        Put(Head(L.T("How it uses this PC")), Row(L.T("Use the offline AI"), L.T("Off leaves its files in place."), Switch(L.T("Use the offline AI"), V("mind.local", "true") == "true", Keep("mind.local"))), Row(L.T("Size to use"), L.T("If more than one is installed."), Pick(L.T("Size to use"), [("small", L.T("Small")), ("medium", L.T("Medium")), ("large", L.T("Large"))], V("mind.size", "large"), Keep("mind.size"))), Row(L.T("A model file of your own"), L.T("The full path of a .gguf file. Empty uses the choice above."), Field(L.T("A model file of your own"), V("mind.path", ""), Keep("mind.path"), 340)));
        Put(Row(L.T("Use of this PC"), L.T("Eco returns the graphics card quickly. Performance keeps the model loaded. Games and recordings always get the graphics card back."), Pick(L.T("Use of this PC"), [("eco", L.T("Eco")), ("balanced", L.T("Balanced")), ("performance", L.T("Performance"))], V("profile", "balanced"), Keep("profile"))), Row(L.T("Free the graphics card after"), L.T("Minutes without use. Empty follows the choice above."), Field(L.T("Free the graphics card after"), V("mind.release", ""), Keep("mind.release"), 60)), Row(L.T("Pause the offline AI while rendering"), null, Switch(L.T("Pause the offline AI while rendering"), On("yield.render"), Keep("yield.render"))));
    }
    string? _sure;

    Task About()
    {
        Put(Row("ATLAS", L.T("A personal assistant for Windows. Free and open source under the MIT licence."), Text(typeof(Window_).Assembly.GetName().Version!.ToString(3), 16, Mist)), Row(L.T("Your data"), L.T("Memory, tasks, keys and logs. It stays on this PC."), Do(L.T("Open the folder"), () => { Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { Paths.Data }, UseShellExecute = false })?.Dispose(); return Task.CompletedTask; })), Row(L.T("Connecting accounts"), L.T("Google, GitHub, your phone."), Do(L.T("Open the guide"), () => { Guide("INTEGRATIONS.md"); return Task.CompletedTask; })), Row(L.T("Security"), L.T("What I may do, and what leaves this PC."), Do(L.T("Open the guide"), () => { Guide("SECURITY.md"); return Task.CompletedTask; })), Row(L.T("Licences"), L.T("The other people's work I'm built on."), Do(L.T("Open the list"), () => { Guide("THIRD_PARTY_LICENSES.md"); return Task.CompletedTask; })));
        Put(Text(L.T("This project is not connected with, or approved by, the makers of any anime, film or game."), 15, Mist).Gap(t: 24)); return Task.CompletedTask;
    }
}
