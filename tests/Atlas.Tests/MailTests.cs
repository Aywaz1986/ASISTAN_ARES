using System.Text;
using System.Text.Json;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Service;

namespace Atlas.Tests;

/// <summary>Slice 7.2: reading and sending mail, and changing the calendar, always after a yes.</summary>
public sealed class MailTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "atlas-mail-" + Guid.NewGuid().ToString("n")); readonly FakeClock _clock; readonly FakeGoogle g = new(); readonly Kernel k; readonly Connectors n;
    public MailTests()
    {
        var d = new DateTime(2026, 12, 18, 15, 10, 0); _clock = new(new(d, TimeZoneInfo.Local.GetUtcOffset(d))); k = new(_dir, _clock, _ => [new Scripted("local")]); n = k.Connectors = new(k, g.Url, g.Url);
    }
    public void Dispose() { k.Dispose(); g.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    void SignedIn() { k.Secrets.Set("google.client", "cid"); k.Secrets.Set("google.refresh", "rt"); k.Secrets.Set("google.scopes", g.Scopes + " " + GoogleAccount.Compose); }
    Task<Reply> Ask(string t) => k.Assistant.Ask(t, "cli", false);
    DateTimeOffset At(int day, int hour, int minute = 0) { var d = new DateTime(2026, 12, day, hour, minute, 0); return new(d, TimeZoneInfo.Local.GetUtcOffset(d)); }
    object Event(string id, string title, DateTimeOffset at, params string[] guests) => new { id, summary = title, start = new { dateTime = at.ToString("o") }, end = new { dateTime = at.AddHours(1).ToString("o") }, attendees = guests.Select(x => new { email = x }).ToArray() };
    int Writes => g.Got.Count(x => x.Path.Contains("/calendars/") && x.Method != "GET");

    [Theory]
    [InlineData("maillerime bak", "mail.list")]
    [InlineData("yeni maillerim var mı", "mail.list")]
    [InlineData("Ayşe'den gelen mailleri göster", "mail.find")]
    [InlineData("fatura ile ilgili mailleri bul", "mail.find")]
    [InlineData("bugün takvimde ne var", "calendar.list")]
    [InlineData("yarınki toplantılarım neler", "calendar.list")]
    [InlineData("takvime yarın saat 15'te diş hekimi ekle", "calendar.add")]
    [InlineData("diş hekimi randevusunu yarın saat 16'ya al", "calendar.move")]
    [InlineData("diş hekimi randevusunu iptal et", "calendar.delete")]
    [InlineData("ikincisini oku", "refer")]
    public void Commands_are_understood(string said, string intent) => Assert.Equal(intent, Router.Read(said)!.Name);

    [Fact] public void A_message_keeps_its_own_words_however_long()
    {
        var body = "Merhaba, yarın saat 3'te buluşalım ve raporu konuşalım. " + new string('a', 300) + ".";
        var i = Router.Letter("ali@ornek.com adresine mail gönder, konu Yarınki toplantı, mesaj: " + body)!;
        Assert.Equal("mail.send", i.Name); Assert.Equal("ali@ornek.com", i["to"]); Assert.Equal("Yarınki toplantı", i["subject"]); Assert.Equal(body, i["body"]);
        Assert.Equal("mail.draft", Router.Letter("ali@ornek.com adresine mail taslağı hazırla: Selam")!.Name);
        Assert.Null(Router.Letter("maillerime bak"));
    }

    [Theory]
    [InlineData("ali@ornek.com", 1)] [InlineData("ali@ornek.com, veli@ornek.com", 2)]
    public void Addresses_are_taken_whole(string said, int count) => Assert.Equal(count, Gmail.Addresses(said)!.Length);

    [Theory]
    [InlineData("ali")] [InlineData("ali@ornek.com\r\nBcc: x@y.com x")] [InlineData("<ali@ornek.com>")]
    public void Anything_else_is_not_an_address(string said) => Assert.Null(Gmail.Addresses(said));

    [Fact] public async Task A_message_leaves_only_after_a_yes_and_the_card_shows_all_of_it()
    {
        SignedIn(); var body = "Birinci satır.\nİkinci satır: görüşmek üzere.";
        var r = await Ask("ali@ornek.com adresine mail gönder, konu Selam, mesaj: " + body); Assert.NotNull(r.Approval); Assert.True(r.Private); Assert.Equal(0, g.Count("/messages/send"));
        var card = r.Scene!.Parts.OfType<Ask>().Single().Detail!;
        Assert.Contains("Kimden: me@example.com", card); Assert.Contains("Kime: ali@ornek.com", card); Assert.Contains("Konu: Selam", card); Assert.Contains(body, card);
        var done = await k.Assistant.Decide(r.Approval!, true); Assert.Contains("Gönderildi", done.Text);
        var raw = Json.Read<JsonElement>(g.Got.Single(x => x.Path.EndsWith("/messages/send")).Body).Str("raw")!.Replace('-', '+').Replace('_', '/');
        var mail = Encoding.UTF8.GetString(Convert.FromBase64String(raw.PadRight((raw.Length + 3) / 4 * 4, '=')));
        Assert.StartsWith("To: ali@ornek.com\r\n", mail); Assert.Equal(body, Encoding.UTF8.GetString(Convert.FromBase64String(mail.Split("\r\n\r\n")[1])));
    }

    [Fact] public async Task A_no_sends_nothing_and_a_draft_does_not_send()
    {
        SignedIn(); await k.Assistant.Decide((await Ask("ali@ornek.com adresine mail gönder: Selam")).Approval!, false); Assert.Equal(0, g.Count("/messages/send"));
        var r = await Ask("ali@ornek.com adresine mail taslağı hazırla: Selam"); Assert.Null(r.Approval); Assert.Equal(1, g.Count("/drafts")); Assert.Equal(0, g.Count("/messages/send"));
    }

    [Fact] public async Task What_cannot_be_shown_whole_is_not_sent()
    {
        SignedIn(); var r = await Ask("ali@ornek.com adresine mail gönder: " + new string('a', 1000)); Assert.Null(r.Approval); Assert.False(r.Ok); Assert.Equal(0, g.Count("/messages/send"));
    }

    [Fact] public async Task Long_addresses_never_push_the_text_off_the_card()
    {
        SignedIn(); var to = string.Join(", ", Enumerable.Range(0, 5).Select(i => new string('a', 90) + i + "@ornek.com"));
        var r = await Ask(to + " adresine mail gönder: " + new string('b', 890)); Assert.Null(r.Approval); Assert.Equal(0, g.Count("/messages/send"));
    }

    [Fact] public void Sending_and_calendar_changes_can_never_be_allowed_for_good()
    {
        foreach (var c in new[] { "mail.send", "calendar.write" })
        {
            Assert.Throws<ArgumentException>(() => k.Guardian.SetGrant(c, "*", "always", Origin.Owner));
            Assert.Equal(Verdict.Ask, k.Guardian.Evaluate(new(c, new { a = 1 }, Origin.Owner, "t", "t")).Verdict);
        }
    }

    [Fact] public async Task Mail_and_calendar_are_kept_from_the_online_AI()
    {
        SignedIn(); k.Settings.Set("mind.cloud", "true", Origin.Owner); g.Mail["a"] = FakeGoogle.Letter("Ayşe <ayse@ornek.com>", "Gizli konu", "Metin", _clock.Now);
        var r = await Ask("maillerime bak"); Assert.True(r.Private);
        await Ask("ali@ornek.com adresine mail gönder: çok gizli cümle");
        Assert.DoesNotContain(k.Db.Query("SELECT text FROM turns", null, x => x.Str("text")), x => x.Contains("çok gizli") || x.Contains("Gizli konu"));
        foreach (var t in new[] { "mail_search", "mail_read", "mail_send", "calendar_read", "calendar_add", "calendar_move", "calendar_delete" }) Assert.True(Tools.Kept(t), t);
    }

    [Fact] public async Task A_listed_message_can_be_read()
    {
        SignedIn(); g.Mail["a"] = FakeGoogle.Letter("Ayşe <ayse@ornek.com>", "Rapor", "Rapor ektedir.", _clock.Now);
        await Ask("maillerime bak"); var r = await Ask("ilkini oku"); Assert.True(r.Private); Assert.Contains("Rapor ektedir.", r.Scene!.Parts.OfType<Notice>().Single().Text);
    }

    [Fact] public async Task Mail_is_not_read_on_its_own_unless_switched_on()
    {
        SignedIn(); g.Mail["a"] = FakeGoogle.Letter("x@y.com", "Sponsorship", "Sponsorship", _clock.Now); await n.SyncAll(true); Assert.Equal("connected", n.State("gmail")); Assert.Equal(0, g.Count("/messages"));
    }

    [Fact] public async Task An_event_is_added_only_after_a_yes()
    {
        SignedIn(); var r = await Ask("takvime yarın saat 15'te diş hekimi ekle"); Assert.NotNull(r.Approval); Assert.Equal(0, Writes);
        Assert.Contains("diş hekimi", r.Scene!.Parts.OfType<Ask>().Single().Detail);
        await k.Assistant.Decide(r.Approval!, true);
        var sent = Json.Read<JsonElement>(g.Got.Single(x => x.Method == "POST" && x.Path.Contains("/calendars/")).Body);
        Assert.Equal("diş hekimi", sent.Str("summary")); Assert.Equal(At(19, 15), DateTimeOffset.Parse(sent.GetProperty("start").Str("dateTime")!));
    }

    [Fact] public async Task A_time_given_without_a_day_keeps_the_events_day()
    {
        SignedIn(); g.Events = new { items = new[] { Event("e1", "Diş hekimi", At(22, 10)) } };
        var r = await Ask("diş hekimi randevusunu saat 16'ya al"); await k.Assistant.Decide(r.Approval!, true);
        var sent = Json.Read<JsonElement>(g.Got.Single(x => x.Method == "PATCH").Body); Assert.Equal(At(22, 16), DateTimeOffset.Parse(sent.GetProperty("start").Str("dateTime")!));
    }

    [Fact] public async Task Several_matches_are_asked_about_and_guests_are_told()
    {
        SignedIn(); g.Events = new { items = new[] { Event("e1", "Proje toplantısı", At(21, 10)), Event("e2", "Bütçe toplantısı", At(22, 10), "veli@ornek.com") } };
        var r = await Ask("toplantı etkinliğini sil"); Assert.Null(r.Approval); Assert.Equal(0, Writes);
        var one = await Ask("ikincisini seç"); Assert.NotNull(one.Approval); Assert.Contains("veli@ornek.com", one.Scene!.Parts.OfType<Ask>().Single().Detail);
        await k.Assistant.Decide(one.Approval!, true); var sent = g.Got.Single(x => x.Method == "DELETE"); Assert.Contains("/events/e2", sent.Path); Assert.Contains("sendUpdates=all", sent.Path);
    }

    [Fact] public async Task Guests_who_cannot_all_be_shown_are_not_written_to()
    {
        SignedIn(); g.Events = new { items = new[] { Event("e1", "Büyük toplantı", At(22, 10), [.. Enumerable.Range(0, 80).Select(i => $"davetli{i}@ornek.com")]) } };
        var r = await Ask("büyük toplantı etkinliğini sil"); Assert.Null(r.Approval); Assert.Equal(0, Writes);
    }

    [Fact] public async Task An_event_that_changed_after_the_question_is_left_alone()
    {
        SignedIn(); g.Events = new { items = new[] { Event("e1", "Diş hekimi", At(22, 10)) } };
        var r = await Ask("diş hekimi randevusunu sil"); g.Events = new { items = new[] { Event("e1", "Diş hekimi", At(23, 10)) } };
        await k.Assistant.Decide(r.Approval!, true); Assert.Equal(0, Writes);
    }
}
