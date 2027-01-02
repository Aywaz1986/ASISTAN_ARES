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
        lock (_gate) _heads.Remove(name);
        Close(name); return null;
    }
    public void Remove(string name) { Close(name); lock (_gate) _heads.Remove(name); secrets.Remove(Key(name)); Write([.. All().Where(x => x.Name != name)]); }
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
        p.OutputDataReceived += (_, e) => { if (e.Data == "playing") seen.TrySetResult(null); else if (e.Data == "error") seen.TrySetResult("Kameraya bağlanamadım. Kamera açık mı, IP adresi, kullanıcı adı ve şifre doğru mu?"); else if (e.Data?.StartsWith("crash ", StringComparison.Ordinal) == true) { Log.Info("camera window: " + e.Data); seen.TrySetResult("Kamera penceresi açılamadı; ayrıntı günlükte."); } else if (e.Data?.StartsWith("move ", StringComparison.Ordinal) == true) _ = Task.Run(async () => { if (await Move(camera, e.Data[5..], 1, default) is { } why) Send(p, "say " + why); }); else if (e.Data == null) seen.TrySetResult("Kamera penceresi kapandı."); };
        p.Start(); p.BeginOutputReadLine();
        lock (_gate) _open[camera.Name] = p;
        Send(p, JsonSerializer.Serialize(new { title = camera.Name, url, user = who[0], password = who.ElementAtOrDefault(1) ?? "" }, Web));
        try { return await seen.Task.WaitAsync(TimeSpan.FromSeconds(12), c); }
        catch (TimeoutException) { return "Pencereyi açtım ama kameradan henüz görüntü gelmedi. Denemeye devam ediyor."; }
    }

    static readonly HttpClient Web_ = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false }) { Timeout = TimeSpan.FromSeconds(8) };
    readonly Dictionary<string, Onvif> _heads = []; readonly SemaphoreSlim _turning = new(1);

    /// <summary>"left", "right", "up" or "down". An amount of 1 is an ordinary step.</summary>
    public async Task<string?> Move(Camera camera, string way, double amount, CancellationToken c)
    {
        var (url, _, _, wrong) = Cameras.Stream(camera.Address); if (url == null) return wrong;
        var (x, y) = way switch { "left" => (-0.6, 0.0), "right" => (0.6, 0.0), "up" => (0.0, 0.6), "down" => (0.0, -0.6), _ => (0.0, 0.0) };
        if (x == 0 && y == 0) return null;
        Onvif head;
        lock (_gate)
        {
            var who = (secrets.Get(Key(camera.Name)) ?? "\n").Split('\n', 2);
            if (!_heads.TryGetValue(camera.Name, out head!)) _heads[camera.Name] = head = new(Web_, new Uri(url).Host, who[0], who.ElementAtOrDefault(1) ?? "");
        }
        await _turning.WaitAsync(c);
        try { return await head.Turn(x, y, TimeSpan.FromSeconds(Math.Clamp(0.5 * amount, 0.2, 3)), c); }
        finally { _turning.Release(); }
    }

    /// <summary>The camera a spoken move or zoom is for: the one named, if its window is open, else the only open one.</summary>
    public Camera? Showing(Camera? named)
    {
        lock (_gate)
        {
            var open = All().Where(x => _open.TryGetValue(x.Name, out var p) && !p.HasExited).ToList();
            return named != null ? open.FirstOrDefault(x => x.Name == named.Name) : open.Count == 1 ? open[0] : null;
        }
    }

    /// <summary>"in", "out" or "reset". It enlarges the picture in the window; the camera itself is not changed.</summary>
    public void Zoom(string name, string how) { lock (_gate) if (_open.TryGetValue(name, out var p) && !p.HasExited) Send(p, "zoom " + how); }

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
