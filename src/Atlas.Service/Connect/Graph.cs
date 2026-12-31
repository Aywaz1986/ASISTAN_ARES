using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Atlas.Core;
using Atlas.Core.Planning;
using Atlas.Core.Store;

namespace Atlas.Service;

/// <summary>
/// Sign-in to the owner's personal Microsoft account with their own app registration, in their own browser
/// (authorization code, PKCE, loopback address, no client secret). ATLAS never sees a password.
/// </summary>
public sealed class MicrosoftAccount(Kernel k, string? test = null)
{
    public const string Scopes = "offline_access User.Read Mail.ReadWrite Mail.Send Calendars.ReadWrite";
    readonly SemaphoreSlim _one = new(1); string? _token; DateTimeOffset _until;

    string Login => (test ?? "https://login.microsoftonline.com") + "/consumers/oauth2/v2.0";
    public string Root => (test ?? "https://graph.microsoft.com") + "/v1.0";
    public string Address => k.Secrets.Get("microsoft.address") ?? "";
    public string? Missing() => !k.Secrets.Has("microsoft.client") ? "Needs your Microsoft app ID. See docs/INTEGRATIONS.md." : !k.Secrets.Has("microsoft.refresh") || Address.Length == 0 ? "Needs you to sign in to Microsoft." : null;

    public async Task<string> SignIn(Action<string> open, CancellationToken c)
    {
        var id = k.Secrets.Get("microsoft.client") ?? throw new Refused("Add your Microsoft app ID first.", true);
        var verifier = B64(RandomNumberGenerator.GetBytes(48)); var state = B64(RandomNumberGenerator.GetBytes(24));
        // Microsoft only takes "localhost", which a browser may resolve to either loopback address, so both are listened on.
        using var four = new TcpListener(IPAddress.Loopback, 0); four.Start(); var port = ((IPEndPoint)four.LocalEndpoint).Port;
        using var six = new TcpListener(IPAddress.IPv6Loopback, port); var on = new List<TcpListener> { four };
        try { six.Start(); on.Add(six); } catch (SocketException) { }
        var back = $"http://localhost:{port}/";
        open($"{Login}/authorize?" + GoogleAccount.Query(new()
        {
            ["client_id"] = id, ["redirect_uri"] = back, ["response_type"] = "code", ["response_mode"] = "query", ["scope"] = Scopes, ["state"] = state, ["prompt"] = "select_account",
            ["code_challenge"] = B64(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))), ["code_challenge_method"] = "S256",
        }));
        using var t = CancellationTokenSource.CreateLinkedTokenSource(c); t.CancelAfter(TimeSpan.FromMinutes(5));
        var code = await Loopback.Code([.. on], state, "Microsoft", t.Token);
        await _one.WaitAsync(c);
        try
        {
            // Nothing is kept until both the key and whose account it is are known, so a card never names the wrong sender.
            var d = await Ask(new() { ["code"] = code, ["code_verifier"] = verifier, ["redirect_uri"] = back, ["grant_type"] = "authorization_code" }, c);
            if (d.Str("refresh_token") is not { } keep || d.Str("access_token") is not { } access) throw new Refused("Microsoft didn't allow staying signed in.", true);
            var me = await Api.Call("Microsoft", HttpMethod.Get, Root + "/me", access, null, c);
            var address = me.Str("mail") ?? me.Str("userPrincipalName") ?? throw new Refused("Microsoft didn't say whose account this is.", true);
            k.Secrets.Set("microsoft.refresh", keep); k.Secrets.Set("microsoft.address", address); Use(d);
        }
        finally { _one.Release(); }
        k.Events.Publish("secret.changed", new { name = "microsoft" }, Origin.Owner, "microsoft"); return Address;
    }

    /// <summary>Microsoft gives a new refresh token with each renewal; the newest one is kept.</summary>
    Task<JsonElement> Ask(Dictionary<string, string> f, CancellationToken c)
    {
        f["client_id"] = k.Secrets.Get("microsoft.client")!; f["scope"] = Scopes;
        return Api.Call("Microsoft", HttpMethod.Post, Login + "/token", null, new FormUrlEncodedContent(f), c);
    }
    void Use(JsonElement d) { _token = d.Str("access_token"); _until = k.Clock.Now.AddSeconds((d.Num("expires_in") ?? 3600) - 90); }

    async Task Renew(CancellationToken c)
    {
        var d = await Ask(new() { ["grant_type"] = "refresh_token", ["refresh_token"] = k.Secrets.Get("microsoft.refresh") ?? throw new Refused("Please sign in to Microsoft.", true) }, c);
        Use(d); if (d.Str("refresh_token") is { } keep) k.Secrets.Set("microsoft.refresh", keep);
    }

    /// <param name="path">A path under /v1.0, or a whole next-page address that Graph itself gave.</param>
    public async Task<JsonElement> Call(HttpMethod m, string path, object? body, CancellationToken c, string? prefer = null)
    {
        var url = path.StartsWith('/') ? Root + path : path.StartsWith(Root + "/", StringComparison.Ordinal) ? path : throw new HttpRequestException("Microsoft gave an address elsewhere.");
        await _one.WaitAsync(c); string token;
        try
        {
            if (_token == null || k.Clock.Now >= _until) await Renew(c);
            token = _token!;
        }
        finally { _one.Release(); }
        k.Usage.Add("microsoft");
        try { return await Api.Call("Microsoft", m, url, token, body, c, prefer); } catch (Refused e) when (e.SignIn) { _token = null; throw; }
    }

    /// <summary>Forgets the account on this PC. Personal accounts have no address for withdrawing the permission; the owner does that on Microsoft's page.</summary>
    public void SignOut()
    {
        // A renewal under way would write the key back, so it is waited for.
        _one.Wait(); try { k.Secrets.Remove("microsoft.refresh"); k.Secrets.Remove("microsoft.address"); _token = null; } finally { _one.Release(); }
        k.Events.Publish("secret.changed", new { name = "microsoft" }, Origin.Owner, "microsoft");
    }
    static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>The personal mailbox and calendar through Microsoft Graph, shaped like the company one so the same commands serve both.</summary>
