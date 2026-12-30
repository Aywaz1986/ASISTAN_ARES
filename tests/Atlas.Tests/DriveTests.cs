using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Service;

namespace Atlas.Tests;

/// <summary>Slice 7.1: signing in for Drive, finding files by Turkish commands, and uploading only after a yes.</summary>
public sealed class DriveTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "atlas-drv-" + Guid.NewGuid().ToString("n")); readonly string _files; readonly FakeClock _clock; readonly FakeGoogle g = new(); readonly Kernel k; readonly Connectors n;
    public DriveTests()
    {
        var d = new DateTime(2026, 12, 18, 15, 10, 0); _clock = new(new(d, TimeZoneInfo.Local.GetUtcOffset(d))); k = new(_dir, _clock, _ => [new Scripted("local")]); n = k.Connectors = new(k, g.Url, g.Url);
        _files = Path.Combine(_dir, "my files"); Directory.CreateDirectory(_files); k.Settings.Set("files.folders", _files, Origin.Owner);
    }
    public void Dispose() { k.Dispose(); g.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    void SignedIn() { k.Secrets.Set("google.client", "cid"); k.Secrets.Set("google.refresh", "rt"); k.Secrets.Set("google.scopes", GoogleAccount.DriveMeta + " " + GoogleAccount.OwnFiles); }
    Task<Reply> Ask(string t) => k.Assistant.Ask(t, "cli", false);

    [Theory]
    [InlineData("Drive'da bütçe ara", "drive.find", "bütçe")]
    [InlineData("google drive'da yıllık rapor dosyasını bul", "drive.find", "yıllık rapor")]
    [InlineData("Drive'daki bütçe dosyasını aç", "drive.open", "bütçe")]
    [InlineData("Drive'dan sunum aç", "drive.open", "sunum")]
    [InlineData("rapor dosyasını Drive'a yükle", "drive.upload", "rapor")]
    [InlineData("izin listesi Google Drive'a yükle", "drive.upload", "izin listesi")]
    public void Drive_commands_are_understood(string said, string intent, string name)
    {
        var i = Router.Read(said)!; Assert.Equal(intent, i.Name); Assert.Equal(name, i["name"]);
    }

    [Theory]
    [InlineData("ikincisini aç", "second")] [InlineData("ilkini aç", "first")]
    public void A_number_picks_from_the_list(string said, string n) { var i = Router.Read(said)!; Assert.Equal("refer", i.Name); Assert.Equal(n, i["n"]); }

    [Fact] public async Task Sign_in_asks_for_Drive_mail_and_the_calendar()
    {
        k.Secrets.Set("google.client", "cid"); string? url = null; using var stop = new CancellationTokenSource(); var t = n.Google.SignIn(u => url = u, stop.Token);
        var scope = Uri.UnescapeDataString(System.Text.RegularExpressions.Regex.Match(url!, @"[?&]scope=([^&]+)").Groups[1].Value);
        Assert.Equal(string.Join(' ', GoogleAccount.DriveMeta, GoogleAccount.OwnFiles, GoogleAccount.Mail, GoogleAccount.Compose, GoogleAccount.Cal), scope); stop.Cancel(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => t);
    }

    [Fact] public async Task Finding_lists_the_files_and_keeps_the_names_from_the_online_AI()
    {
        SignedIn(); k.Settings.Set("mind.cloud", "true", Origin.Owner); g.Files = ["Bütçe 2026", "Bütçe 2027"];
        var r = await Ask("Drive'da bütçe ara"); Assert.True(r.Private); Assert.StartsWith("Drive'ınızda 2 dosya uyuyor", r.Text);
        Assert.DoesNotContain(k.Db.Query("SELECT text FROM turns WHERE who='atlas'", null, x => x.Str("text")), x => x.Contains("uyuyor"));
        Assert.True(Tools.Kept("drive_search") && Tools.Kept("drive_open") && Tools.Kept("drive_upload"));
    }

    [Fact] public async Task Without_sign_in_it_says_what_is_missing() => Assert.StartsWith("Drive bağlı değil.", (await Ask("Drive'da bütçe ara")).Text);

    [Fact] public void Only_an_exact_or_single_match_is_opened()
    {
        DriveFile F(string name) => new(name, "", "https://docs.google.com/x");
        Assert.Equal("Bütçe", Drive.Sure([F("Bütçe"), F("Bütçe 2027")], "bütçe")!.Name); Assert.Null(Drive.Sure([F("Bütçe 2026"), F("Bütçe 2027")], "bütçe"));
    }

    [Theory]
    [InlineData("https://docs.google.com/x", true)] [InlineData("https://drive.google.com/file/d/1", true)] [InlineData("http://docs.google.com/x", false)]
    [InlineData("https://google.com.evil.example/x", false)] [InlineData("https://evilgoogle.com/x", false)]
    public void Only_Google_addresses_are_opened(string link, bool ok) => Assert.Equal(ok, Drive.Trusted(link));

    [Fact] public async Task A_file_leaves_only_after_a_yes()
    {
        SignedIn(); File.WriteAllText(Path.Combine(_files, "rapor.txt"), "merhaba");
        var r = await Ask("rapor dosyasını Drive'a yükle"); Assert.NotNull(r.Approval); Assert.Equal(0, g.Count("/upload/"));
        var done = await k.Assistant.Decide(r.Approval!, true); Assert.Contains("yüklendi", done.Text);
        Assert.Contains("rapor.txt", g.Got.First(x => x.Path.StartsWith("/upload/drive")).Body); Assert.Equal("merhaba", g.Got.Single(x => x.Path == "/upload/session").Body);
    }

    [Fact] public async Task A_no_sends_nothing_and_a_changed_file_is_not_sent()
    {
        SignedIn(); var f = Path.Combine(_files, "rapor.txt"); File.WriteAllText(f, "merhaba");
        await k.Assistant.Decide((await Ask("rapor dosyasını Drive'a yükle")).Approval!, false); Assert.Equal(0, g.Count("/upload/"));
        var r = await Ask("rapor dosyasını Drive'a yükle"); File.WriteAllText(f, "bambaşka bir içerik"); await k.Assistant.Decide(r.Approval!, true); Assert.Equal(0, g.Count("/upload/"));
    }

    [Fact] public void Uploading_can_never_be_allowed_for_good()
    {
        Assert.Throws<ArgumentException>(() => k.Guardian.SetGrant("drive.upload", "*", "always", Origin.Owner));
        Assert.Equal(Verdict.Ask, k.Guardian.Evaluate(new("drive.upload", new { file = "a" }, Origin.Owner, "t", "t")).Verdict);
    }
}
