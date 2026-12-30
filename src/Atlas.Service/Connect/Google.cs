using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Planning;
using Atlas.Core.Store;

namespace Atlas.Service;

/// <summary>Waits on this PC for the browser to come back from a sign-in.</summary>
static class Loopback
{
    public static async Task<string> Code(TcpListener[] on, string state, string who, CancellationToken c)
    {
        var waiting = on.Select(l => l.AcceptTcpClientAsync(c).AsTask()).ToList(); string? code = null;
        while (code == null)
        {
            var first = await Task.WhenAny(waiting); var i = waiting.IndexOf(first);
            using var s = await first; waiting[i] = on[i].AcceptTcpClientAsync(c).AsTask();
            using var n = s.GetStream(); using var r = new StreamReader(n, Encoding.ASCII, false, 4096, true);
            var m = Regex.Match(await r.ReadLineAsync(c) ?? "", @"^GET /\?(\S+) HTTP");
            var q = m.Success ? m.Groups[1].Value.Split('&').Select(x => x.Split('=', 2)).Where(x => x.Length == 2).GroupBy(x => x[0]).ToDictionary(x => x.Key, x => Uri.UnescapeDataString(x.First()[1])) : [];
            // Anything on this PC can call that address, so only an answer carrying our own random state counts.
            var ok = q.TryGetValue("state", out var got) && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(got), Encoding.UTF8.GetBytes(state));
            var say = !ok ? "Nothing to see here." : q.ContainsKey("code") ? "ATLAS is connected. You can close this tab." : who + " sign-in was cancelled. You can close this tab.";
            var body = Encoding.UTF8.GetBytes($"<!doctype html><meta charset=utf-8><title>ATLAS</title><body style=\"background:#0c0e10;color:#dfe5e8;font:18px/1.5 system-ui;margin:18vh auto;max-width:30rem\">{say}");
            await n.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {(ok ? "200 OK" : "404 Not Found")}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n"), c); await n.WriteAsync(body, c); await n.FlushAsync(c);
            if (ok) code = q.GetValueOrDefault("code") ?? throw new Refused(who + " sign-in was cancelled.", true);
        }
        return code;
    }
}

/// <summary>
/// Sign-in with the owner's own Google client, in their own browser (OAuth for installed apps, PKCE, loopback address).
/// ATLAS never sees a password. Sending mail and changing the calendar are asked about every time.
/// </summary>
public sealed class GoogleAccount(Kernel k, string? test = null)
{
    const string Auth = "https://www.googleapis.com/auth/";
    public const string Mail = Auth + "gmail.readonly", Compose = Auth + "gmail.compose", Cal = Auth + "calendar.events", DriveMeta = Auth + "drive.metadata.readonly", OwnFiles = Auth + "drive.file", Tube = Auth + "youtube.readonly";
    readonly SemaphoreSlim _one = new(1); string? _token; DateTimeOffset _until;

    string Root(string host) => test ?? "https://" + host;
    /// <summary>Each part asks only for its own permission: Drive, mail and the calendar now, the others once their step is switched on.</summary>
    string[] Wanted => [DriveMeta, OwnFiles, Mail, Compose, Cal, .. On("google.youtube") ? [Tube] : Array.Empty<string>()];
    bool On(string setting) => k.Settings.Flag(setting);
    public bool Has(string scope) => (k.Secrets.Get("google.scopes") ?? "").Split(' ').Contains(scope);
    public string? Missing(string scope) => !k.Secrets.Has("google.client") ? "Needs your Google client ID. See docs/INTEGRATIONS.md." : !k.Secrets.Has("google.refresh") ? "Needs you to sign in to Google." : Has(scope) ? null : Wanted.Contains(scope) ? "This permission wasn't granted at sign-in." : "Not switched on yet. It comes in a later step.";

