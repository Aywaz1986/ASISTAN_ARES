using Atlas.Core;
using Atlas.Core.Mind;
using Atlas.Core.Store;
using Atlas.Service;

namespace Atlas.Tests;

public sealed class DiaryTests
{
    static Diary On(Rig r) => new(r.Db, r.Settings, r.Clock);

    [Fact] public void A_record_survives_restart_and_is_found_by_its_words()
    {
        using var r = new Rig();
        On(r).Add("cli", "aylık personel raporunu hazırla", "Excel açıldı", "Hazır.", true);
        r.Restart();
        var e = Assert.Single(On(r).Search("rapor nasıl hazırlandı"));
        Assert.Equal("Excel açıldı", e.Steps);
    }

    [Fact] public void Passwords_and_long_numbers_are_not_written_down()
    {
        using var r = new Rig(); var d = On(r);
        d.Add("cli", "kart numarası 4111 1111 1111 1111 olsun", "", "Tamam.", true);
        Assert.DoesNotContain("4111", d.Recent(1)[0].Request);
    }

    [Fact] public void A_forgotten_record_does_not_come_back()
    {
        using var r = new Rig(); var d = On(r);
        var id = d.Add("cli", "bütçe tablosunu aç", "", "Açtım.", true)!.Value;
        d.Place("episode", id.ToString(), [1, 0]);
        d.Forget(id); r.Restart();
        Assert.Empty(On(r).Search("bütçe", [1f, 0f]));
        Assert.Empty(On(r).Recent(5));
    }

    [Fact] public void Meaning_finds_what_the_words_miss()
    {
        using var r = new Rig(); var d = On(r);
        var a = d.Add("cli", "maaş bordrosunu çıkar", "", "", true)!.Value;
        var b = d.Add("cli", "hava durumuna bak", "", "", true)!.Value;
        d.Place("episode", a.ToString(), [1, 0]); d.Place("episode", b.ToString(), [0, 1]);
        Assert.Equal(a, Assert.Single(d.Search("ücret pusulası", [0.9f, 0.1f])).Id);
    }

    [Fact] public void After_180_days_a_day_becomes_one_line()
    {
        using var r = new Rig(); var d = On(r);
        d.Add("cli", "eski iş", "", "", true);
        r.Clock.Now = r.Clock.Now.AddDays(Diary.KeptDays - 1); Assert.Equal(0, d.Prune());
        r.Clock.Now = r.Clock.Now.AddDays(2); Assert.Equal(1, d.Prune());
        Assert.Empty(d.Recent(5));
        Assert.Contains("eski iş", Assert.Single(d.Days()).Summary);
    }

    [Fact] public void Paused_means_nothing_is_written()
    {
        using var r = new Rig(); var d = On(r);
        r.Settings.Set("diary.on", "false", Origin.Owner);
        Assert.Null(d.Add("cli", "bir şey", "", "", true));
        Assert.Empty(d.Recent(1));
    }

    [Theory]
    [InlineData("dün ne yaptık", "diary.day")] [InlineData("geçen hafta neler yaptık", "diary.day")]
    [InlineData("nerede kalmıştık", "diary.left")] [InlineData("günlükte rapor ara", "diary.search")]
    [InlineData("aylık raporu nasıl yapmıştık", "diary.search")] [InlineData("son kaydı unut", "diary.forget")]
    [InlineData("hafıza kaydını durdur", "diary.off")] [InlineData("hafıza kaydını başlat", "diary.on")]
    [InlineData("en son neler yapmıştık", "diary.left")] [InlineData("Atlas, kaldığımız notları oku", "diary.left")]
    [InlineData("hafızana aldığın notları oku", "diary.left")] [InlineData("günlükte ara", "diary.left")]
    [InlineData("günlüğü aç", "diary.left")] [InlineData("günlük listesini aç", "diary.left")]
    public void Turkish_commands_are_understood(string words, string intent) => Assert.Equal(intent, Router.Read(words)?.Name);

    [Fact] public async Task A_request_is_written_down_and_told_back_after_a_restart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "atlas-test-" + Guid.NewGuid().ToString("n"));
        var clock = new FakeClock(new DateTimeOffset(new DateTime(2026, 12, 18, 15, 10, 0, DateTimeKind.Local)));
        using (var k = new Kernel(dir, clock, _ => [new Scripted("local")])) await k.Assistant.Ask("hafıza kaydını başlat", "cli", false);
        using (var k = new Kernel(dir, clock, _ => [new Scripted("local")]))
        {
            k.Diary.Add("cli", "aylık raporu hazırla", "Excel açıldı", "Hazır.", true);
            var reply = await k.Assistant.Ask("bugün ne yaptık", "cli", false);
            Assert.Contains("aylık raporu hazırla", reply.Text);
            // Asking about the diary is not itself an entry.
            Assert.Single(k.Diary.Recent(10));
        }
    }
}
