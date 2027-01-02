using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Atlas.Core;
using Atlas.Core.Store;

namespace Atlas.Service;

/// <summary>
/// The home cameras. A camera is shown by AtlasCamera.exe, one window for each, only when the owner asks. The stream
/// goes from the camera to that window and nowhere else: no AI gets a picture of it and nothing is recorded.
/// The password is handed over through the window's input, never on a command line, in a file or in the log.
/// </summary>
public sealed class CameraViewer(Settings settings, Secrets secrets)
{
    readonly Dictionary<string, Process> _open = []; readonly Lock _gate = new();
    static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<Camera> All()
    {
        try { return JsonSerializer.Deserialize<List<Camera>>(settings.Get("cameras", "[]"), Web) ?? []; }
        catch (JsonException) { return []; }
    }
    static string Key(string name) => "camera." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..16];
    public bool SignedIn(string name) => secrets.Has(Key(name));

    /// <returns>What is wrong, or null once it is saved. An empty password keeps the one already saved.</returns>
    public string? Save(string? name, string? address, string? user, string? password)
    {
        name = (name ?? "").Trim(); if (name.Length is 0 or > 40) return "Kameraya kısa bir ad verin, ör. Kızım.";
        var (url, u, p, wrong) = Cameras.Stream(address ?? ""); if (url == null) return wrong;
        var kept = (secrets.Get(Key(name)) ?? "\n").Split('\n', 2);
        user = (user ?? "").Trim() is { Length: > 0 } typed ? typed : u ?? kept[0]; password = password is { Length: > 0 } ? password : p ?? kept.ElementAtOrDefault(1) ?? "";
        if (user.Length > 0 || password.Length > 0) secrets.Set(Key(name), user.Replace("\n", "") + "\n" + password.Replace("\n", "").Replace("\r", ""));
        // A plain IP address stays as typed; a whole line is kept without the name and password in it.
        var typedAddress = address!.Trim().Contains("://", StringComparison.Ordinal) ? url : address.Trim();
        Write([.. All().Where(x => x.Name != name), new(name, typedAddress)]);
        Close(name); return null;
    }
    public void Remove(string name) { Close(name); secrets.Remove(Key(name)); Write([.. All().Where(x => x.Name != name)]); }
    void Write(List<Camera> all) => settings.Set("cameras", JsonSerializer.Serialize(all, Web), Origin.Owner);

    static string Exe => Path.Combine(AppContext.BaseDirectory, "AtlasCamera.exe");

    /// <returns>What went wrong, or null once the picture is on screen.</returns>
    public async Task<string?> Open(Camera camera, CancellationToken c)
    {
        var (url, _, _, wrong) = Cameras.Stream(camera.Address); if (url == null) return wrong;
        lock (_gate) if (_open.TryGetValue(camera.Name, out var had) && !had.HasExited) { Send(had, "show"); return null; }
        if (!File.Exists(Exe)) return "Kamera penceresi programı kurulu değil. ATLAS'ı yeniden kurun.";
        var who = (secrets.Get(Key(camera.Name)) ?? "\n").Split('\n', 2);
        var p = new Process { StartInfo = new(Exe) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8 } };
        var seen = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        p.OutputDataReceived += (_, e) => { if (e.Data == "playing") seen.TrySetResult(null); else if (e.Data == "error") seen.TrySetResult("Kameraya bağlanamadım. Kamera açık mı, IP adresi, kullanıcı adı ve şifre doğru mu?"); else if (e.Data?.StartsWith("crash ", StringComparison.Ordinal) == true) { Log.Info("camera window: " + e.Data); seen.TrySetResult("Kamera penceresi açılamadı; ayrıntı günlükte."); } else if (e.Data == null) seen.TrySetResult("Kamera penceresi kapandı."); };
        p.Start(); p.BeginOutputReadLine();
        lock (_gate) _open[camera.Name] = p;
        Send(p, JsonSerializer.Serialize(new { title = camera.Name, url, user = who[0], password = who.ElementAtOrDefault(1) ?? "" }, Web));
        try { return await seen.Task.WaitAsync(TimeSpan.FromSeconds(12), c); }
        catch (TimeoutException) { return "Pencereyi açtım ama kameradan henüz görüntü gelmedi. Denemeye devam ediyor."; }
    }

    static void Send(Process p, string line) { try { p.StandardInput.WriteLine(line); p.StandardInput.Flush(); } catch (Exception e) when (e is IOException or InvalidOperationException) { } }

    /// <summary>Closes one camera's window, or all of them. Returns how many were open.</summary>
    public int Close(string? name = null)
    {
        List<Process> going;
        lock (_gate)
        {
            var keys = name == null ? [.. _open.Keys] : _open.ContainsKey(name) ? new List<string> { name } : [];
            going = [.. keys.Select(k => _open[k])]; foreach (var k in keys) _open.Remove(k);
        }
        var n = 0;
        foreach (var p in going)
        {
            if (!p.HasExited) { n++; Send(p, "close"); if (!p.WaitForExit(2000)) p.Kill(); }
            p.Dispose();
        }
        return n;
    }

    public int Size(string? name, bool big)
    {
        lock (_gate)
        {
            var here = _open.Where(x => (name == null || x.Key == name) && !x.Value.HasExited).ToList();
            foreach (var x in here) Send(x.Value, big ? "big" : "small");
            return here.Count;
        }
    }
}