    /// <summary>Opens the browser for consent and waits for Google to come back. Returns what was granted.</summary>
    public async Task<string[]> SignIn(Action<string> open, CancellationToken c)
    {
        var id = k.Secrets.Get("google.client") ?? throw new Refused("Add your Google client ID first.", true);
        var verifier = B64(RandomNumberGenerator.GetBytes(48)); var state = B64(RandomNumberGenerator.GetBytes(24));
        using var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var back = $"http://127.0.0.1:{((IPEndPoint)l.LocalEndpoint).Port}/";
        open($"{Root("accounts.google.com")}/o/oauth2/v2/auth?" + Query(new()
        {
            ["client_id"] = id, ["redirect_uri"] = back, ["response_type"] = "code", ["scope"] = string.Join(' ', Wanted), ["state"] = state, ["access_type"] = "offline", ["prompt"] = "consent",
            ["code_challenge"] = B64(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))), ["code_challenge_method"] = "S256",
        }));
        using var t = CancellationTokenSource.CreateLinkedTokenSource(c); t.CancelAfter(TimeSpan.FromMinutes(5));
        var code = await Loopback.Code([l], state, "Google", t.Token);
        var d = await Token(new() { ["code"] = code, ["code_verifier"] = verifier, ["redirect_uri"] = back, ["grant_type"] = "authorization_code" }, c);
        if (d.Str("refresh_token") is not { } keep) throw new Refused("Google didn't allow staying signed in.", true);
        k.Secrets.Set("google.refresh", keep); k.Secrets.Set("google.scopes", d.Str("scope") ?? ""); k.Events.Publish("secret.changed", new { name = "google" }, Origin.Owner, "google"); return (d.Str("scope") ?? "").Split(' ');
    }

    async Task<JsonElement> Token(Dictionary<string, string> f, CancellationToken c)
    {
        f["client_id"] = k.Secrets.Get("google.client")!; if (k.Secrets.Get("google.secret") is { } s) f["client_secret"] = s;
        var d = await Api.Call("Google", HttpMethod.Post, Root("oauth2.googleapis.com") + "/token", null, new FormUrlEncodedContent(f), c);
        _token = d.Str("access_token"); _until = k.Clock.Now.AddSeconds((d.Num("expires_in") ?? 3600) - 90); return d;
    }

    public async Task<JsonElement> Call(string id, string service, HttpMethod m, string host, string path, object? body, CancellationToken c)
    {
        await _one.WaitAsync(c); string token;
        try { if (_token == null || k.Clock.Now >= _until) await Token(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = k.Secrets.Get("google.refresh") ?? throw new Refused("Please sign in to Google.", true) }, c); token = _token!; } finally { _one.Release(); }
        k.Usage.Add(id); try { return await Api.Call(service, m, Root(host) + path, token, body, c); } catch (Refused e) when (e.SignIn) { _token = null; throw; }
    }

    // A file takes longer than a question, so uploads have their own patience.
    static readonly HttpClient Sender = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(10) };

    /// <summary>Puts one file into the owner's Drive. The bytes go only to the address Google's own upload service gives.</summary>
    public async Task<JsonElement> Upload(string id, string file, CancellationToken c)
    {
        await _one.WaitAsync(c); string token;
        try { if (_token == null || k.Clock.Now >= _until) await Token(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = k.Secrets.Get("google.refresh") ?? throw new Refused("Please sign in to Google.", true) }, c); token = _token!; } finally { _one.Release(); }
        var root = Root("www.googleapis.com"); await using var bytes = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var first = new HttpRequestMessage(HttpMethod.Post, root + "/upload/drive/v3/files?uploadType=resumable&fields=id,name,size,webViewLink") { Content = new StringContent(Json.Write(new { name = Path.GetFileName(file) }), Encoding.UTF8, "application/json") };
        first.Headers.Authorization = new("Bearer", token); first.Headers.Add("X-Upload-Content-Length", bytes.Length.ToString());
        k.Usage.Add(id); using var opened = await Sender.SendAsync(first, c); if (!opened.IsSuccessStatusCode) Api.Refuse("Google Drive", opened, await opened.Content.ReadAsStringAsync(c));
        var to = opened.Headers.Location?.ToString(); if (to == null || !to.StartsWith(root + "/", StringComparison.Ordinal)) throw new HttpRequestException("Google Drive didn't give an upload address.");
        using var put = new HttpRequestMessage(HttpMethod.Put, to) { Content = new StreamContent(bytes) }; put.Headers.Authorization = new("Bearer", token);
        using var done = await Sender.SendAsync(put, c); var s = await done.Content.ReadAsStringAsync(c); if (!done.IsSuccessStatusCode) Api.Refuse("Google Drive", done, s); return Json.Read<JsonElement>(s);
    }

    /// <summary>Forgets the account here and asks Google to cancel the permission too.</summary>
    public async Task SignOut(CancellationToken c)
    {
        var t = k.Secrets.Get("google.refresh"); k.Secrets.Remove("google.refresh"); k.Secrets.Remove("google.scopes"); _token = null;
        if (t != null) try { await Api.Call("Google", HttpMethod.Post, Root("oauth2.googleapis.com") + "/revoke", null, new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = t }), c); } catch (Exception e) when (e is HttpRequestException or Refused) { Log.Info("revoke: " + e.Message); }
        k.Events.Publish("secret.changed", new { name = "google" }, Origin.Owner, "google");
    }
    static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    public static string Query(Dictionary<string, string> q) => string.Join('&', q.Select(x => Uri.EscapeDataString(x.Key) + "=" + Uri.EscapeDataString(x.Value)));
}