public sealed class GraphMailbox(MicrosoftAccount m) : IMailbox
{
    const string Fields = "id,from,subject,receivedDateTime,isRead";
    static string Zone => TimeZoneInfo.Local.Id;
    static string InZone => $"outlook.timezone=\"{Zone}\"";
    static string E(string s) => Uri.EscapeDataString(s);

    /// <summary>A dropped connection is said in words, like a refusal.</summary>
    static async Task<T> Say<T>(Func<Task<T>> f)
    {
        try { return await f(); }
        catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound) { throw new Refused("That isn't in the Microsoft account any more."); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException) { Log.Info("microsoft: " + e.GetType().Name); throw new Refused("Microsoft can't be reached."); }
    }

    static string Who(JsonElement e) => e.TryGetProperty("emailAddress", out var a) ? a.Str("address") ?? "" : "";
    static string From(JsonElement e) => e.TryGetProperty("from", out var f) && f.ValueKind == JsonValueKind.Object && f.TryGetProperty("emailAddress", out var a) ? a.Str("name") is { Length: > 0 } n ? $"{n} <{a.Str("address")}>" : a.Str("address") ?? "" : "";
    static string Short(string s, int n) => s.Length <= n ? s : s[..n];
    static WorkMail Letter(JsonElement e, string text) => new(e.Str("id") ?? "", From(e), e.Str("subject") ?? "", DateTimeOffset.TryParse(e.Str("receivedDateTime"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at) ? at.ToLocalTime() : default, text, e.Bool("isRead") == false);
    static object[] To(string[] to) => [.. to.Select(x => (object)new { emailAddress = new { address = x } })];

    public Task<List<WorkMail>> Mail(string account, string? words, bool unread, int most) => Say(async () =>
    {
        // Graph takes no order or filter together with a search, and wants the ordered field first in a filter.
        var q = words is { Length: > 0 } ? $"$search={E("\"" + words.Replace("\"", "").Replace("\\", "") + "\"")}" : "$orderby=receivedDateTime%20desc" + (unread ? "&$filter=" + E("receivedDateTime ge 1900-01-01T00:00:00Z and isRead eq false") : "");
        var d = await m.Call(HttpMethod.Get, $"/me/mailFolders/inbox/messages?$top={most}&$select={Fields}&{q}", null, default);
        return d.GetProperty("value").EnumerateArray().Select(e => Letter(e, "")).ToList();
    });

    public Task<WorkMail> Read(string account, string id) => Say(async () =>
    {
        var e = await m.Call(HttpMethod.Get, $"/me/messages/{E(id)}?$select={Fields},body", null, default, "outlook.body-content-type=\"text\"");
        return Letter(e, e.TryGetProperty("body", out var b) ? Short(b.Str("content") ?? "", 4000) : "");
    });

    public Task<string[]> ReplyTo(string account, string id) => Say(async () =>
    {
        var e = await m.Call(HttpMethod.Get, $"/me/messages/{E(id)}?$select=from,replyTo", null, default);
        if (e.TryGetProperty("replyTo", out var r) && r.GetArrayLength() > 0) return r.EnumerateArray().Select(Who).ToArray();
        return e.TryGetProperty("from", out var f) && f.ValueKind == JsonValueKind.Object ? [Who(f)] : Array.Empty<string>();
    });

    public Task Post(string account, bool send, string[] to, string subject, string body, string? reply) => Say(async () =>
    {
        if (reply == null)
        {
            var message = new { subject, body = new { contentType = "Text", content = body }, toRecipients = To(to) };
            if (send) await m.Call(HttpMethod.Post, "/me/sendMail", new { message, saveToSentItems = true }, default);
            else await m.Call(HttpMethod.Post, "/me/messages", message, default);
            return true;
        }
        // Microsoft makes the answer with its own recipients and the earlier text below; the new words go above it.
        var expected = await ReplyTo(account, reply);
        var draft = await m.Call(HttpMethod.Post, $"/me/messages/{E(reply)}/createReply", new { }, default);
        var id = draft.Str("id") ?? throw new Refused("Microsoft didn't prepare the answer, so nothing was sent.");
        var got = draft.GetProperty("toRecipients").EnumerateArray().Select(Who).ToArray();
        var extra = new[] { "ccRecipients", "bccRecipients" }.Any(n => draft.TryGetProperty(n, out var x) && x.GetArrayLength() > 0);
        if (extra || !got.SequenceEqual(expected, StringComparer.OrdinalIgnoreCase)) throw new Refused("Microsoft would send the answer to someone else, so nothing was sent.");
        var old = draft.TryGetProperty("body", out var b) ? b : default;
        static string Html(string s) => "<div>" + WebUtility.HtmlEncode(s).Replace("\r", "").Replace("\n", "<br>") + "</div>";
        var mine = Html(body) + "<br>";
        var was = old.ValueKind == JsonValueKind.Object ? old.Str("content") ?? "" : "";
        if (old.ValueKind == JsonValueKind.Object && !string.Equals(old.Str("contentType"), "html", StringComparison.OrdinalIgnoreCase)) was = Html(was);
        var tag = was.IndexOf("<body", StringComparison.OrdinalIgnoreCase); var at = tag < 0 ? 0 : was.IndexOf('>', tag) + 1;
        await m.Call(HttpMethod.Patch, $"/me/messages/{E(id)}", new { body = new { contentType = "HTML", content = was.Insert(at, mine) } }, default);
        if (send) await m.Call(HttpMethod.Post, $"/me/messages/{E(id)}/send", null, default);
        return true;
    });

    public Task Delete(string account, string id) => Say(async () => await m.Call(HttpMethod.Post, $"/me/messages/{E(id)}/move", new { destinationId = "deleteditems" }, default));

    // ---------------------------------------------------------------- the calendar

    const string EventFields = "id,subject,start,end,isAllDay,showAs,isOrganizer,isCancelled,responseStatus,attendees,type";

    static DateTimeOffset At(JsonElement t)
    {
        var d = DateTime.Parse(t.Str("dateTime")!, CultureInfo.InvariantCulture, DateTimeStyles.None);
        return t.Str("timeZone") is "UTC" ? new DateTimeOffset(d, TimeSpan.Zero).ToLocalTime() : new DateTimeOffset(d, TimeZoneInfo.Local.GetUtcOffset(d));
    }

    /// <summary>Null for what isn't going to happen for the owner.</summary>
    WorkEvent? Event(JsonElement e)
    {
        if (e.Bool("isCancelled") == true || e.TryGetProperty("responseStatus", out var r) && r.ValueKind == JsonValueKind.Object && r.Str("response") == "declined") return null;
        var all = e.Bool("isAllDay") == true; var at = At(e.GetProperty("start")); var end = At(e.GetProperty("end"));
        var guests = e.TryGetProperty("attendees", out var a) ? a.EnumerateArray().Select(Who).Where(x => x.Length > 0 && !x.Equals(m.Address, StringComparison.OrdinalIgnoreCase)).ToArray() : [];
        return new(e.Str("id") ?? "", e.Str("subject") is { Length: > 0 } s ? s : "(adsız)", at, end, all, e.Str("showAs") == "free", e.Bool("isOrganizer") != false, guests);
    }

    public Task<List<WorkEvent>> Between(string account, DateTimeOffset from, DateTimeOffset to) => Say(async () =>
    {
        static string U(DateTimeOffset t) => t.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss'Z'", CultureInfo.InvariantCulture);
        var found = new List<WorkEvent>(); string? next = $"/me/calendarView?startDateTime={U(from)}&endDateTime={U(to)}&$orderby=start/dateTime&$top=100&$select={EventFields}";
        for (var page = 0; next != null && page < 5; page++)
        {
            var d = await m.Call(HttpMethod.Get, next, null, default, InZone);
            foreach (var e in d.GetProperty("value").EnumerateArray()) if (Event(e) is { } x && x.At < to && x.End > from) found.Add(x);
            next = d.Str("@odata.nextLink");
        }
        return found;
    });

    static object When(DateTimeOffset t) => new { dateTime = t.LocalDateTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), timeZone = Zone };

    public Task Add(string account, string title, DateTimeOffset at, DateTimeOffset end, bool allDay, string[] guests) => Say(async () => await m.Call(HttpMethod.Post, "/me/events",
        new { subject = title, start = When(at), end = When(end), isAllDay = allDay, attendees = guests.Select(x => new { emailAddress = new { address = x }, type = "required" }).ToArray() }, default));

    /// <summary>The event as it is now, if it is still the one that was shown; a repeating series itself is never touched.</summary>
    async Task<bool> Same(WorkEvent e)
    {
        JsonElement d;
        try { d = await m.Call(HttpMethod.Get, $"/me/events/{E(e.Id)}?$select={EventFields}", null, default, InZone); }
        catch (HttpRequestException x) when (x.StatusCode == HttpStatusCode.NotFound) { return false; }
        return d.Str("type") != "seriesMaster" && Event(d) is { } now && now.At == e.At && now.End == e.End && now.Title == e.Title && now.Guests.SequenceEqual(e.Guests);
    }

    public Task<bool> Move(string account, WorkEvent e, DateTimeOffset at) => Say(async () =>
    {
        if (!await Same(e)) return false;
        await m.Call(HttpMethod.Patch, $"/me/events/{E(e.Id)}", new { start = When(at), end = When(at + (e.End - e.At)) }, default); return true;
    });

    public Task<bool> Remove(string account, WorkEvent e) => Say(async () =>
    {
        if (!await Same(e)) return false;
        if (e.Organizer && e.Guests.Length > 0) await m.Call(HttpMethod.Post, $"/me/events/{E(e.Id)}/cancel", new { comment = "" }, default); // tells the guests it is off
        else await m.Call(HttpMethod.Delete, $"/me/events/{E(e.Id)}", null, default);
        return true;
    });
}

/// <summary>The personal Microsoft account. Only the busy hours of its calendar are kept.</summary>
public sealed class PersonalMicrosoft(Kernel k, MicrosoftAccount account) : Connector(k)
{
    public IMailbox Client { get; } = new GraphMailbox(account);
    public string Account => account.Address;
    public override string Id => "microsoft"; public override string Name => "Microsoft"; public override TimeSpan Every => TimeSpan.FromMinutes(10);
    public override string? Missing() { var m = account.Missing(); if (m != null) K.PersonalBusy = []; return m; }
    public override (string, string)[] Abilities => [("personal mail and calendar; every send and change is asked about", "Mail.ReadWrite, Mail.Send, Calendars.ReadWrite")];
    public override async Task<string> Sync(CancellationToken c)
    {
        var from = new DateTimeOffset(K.Clock.Now.LocalDateTime.Date);
        var found = await Client.Between(Account, from, from.AddDays(28));
        K.PersonalBusy = [.. found.Where(e => !e.AllDay && !e.Free).Select(e => new Span(e.At, e.End))];
        return "Connected; only the busy hours are used for planning.";
    }
}
