using System.Diagnostics;
using System.Runtime.InteropServices;
using Atlas.Core.Guardian;
using Windows.Media.Control;

namespace Atlas.Hands;

/// <summary>
/// The volume of the default speakers, read and set through Windows itself. The calls go straight to Windows, on a thread of
/// their own: through .NET's COM wrappers, which the microphone and the speaker share, they failed every other time.
/// </summary>
public static class Sound
{
    static Guid Enumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E"), Devices = new("A95664D2-9614-4F35-A746-DE8DB63617E6"), Volume = new("5CDF2C82-841E-4546-9722-0CF74078229A");
    [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid clsid, nint outer, int context, ref Guid iid, out nint instance);

    /// <summary>One speaker control: each call is the method at that place in Windows' IAudioEndpointVolume.</summary>
    readonly unsafe struct Speakers(nint p)
    {
        public float Level() { float x; Check(((delegate* unmanaged[Stdcall]<nint, float*, int>)Slot(p, 9))(p, &x)); return x; }
        public void Level(float x) => Check(((delegate* unmanaged[Stdcall]<nint, float, Guid*, int>)Slot(p, 7))(p, x, null));
        public bool Muted() { int m; Check(((delegate* unmanaged[Stdcall]<nint, int*, int>)Slot(p, 15))(p, &m)); return m != 0; }
        public void Mute(bool on) => Check(((delegate* unmanaged[Stdcall]<nint, int, Guid*, int>)Slot(p, 14))(p, on ? 1 : 0, null));
    }
    static unsafe nint Slot(nint p, int n) => (*(nint**)p)[n];
    static void Check(int result) { if (result < 0) throw new InvalidOperationException($"Windows wouldn't give me the volume control (0x{result:X8})."); }

    static unsafe T Once<T>(Func<Speakers, T> f)
    {
        nint all = 0, device = 0, volume = 0;
        try
        {
            Check(CoCreateInstance(ref Enumerator, 0, 23, ref Devices, out all));
            if (((delegate* unmanaged[Stdcall]<nint, int, int, nint*, int>)Slot(all, 4))(all, 0, 1, &device) != 0) throw new InvalidOperationException("There are no speakers connected.");
            fixed (Guid* id = &Volume) Check(((delegate* unmanaged[Stdcall]<nint, Guid*, int, nint, nint*, int>)Slot(device, 3))(device, id, 23, 0, &volume));
            return f(new Speakers(volume));
        }
        finally { foreach (var x in new[] { volume, device, all }) if (x != 0) Marshal.Release(x); }
    }
    static T With<T>(Func<Speakers, T> f)
    {
        T result = default!; System.Runtime.ExceptionServices.ExceptionDispatchInfo? failed = null;
        var t = new Thread(() => { try { result = Once(f); } catch (Exception e) { failed = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e); } });
        t.SetApartmentState(ApartmentState.MTA); t.Start(); t.Join(); failed?.Throw(); return result;
    }
    public static (int Level, bool Muted) Read() => With(v => ((int)Math.Round(v.Level() * 100), v.Muted()));
    public static Outcome Set(int? level = null, bool? mute = null)
    {
        With(v => { if (level is { } l) { v.Level(Math.Clamp(l, 0, 100) / 100f); if (l > 0 && mute == null) v.Mute(false); } if (mute is { } m) v.Mute(m); return 0; });
        var (now, off) = Read(); var ok = (level == null || Math.Abs(now - Math.Clamp(level.Value, 0, 100)) <= 1) && (mute == null || off == mute); return new(true, off ? "Muted." : mute == false && level == null ? $"Sound is on, at {now} percent." : $"Volume {now} percent.", ok, new { now, off });
    }
}

