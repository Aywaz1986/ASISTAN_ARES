using Atlas.Core;
using Atlas.Core.Mind;

namespace Atlas.Service;

/// <summary>"Kızımın kamerasını aç". Only the owner's own words reach here; no AI has a tool for it.</summary>
public sealed partial class Assistant
{
    async Task<Reply> CameraCommand(Intent i, CancellationToken c)
    {
        Reply Say(string t, bool ok = true) => new(t, Note(t, ok ? "notice" : "warn"), "tr", Ok: ok);
        // A camera is opened on this PC's screen for the person sitting at it.
        if (_via is "phone" or "screen") return Say("Kamerayı yalnız bu bilgisayardan açarım.", false);
        var all = k.Viewer.All(); var said = i.Slots.GetValueOrDefault("name"); var one = Cameras.Pick(all, said);
        if (i.Name == "camera.close") return Say(k.Viewer.Close(said == null ? null : one?.Name) > 0 ? "Kamerayı kapattım." : "Açık bir kamera penceresi yok.");
        if (i.Name == "camera.size") return Say(k.Viewer.Size(said == null ? null : one?.Name, i.Slots["op"] == "big") > 0 ? "Tamam." : "Açık bir kamera penceresi yok.");
        if (all.Count == 0) return Say("Henüz kayıtlı kamera yok. Ayarlar'da Kameralar sayfasından ekleyin.", false);
        if (one == null) return Say($"Hangi kamera? Kayıtlı olanlar: {string.Join(", ", all.Select(x => x.Name))}.", false);
        var wrong = await k.Viewer.Open(one, c);
        return wrong == null ? Say($"“{one.Name}” kamerasını açtım.") : Say(wrong, false);
    }
}
