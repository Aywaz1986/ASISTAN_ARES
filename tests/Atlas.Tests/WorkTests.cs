using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Service;

namespace Atlas.Tests;

/// <summary>Stands in for classic Outlook. It proves ATLAS's side only; the COM side can't run without Outlook.</summary>
sealed class FakeOutlook : IOutlook
{
    public bool Installed { get; set; } = true;
    public bool Running { get; set; } = true;
    public List<WorkMail> Inbox = []; public List<WorkEvent> Calendar = [];
    public readonly List<(bool Send, string[] To, string Subject, string Body, string? Reply)> Posted = []; public readonly List<string> Changed = [];
    public Task<List<WorkAccount>> Accounts() => Task.FromResult(new List<WorkAccount> { new("murat@sirket.example", "Şirket") });
    public Task<List<WorkMail>> Mail(string account, string? words, bool unread, int most) => Task.FromResult(Inbox.Take(most).ToList());
    public Task<WorkMail> Read(string account, string id) => Task.FromResult(Inbox.First(m => m.Id == id));
    public Task<string[]> ReplyTo(string account, string id) => Task.FromResult(new[] { "Ayşe <ayse@sirket.example>" });
    public Task Post(string account, bool send, string[] to, string subject, string body, string? reply) { Posted.Add((send, to, subject, body, reply)); return Task.CompletedTask; }
    public Task Delete(string account, string id) { Changed.Add("delete-mail " + id); return Task.CompletedTask; }
    public Task<List<WorkEvent>> Between(string account, DateTimeOffset from, DateTimeOffset to) => Task.FromResult(Calendar.Where(e => e.At < to && e.End > from).ToList());
    public Task Add(string account, string title, DateTimeOffset at, DateTimeOffset end, bool allDay, string[] guests) { Changed.Add($"add {title} {at:HH:mm}"); return Task.CompletedTask; }
    public Task<bool> Move(string account, WorkEvent e, DateTimeOffset at) { if (!Calendar.Contains(e)) return Task.FromResult(false); Changed.Add($"move {e.Id} {at:dd HH:mm}"); return Task.FromResult(true); }
    public Task<bool> Remove(string account, WorkEvent e) { if (!Calendar.Contains(e)) return Task.FromResult(false); Changed.Add("remove " + e.Id); return Task.FromResult(true); }
}

