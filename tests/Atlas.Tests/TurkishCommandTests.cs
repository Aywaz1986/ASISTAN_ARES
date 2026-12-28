using Atlas.Core.Mind;
using Atlas.Service;
using Xunit;

namespace Atlas.Tests;

public sealed class TurkishCommandTests
{
    [Theory]
    [InlineData("sesi kıs", "volume", "dir=down")]
    [InlineData("Sesi yükselt", "volume", "dir=up")]
    [InlineData("sesi kapat", "volume", "dir=mute")]
    [InlineData("sesi 30 yap", "volume", "set=30")]
    [InlineData("videoyu durdur", "media.pause", "hold=1")]
    [InlineData("sonraki şarkı", "media.skip", "next=1")]
    [InlineData("10 saniye geri sar", "media.skip", "back=1;n=10;unit=seconds")]
    [InlineData("saat kaç", "time", "")]
    [InlineData("SAAT KAÇ?", "time", "")]
    [InlineData("hey atlas, ekran görüntüsü al", "screenshot", "")]
    [InlineData("Chrome'u aç", "app.open", "app=Chrome")]
    [InlineData("not defterini aç", "app.open", "app=not defteri")]
    [InlineData("hesap makinesi aç", "app.open", "app=hesap makinesi")]
    [InlineData("Gemini aç", "app.open", "app=Gemini")]
    [InlineData("Spotify'ı kapat", "window", "app=Spotify;op=close")]
    [InlineData("Chrome'u küçült", "window", "app=Chrome;op=minimize")]
    [InlineData("masaüstünü göster", "window", "op=show")]
    [InlineData("bilgisayarı kapat", "power", "op=shut down")]
    [InlineData("bilgisayarı yeniden başlat", "power", "op=restart")]
    [InlineData("ekranı kilitle", "power", "op=lock")]
    [InlineData("indirilenleri aç", "file.open", "folder=downloads")]
    [InlineData("bütçe raporu dosyasını bul", "file.find", "name=bütçe raporu")]
    [InlineData("YouTube'da Sezen Aksu aç", "youtube", "q=Sezen Aksu")]
    [InlineData("google'da izin yönetmeliği ara", "search", "q=izin yönetmeliği;where=google")]
    [InlineData("Gönder'e tıkla", "click", "label=Gönder")]
    [InlineData("hava nasıl", "weather", "")]
    [InlineData("İzmir'de hava nasıl", "weather", "place=İzmir")]
    [InlineData("10 dakikalık zamanlayıcı kur", "remind", "timer=1")]
    [InlineData("beni 7'de uyandır", "remind", "wake=1")]
    [InlineData("yarın saat 15'te Ali'yi aramayı hatırlat", "remind", "")]
    [InlineData("bana raporu göndermeyi hatırlat", "task.add", "title=raporu göndermeyi")]
    [InlineData("görev ekle: arşivi düzenle", "task.add", "title=arşivi düzenle")]
    [InlineData("hatırlatıcıları göster", "remind.list", "")]
    [InlineData("zamanlayıcıyı iptal et", "remind.list", "cancel=1")]
    [InlineData("ayarları aç", "settings.open", "")]
    [InlineData("geri al", "undo", "")]
    [InlineData("dur", "stop", "")]
    public void Turkish_commands_become_the_same_intents(string said, string name, string slots)
    {
        var i = Router.Read(said);
        Assert.Equal(name, i?.Name);
        Assert.Equal(slots, string.Join(';', i!.Slots.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"{x.Key}={x.Value}")));
    }

    [Theory]
    [InlineData("wifi'yi kapat")] [InlineData("ışıkları kapat")] [InlineData("bunu kapat")] [InlineData("Chrome ve Spotify'ı aç")] [InlineData("bana bir şiir yaz")] [InlineData("bu raporu nasıl hazırlarım")]
    public void Other_sentences_are_left_to_the_ai(string said) => Assert.Null(Router.Read(said));

    static DateTimeOffset At(int day, int hour, int minute) { var d = new DateTime(2026, 12, day, hour, minute, 0); return new(d, TimeZoneInfo.Local.GetUtcOffset(d)); }

    [Theory]
    [InlineData("10 dakikalık zamanlayıcı kur", "timer", 18, 15, 10, "")]
    [InlineData("yarım saat sonra ilacı hatırlat", "note", 18, 15, 30, "İlacı")]
    [InlineData("bana yarın saat 15'te Ali'yi aramayı hatırlat", "note", 19, 15, 0, "Ali'yi aramayı")]
    [InlineData("beni 7'de uyandır", "wake", 19, 7, 0, "")]
    [InlineData("saat 7'de beni uyandır", "wake", 19, 7, 0, "")]
    [InlineData("17:30'da toplantıyı hatırlat", "note", 18, 17, 30, "Toplantıyı")]
    public void Turkish_reminders_are_timed(string said, string kind, int day, int hour, int minute, string what)
    {
        var w = Assistant.When_(said, kind, At(18, 15, 0))!.Value; Assert.Equal(At(day, hour, minute), w.At); Assert.Equal(what, w.What);
    }
    [Theory] [InlineData("uykuya geç")] [InlineData("Uykuya geç.")] [InlineData("uyku moduna geç")] [InlineData("artık uyu")] [InlineData("Atlas uykuya geçebilirsin")] [InlineData("dinlemeyi bırakabilirsin")] [InlineData("beni dinleme")] [InlineData("go to sleep")]
    public void Ways_of_sending_it_to_sleep(string said) => Assert.Equal("rest", Router.Read(said)?.Name);
}

public sealed class SettingsWordsTests
{
    [Theory] [InlineData("ayarlar", "")] [InlineData("ayarları aç", "")] [InlineData("Atlas ayarları", "")] [InlineData("Atlas'ın ayarlarını aç", "")] [InlineData("kendi ayarlarını göster", "")]
    [InlineData("Atlasın ayarları", "")] [InlineData("ayarlara git", "")] [InlineData("bilgisayar ayarlarını aç", "windows")] [InlineData("Windows ayarları", "windows")]
    public void Settings_are_mine_unless_the_pc_is_named(string said, string of)
    {
        var made = Atlas.Core.Mind.TurkishCommands.Read(said); Assert.Equal("settings.open", made?.Name); Assert.Equal(of, made!.Value.Slots.GetValueOrDefault("of", ""));
    }

    [Theory] [InlineData("ATLAS settings", "atlas")] [InlineData("Atlas'ın ayarları", "atlas")] [InlineData("Ayarlar", "atlas")] [InlineData("Windows settings", "windows")] [InlineData("Bilgisayar ayarları", "windows")] [InlineData("Settings", null)] [InlineData("Chrome", null)]
    public void A_program_name_that_means_settings_is_recognised(string app, string? whose) => Assert.Equal(whose, Atlas.Core.Mind.TurkishCommands.SettingsNamed(app));
}
