using Itachi.Core;
using Itachi.Core.Guardian;
using Itachi.Core.Mind;
using Itachi.Service;

namespace Itachi.Tests;

/// <summary>With the language setting on Turkish (the default), English commands are answered in Turkish too.</summary>
public sealed class TurkishUiTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "itachi-tui-" + Guid.NewGuid().ToString("n")); readonly FakeClock _clock; readonly Kernel k;
    public TurkishUiTests() { var d = new DateTime(2026, 12, 18, 15, 10, 0); _clock = new(new(d, TimeZoneInfo.Local.GetUtcOffset(d))); k = new(_dir, _clock, _ => [new Scripted("local")]); }
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    async Task<string> Ask(string t) => (await k.Assistant.Ask(t, "cli", false)).Text;

    [Fact] public async Task English_commands_are_answered_in_Turkish()
    {
        Assert.Equal("Kurulu zamanlayıcı veya hatırlatıcı yok.", await Ask("show my timers"));
        Assert.Equal("Zamanlayıcı kuruldu: 10 dakika sonra.", await Ask("set a timer for 10 minutes"));
        Assert.Equal("Onay bekleyen bir şey yok.", await Ask("approve"));
        Assert.StartsWith("Saat 15:10", await Ask("what time is it"));
        Assert.StartsWith("Bugün ne yapacağınızı sorun", await Ask("help"));
        Assert.StartsWith("İyiyim.", await Ask("how are you"));
    }

    [Fact] public async Task The_English_setting_keeps_English()
    {
        k.Settings.Set("ui.language", "en", Origin.Owner);
        Assert.Equal("No timers or reminders are set.", await Ask("show my timers"));
    }

    [Theory]
    [InlineData("Open Word? I need your approval.", "Word açılsın mı? Onayınız gerekiyor.")]
    [InlineData("I can't reach that service right now. Nothing was changed.", "Şu anda o hizmete ulaşamıyorum. Hiçbir şey değişmedi.")]
    [InlineData("I couldn't do that. Spotify isn't open.", "Bunu yapamadım. Spotify açık değil.")]
    [InlineData("I can't find a place called Qwzx.", "“Qwzx” adında bir yer bulamadım.")]
    [InlineData("Understood. I won't.", "Anlaşıldı, yapmıyorum.")]
    public void Errors_and_approvals_are_said_in_Turkish(string english, string turkish) => Assert.Equal(turkish, Replies.Turkish(english));

    [Fact] public void An_approval_card_is_put_in_Turkish()
    {
        var card = Replies.Turkish(new Scene("notice", [new Ask("1", "Restart the PC?", "You get 40 seconds to change your mind, and apps with unsaved work can still object.")]));
        var ask = Assert.IsType<Ask>(card.Parts[0]); Assert.Equal("Bilgisayar yeniden başlatılsın mı?", ask.Text); Assert.StartsWith("Vazgeçmek için", ask.Detail);
    }
}