/// <summary>Slice 7.3: the company account through classic Outlook.</summary>
public sealed class WorkTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "atlas-work-" + Guid.NewGuid().ToString("n")); readonly FakeClock _clock; readonly FakeOutlook o = new(); readonly Kernel k; readonly Connectors n; readonly Scripted _cloud = new("gemini", false);
    public WorkTests()
    {
        var d = new DateTime(2026, 12, 18, 9, 0, 0); _clock = new(new(d, TimeZoneInfo.Local.GetUtcOffset(d))); k = new(_dir, _clock, _ => [_cloud]); n = k.Connectors = new(k, "http://127.0.0.1:1", "http://127.0.0.1:1", o);
        k.Settings.Set("work.account", "murat@sirket.example", Origin.Owner);
    }
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    Task<Reply> Ask(string t) => k.Assistant.Ask(t, "cli", false);
    DateTimeOffset At(int day, int hour) { var d = new DateTime(2026, 12, day, hour, 0, 0); return new(d, TimeZoneInfo.Local.GetUtcOffset(d)); }
    WorkEvent Event(string id, string title, int day, int hour, bool organizer = true) => new(id, title, At(day, hour), At(day, hour + 1), false, false, organizer, []);

    [Theory]
    [InlineData("iş maillerime bak", "work.mail.list")]
    [InlineData("yeni şirket maillerim var mı", "work.mail.list")]
    [InlineData("Ayşe'den gelen iş maillerini göster", "work.mail.find")]
    [InlineData("iş maillerinde bütçe ara", "work.mail.find")]
    [InlineData("bu iş mailini sil", "work.mail.delete")]
    [InlineData("bugün iş takvimimde ne var", "work.cal.list")]
    [InlineData("iş takvimine yarın saat 15'te bütçe görüşmesi ekle", "work.cal.add")]
    [InlineData("bütçe iş toplantısını sil", "work.cal.delete")]
    [InlineData("bütçe iş toplantısını yarın saat 16'ya al", "work.cal.move")]
    [InlineData("maillerime bak", "mail.list")]
    [InlineData("takvime yarın saat 15'te diş hekimi ekle", "calendar.add")]
    public void The_company_account_is_named(string said, string intent) => Assert.Equal(intent, Router.Read(said)!.Name);

    [Theory]
    [InlineData("ali@ornek.com adresine iş maili gönder: Selam", "work.send")]
    [InlineData("ali@ornek.com adresine şirketten mail gönder: Selam", "work.send")]
    [InlineData("ali@ornek.com adresine iş mail taslağı hazırla: Selam", "work.draft")]
    [InlineData("ali@ornek.com adresine mail gönder: Selam", "mail.send")]
    [InlineData("bu iş mailine cevap yaz: Tamamdır.", "work.reply")]
    public void Messages_go_to_the_account_named(string said, string intent) => Assert.Equal(intent, Router.Letter(said)!.Name);

    [Fact] public async Task A_company_message_is_sent_only_after_a_yes_on_screen()
    {
        var r = await Ask("ali@ornek.com adresine iş maili gönder, konu Gizli proje, mesaj: Teklif yarın."); Assert.NotNull(r.Approval); Assert.True(r.Company); Assert.Empty(o.Posted);
        var card = r.Scene!.Parts.OfType<Ask>().Single(); Assert.Contains("Kimden: murat@sirket.example", card.Detail); Assert.Contains("Teklif yarın.", card.Detail); Assert.DoesNotContain("Gizli proje", card.Text);
        await k.Assistant.Decide(r.Approval!, true); var sent = Assert.Single(o.Posted); Assert.True(sent.Send); Assert.Equal("Teklif yarın.", sent.Body);
    }

    [Fact] public async Task Nothing_of_the_company_is_written_down_or_given_to_an_AI()
    {
        k.Settings.Set("mind.cloud", "true", Origin.Owner); k.Settings.Set("cloud.private", "true", Origin.Owner); // even when private things are allowed
        o.Inbox.Add(new("m1", "Ayşe", "zamlistesi", _clock.Now, "maaslar ektedir.", true));
        await Ask("iş maillerime bak"); await Ask("ilkini oku"); var r = await Ask("bu iş mailine cevap yaz: rakamlar tamam."); await k.Assistant.Decide(r.Approval!, true);
        var kept = string.Join("\n", new[] { "SELECT text FROM turns", "SELECT payload FROM events", "SELECT * FROM approvals" }.SelectMany(q => k.Db.Query(q, null, x => q.Contains("turns") ? x.Str("text") : q.Contains("events") ? x.Str("payload") : x.Str("args") + x.Str("summary"))));
        foreach (var secret in new[] { "zamlistesi", "maaslar", "rakamlar", "ayse@sirket" }) Assert.DoesNotContain(secret, kept);
        Assert.Equal(0, _cloud.Calls); Assert.DoesNotContain(k.MoreTools, t => t.Name.StartsWith("work")); Assert.Equal("m1", Assert.Single(o.Posted).Reply);
    }

    [Fact] public void Company_changes_can_never_be_allowed_for_good()
    {
        foreach (var c in new[] { "work.send", "work.write", "work.delete" })
        {
            Assert.Throws<ArgumentException>(() => k.Guardian.SetGrant(c, "*", "always", Origin.Owner));
            Assert.Equal(Verdict.Ask, k.Guardian.Evaluate(new(c, new { a = 1 }, Origin.Owner, "t", "t")).Verdict);
        }
    }

    [Fact] public async Task A_mail_is_deleted_only_when_open_and_after_a_yes()
    {
        var none = await Ask("bu iş mailini sil"); Assert.Null(none.Approval);
        o.Inbox.Add(new("m1", "Ayşe", "Konu", _clock.Now, "Metin", false)); await Ask("iş maillerime bak"); await Ask("ilkini oku");
        var r = await Ask("bu iş mailini sil"); Assert.Empty(o.Changed); await k.Assistant.Decide(r.Approval!, true); Assert.Equal("delete-mail m1", Assert.Single(o.Changed));
    }

    [Fact] public async Task The_work_calendar_is_changed_after_a_yes()
    {
        o.Calendar.Add(Event("e1", "Bütçe toplantısı", 22, 10));
        var r = await Ask("bütçe iş toplantısını saat 16'ya al"); Assert.Empty(o.Changed); await k.Assistant.Decide(r.Approval!, true); Assert.Equal("move e1 22 16:00", Assert.Single(o.Changed));
    }

    [Fact] public async Task Someone_elses_meeting_is_not_moved_and_a_changed_one_is_left_alone()
    {
        o.Calendar.Add(Event("e1", "Bütçe toplantısı", 22, 10, organizer: false)); var r = await Ask("bütçe iş toplantısını saat 16'ya al"); Assert.Null(r.Approval); Assert.Empty(o.Changed);
        var gone = await Ask("bütçe iş toplantısını sil"); o.Calendar[0] = Event("e1", "Bütçe toplantısı", 23, 10, organizer: false); await k.Assistant.Decide(gone.Approval!, true); Assert.Empty(o.Changed);
    }

    [Fact] public async Task Only_busy_hours_reach_the_planner()
    {
        o.Calendar.Add(Event("e1", "Gizli görüşme", 18, 10)); o.Calendar.Add(new("e2", "Tatil", At(19, 0), At(20, 0), true, false, true, []));
        await n.SyncAll(true); Assert.Single(k.Busy); Assert.DoesNotContain("Gizli", Json.Write(n.Report()));
    }

    [Fact] public async Task A_closed_Outlook_is_said_not_started()
    {
        o.Running = false; var r = await Ask("iş maillerime bak"); Assert.Contains("Outlook kapalı", r.Text);
    }

    [Fact] public async Task No_account_chosen_means_nothing_is_touched()
    {
        k.Settings.Set("work.account", "", Origin.Owner); var r = await Ask("iş maillerime bak"); Assert.Contains("şirket hesabınızı seçin", r.Text);
    }
}
