using Atlas.Core;
using Atlas.Core.Mind;
using Xunit;

namespace Atlas.Tests;

public sealed class JournalTests
{
    [Theory]
    [InlineData("ali.veli@sirket.com.tr adresine yaz", "[e-posta] adresine yaz")]
    [InlineData("şifrem Gizli123! olsun", "şifrem [gizli] olsun")]
    [InlineData("parola: abc123", "parola: [gizli]")]
    [InlineData("anahtar AIzaSyA1234567890abcdefghijklmnop", "anahtar [anahtar]")]
    [InlineData("beni 0532 123 45 67 ara", "beni [numara] ara")]
    [InlineData("kimlik 12345678901", "kimlik [numara]")]
    public void Private_things_are_hidden(string said, string kept) => Assert.Equal(kept, Journal.Mask(said));

    [Theory]
    [InlineData("Huawei Watch GT 7 Pro ₺22.999,00")] [InlineData("2026-12-29 saat 12:30")] [InlineData("https://www.akakce.com/en-ucuz-huawei-watch-gt-7-pro-titanyum-fiyati,1715552443.html")]
    public void Ordinary_text_is_left_alone(string s) => Assert.Equal(s, Journal.Mask(s));

    [Fact] public void A_line_carries_its_time_kind_and_flag() =>
        Assert.StartsWith("12:31:02.000 [SORUN] İŞLEM", Journal.Format(new DateTime(2026, 12, 29, 12, 31, 2), "İŞLEM", "olmadı", true));

    [Theory] [InlineData("kapattığın sekmeyi geri aç")] [InlineData("son kapatılan sekmeyi aç")] [InlineData("sekmeyi tekrar aç")]
    public void A_closed_tab_is_asked_back(string said)
    {
        var i = Router.Read(said); Assert.Equal("keys", i?.Name); Assert.Equal("reopen", i!["act"]);
    }

    [Theory]
    [InlineData("bunu hata olarak işaretle", "mark")] [InlineData("hata kaydet", "mark")] [InlineData("kaydı paketle", "pack")] [InlineData("izlemeyi durdur", "off")] [InlineData("bu işlemi hatalı olarak işaretle", "mark")] [InlineData("Atlas, bu kaydı paketle", "pack")] [InlineData("kaydı başlat", "on")] [InlineData("izleme kaydını başlat", "on")]
    public void The_log_is_worked_by_voice(string said, string op)
    {
        var i = Router.Read(said); Assert.Equal("journal", i?.Name); Assert.Equal(op, i!["op"]);
    }
}
