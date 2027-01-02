using Atlas.Core.Guardian;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using Atlas.Core;
using Atlas.Core.Wire;
using System.Text.RegularExpressions;
using static Atlas.Control.Kit;

namespace Atlas.Control;

static class Program
{
    [STAThread] static void Main(string[] a) { using var one = new Mutex(true, @"Local\AtlasSettings-" + Peer.Name, out var mine); if (!mine) return; var app = new Application(); app.Run(new Window_(a.FirstOrDefault() ?? "AI")); }
}

/// <summary>Everything the owner can inspect or change. It runs only while open and holds nothing itself.</summary>
sealed partial class Window_ : Window
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int n);
    readonly PipeClient _core = new(); readonly StackPanel _page = new() { HorizontalAlignment = HorizontalAlignment.Left }; readonly StackPanel _nav = new(); readonly TextBlock _say = Text("", 15, Mist); readonly ScrollViewer _scroll; string _at = ""; int _turn;
    readonly (string Name, Func<Task> Draw)[] _pages; Dictionary<string, string> _set = [];

    public Window_(string first)
    {
        Title = L.T("ATLAS settings"); Width = 1160; Height = 800; MinWidth = 860; MinHeight = 480; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Ground; FontFamily = Anek; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        _pages = [("Start", Start), ("System check", Checks), ("You", You), ("AI", Ai), ("Offline", Offline), ("Voice", Voice), ("Connections", Connections), ("Cameras", Cameras_), ("Guides", GuidesPage), ("Permissions", Permissions), ("Memory", Memory_), ("Day", Day), ("Behaviour", Behaviour), ("History", History), ("Usage", Usage), ("About", About)];
        
        _scroll = new() { Content = _page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }; _scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Thin); _scroll.SizeChanged += (_, e) => _page.Width = Math.Min(860, Math.Max(400, e.NewSize.Width - 40));
        var g = new Grid { Margin = new(48, 36, 32, 22) }; g.ColumnDefinitions.Add(new() { Width = new(168) }); g.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); g.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) }); g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.Children.Add(_nav); Grid.SetColumn(_scroll, 1); g.Children.Add(_scroll); Grid.SetRow(_say, 1); Grid.SetColumn(_say, 1); _say.Margin = new(0, 12, 0, 0); _say.MinHeight = 24; AutomationProperties.SetLiveSetting(_say, AutomationLiveSetting.Polite); g.Children.Add(_say); Content = g;
        Say = s => Dispatcher.Invoke(() => { _say.Text = s; }); SourceInitialized += (_, _) => { var h = new WindowInteropHelper(this).Handle; int on = 1, ground = 0x110F0D; DwmSetWindowAttribute(h, 20, ref on, 4); DwmSetWindowAttribute(h, 35, ref ground, 4); DwmSetWindowAttribute(h, 34, ref ground, 4); };
        Loaded += async (_, _) => { try { await _core.Connect(30000); /* the installer opens this while the core is still starting */ Speak((await Call("settings")).Deserialize<Dictionary<string, string>>()?.GetValueOrDefault("ui.language")); await Go(_pages.Any(p => p.Name == first) ? first : "AI"); } catch (Exception e) when (e is TimeoutException or IOException) { _page.Children.Add(Text(L.T("ATLAS isn't running. Start it, then open this window again."), 20).Gap(t: 60)); } }; Closed += (_, _) => _core.Dispose();
    }

    async Task Go(string name)
    {
        var n = ++_turn; _at = name; foreach (var b in _nav.Children.OfType<Button>()) ((TextBlock)b.Content).Foreground = (string)b.Tag == name ? Ice : Faint;
        _set = (await Call("settings")).Deserialize<Dictionary<string, string>>() ?? []; if (n != _turn) return; _page.Children.Clear(); _say.Text = ""; _scroll.ScrollToTop(); await _pages.First(p => p.Name == name).Draw();
    }
    /// <summary>Takes the owner's language, then writes the title and the page names in it.</summary>
    void Speak(string? language)
    {
        L.Use(language); Title = L.T("ATLAS settings"); _nav.Children.Clear();
        foreach (var (n, _) in _pages) { var b = Do(L.T(n), () => Go(n), n == _at ? Ice : Faint, 18); b.Tag = n; b.Margin = new(0, 0, 0, 7); _nav.Children.Add(b); }
    }
    static string Cap(string s) => s.Length == 0 ? s : char.ToUpper(s[0], L.Culture) + s[1..];
    Task<JsonElement> Call(string m, object? a = null) => _core.Call(m, a ?? new { }, 600_000);
    Func<string, Task> Keep(string key) => async v => { await Call("settings.set", new { key, value = v }); _set[key] = v; Say?.Invoke(L.T("Saved.")); };
    string V(string k, string d) => _set.GetValueOrDefault(k) is { Length: > 0 } v ? v : d; bool On(string k) => V(k, "false") is "true" or "1" or "on";
    void Put(params UIElement[] e) { foreach (var x in e) _page.Children.Add(x); }
    static string When(JsonElement e, string n) => DateTimeOffset.TryParse(e.Str(n), out var t) ? t.LocalDateTime.Date == DateTime.Today ? t.LocalDateTime.ToString(L.T("h:mm tt"), L.Culture) : t.LocalDateTime.ToString(L.T("d MMM, h:mm tt"), L.Culture) : L.T("never");

    string _guide = "";

    Task OpenGuide(string id) { _guide = id; return Go("Guides"); }

    /// <summary>The guides that travel inside the program. One opens below the list.</summary>
    Task GuidesPage()
    {
        Put(Text(L.T("Setup steps, commands and what to do when something doesn't work. The guides are written in Turkish."), 15, Mist));
        foreach (var g in Guides.All) Put(Do(g.Title, () => OpenGuide(g.Id), g.Id == _guide ? Signal : Ice, 17).Gap(t: 8));
        if (Guides.All.FirstOrDefault(g => g.Id == _guide) is not { } open) return Task.CompletedTask;
        Put(Head(open.Title));
        foreach (var line in open.Text.Split('\n'))
        {
            if (line.Length == 0) continue;
            if (line.StartsWith("## ", StringComparison.Ordinal)) { Put(Text(line[3..], 18, Ice, FontWeights.Medium).Gap(t: 18, b: 4)); continue; }
            var item = line.StartsWith("- ", StringComparison.Ordinal);
            Put(Text(item ? "•  " + line[2..] : line, 15, Mist).Gap(t: 4));
            // Text on screen can't be copied, so each address gets a button that opens it.
            foreach (Match u in Regex.Matches(line, @"https://[^\s""]+")) Put(Link(u.Value, u.Value));
        }
        return Task.CompletedTask;
    }

    async Task Connections()
    {
        var list = await Call("connectors"); var google = list.EnumerateArray().Any(c => c.Str("id") is "gmail" or "calendar" && c.Str("state") is not "setup");
        foreach (var c in list.EnumerateArray())
        {
            var st = c.Str("state"); var (word, ink) = st switch { "connected" => (L.T("Connected"), Good), "broken" => (L.T("Not working"), Amber), "waiting" => (L.T("Not checked yet"), Mist), "limited" => (L.T("Limited"), Mist), "unsupported" => (L.T("Not available"), Faint), _ => (L.T("Not connected"), Faint) };
            var does = string.Join("; ", c.GetProperty("abilities").EnumerateArray().Select(a => L.T(a.Str("what")!))); Put(Row(c.Str("name")!, $"{(does.Length > 0 ? Cap(does) + ". " : "")}{L.T(c.Str("detail") ?? "")}{(c.Str("synced") != null ? L.F(" Last checked {0}.", When(c, "synced")) : "")}", Text(word, 16, ink)));
        }
        Put(Head("Google"), Text(L.T("Create a desktop OAuth client in your own Google Cloud project, then paste its ID and secret. It takes about ten minutes, once, and is free. Values are encrypted for your Windows account and never shown again."), 15, Mist), Do(L.T("Open the guide"), () => OpenGuide("google-drive")).Gap(t: 6));
        Put(Row(L.T("Client ID"), L.T("Press Enter to save."), Secret("google.client")), Row(L.T("Client secret"), null, Secret("google.secret")), Row(L.T("Look for sponsorship mail"), L.T("Reads recent business mail on its own, with the model on this PC. Off: mail is read only when you ask."), Switch(L.T("Look for sponsorship mail"), On("mail.sponsorships"), Keep("mail.sponsorships"))), Row(L.T("Keep a sponsorship sheet"), L.T("One spreadsheet that ATLAS creates. It can't see your others."), Switch(L.T("Keep a sponsorship sheet"), On("sheets.sponsorships"), Keep("sheets.sponsorships"))));
        Put(Do(L.T("Sign in to Google"), async () => { Say?.Invoke(L.T("Finish signing in in your browser.")); await Call("google.signin"); await Go("Connections"); }).Gap(t: 14), Do(L.T("Sign out and withdraw permission"), async () => { await Call("google.signout"); await Go("Connections"); }, Mist).Gap(t: 4));
        var accounts = new StackPanel(); var chosen = V("work.account", "");
        Put(Head(L.T("Company account (Outlook)")), Text(L.T("Uses the classic Outlook already open on this PC. ATLAS holds no password. What the company account says is shown on screen and never given to an AI. Check your company's rules first."), 15, Mist),
            Row(L.T("Chosen account"), null, Text(chosen.Length > 0 ? chosen : L.T("None"), 16, chosen.Length > 0 ? Good : Faint)),
            Do(L.T("Find accounts in Outlook"), async () =>
            {
                var found = await Call("outlook.accounts"); accounts.Children.Clear();
                foreach (var a in found.EnumerateArray()) { var address = a.Str("address")!; accounts.Children.Add(Do(L.F("Use {0}", address), async () => { await Keep("work.account")(address); await Call("connectors.sync"); await Go("Connections"); }).Gap(t: 4)); }
            }).Gap(t: 6), accounts);
        if (chosen.Length > 0) Put(Do(L.T("Stop using this account"), async () => { await Keep("work.account")(""); await Go("Connections"); }, Mist).Gap(t: 4));
        Put(Do(L.T("Open the guide"), () => OpenGuide("sirket-hesabi")).Gap(t: 6));
        Put(Head(L.T("Personal Microsoft account")), Text(L.T("Register ATLAS as an app in your own Microsoft directory, paste its application ID, then sign in in your browser. The guide has the steps. The key is encrypted for your Windows account."), 15, Mist), Do(L.T("Open the guide"), () => OpenGuide("sahsi-microsoft")).Gap(t: 6));
        Put(Row(L.T("Application ID"), L.T("Press Enter to save."), Secret("microsoft.client")));
        Put(Do(L.T("Sign in to Microsoft"), async () => { Say?.Invoke(L.T("Finish signing in in your browser.")); await Call("microsoft.signin"); await Go("Connections"); }).Gap(t: 14), Do(L.T("Sign out on this PC"), async () => { await Call("microsoft.signout"); await Go("Connections"); }, Mist).Gap(t: 4));
        Put(Head("GitHub"), Row(L.T("GitHub token"), L.T("A fine-grained token with read-only access is enough."), Secret("github")));
        var code = new StackPanel(); Put(Head(L.T("Phone")), Text(L.T("Your phone page runs on your own free Cloudflare account, which only ever holds encrypted text. The guide has the steps."), 15, Mist), Row(L.T("Address of your node"), L.T("Enter it to make new keys and a pairing code. A phone paired earlier stops working."), Field(L.T("Address of your node"), V("phone.url", ""), async u => { if (u.Length == 0) { await Call("phone.unpair"); await Go("Connections"); return; } var r = await Call("phone.pair", new { url = u }); ShowPairing(code, r); }, 340)), code);
        Put(Do(L.T("Check everything now"), async () => { Say?.Invoke(L.T("Checking.")); await Call("connectors.sync"); await Go("Connections"); }).Gap(t: 22));
        Put(Head(L.T("Other assistants on this PC")), Row(L.T("Let them use ATLAS"), L.T("Claude Desktop or Claude Code can then read your plan and memory, and add tasks. Nothing else. What they read goes to their provider. The steps are in the guide."), Switch(L.T("Let other assistants use ATLAS"), On("mcp"), Keep("mcp"))));
        var chats = await Call("chats"); Put(Head(L.T("Earlier conversations")), Text(chats.GetArrayLength() == 0 ? L.T("Nothing has been imported. Use the export file from ChatGPT, Claude or Google Takeout.") : string.Join("   ", chats.EnumerateArray().Select(c => $"{c.Str("source")}: {c.Num("conversations")}")), 15, Mist), Do(L.T("Import an export file"), async () => { var d = new Microsoft.Win32.OpenFileDialog { Filter = L.T("Exports") + "|*.zip;*.json" }; if (d.ShowDialog(this) != true) return; var r = await Call("chats.import", new { file = d.FileName }); await Go("Connections"); Say?.Invoke(L.F("{0} added, {1} updated.", r.Num("added"), r.Num("updated"))); }).Gap(t: 8));
    }
    /// <summary>The code is the key. It is drawn here, on this screen, and kept nowhere else.</summary>
    static void ShowPairing(StackPanel at, JsonElement r)
    {
        using var g = new QRCoder.QRCodeGenerator(); using var d = g.CreateQrCode(r.Str("link")!, QRCoder.QRCodeGenerator.ECCLevel.M); var png = new QRCoder.PngByteQRCode(d).GetGraphic(8); var i = new System.Windows.Media.Imaging.BitmapImage(); i.BeginInit(); i.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; i.StreamSource = new MemoryStream(png); i.EndInit();
        FrameworkElement Copy(string n, string v) => Row(n, v, Do(L.T("Copy"), () => { Clipboard.SetText(v); Say?.Invoke(L.T("Copied.")); return Task.CompletedTask; })); at.Children.Clear(); at.Children.Add(Text(L.T("Set these two values on the node, then scan the code with your phone. Don't let anyone else photograph it."), 15, Mist).Gap(t: 12)); at.Children.Add(Copy("PC_HASH", r.Str("pcHash")!)); at.Children.Add(Copy("PHONE_HASH", r.Str("phoneHash")!)); at.Children.Add(new Image { Source = i, Width = 230, Height = 230, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 18, 0, 0) });
    }
    FrameworkElement Secret(string n, Func<Task>? then = null) => Field(n, "", async v => { await Call("secret.set", new { name = n, value = v }); Say?.Invoke(L.T("Saved and encrypted.")); if (then != null) await then(); }, 260, true);

    async Task Permissions()
    {
        Put(Row(L.T("How much I may do alone"), L.T("Observer suggests and never acts. Balanced does what can be undone and asks for the rest. Autonomous also clicks and types in apps you have allowed."), Pick(L.T("Autonomy"), [("observer", L.T("Observer")), ("balanced", L.T("Balanced")), ("autonomous", L.T("Autonomous"))], V("autonomy", "balanced"), Keep("autonomy"))));
        var caps = await Call("capabilities"); var grants = (await Call("grants")).EnumerateArray().ToList();
        foreach (var (risk, head, about) in new[] { ("reversible", L.T("Can be undone"), ""), ("consequential", L.T("Changes something outside"), ""), ("irreversible", L.T("Can't be undone"), L.T("These always ask, whatever is set above.")) })
        {
            Put(Head(head)); if (about.Length > 0) Put(Text(about, 15, Mist)); foreach (var c in caps.EnumerateArray().Where(c => c.Str("risk") == risk && c.Bool("ownerOnly") != true))
            {
                var id = c.Str("id")!; var g = grants.FirstOrDefault(x => x.Str("capability") == id && x.Str("scope") == "*"); var now = g.ValueKind == JsonValueKind.Object ? g.Str("mode")! : "ask"; var what = L.T(c.Str("what")!); (string, string)[] of = risk == "irreversible" || c.Bool("confirm") == true ? [("ask", L.T("Ask")), ("never", L.T("Never"))] : [("ask", L.T("Usual")), ("always", L.T("Always")), ("never", "Never")];
                Put(Row(Cap(what), null, Pick(what, of, now, async v => { await Call("grants.set", new { capability = id, mode = v }); Say?.Invoke(L.T("Saved.")); })));
            }
        }
        Put(Head(L.T("Sites")), Text(L.T("Permission to click, type and close tabs, one site at a time. “Always” above doesn't cover browsers."), 15, Mist));
        foreach (var g in grants.Where(g => g.Str("scope")!.StartsWith(Site.Scope)))
        {
            var scope = g.Str("scope")!; var name = scope[Site.Scope.Length..];
            var two = new StackPanel { Orientation = Orientation.Horizontal };
            two.Children.Add(Pick(name, [("always", L.T("Always")), ("never", L.T("Never"))], g.Str("mode")!, async v => { await Call("grants.set", new { capability = "input.act", scope, mode = v }); Say?.Invoke(L.T("Saved.")); }));
            two.Children.Add(Do(L.T("Remove"), async () => { await Call("grants.set", new { capability = "input.act", scope, mode = "ask" }); await Go("Permissions"); }, Mist));
            Put(Row(name, null, two));
        }
        foreach (var (mode, title) in new[] { ("always", L.T("Add a site to always allow")), ("never", L.T("Add a site to never allow")) })
            Put(Row(title, L.T("For example docs.google.com. Press Enter to add."), Field(title, "", async v => { if (v.Trim().Length == 0) return; await Call("grants.set", new { capability = "input.act", scope = Site.Scope + v.Trim(), mode }); await Go("Permissions"); })));
        var narrow = grants.Where(g => g.Str("scope") != "*" && !g.Str("scope")!.StartsWith(Site.Scope)).ToList(); if (narrow.Count > 0) { Put(Head(L.T("Allowed for one app or site"))); foreach (var g in narrow) Put(Row($"{g.Str("capability")}, {g.Str("scope")}", g.Str("mode") is "always" ? L.T("Always") : g.Str("mode") is "never" ? L.T("Never") : g.Str("mode"), Do(L.T("Remove"), async () => { await Call("grants.set", new { capability = g.Str("capability"), scope = g.Str("scope"), mode = "ask" }); await Go("Permissions"); }, Mist))); }
    }

    /// <summary>The home cameras. The password is sent once to be encrypted and is never shown again.</summary>
    async Task Cameras_()
    {
        var list = await Call("camera.list");
        Put(Text(L.T("A camera opens only when you ask for it. Its picture stays on your home network: no AI sees it and nothing is recorded."), 15, Mist));
        Put(Do(L.T("Open the guide"), () => OpenGuide("kamera")).Gap(t: 6));
        foreach (var x in list.EnumerateArray())
        {
            var n = x.Str("name")!;
            async Task Try() { var r = await Call("camera.open", new { name = n }); Say?.Invoke(r.Str("problem") is { Length: > 0 } why ? why : L.T("Opened.")); }
            Put(Row(n, x.Str("address")! + (x.Bool("signedIn") == true ? " · " + L.T("password saved") : ""), Side(Do(L.T("Open"), Try), Do(L.T("Remove"), async () => { await Call("camera.remove", new { name = n }); await Go("Cameras"); }, Mist))));
        }
        var name = Line_(L.T("Camera name")); var address = Line_(L.T("Camera address")); var user = Line_(L.T("Camera user name")); var password = Hidden_(L.T("Camera password"));
        Put(Head(L.T("Add or change a camera")), Row(L.T("Camera name"), L.T("For example “Kızım”, if you will say “kızımın kamerasını aç”."), name),
            Row(L.T("Camera address"), L.T("For Tapo only the IP address. For other cameras the whole line starting with rtsp://."), address),
            Row(L.T("Camera user name"), L.T("The camera's own account, not your Tapo account."), user),
            Row(L.T("Camera password"), L.T("Leave empty to keep the saved one."), password));
        Put(Do(L.T("Save"), async () =>
        {
            var r = await Call("camera.save", new { name = name.Text, address = address.Text, user = user.Text, password = password.Password });
            if (r.Str("problem") is { Length: > 0 } why) { Say?.Invoke(why); return; }
            password.Clear(); await Go("Cameras"); Say?.Invoke(L.T("Saved."));
        }).Gap(t: 14));
    }

    async Task Memory_()
    {
        var found = new StackPanel(); async Task Find(string q)
        {
            var r = await Call("memory", new { query = q }); found.Children.Clear(); if (r.GetArrayLength() == 0) found.Children.Add(Text(q.Length == 0 ? L.T("Nothing is remembered yet. Tell ATLAS “remember that…”.") : L.T("Nothing matches."), 17, Mist).Gap(t: 24)); string last = "";
            foreach (var f in r.EnumerateArray())
            {
                if (f.Str("entity") != last) { last = f.Str("entity")!; found.Children.Add(Head(char.ToUpper(last[0]) + last[1..])); } var id = f.Str("id")!; var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(Field(f.Str("key")!, f.Str("value")!, async v => { await Call("memory.correct", new { id, value = v }); await Find(q); }, 340)); row.Children.Add(Do(L.T("Forget"), async () => { await Call("memory.forget", new { id }); await Find(q); }, Mist).Gap(18));
                found.Children.Add(Row(f.Str("key")!, $"{Cap(L.T(f.Str("certainty")!))}. {(f.Str("source") is "you told me" or "owner" ? L.T("You told me") : L.F("From {0}", f.Str("source")))}, {When(f, "updated")}", row));
            }
        }
        var search = (Grid)Field(L.T("Search memory"), "", Find, 420); search.HorizontalAlignment = HorizontalAlignment.Left; var box = (TextBox)search.Children[0]; box.TextAlignment = TextAlignment.Left; box.HorizontalAlignment = HorizontalAlignment.Left; ((TextBlock)search.Children[1]).HorizontalAlignment = HorizontalAlignment.Left; Put(Text(L.T("Search what I remember, change it, or make me forget it. Press Enter."), 15, Mist), search, found); await Find("");
        await Skills_();
        await Diary_();
    }

    /// <summary>The skill book: what each saved phrase does, to be changed, taken back or forgotten.</summary>
    async Task Skills_()
    {
        var list = await Call("workflows"); Put(Head(L.T("Skills")));
        if (list.GetArrayLength() == 0) Put(Text(L.T("No skills yet. Have me do something, then say “bunu … diye kaydet”."), 17, Mist).Gap(t: 12));
        Put(Do(L.T("Open the guide"), () => OpenGuide("beceri")).Gap(t: 6));
        foreach (var w in list.EnumerateArray())
        {
            var n = w.Str("name")!; string Joined(string of) => string.Join("; ", w.GetProperty(of).EnumerateArray().Select(x => x.ToString()));
            async Task Change(object what) { var r = await Call("workflows.save", what); Say?.Invoke(r.Bool("ok") == true ? L.T("Saved.") : r.Str("problem")!); await Go("Memory"); }
            Put(Row(n, L.F("Ran {0} times, stopped {1} times.", w.Num("runs") ?? 0, w.Num("failures") ?? 0), Do(L.T("Forget"), async () => { await Call("workflows.forget", new { name = n }); await Go("Memory"); }, Mist)));
            var steps = w.GetProperty("steps").EnumerateArray().Select(x => x.ToString()).ToArray();
            if (!steps.Any(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"^(komut|cmd|powershell|program|klasör|dosya|bas|tuş|yaz|ekle)\b.*?:", System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
                Put(Row(L.T("Steps"), L.T("In order, separated by semicolons. Press Enter to save."), Field(L.T("Steps") + " " + n, Joined("steps"), v => Change(new { name = n, steps = v }), 420)));
            else
            {
                for (var at = 0; at < steps.Length; at++) { var mine = at; Put(Row($"{L.T("Step")} {at + 1}", at == 0 ? L.T("Press Enter to save. Empty it to remove the step.") : null, Field($"{L.T("Step")} {at + 1} {n}", steps[at], v => Change(new { name = n, list = steps.Select((x, j) => j == mine ? v : x).ToArray() }), 420))); }
                Put(Row(L.T("Add a step"), null, Field(L.T("Add a step") + " " + n, "", async v => { if (v.Trim().Length > 0) await Change(new { name = n, list = steps.Append(v).ToArray() }); }, 420)));
            }
            Put(Row(L.T("Also say"), L.T("Other ways to ask for it, separated by semicolons."), Field(L.T("Also say") + " " + n, Joined("says"), v => Change(new { name = n, says = v }), 420)));
            if (w.Bool("canRevert") == true) Put(Do(L.T("Put back the way it was"), async () => { await Call("workflows.revert", new { name = n }); await Go("Memory"); }, Mist).Gap(t: 4));
        }
    }

    /// <summary>What was asked and done: looked at, removed, or no longer kept.</summary>
    async Task Diary_()
    {
        var d = await Call("diary");
        Put(Head(L.T("Diary")), Row(L.T("Keep a diary"), L.T("What you ask and what I did, kept on this PC for 180 days, then as one line a day."), Switch(L.T("Keep a diary"), d.Bool("on") == true, async v => { await Keep("diary.on")(v); await Go("Memory"); })));
        if (d.Bool("meaning") != true) Put(Text(L.T("To find things by meaning, download “Memory search by meaning” on the Offline page. Until then I search by words."), 15, Mist).Gap(t: 6));
        Put(Do(L.T("Open the guide"), () => OpenGuide("hafiza")).Gap(t: 6));
        foreach (var e in d.GetProperty("records").EnumerateArray())
        {
            var id = e.Num("id") ?? 0; var steps = e.Str("steps") ?? "";
            Put(Row(e.Str("request")!, $"{When(e, "at")}{(steps.Length > 0 ? ". " + steps : "")}{(e.Bool("ok") == false ? ". " + L.T("It didn't work") : "")}", Do(L.T("Forget"), async () => { await Call("diary.forget", new { id }); await Go("Memory"); }, Mist)));
        }
        foreach (var e in d.GetProperty("days").EnumerateArray())
        {
            var day = e.Str("day")!;
            Put(Row(day, e.Str("summary"), Do(L.T("Forget"), async () => { await Call("diary.forget", new { day }); await Go("Memory"); }, Mist)));
        }
        Put(Do(L.T("Forget the whole diary"), async () => { if (MessageBox.Show(L.T("Remove every diary record? This can't be undone."), "ATLAS", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return; await Call("diary.forget", new { all = true }); await Go("Memory"); }, Mist).Gap(t: 14));
    }

    async Task Voice()
    {
        var sound = await Call("audio"); var ai = await Call("ai"); var gemini = ai.Str("voice") == "gemini"; (string, string)[] Of(string n) => [("", L.T("Windows' own choice")), .. sound.GetProperty(n).EnumerateArray().Select(d => (d.Str("id")!, d.Str("name")!))];
        FrameworkElement Device(string title, string list, string key) { var at = new StackPanel(); var all = Of(list); var now = V(key, ""); return Stack(Row(title, null, Side(Text(all.FirstOrDefault(d => d.Item1 == now) is { Item2: { } w } ? w : L.T("Not plugged in"), 16, Mist), Do(L.T("Change"), () => { Offer(at, all, now, async v => { await Keep(key)(v); await Go("Voice"); Say?.Invoke(L.T("Saved. It is used the next time you talk to me.")); }); return Task.CompletedTask; }))), at); }
        var s = await Call("status"); if (s.TryGetProperty("voice", out var v) && v.ValueKind == JsonValueKind.Object) Put(Row(L.T("Speaking through"), v.Str("fallback") ?? L.T("This is what is really in use right now."), Text(v.Str("provider") == "gemini-live" ? "Gemini Live" : L.T("This PC"), 16, Good)));
        if (!gemini) Put(Row(L.T("Gemini key"), L.T("Gives me the natural voice. It is free within Google's limits. Paste it and press Enter."), Side(Secret("gemini", () => Go("Voice")), Link(L.T("Get a key"), "https://aistudio.google.com/apikey"))));
        Put(Device(L.T("Microphone"), "microphones", "voice.microphone"), Device(L.T("Speakers"), "speakers", "voice.speakers"), Row(L.T("I use headphones"), L.T("Then you can always interrupt me by speaking."), Switch(L.T("I use headphones"), On("voice.headphones"), Keep("voice.headphones"))));
        Put(Row(L.T("Bluetooth headset"), L.T("When one is connected I listen and speak through it, and return to the PC when it is gone. Music sounds like a phone call while its microphone is open."), Pick(L.T("Bluetooth headset"), [("auto", L.T("Use it when connected")), ("off", L.T("Don't switch by yourself"))], V("voice.headset", "auto"), Keep("voice.headset"))), Row(L.T("Wake with the headset button"), L.T("While a Bluetooth headset is connected, its button wakes me, stops me or ends listening, instead of pausing music. A keyboard's Play/Pause key does the same then."), Pick(L.T("Wake with the headset button"), [("on", L.T("On")), ("off", L.T("Off"))], V("voice.headset.button", "on"), Keep("voice.headset.button"))), Row(L.T("Microphone sensitivity"), L.T("Raise it if I don't hear my name. Lower it if I wake when nobody called."), Pick(L.T("Microphone sensitivity"), [("normal", L.T("Normal")), ("high", L.T("High")), ("max", L.T("Highest"))], V("voice.sensitivity", "high"), Keep("voice.sensitivity"))), Row(L.T("Second ear for the wake word"), L.T("The speech recogniser on this PC also listens for “Hey Atlas”, and hears a quiet or Turkish voice much better. Needs the NVIDIA card. Nothing leaves this PC."), Pick(L.T("Second ear for the wake word"), [("auto", L.T("Use it when possible")), ("off", L.T("Off"))], V("voice.wake.second", "auto"), Keep("voice.wake.second"))));
        Put(Row(L.T("Voice service"), L.T("Gemini is the natural voice and needs a key. Without one, or offline, I use what is on this PC, which needs the offline voice and hearing."), Pick(L.T("Voice service"), [("gemini", L.T("Gemini first")), ("local", L.T("Only this PC"))], V("voice.provider", "gemini"), Keep("voice.provider"))), Row(L.T("Wake word"), L.T("Listens for “Hey Atlas” on this PC. The microphone stays open while this is on. It misses more in noise."), Switch(L.T("Wake word"), On("voice.wake"), Keep("voice.wake"))), Row(L.T("Speak answers aloud"), null, Pick(L.T("Speak answers aloud"), [("false", L.T("Yes")), ("true", L.T("No"))], On("voice.silent") ? "true" : "false", Keep("voice.silent"))));
        Put(Row(L.T("Turkish voice on this PC"), L.T("Used without the internet. Click a voice to choose it and hear it. Download the voices on the Offline page."), null),
            Column(L.T("Turkish voice on this PC"), [("windows", L.T("Windows voice")), ("atlas:0", "Atlas 1 · " + L.T("high pitch")), ("atlas:1", "Atlas 2 · " + L.T("high pitch")), ("atlas:2", "Atlas 3 · " + L.T("high pitch")), ("atlas:3", "Atlas 4 · " + L.T("high pitch")), ("atlas:4", "Atlas 5 · " + L.T("middle pitch")), ("atlas:5", "Atlas 6 · " + L.T("middle pitch")), ("atlas:6", "Atlas 7 · " + L.T("low pitch")), ("atlas:7", "Atlas 8 · " + L.T("low pitch")), ("atlas:8", "Atlas 9 · " + L.T("low pitch")), ("atlas:9", "Atlas 10 · " + L.T("low pitch")), ("piper:fettah", "Fettah · " + L.T("high pitch")), ("piper:fahrettin", "Fahrettin · " + L.T("low pitch")), ("piper:dfki", "DFKI · " + L.T("personal use only"))], V("voice.local.tr", "windows"), async v => { await Keep("voice.local.tr")(v); var r = await Call("voice.preview"); if (r.Str("problem") is { Length: > 0 } why) Say?.Invoke(L.T(why)); }));
        Put(Row(L.T("English voice on this PC"), L.T("Needs the offline voice."), Pick(L.T("English voice"), [("26", "George"), ("27", "Lewis"), ("24", "Daniel"), ("16", "Michael"), ("21", "Emma"), ("3", "Heart")], V("voice.local.en", "26"), Keep("voice.local.en"))), Row(L.T("Hindi voice on this PC"), null, Pick(L.T("Hindi voice"), [("33", "Omega"), ("34", "Psi"), ("31", "Alpha"), ("32", "Beta")], V("voice.local.hi", "33"), Keep("voice.local.hi"))), Row(L.T("Gemini voice"), L.T("The name of one of Google's prebuilt voices."), Field(L.T("Gemini voice"), V("voice.gemini", "Charon"), Keep("voice.gemini"), 160)));
        Put(Row(L.T("Speed of the voice on this PC"), L.T("1 is normal."), Field(L.T("Speed"), V("voice.speed", "1"), Keep("voice.speed"), 60)), Row(L.T("Wait for you to finish"), L.T("Seconds of silence that end your turn. Raise it if I cut you off."), Field(L.T("Wait"), V("voice.pause", "0.55"), Keep("voice.pause"), 60)), Row(L.T("Keep listening after I answer"), L.T("Seconds."), Field(L.T("Keep listening"), V("voice.followup", "8"), Keep("voice.followup"), 60)), Row(L.T("Words I should know"), L.T("Names I tend to mishear, separated by commas."), Field(L.T("Words I should know"), V("voice.words", ""), Keep("voice.words"), 340)), Row(L.T("Pronunciations"), L.T("Word=how it sounds, separated by commas."), Field(L.T("Pronunciations"), V("voice.say", ""), Keep("voice.say"), 340)), Head(L.T("Sound")), Row(L.T("Voice"), L.T("0 to 1"), Field(L.T("Voice volume"), V("volume.voice", "0.9"), Keep("volume.voice"), 80)), Row(L.T("Interface"), null, Field(L.T("Interface volume"), V("volume.interface", "0.7"), Keep("volume.interface"), 80)), Row(L.T("Start-up"), null, Field(L.T("Start-up volume"), V("volume.startup", "0.8"), Keep("volume.startup"), 80)), Row(L.T("Mute everything"), null, Switch(L.T("Mute everything"), On("mute"), Keep("mute"))));
    }

    Task Day()
    {
        Put(Row(L.T("Home from"), L.T("Personal time begins."), Field(L.T("Home from"), V("routine.home", "13:00"), Keep("routine.home"), 90)), Row(L.T("Work starts"), L.T("The briefing comes at this time, and a note ten minutes earlier."), Field(L.T("Work starts"), V("routine.start", "15:00"), Keep("routine.start"), 90)), Row(L.T("Work ends"), L.T("Nothing is planned after this."), Field(L.T("Work ends"), V("routine.end", "21:00"), Keep("routine.end"), 90)), Row(L.T("Upload every"), L.T("Days between videos."), Field(L.T("Upload every"), V("cadence.days", "3"), Keep("cadence.days"), 60)), Row(L.T("Topics for ideas"), L.T("Separated by commas."), Field(L.T("Topics"), V("creator.topics", ""), Keep("creator.topics"), 340)));
        Put(Head(L.T("Discipline")), Row(L.T("When entertainment runs into work time"), L.T("Gentle mentions it once. Contextual speaks only when a deadline is at risk. Enforced may also pause and minimise the apps you list."), Pick(L.T("Discipline"), [("disabled", L.T("Off")), ("gentle", L.T("Gentle")), ("contextual", L.T("Contextual")), ("enforced", L.T("Enforced"))], V("discipline", "gentle"), Keep("discipline"))), Row(L.T("Apps it may pause"), L.T("Only used by Enforced. Nothing is ever closed."), Field(L.T("Apps it may pause"), V("discipline.apps", ""), Keep("discipline.apps"), 340))); return Task.CompletedTask;
    }

    async Task Behaviour()
    {
        Put(Row("Dil / Language", null, Pick("Dil / Language", [("tr", "Türkçe"), ("en", "English")], L.Language, async v => { await Keep("ui.language")(v); Speak(v); await Go("Behaviour"); })));
        Put(Row(L.T("Start-up sequence"), null, Pick(L.T("Start-up sequence"), [("full", L.T("Full")), ("off", L.T("Off"))], V("startup.sequence", "full"), Keep("startup.sequence"))), Row(L.T("The eye when I think deeply"), L.T("The Sharingan is red. The original is ATLAS's own design, in gold."), Pick(L.T("The eye when I think deeply"), [("sharingan", "Sharingan"), ("original", L.T("Original"))], V("eye", "sharingan"), Keep("eye"))), Row(L.T("Less motion"), L.T("Replaces movement with fades. Windows' own setting is followed too."), Switch(L.T("Less motion"), On("motion.reduced"), Keep("motion.reduced"))), Row(L.T("Start with Windows"), null, Switch(L.T("Start with Windows"), Startup.On, v => { Startup.Set(v == "true"); Say?.Invoke(L.T("Saved.")); return Task.CompletedTask; })));
    }

    async Task History()
    {
        var s = await Call("status"); Put(Text(s.Bool("historyIntact") == true ? L.T("Every action is listed here, and the record hasn't been altered.") : L.T("This record has been altered outside ATLAS."), 15, s.Bool("historyIntact") == true ? Mist : Amber)); var h = await Call("history", new { limit = 80 }); if (h.GetArrayLength() == 0) Put(Text(L.T("No actions yet."), 17, Mist).Gap(t: 24));
        foreach (var e in h.EnumerateArray().GroupBy(e => e.Str("action")).Select(g => g.OrderByDescending(x => x.Num("seq")).First())) { var ph = e.Str("phase")!; Put(Row(e.Str("objective") is { Length: > 0 } o ? o : e.Str("capability")!, L.F("{0}, asked by {1}", When(e, "at"), e.Str("origin") switch { "owner" => L.T("you"), "model" => L.T("the model"), "system" => "ATLAS", var x => x }), Text(ph == "done-unverified" ? L.T("Not confirmed") : Cap(L.T(ph)), 16, ph is "verified" ? Good : ph is "denied" or "failed" or "stopped" ? Amber : Mist))); }
    }

    async Task Usage()
    {
        Put(Text(L.T("What was sent this month. I can't see what a service charges; its own page shows that. The daily limit is under AI."), 15, Mist)); var u = await Call("usage"); if (u.GetArrayLength() == 0) Put(Text(L.T("Nothing has been used this month."), 17, Mist).Gap(t: 24));
        foreach (var x in u.EnumerateArray()) Put(Row(x.Str("provider")!, L.F("{0:N0} requests", x.Num("requests")) + (x.Num("unitsIn") > 0 ? L.F(", {0:N0} in and {1:N0} out", x.Num("unitsIn"), x.Num("unitsOut")) : ""), Text(x.Str("provider") == "local" ? L.T("On this PC") : L.T("Online"), 16, Mist)));
        var s = await Call("status"); Put(Head(L.T("Right now")), Row(L.T("Memory used by the core"), null, Text($"{s.Num("memoryMb"):0} MB", 16, Mist)), Row(L.T("Local model"), s.GetProperty("localModel").Str("suspended") is { } w ? L.F("Paused because {0}.", w) : null, Text(s.GetProperty("localModel").Bool("running") == true ? L.T("Loaded") : L.T("Asleep"), 16, Mist)));
    }
}

/// <summary>A shortcut in the owner's own Startup folder: visible in Task Manager, removable by hand.</summary>
static class Startup
{
    static string Link => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "ATLAS.lnk");
    static string Before => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "I" + "TACHI.lnk");
    public static bool On => File.Exists(Link) || File.Exists(Before);
    public static void Set(bool on)
    {
        File.Delete(Before); if (!on) { File.Delete(Link); return; }
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!; var l = sh.CreateShortcut(Link); var look = Path.Combine(AppContext.BaseDirectory, "AtlasSpatial.exe"); if (!File.Exists(look)) look = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "v2", "AtlasSpatial.exe")); var now = File.Exists(look);
        l.TargetPath = now ? look : Path.Combine(AppContext.BaseDirectory, "Atlas.exe"); if (now) l.Arguments = "--quiet-start --rest"; l.WorkingDirectory = Path.GetDirectoryName((string)l.TargetPath); l.Save(); // at sign-in only the small eye appears, never the whole cockpit
    }
}
