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
        if (i.Name is "camera.move" or "camera.zoom")
        {
            if (k.Viewer.Showing(said == null ? null : one) is not { } shown) return Say("Önce kamerayı açın: “kızımın kamerasını aç” gibi.", false);
            if (i.Name == "camera.zoom") { k.Viewer.Zoom(shown.Name, i.Slots["op"]); return Say("Tamam."); }
            var far = i.Slots.GetValueOrDefault("amount") is { } much ? When.Fold(much) is "cok" or "iyice" ? 3 : When.Fold(much).Contains("biraz") || When.Fold(much) == "azicik" ? 0.6 : 1 : 1;
            var way = When.Fold(i.Slots["dir"]) switch { "sola" => "left", "saga" => "right", "yukari" => "up", _ => "down" };
            return await k.Viewer.Move(shown, way, far, c) is { } why ? Say(why, false) : Say("Tamam.");
        }
        if (all.Count == 0) return Say("Henüz kayıtlı kamera yok. Ayarlar'da Kameralar sayfasından ekleyin.", false);
        if (one == null) return Say($"Hangi kamera? Kayıtlı olanlar: {string.Join(", ", all.Select(x => x.Name))}.", false);
        var wrong = await k.Viewer.Open(one, c);
        return wrong == null ? Say($"“{one.Name}” kamerasını açtım.") : Say(wrong, false);
    }
}
