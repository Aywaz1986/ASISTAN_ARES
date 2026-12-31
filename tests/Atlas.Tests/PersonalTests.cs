using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Service;

namespace Atlas.Tests;

/// <summary>Stands in for Microsoft's sign-in and Graph on this PC. It proves ATLAS's side only.</summary>
sealed class FakeGraph : IDisposable
{
    readonly HttpListener _l = new(); public readonly string Url;
    public readonly List<(string Method, string Path, string Body, string? Prefer)> Got = [];
    public List<Dictionary<string, object>> Events = []; public List<object> Mail = []; public object[] DraftTo = [Address("ayse@ornek.com")]; public int Renewals; public bool Expired, NoName;
    public static object Address(string a, string? name = null) => new { emailAddress = new { address = a, name } };
    public static object Letter(string id, string from, string subject, string text) => new Dictionary<string, object> { ["id"] = id, ["from"] = Address(from, "Ayşe"), ["subject"] = subject, ["receivedDateTime"] = "2026-12-18T08:00:00Z", ["isRead"] = false, ["body"] = new { contentType = "text", content = text } };
    public FakeGraph() { var p = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); p.Start(); var port = ((IPEndPoint)p.LocalEndpoint).Port; p.Stop(); Url = $"http://localhost:{port}"; _l.Prefixes.Add(Url + "/"); _l.Start(); _ = Task.Run(Run); }
    public int Count(string method, string path) { lock (Got) return Got.Count(g => g.Method == method && g.Path.Split('?')[0].EndsWith(path)); }
    async Task Run()
    {
        while (_l.IsListening)
        {
            HttpListenerContext c; try { c = await _l.GetContextAsync(); } catch { return; }
            var body = await new StreamReader(c.Request.InputStream, Encoding.UTF8).ReadToEndAsync(); var method = c.Request.HttpMethod; var path = c.Request.Url!.AbsolutePath;
            lock (Got) Got.Add((method, c.Request.Url.PathAndQuery, body, c.Request.Headers["Prefer"]));
            object o = new { }; var code = 200;
            if (path.EndsWith("/token"))
            {
                if (Expired) { code = 400; o = new { error = "invalid_grant", error_description = "expired" }; }
                else { Renewals++; o = new { access_token = "at", expires_in = 3600, refresh_token = "rt" + Renewals }; }
            }
            else if (path == "/v1.0/me") o = NoName ? new { } : new { mail = "murat@ornek.com" };
            else if (path.EndsWith("/inbox/messages")) o = new { value = Mail };
            else if (path.EndsWith("/createReply")) o = new { id = "d1", toRecipients = DraftTo, body = new { contentType = "html", content = "<html><body><p>önceki</p></body></html>" } };
            else if (method == "GET" && Regex.Match(path, "/messages/([^/]+)$") is { Success: true } m) o = Mail.Cast<Dictionary<string, object>>().First(x => (string)x["id"] == m.Groups[1].Value);
            else if (path.EndsWith("/calendarView")) o = new { value = Events };
            else if (method == "GET" && Regex.Match(path, "/events/([^/]+)$") is { Success: true } e)
            {
                var found = Events.FirstOrDefault(x => (string)x["id"] == e.Groups[1].Value);
                if (found == null) { code = 404; o = new { error = new { code = "ErrorItemNotFound", message = "not found" } }; } else o = found;
            }
            else if (path.EndsWith("/sendMail") || path.EndsWith("/send") || path.EndsWith("/cancel")) code = 202;
            var bytes = code == 202 ? [] : Encoding.UTF8.GetBytes(Json.Write(o)); c.Response.StatusCode = code; c.Response.OutputStream.Write(bytes); c.Response.Close();
        }
    }
    public void Dispose() => _l.Close();
}