public sealed record Appointment(string Id, string Title, DateTimeOffset At, DateTimeOffset End, bool AllDay, string[] Guests, bool Free = false);

public sealed class GoogleCalendar(Kernel k, GoogleAccount g) : Connector(k), IGivesTools
{
    List<Appointment> _events = [];
    public override string Id => "calendar"; public override string Name => "Google Calendar"; public override TimeSpan Every => TimeSpan.FromMinutes(10);
    public override string? Missing() => g.Missing(GoogleAccount.Cal);
    public override (string, string)[] Abilities => [("plan around your events", "calendar.events"), ("add, move and delete events, asking every time", "calendar.events")];
    const string Events = "/calendar/v3/calendars/primary/events";
    Task<JsonElement> Call(HttpMethod m, string path, object? body, CancellationToken c) => g.Call(Id, Name, m, "www.googleapis.com", Events + path, body, c);
    static string Iso(DateTimeOffset t) => t.ToString("yyyy-MM-ddTHH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture);
    static object When(DateTimeOffset t, bool allDay) => allDay ? new { date = t.LocalDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) } : new { dateTime = Iso(t) };

    /// <summary>What is on the calendar between two moments, asked for now.</summary>
    public async Task<List<Appointment>> Between(DateTimeOffset from, DateTimeOffset to, CancellationToken c)
    {
        var found = new List<Appointment>(); string? page = null;
        do
        {
            var q = new Dictionary<string, string> { ["singleEvents"] = "true", ["orderBy"] = "startTime", ["maxResults"] = "250", ["timeMin"] = Iso(from), ["timeMax"] = Iso(to) }; if (page != null) q["pageToken"] = page;
            var d = await Call(HttpMethod.Get, "?" + GoogleAccount.Query(q), null, c); page = d.Str("nextPageToken");
            foreach (var e in d.GetProperty("items").EnumerateArray())
            {
                if (e.Str("status") == "cancelled" || !e.TryGetProperty("start", out var s) || !e.TryGetProperty("end", out var n)) continue;
                var who = e.TryGetProperty("attendees", out var at) ? at.EnumerateArray().ToList() : [];
                if (who.Any(x => x.Bool("self") == true && x.Str("responseStatus") == "declined")) continue;
                var all = s.Str("dateTime") == null; if (!DateTimeOffset.TryParse(s.Str("dateTime") ?? s.Str("date"), out var a) || !DateTimeOffset.TryParse(n.Str("dateTime") ?? n.Str("date"), out var b)) continue;
                found.Add(new(e.Str("id") ?? "", e.Str("summary") ?? "(untitled)", a, b, all, [.. who.Where(x => x.Bool("self") != true).Select(x => x.Str("email") ?? "").Where(x => x.Length > 0)], e.Str("transparency") == "transparent"));
            }
        } while (page != null);
        return found;
    }
    public override async Task<string> Sync(CancellationToken c)
    {
        var from = K.Clock.Now.LocalDateTime.Date; _events = await Between(new DateTimeOffset(from), new DateTimeOffset(from.AddDays(28)), c);
        var busy = _events.Where(e => !e.AllDay && !e.Free).Select(e => new Core.Planning.Span(e.At, e.End)).ToList();
        K.Busy = busy; return busy.Count == 0 ? "No timed events in the next four weeks." : $"{busy.Count} {(busy.Count == 1 ? "event" : "events")} in the next four weeks, kept free of work.";
    }

