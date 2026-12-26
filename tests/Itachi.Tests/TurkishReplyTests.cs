using Itachi.Core;
using Itachi.Core.Mind;
using Itachi.Service;

namespace Itachi.Tests;

public sealed class TurkishReplyTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "itachi-trr-" + Guid.NewGuid().ToString("n")); readonly FakeClock _clock; readonly Kernel k;
    public TurkishReplyTests() { var d = new DateTime(2026, 12, 18, 15, 10, 0); _clock = new(new(d, TimeZoneInfo.Local.GetUtcOffset(d))); k = new(_dir, _clock, _ => [new Scripted("local")]); }
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    async Task<string> Ask(string t) => (await k.Assistant.Ask(t, "cli", false)).Text;

    [Fact] public async Task Tasks_answer_in_Turkish()
    {
        Assert.Equal("Açık göreviniz yok.", await Ask("görevleri göster"));
        Assert.Equal("Eklendi: İlaç al.", await Ask("görev ekle ilaç al"));
        Assert.Equal("1 açık görev var: İlaç al.", await Ask("görevleri göster"));
        Assert.Equal("Silindi: İlaç al.", await Ask("ilaç al görevini sil"));
        Assert.Equal("Geri aldım.", await Ask("geri al"));
        Assert.Equal("Tamamlandı: İlaç al.", await Ask("ilaç al görevini tamamla"));
        Assert.Equal("“rapor” diye bir görev bulamadım.", await Ask("rapor görevini sil"));
    }

    [Fact] public async Task Timers_and_reminders_answer_in_Turkish()
    {
        Assert.Equal("Kurulu zamanlayıcı veya hatırlatıcı yok.", await Ask("hatırlatıcıları göster"));
        Assert.Equal("Zamanlayıcı kuruldu: 10 dakika sonra.", await Ask("10 dakikalık sayaç kur"));
        Assert.Equal("Zamanlayıcı: 10 dakika kaldı.", await Ask("hatırlatıcıları göster"));
        Assert.Equal("İptal edildi: Zamanlayıcı.", await Ask("sayacı iptal et"));
        Assert.Equal("Hatırlatacağım (yarın 15:00): Ali'yi aramayı.", await Ask("yarın saat 15'te Ali'yi aramayı hatırlat"));
    }

    [Fact] public void An_English_command_still_answers_in_English() => Assert.Equal("en", Router.Read("set a timer for 10 minutes")!.Lang);
}
