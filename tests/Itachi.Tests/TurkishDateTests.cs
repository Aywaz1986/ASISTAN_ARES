using Itachi.Core;
using Itachi.Core.Mind;
using Itachi.Service;
using Xunit;

namespace Itachi.Tests;

public sealed class TurkishDateTests
{
    // Friday 18 December 2026, 15:00.
    static readonly DateTime Start = new(2026, 12, 18, 15, 0, 0);
    static readonly DateTimeOffset Now = new(Start, TimeZoneInfo.Local.GetUtcOffset(Start));

    [Theory]
    [InlineData("yarın saat 15'te Ali'yi ara", "2026-12-19 15:00", "Ali'yi ara")]
    [InlineData("YARIN SAAT 15:30 rapor", "2026-12-19 15:30", "rapor")]
    [InlineData("yarin aksam 8 toplantı", "2026-12-19 20:00", "toplantı")]
    [InlineData("yarın sabah dokuzda sunum", "2026-12-19 09:00", "sunum")]
    [InlineData("öğleden sonra 3 buçukta çay", "2026-12-18 15:30", "çay")]
    [InlineData("saat 5'te çık", "2026-12-18 17:00", "çık")]
    [InlineData("saat 9'da ara", "2026-12-18 21:00", "ara")]
    [InlineData("saat 05:00 yedek al", "2026-12-19 05:00", "yedek al")]
    [InlineData("beşe çeyrek kala ara saat", "2026-12-18 16:45", "ara saat")]
    [InlineData("yarın üçü on geçe ara", "2026-12-19 15:10", "ara")]
    [InlineData("haftaya salı saat 10'da görüşme", "2026-12-22 10:00", "görüşme")]
    [InlineData("pazartesi 14:00 denetim", "2026-12-21 14:00", "denetim")]
    [InlineData("pazar günü saat 11'de kahvaltı", "2026-12-20 11:00", "kahvaltı")]
    [InlineData("3 ocak saat 12'de izin", "2027-01-03 12:00", "izin")]
    [InlineData("25.12.2026 saat 9 teslim", "2026-12-25 09:00", "teslim")]
    [InlineData("2 gün sonra saat 16'da ara", "2026-12-20 16:00", "ara")]
    [InlineData("yarım saat sonra ilacı al", "2026-12-18 15:30", "ilacı al")]
    [InlineData("20 dakika sonra bak", "2026-12-18 15:20", "bak")]
    [InlineData("1 buçuk saat sonra ara", "2026-12-18 16:30", "ara")]
    [InlineData("bu gece 1'de yedek", "2026-12-19 01:00", "yedek")]
    [InlineData("yarın akşam yemeği", "2026-12-19 19:00", "akşam yemeği")]
    public void Reads_turkish_times(string said, string expected, string rest)
    {
        var (at, left, hasTime) = When.Parse(said, Now);
        Assert.Equal(expected, at?.LocalDateTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)); Assert.Equal(rest, left); Assert.True(hasTime);
    }

    [Theory]
    [InlineData("yarın raporu gönder", 19, "raporu gönder")]
    [InlineData("cumaya kadar izin formu", 25, "izin formu")]
    [InlineData("bu cuma maaşlar", 18, "maaşlar")]
    [InlineData("öbür gün arşiv", 20, "arşiv")]
    [InlineData("hafta sonu temizlik", 19, "temizlik")]
    public void A_day_without_an_hour_has_no_time(string said, int day, string rest)
    {
        var (at, left, hasTime) = When.Parse(said, Now);
        Assert.Equal(day, at?.LocalDateTime.Day); Assert.Equal(rest, left); Assert.False(hasTime);
    }

    [Theory]
    [InlineData("pazar araştırması yap")] [InlineData("Windows 11'de hata")] [InlineData("sabah gazetesi oku")] [InlineData("yarım kalan işi bitir")] [InlineData("saatlik ücret listesi")]
    public void Ordinary_words_are_not_read_as_a_time(string said) => Assert.Null(When.Parse(said, Now).At);

    [Theory]
    [InlineData("remind me Ali'yi ara yarın saat 15:00", 19, 15, 0)]
    [InlineData("remind me raporu gönder 20 dakika sonra", 18, 15, 20)]
    [InlineData("remind me Ali'yi ara yarın akşam 8", 19, 20, 0)]
    public void A_reminder_takes_a_turkish_time(string said, int day, int hour, int minute)
    {
        var w = Assistant.When_(said, "note", Now)!.Value;
        Assert.Equal((day, hour, minute), (w.At.LocalDateTime.Day, w.At.LocalDateTime.Hour, w.At.LocalDateTime.Minute));
        Assert.Equal("remind", Router.Read(said)?.Name);
    }
}