    static string Notify(IReadOnlyCollection<string> guests) => guests.Count > 0 ? "?sendUpdates=all" : "";
    /// <summary>An all-day event ends on the following day, as Google counts it.</summary>
    public async Task<bool> Add(string title, DateTimeOffset at, DateTimeOffset end, bool allDay, string[] guests, CancellationToken c)
    {
        var made = await Call(HttpMethod.Post, Notify(guests), new { summary = title, start = When(at, allDay), end = When(end, allDay), attendees = guests.Select(x => new { email = x }).ToArray() }, c);
        return made.Str("id") != null;
    }
    public async Task<bool> Move(Appointment e, DateTimeOffset at, CancellationToken c)
    {
        var end = at + (e.End - e.At);
        var made = await Call(HttpMethod.Patch, "/" + Uri.EscapeDataString(e.Id) + Notify(e.Guests), new { start = When(at, e.AllDay), end = When(end, e.AllDay) }, c);
        return made.Str("id") != null;
    }
    public Task Delete(Appointment e, CancellationToken c) => Call(HttpMethod.Delete, "/" + Uri.EscapeDataString(e.Id) + Notify(e.Guests), null, c);
    /// <summary>The event as it is now, so that an approval is never used on one that has since changed.</summary>
    public async Task<bool> Unchanged(Appointment e, CancellationToken c) =>
        (await Between(e.At.AddMinutes(-1), (e.End > e.At ? e.End : e.At).AddMinutes(1), c)).Any(x => x.Id == e.Id && x.Title == e.Title && x.At == e.At && x.End == e.End && x.Guests.SequenceEqual(e.Guests));

    public static string Line(Appointment e) => $"{e.At.LocalDateTime:ddd d MMM}{(e.AllDay ? " all day" : $" {e.At.LocalDateTime:HH:mm}–{e.End.LocalDateTime:HH:mm}")} {e.Title}";
    public IEnumerable<Tool> Tools()
    {
        yield return new("calendar_read", "The owner's calendar for the next four weeks.", new { type = "object", properties = new { } }, (_, _) => Task.FromResult(Missing() is { } m ? "The calendar isn't connected. " + m : _events.Count == 0 ? "Nothing on the calendar." :
            string.Join("\n", _events.Take(60).Select(Line))));
    }
}

public sealed record DriveFile(string Name, string Modified, string Link);

public sealed class Drive(Kernel k, GoogleAccount g) : Connector(k), IGivesTools
{
    /// <summary>Above this a file isn't sent: the question on screen should not be followed by a long silence.</summary>
    public const long Largest = 100_000_000;
    public override string Id => "drive"; public override string Name => "Google Drive"; public override TimeSpan Every => TimeSpan.FromHours(2);
    public override string? Missing() => g.Missing(GoogleAccount.DriveMeta);
    public string? MissingUpload() => g.Missing(GoogleAccount.OwnFiles);
    public override (string, string)[] Abilities => [("find files by name and open them; contents are not read", "drive.metadata.readonly"), ("upload a file, asking every time", "drive.file")];
    Task<JsonElement> Find(string q, int n, CancellationToken c) => g.Call(Id, Name, HttpMethod.Get, "www.googleapis.com", "/drive/v3/files?" + GoogleAccount.Query(new() { ["q"] = q, ["pageSize"] = n.ToString(), ["orderBy"] = "modifiedTime desc", ["fields"] = "files(id,name,mimeType,modifiedTime,webViewLink)" }), null, c);
    public override async Task<string> Sync(CancellationToken c) => (await Find("trashed=false", 1, c)).GetProperty("files").GetArrayLength() == 0 ? "Connected; no files." : "File names can be searched.";

    static string Quoted(string s) => "name contains '" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
    /// <summary>The words as said first; if no name holds them together, each word on its own.</summary>
    public async Task<List<DriveFile>> Search(string said, CancellationToken c)
    {
        async Task<List<DriveFile>> Ask(string q) => [.. (await Find("trashed=false and " + q, 10, c)).GetProperty("files").EnumerateArray().Select(f => new DriveFile(f.Str("name") ?? "", f.Str("modifiedTime") ?? "", f.Str("webViewLink") ?? ""))];
        var name = said.Trim(); if (name.Length == 0) return [];
        var found = await Ask(Quoted(name)); var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return found.Count > 0 || words.Length < 2 ? found : await Ask(string.Join(" and ", words.Take(6).Select(Quoted)));
    }
    /// <summary>The one meant: the only match, or the only one with exactly that name. Otherwise null, and the owner is asked.</summary>
    public static DriveFile? Sure(IReadOnlyList<DriveFile> found, string said)
    {
        if (found.Count == 1) return found[0];
        var exact = found.Where(f => Memory.Norm(f.Name) == Memory.Norm(said) || Memory.Norm(Path.GetFileNameWithoutExtension(f.Name)) == Memory.Norm(said)).ToList(); return exact.Count == 1 ? exact[0] : null;
    }
    /// <summary>Only Google's own pages are opened, whatever an answer says.</summary>
    public static bool Trusted(string link) => Uri.TryCreate(link, UriKind.Absolute, out var u) && u.Scheme == "https" && (u.Host == "google.com" || u.Host.EndsWith(".google.com", StringComparison.Ordinal));
    public Task<JsonElement> Upload(string file, CancellationToken c) => g.Upload(Id, file, c);