public sealed partial class HandsService
{
    static async Task<GlobalSystemMediaTransportControlsSession?> Player() => InputArmed ? (await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetCurrentSession() : null; // a unit test must never reach the owner's own player
    static async Task<string> Title(GlobalSystemMediaTransportControlsSession s) { try { var p = await s.TryGetMediaPropertiesAsync(); return p.Title ?? ""; } catch (Exception e) when (e is COMException or InvalidOperationException) { return ""; } }

    /// <summary>What Windows says is playing, if any player reports it.</summary>
    public static async Task<(bool Playing, string Title)?> Playing() { if (await Player() is not { } s) return null; return (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing, await Title(s)); }

    public static async Task<Outcome> Skip(bool next, CancellationToken c = default)
    {
        if (await Player() is not { } s) return new(false, "Nothing is playing."); var was = await Title(s); if (!(next ? await s.TrySkipNextAsync() : await s.TrySkipPreviousAsync())) return new(false, "That player doesn't offer a next or previous.");
        for (int i = 0; i < 25; i++) { await Task.Delay(120, c); if (await Player() is { } n && await Title(n) is { Length: > 0 } t && t != was) return new(true, $"Now {t}.", true); } return new(true, "I asked the player to skip, but the title hasn't changed.", false);
    }

    public static async Task<Outcome> Seek(double seconds, CancellationToken c = default)
    {
        if (await Player() is not { } s) return new(false, "Nothing is playing."); var t = s.GetTimelineProperties(); if (!s.GetPlaybackInfo().Controls.IsPlaybackPositionEnabled || t.EndTime <= TimeSpan.Zero) return new(false, "That player doesn't let me move through the video.");
        var at = t.Position + (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing ? DateTimeOffset.Now - t.LastUpdatedTime : TimeSpan.Zero); var to = TimeSpan.FromSeconds(Math.Clamp((at + TimeSpan.FromSeconds(seconds)).TotalSeconds, t.StartTime.TotalSeconds, Math.Max(0, t.EndTime.TotalSeconds - 1)));
        if (!await s.TryChangePlaybackPositionAsync(to.Ticks)) return new(false, "The player refused to move."); for (int i = 0; i < 15; i++) { await Task.Delay(120, c); if (Math.Abs((s.GetTimelineProperties().Position - to).TotalSeconds) < 4) return new(true, $"{(seconds > 0 ? "Forward" : "Back")} {Math.Abs(seconds):0} seconds.", true); } return new(true, "I sent it, but the player hasn't confirmed.", false);
    }

    /// <summary>Waits until a player reports that something began, which is the only proof a page really started playing.</summary>
    public static async Task<string?> Started(string? before, TimeSpan wait, CancellationToken c) { for (var w = Stopwatch.StartNew(); w.Elapsed < wait;) { if (await Playing() is { Playing: true, Title: { Length: > 0 } t } && t != before) return t; await Task.Delay(250, c); } return null; }

    /// <summary>Opens a document, picture, video or folder with the program Windows uses for it. Programs and scripts are never started this way.</summary>
    static readonly HashSet<string> Safe = [.. ".pdf .doc .docx .odt .rtf .txt .md .csv .tsv .xls .xlsx .ods .ppt .pptx .odp .png .jpg .jpeg .gif .webp .bmp .tif .tiff .heic .svg .psd .ai .mp4 .mkv .mov .webm .avi .flv .m4v .mp3 .wav .m4a .flac .ogg .aac .srt .vtt .zip .log .json .prproj .aep .drp .blend .epub".Split(' ')];
    public static bool Openable(string path) => Directory.Exists(path) || Safe.Contains(Path.GetExtension(path).ToLowerInvariant());
    /// <summary>The folder a shortcut leads to, when it leads to a folder on this PC's own drives. Opening a folder runs nothing.</summary>
    public static string? FolderBehind(string path)
    {
        if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || !File.Exists(path) || System.Type.GetTypeFromProgID("WScript.Shell") is not { } kind) return null;
        try { dynamic shell = Activator.CreateInstance(kind)!; string to = shell.CreateShortcut(path).TargetPath; return to.Length > 2 && to[1] == ':' && Directory.Exists(to) ? to : null; }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { return null; }
    }