/// <summary>Slice 7.4: the personal Microsoft account through Graph.</summary>
public sealed class PersonalTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "atlas-ms-" + Guid.NewGuid().ToString("n")); readonly FakeClock _clock; readonly FakeGraph g = new(); readonly Scripted _cloud = new("cloud", false); readonly Kernel k; readonly Connectors n;
    public PersonalTests()
    {
        var d = new DateTime(2026, 12, 18, 9, 0, 0); _clock = new(new(d, TimeZoneInfo.Local.GetUtcOffset(d))); k = new(_dir, _clock, _ => [_cloud]);
        n = k.Connectors = new(k, "http://127.0.0.1:1", "http://127.0.0.1:1", new FakeOutlook { Installed = false }, g.Url);
    }
    public void Dispose() { k.Dispose(); g.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    void SignedIn() { k.Secrets.Set("microsoft.client", "app"); k.Secrets.Set("microsoft.refresh", "rt"); k.Secrets.Set("microsoft.address", "murat@ornek.com"); }
    Task<Reply> Ask(string t) => k.Assistant.Ask(t, "cli", false);
    static Dictionary<string, object> Event(string id, string title, int day, int hour, bool organizer = true, params string[] guests) => new()
    {
        ["id"] = id, ["subject"] = title, ["start"] = new { dateTime = $"2026-12-{day:00}T{hour:00}:00:00.0000000", timeZone = TimeZoneInfo.Local.Id }, ["end"] = new { dateTime = $"2026-12-{day:00}T{hour + 1:00}:00:00.0000000", timeZone = TimeZoneInfo.Local.Id },
        ["isAllDay"] = false, ["showAs"] = "busy", ["isOrganizer"] = organizer, ["type"] = "singleInstance", ["attendees"] = guests.Select(x => FakeGraph.Address(x)).ToArray(),
    };

    [Theory]
    [InlineData("şahsi maillerime bak", "ms.mail.list")]
    [InlineData("yeni hotmail maillerim var mı", "ms.mail.list")]
    [InlineData("kişisel maillerimde fatura ara", "ms.mail.find")]
    [InlineData("şahsi outlook maillerime bak", "ms.mail.list")]
    [InlineData("bu şahsi maili sil", "ms.mail.delete")]
    [InlineData("bugün şahsi takvimimde ne var", "ms.cal.list")]
    [InlineData("şahsi takvimime yarın saat 15'te diş hekimi ekle", "ms.cal.add")]
    [InlineData("yarın saat 15'te diş hekimi şahsi outlook takvimime ekle", "ms.cal.add")]
    [InlineData("diş hekimi şahsi randevusunu yarın saat 16'ya al", "ms.cal.move")]
    [InlineData("iş maillerime bak", "work.mail.list")]
    [InlineData("outlook maillerime bak", "work.mail.list")]
    [InlineData("maillerime bak", "mail.list")]
    public void The_personal_account_is_named(string said, string intent) => Assert.Equal(intent, Router.Read(said)!.Name);

    [Theory]
    [InlineData("ali@ornek.com adresine şahsi mail gönder: Selam", "ms.send")]
    [InlineData("ali@ornek.com adresine hotmailden mail gönder: Selam", "ms.send")]
    [InlineData("ali@ornek.com adresine şahsi mail taslağı hazırla: Selam", "ms.draft")]
    [InlineData("ali@ornek.com adresine iş maili gönder: Selam", "work.send")]
    [InlineData("ali@ornek.com adresine mail gönder: Selam", "mail.send")]
    [InlineData("ali@ornek.com adresine şahsi microsoft maili gönder: Selam", "ms.send")]
    [InlineData("bu şahsi maile cevap yaz: Tamamdır.", "ms.reply")]
    public void Messages_go_to_the_account_named(string said, string intent) => Assert.Equal(intent, Router.Letter(said)!.Name);

    [Fact] public async Task Signing_in_keeps_the_newest_key_and_learns_the_address()
    {
        k.Secrets.Set("microsoft.client", "app"); string? url = null; using var h = new HttpClient();
        var t = n.Microsoft.SignIn(u => url = u, default); var q = new Uri(url!).Query; string Q(string x) => Uri.UnescapeDataString(Regex.Match(q, $@"[?&]{x}=([^&]+)").Groups[1].Value);
        Assert.StartsWith("http://localhost:", Q("redirect_uri")); Assert.Equal("S256", Q("code_challenge_method")); Assert.Contains("Mail.Send", Q("scope"));
        var back = Q("redirect_uri").Replace("localhost", "127.0.0.1");
        using (var wrong = await h.GetAsync(back + "?code=x&state=nope")) Assert.Equal(HttpStatusCode.NotFound, wrong.StatusCode);
        using (await h.GetAsync(back + "?code=abc&state=" + Q("state"))) { }
        Assert.Equal("murat@ornek.com", await t); Assert.Equal("rt1", k.Secrets.Get("microsoft.refresh"));
        _clock.Advance(TimeSpan.FromHours(2)); await n.SyncAll(true); Assert.Equal("rt2", k.Secrets.Get("microsoft.refresh")); Assert.Equal("connected", n.State("microsoft"));
        n.Microsoft.SignOut(); Assert.False(k.Secrets.Has("microsoft.refresh")); Assert.Equal("", n.Microsoft.Address);
    }

    [Fact] public async Task Without_a_sign_in_nothing_is_asked_of_Microsoft()
    {
        var r = await Ask("şahsi maillerime bak"); Assert.Contains("bağlı değil", r.Text); Assert.Empty(g.Got);
    }

    [Fact] public async Task A_message_leaves_only_after_a_yes_and_the_card_shows_all_of_it()
    {
        SignedIn(); var r = await Ask("ali@ornek.com adresine şahsi mail gönder, konu Selam, mesaj: Yarın görüşelim."); Assert.NotNull(r.Approval); Assert.True(r.Private); Assert.False(r.Company); Assert.Equal(0, g.Count("POST", "/sendMail"));
        var card = r.Scene!.Parts.OfType<Ask>().Single().Detail!; Assert.Contains("Kimden: murat@ornek.com", card); Assert.Contains("Yarın görüşelim.", card);
        var done = await k.Assistant.Decide(r.Approval!, true); Assert.Contains("Gönderildi", done.Text);
        var sent = Json.Read<JsonElement>(g.Got.Single(x => x.Path.EndsWith("/sendMail")).Body).GetProperty("message");
        Assert.Equal("Yarın görüşelim.", sent.GetProperty("body").Str("content")); Assert.Equal("ali@ornek.com", sent.GetProperty("toRecipients")[0].GetProperty("emailAddress").Str("address"));
    }

    [Fact] public async Task A_no_sends_nothing_and_a_draft_does_not_send()
    {
        SignedIn(); await k.Assistant.Decide((await Ask("ali@ornek.com adresine şahsi mail gönder: Selam")).Approval!, false); Assert.Equal(0, g.Count("POST", "/sendMail"));
        var r = await Ask("ali@ornek.com adresine şahsi mail taslağı hazırla: Selam"); Assert.Null(r.Approval); Assert.Equal(1, g.Count("POST", "/me/messages")); Assert.Equal(0, g.Count("POST", "/sendMail"));
    }

    [Fact] public async Task An_answer_keeps_the_earlier_text_and_goes_only_to_those_shown()
    {
        SignedIn(); g.Mail.Add(FakeGraph.Letter("m1", "ayse@ornek.com", "Buluşma", "Cuma olur mu?"));
        await Ask("şahsi maillerime bak"); var read = await Ask("ilkini oku"); Assert.Contains("Cuma olur mu?", read.Scene!.Parts.OfType<Notice>().Single().Text);
        var r = await Ask("bu şahsi maile cevap yaz: <Olur>."); Assert.Contains("ayse@ornek.com", r.Scene!.Parts.OfType<Ask>().Single().Detail!); await k.Assistant.Decide(r.Approval!, true);
        var patched = Json.Read<JsonElement>(g.Got.Single(x => x.Method == "PATCH").Body).GetProperty("body").Str("content")!;
        Assert.Contains("&lt;Olur&gt;.", patched); Assert.True(patched.IndexOf("Olur", StringComparison.Ordinal) < patched.IndexOf("önceki", StringComparison.Ordinal)); Assert.Equal(1, g.Count("POST", "/messages/d1/send"));
    }

    [Fact] public async Task An_answer_Microsoft_would_send_elsewhere_is_not_sent()
    {
        SignedIn(); g.Mail.Add(FakeGraph.Letter("m1", "ayse@ornek.com", "Buluşma", "Metin")); g.DraftTo = [FakeGraph.Address("baska@ornek.com")];
        await Ask("şahsi maillerime bak"); await Ask("ilkini oku"); var r = await Ask("bu şahsi maile cevap yaz: Tamam."); var done = await k.Assistant.Decide(r.Approval!, true);
        Assert.Contains("hiçbir şey gönderilmedi", done.Text); Assert.Equal(0, g.Count("POST", "/messages/d1/send"));
    }

    [Fact] public async Task A_message_is_deleted_only_after_a_yes_and_goes_to_Deleted_Items()
    {
        SignedIn(); g.Mail.Add(FakeGraph.Letter("m1", "ayse@ornek.com", "Buluşma", "Metin"));
        await Ask("şahsi maillerime bak"); await Ask("ilkini oku"); var r = await Ask("bu şahsi maili sil"); Assert.NotNull(r.Approval); Assert.Equal(0, g.Count("POST", "/move"));
        await k.Assistant.Decide(r.Approval!, true); Assert.Contains("deleteditems", g.Got.Single(x => x.Path.EndsWith("/move")).Body);
    }

    [Fact] public async Task The_calendar_is_read_and_changed_after_a_yes()
    {
        SignedIn(); g.Events.Add(Event("e1", "Diş hekimi", 19, 11));
        var list = await Ask("yarınki şahsi randevularım"); Assert.Contains("1 etkinlik", list.Text);
        var add = await Ask("şahsi takvimime yarın saat 15'te spor ekle"); Assert.NotNull(add.Approval); Assert.Equal(0, g.Count("POST", "/me/events")); await k.Assistant.Decide(add.Approval!, true);
        var made = Json.Read<JsonElement>(g.Got.Single(x => x.Method == "POST" && x.Path.EndsWith("/me/events")).Body); Assert.Equal("2026-12-19T15:00:00", made.GetProperty("start").Str("dateTime"));
        var move = await Ask("diş hekimi şahsi randevusunu yarın saat 16'ya al"); await k.Assistant.Decide(move.Approval!, true);
        Assert.Contains("2026-12-19T16:00:00", g.Got.Single(x => x.Method == "PATCH").Body);
        var drop = await Ask("diş hekimi şahsi randevusunu sil"); await k.Assistant.Decide(drop.Approval!, true); Assert.Equal(1, g.Count("DELETE", "/events/e1"));
    }

    [Fact] public async Task A_meeting_of_your_own_is_cancelled_so_the_guests_hear_of_it()
    {
        SignedIn(); g.Events.Add(Event("e1", "Plan", 19, 11, true, "ali@ornek.com"));
        var r = await Ask("plan şahsi toplantısını sil"); Assert.Contains("ali@ornek.com", r.Scene!.Parts.OfType<Ask>().Single().Detail!);
        await k.Assistant.Decide(r.Approval!, true); Assert.Equal(1, g.Count("POST", "/events/e1/cancel")); Assert.Equal(0, g.Count("DELETE", "/events/e1"));
    }

    [Fact] public async Task An_event_that_changed_after_the_question_is_left_alone()
    {
        SignedIn(); g.Events.Add(Event("e1", "Diş hekimi", 19, 11));
        var r = await Ask("diş hekimi şahsi randevusunu sil"); g.Events[0] = Event("e1", "Diş hekimi", 19, 12);
        var done = await k.Assistant.Decide(r.Approval!, true); Assert.Contains("dokunmadım", done.Text); Assert.Equal(0, g.Count("DELETE", "/events/e1"));
    }

    [Fact] public async Task Only_the_busy_hours_are_kept_and_nothing_is_written_down_or_given_to_an_AI()
    {
        SignedIn(); g.Events.Add(Event("e1", "Gizli randevu", 19, 11)); g.Mail.Add(FakeGraph.Letter("m1", "ayse@ornek.com", "Gizli konu", "Gizli metin"));
        k.Settings.Set("mind.cloud", "true", Origin.Owner);
        await n.SyncAll(true); Assert.Contains(k.Busy, s => s.Start.Hour == 11);
        await Ask("şahsi maillerime bak"); await Ask("ilkini oku"); await Ask("yarınki şahsi randevularım");
        var kept = string.Join("\n", k.Db.Query("SELECT text FROM turns", null, x => x.Str("text")).Concat(k.Db.Query("SELECT payload FROM events", null, x => x.Str("payload"))));
        foreach (var secret in new[] { "Gizli konu", "Gizli metin", "Gizli randevu" }) Assert.DoesNotContain(secret, kept);
        Assert.Equal(0, _cloud.Calls); n.Microsoft.SignOut(); await n.SyncAll(true); Assert.Empty(k.PersonalBusy);
    }

    [Fact] public void Deleting_is_never_approved_by_voice()
    {
        foreach (var c in new[] { "mail.delete", "calendar.delete" }) Assert.False(Assistant.ByPhrase(c, true), c);
    }

    [Fact] public async Task A_sign_in_that_cannot_tell_whose_account_it_is_keeps_nothing()
    {
        k.Secrets.Set("microsoft.client", "app"); g.NoName = true; string? url = null; using var h = new HttpClient();
        var t = n.Microsoft.SignIn(u => url = u, default); var q = new Uri(url!).Query; string Q(string x) => Uri.UnescapeDataString(Regex.Match(q, $@"[?&]{x}=([^&]+)").Groups[1].Value);
        using (await h.GetAsync(Q("redirect_uri").Replace("localhost", "127.0.0.1") + "?code=abc&state=" + Q("state"))) { }
        await Assert.ThrowsAsync<Refused>(() => t); Assert.False(k.Secrets.Has("microsoft.refresh"));
    }

    [Fact] public void Sending_and_deleting_can_never_be_allowed_for_good()
    {
        foreach (var c in new[] { "mail.send", "mail.delete", "calendar.write", "calendar.delete" })
        {
            Assert.Throws<ArgumentException>(() => k.Guardian.SetGrant(c, "*", "always", Origin.Owner));
            Assert.Equal(Verdict.Ask, k.Guardian.Evaluate(new(c, new { a = 1 }, Origin.Owner, "t", "t")).Verdict);
        }
    }
}