    public IEnumerable<Tool> Tools()
    {
        yield return new("drive_search", "Find files in the owner's Google Drive by name. To open one use drive_open.", new { type = "object", properties = new { name = new { type = "string" } }, required = new[] { "name" } }, async (a, c) =>
        {
            if (Missing() is { } m) return "Drive isn't connected. " + m;
            return string.Join("\n", (await Search(a.Str("name") ?? "", c)).Select(f => $"{f.Name} | {f.Modified} | {f.Link}")) is { Length: > 0 } s ? s : "No file has that name.";
        });
    }
}

/// <summary>Keeps one spreadsheet of its own with the sponsorship record. The permission covers only files ATLAS created.</summary>
public sealed class Sheets(Kernel k, GoogleAccount g) : Connector(k)
{
    public override string Id => "sheets"; public override string Name => "Google Sheets"; public override TimeSpan Every => TimeSpan.FromHours(1);
    public override (string, string)[] Abilities => [("keep a sponsorship sheet that ATLAS created; no other sheet is visible to it", "drive.file")];
    public override string? Missing() => g.Missing(GoogleAccount.OwnFiles) ?? (K.Settings.Flag("sheets.sponsorships") ? null : "Off. Turn on “sheets.sponsorships” to keep a sponsorship sheet.");
    public override async Task<string> Sync(CancellationToken c)
    {
        var id = K.Settings.Get("sheets.id", "");
        if (id.Length == 0)
        {
            var made = await g.Call(Id, Name, HttpMethod.Post, "sheets.googleapis.com", "/v4/spreadsheets", new { properties = new { title = "ATLAS sponsorships" }, sheets = new[] { new { properties = new { title = "Sponsorships" } } } }, c);
            id = made.Str("spreadsheetId") ?? throw new InvalidDataException("No sheet was created."); K.Settings.Set("sheets.id", id, Origin.Owner);
        }
        var deals = K.Work.Deals(false); var rows = new List<object?[]> { new object?[] { "Brand", "Status", "Confirmed", "Deliverables", "Deadline", "Amount", "Currency", "Updated" } };
        foreach (var d in deals) rows.Add([K.Memory.ById(d.Brand)?.Name ?? "", d.Status, d.Certainty == Certainty.Confirmed ? "yes" : "no", string.Join("; ", d.Deliverables), d.Deadline?.LocalDateTime.ToString("yyyy-MM-dd") ?? "", d.Amount, d.Currency ?? "", d.Updated.LocalDateTime.ToString("yyyy-MM-dd HH:mm")]);
        // RAW keeps text from a stranger's mail as text; it can never become a formula.
        await g.Call(Id, Name, HttpMethod.Put, "sheets.googleapis.com", $"/v4/spreadsheets/{Uri.EscapeDataString(id)}/values/Sponsorships!A1?valueInputOption=RAW", new { range = "Sponsorships!A1", majorDimension = "ROWS", values = rows }, c);
        return $"{deals.Count} sponsorships written.";
    }
}