    public async Task<Outcome> OpenFile(string path, CancellationToken c = default)
    {
        path = FolderBehind(path) ?? path;
        var name = Path.GetFileName(path.TrimEnd('\\', '/')); var dir = Directory.Exists(path); if (!dir && !File.Exists(path)) return new(false, $"{name} isn't there any more.");
        var was = Desk.All().ToDictionary(w => w.Handle, w => w.Title); if (!Openable(path)) { var i = new ProcessStartInfo("explorer.exe") { UseShellExecute = false }; i.ArgumentList.Add("/select," + path); Process.Start(i)?.Dispose(); return new(true, $"{name} could run code, so I'm showing it in its folder instead of opening it.", false); }
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); } catch (System.ComponentModel.Win32Exception) { return new(false, $"No program on this PC opens {Path.GetExtension(path)} files."); }
        var stem = Path.GetFileNameWithoutExtension(name); for (int i = 0; i < 70; i++) { await Task.Delay(120, c); if (Desk.All().FirstOrDefault(w => !Desk.Own.Contains(w.Pid) && (!was.TryGetValue(w.Handle, out var t) || t != w.Title) && (w.Title.Contains(stem, StringComparison.OrdinalIgnoreCase) || !was.ContainsKey(w.Handle))) is { } n) return new(true, $"{name} is open.", true, new { n.Title, n.App }); if (i > 20 && Desk.Front() is { } f && f.Title.Contains(stem, StringComparison.OrdinalIgnoreCase)) return new(true, $"{name} is open.", true, new { f.Title, already = true }); }
        return new(true, $"I opened {name}, but no window has shown it yet.", false);
    }

    /// <summary>Presses the best link on a results page. Used only when the owner asked to play something by name.</summary>
    public async Task<Outcome> PressBest(string words, nint window, CancellationToken c)
    {
        for (int i = 0; i < 12; i++)
        {
            c.ThrowIfCancellationRequested(); var (one, rest) = await Find(words, window, c: c); var t = (one == null ? rest : [one, .. rest]).Where(x => x.Kind == "link" && x.Y > 120 && !x.Name.Contains("sponsored", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Y).FirstOrDefault();
            if (t != null) return await Press(t.Name, window, c); await Task.Delay(600, c);
        }
        return new(false, "I couldn't find a matching result on the page.");
    }

    /// <summary>Off in unit tests, so they can never press, type or scroll in a window the owner really has open.</summary>
    public static bool InputArmed { get; set; }
    /// <summary>Off everywhere except in the real app, which switches it on as it starts. A test or a trial copy can't lock, sleep, restart or shut down this PC, whatever else goes wrong.</summary>
    public static bool PowerArmed { get; set; }
    static readonly Outcome Unarmed = new(false, "Power control is off in this copy of ATLAS.");
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool hibernate, bool force, bool noWake);
    public static Outcome Lock() => !PowerArmed ? Unarmed : LockWorkStation() ? new(true, "Locked.", true) : new(false, "Windows wouldn't lock.");
    public static Outcome Sleep() { if (!PowerArmed) return Unarmed; _ = Task.Delay(1500).ContinueWith(_ => SetSuspendState(false, false, false)); return new(true, "Going to sleep.", false); }
    /// <summary>Uses Windows' own countdown, so apps with unsaved work can object and the owner can still cancel.</summary>
    public static Outcome Power(string switches, string said) { if (!PowerArmed) return Unarmed; using var p = Process.Start(new ProcessStartInfo("shutdown.exe", switches) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true })!; p.WaitForExit(5000); return p.HasExited && p.ExitCode == 0 ? new(true, said, true) : new(false, "Windows refused: " + p.StandardError.ReadToEnd().Trim()); }
}

public static class Arrange
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern nint MonitorFromWindow(nint h, uint f);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(nint m, ref MonitorInfo i);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out Box r, int n);
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public Box All, Work; public uint Flags; }

    public static async Task<bool> Maximize(nint h, CancellationToken c = default) { Win.ShowWindow(h, 3); await Task.Delay(150, c); return IsZoomed(h); }
    /// <summary>Half of the screen the window is on. The invisible border Windows keeps around a window is allowed for, so the edges really meet.</summary>
    public static async Task<bool> Half(nint h, bool left, CancellationToken c = default)
    {
        Win.ShowWindow(h, 9); await Task.Delay(120, c); var i = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() }; if (!GetMonitorInfo(MonitorFromWindow(h, 2), ref i)) return false; Win.GetWindowRect(h, out var o); var v = DwmGetWindowAttribute(h, 9, out var d, 16) == 0 ? d : o; int l = v.Left - o.Left, r = o.Right - v.Right, b = o.Bottom - v.Bottom, half = i.Work.W / 2;
        SetWindowPos(h, 0, (left ? i.Work.Left : i.Work.Left + half) - l, i.Work.Top, half + l + r, i.Work.H + b, 0x14); await Task.Delay(150, c); Win.GetWindowRect(h, out var n); return Math.Abs(n.Left + l - (left ? i.Work.Left : i.Work.Left + half)) < 8;
    }
    /// <summary>Shows the desktop, or brings everything back.</summary>
    public static Task<bool> Desktop(bool show) { var t = new TaskCompletionSource<bool>(); var th = new Thread(() => { try { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!; if (show) s.MinimizeAll(); else s.UndoMinimizeALL(); t.SetResult(true); } catch (Exception e) { t.SetException(e); } }); th.SetApartmentState(ApartmentState.STA); th.Start(); return t.Task; }
}