public sealed class YouTube(Kernel k, GoogleAccount g) : Connector(k), IGivesTools
{
    string _now = "";
    public override string Id => "youtube"; public override string Name => "YouTube"; public override TimeSpan Every => TimeSpan.FromHours(3);
    public override string? Missing() => g.Missing(GoogleAccount.Tube);
    public override (string, string)[] Abilities => [("read your channel's public counts and recent uploads", "youtube.readonly")];
    Task<JsonElement> Get(string p, CancellationToken c) => g.Call(Id, Name, HttpMethod.Get, "www.googleapis.com", "/youtube/v3/" + p, null, c);
    public override async Task<string> Sync(CancellationToken c)
    {
        var d = await Get("channels?part=snippet,statistics,contentDetails&mine=true", c); if (!d.TryGetProperty("items", out var it) || it.GetArrayLength() == 0) return "This Google account has no channel.";
        var ch = it[0]; var name = ch.GetProperty("snippet").Str("title") ?? "channel"; var st = ch.GetProperty("statistics"); var up = ch.GetProperty("contentDetails").GetProperty("relatedPlaylists").Str("uploads") ?? "";
        var list = await Get($"playlistItems?part=contentDetails&maxResults=12&playlistId={Uri.EscapeDataString(up)}", c); var ids = list.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("contentDetails").Str("videoId")!).ToList();
        var v = ids.Count == 0 ? [] : (await Get("videos?part=snippet,statistics,status&id=" + string.Join(',', ids), c)).GetProperty("items").EnumerateArray().Select(x => (Title: x.GetProperty("snippet").Str("title")!, At: DateTimeOffset.Parse(x.GetProperty("snippet").Str("publishedAt")!), Views: long.Parse(x.GetProperty("statistics").Str("viewCount") ?? "0"), Public: x.TryGetProperty("status", out var s) && s.Str("privacyStatus") == "public")).OrderByDescending(x => x.At).ToList();
        var gaps = v.Zip(v.Skip(1), (a, b) => (a.At - b.At).TotalDays).Order().ToList(); var pace = gaps.Count >= 3 ? gaps[gaps.Count / 2] : (double?)null; var e = K.Memory.Entity("channel", name);
        K.Memory.Learn(e.Id, "subscribers", st.Str("subscriberCount") ?? "hidden", Certainty.Confirmed, 1, Origin.External, "youtube", K.Clock.Now.AddDays(7));
        if (pace is { } p) K.Memory.Learn(e.Id, "upload rhythm", $"one video every {p:0.#} days", Certainty.Confirmed, .9, Origin.External, "youtube", K.Clock.Now.AddDays(30));
        // Seeing the video live is the proof that it was published.
        foreach (var t in K.Work.All().Where(t => t.Stage == "scheduled" && t.Project != null)) if (v.Any(x => x.Public && Memory.Norm(x.Title) == Memory.Norm(K.Memory.ById(t.Project)!.Name))) K.Work.Set(t.Id, Status.Done);
        _now = $"{name}: {st.Str("subscriberCount")} subscribers, {st.Str("viewCount")} views in total, {st.Str("videoCount")} videos.\n" + string.Join("\n", v.Select(x => $"{x.At.LocalDateTime:d MMM} | {x.Views:N0} views | {x.Title}"));
        return $"{name}: {v.Count} recent videos{(pace is { } q ? $", about one every {q:0.#} days" : "")}.";
    }
    public IEnumerable<Tool> Tools() { yield return new("channel_read", "The owner's YouTube channel counts and recent videos.", new { type = "object", properties = new { } }, (_, _) => Task.FromResult(Missing() is { } m ? "YouTube isn't connected. " + m : _now.Length > 0 ? _now : "Not synced yet.")); }
}

public sealed class GitHub(Kernel k, string? test = null) : Connector(k), IGivesTools
{
    string _now = "";
    public override string Id => "github"; public override string Name => "GitHub";
    public override (string, string)[] Abilities => [("see issues and pull requests assigned to you", "fine-grained token, read-only")];
    public override string? Missing() => K.Secrets.Has("github") ? null : "Needs a read-only GitHub token.";
    Task<JsonElement> Get(string p, CancellationToken c) { K.Usage.Add(Id); return Api.Call(Name, HttpMethod.Get, (test ?? "https://api.github.com") + p, K.Secrets.Get("github"), null, c); }
    public override async Task<string> Sync(CancellationToken c)
    {
        var me = (await Get("/user", c)).Str("login"); var issues = await Get("/issues?filter=assigned&state=open&per_page=30", c);
        _now = $"Signed in as {me}.\n" + string.Join("\n", issues.EnumerateArray().Select(i => $"{(i.TryGetProperty("pull_request", out _) ? "pull request" : "issue")} | {i.Str("title")} | {i.Str("html_url")}")); return $"{issues.GetArrayLength()} open items assigned to {me}.";
    }
    public IEnumerable<Tool> Tools() { yield return new("github_mine", "Open GitHub issues and pull requests assigned to the owner.", new { type = "object", properties = new { } }, (_, _) => Task.FromResult(Missing() is { } m ? "GitHub isn't connected. " + m : _now.Length > 0 ? _now : "Not synced yet.")); }
}
