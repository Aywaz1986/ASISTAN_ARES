using Atlas.Core;
using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Atlas.Voice;
using Microsoft.Win32;

namespace Atlas.Service;

/// <summary>What was found on this PC. Gathered once per look, then judged.</summary>
public sealed record Machine(int Build, bool Runtime, string[] Cards, string? Nvidia, double NvidiaGb, string? Driver, bool HearingCard, bool HearingCpu, bool Mind, bool OfflineVoice, bool TurkishVoice, int Microphones, int Speakers, bool MicrophoneAllowed, bool SoundFiles, bool GeminiKey, bool AnyAi, bool Internet, bool Ffmpeg, double FreeGb, bool AppControl = false, bool Espeak = false, string Voice = "windows", bool VoiceHere = false, bool Winget = true);

/// <summary>One requirement. <see cref="State"/> is "ok", "missing" (something won't work) or "optional" (only an extra is absent).</summary>
public sealed record Check(string Group, string Name, string State, string Value, string Note = "", string Button = "", string Action = "");

/// <summary>Everything ATLAS needs to run, on one list, with what to do about each thing that isn't there.</summary>
public static class SystemCheck
{
    public const string Windows = "Windows and programs", Helpers = "Helper programs", Card = "Graphics card", Sound = "Sound and microphone", Offline = "Without the internet", Online = "Online";
    const string DriverUrl = "https://www.nvidia.com/drivers";

    public static List<Check> Judge(Machine m)
    {
        var made = new List<Check>(); var card = m.Nvidia != null && m.NvidiaGb >= 3.5; var hasNvidia = m.Cards.Any(c => c.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase));
        void Add(string group, string name, bool ok, string value, string note = "", string button = "", string action = "", bool optional = false) => made.Add(new(group, name, ok ? "ok" : optional ? "optional" : "missing", value, ok ? "" : note, ok ? "" : button, ok ? "" : action));

        Add(Windows, "Windows version", m.Build >= 19041, $"build {m.Build}", "Windows 11, or Windows 10 version 2004 or newer, is needed.", "Windows Update", "ms-settings:windowsupdate");
        Add(Helpers, "Windows package installer (winget)", m.Winget, "", "The “Install” buttons use it.", "Get it from Microsoft", "ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1", optional: true);
        Add(Helpers, "Microsoft Visual C++ runtime", m.Runtime, "", "Offline hearing and offline AI don't start without it.", "Install", "winget:Microsoft.VCRedist.2015+.x64");
        Add(Helpers, "FFmpeg", m.Ffmpeg, "", "Only for removing silence and making subtitles. Restart ATLAS after installing it.", "Install", "winget:Gyan.FFmpeg", optional: true);
        var piper = m.Voice.StartsWith("piper:");
        Add(Helpers, "eSpeak NG", m.Espeak, "", "The Piper Turkish voices need it to pronounce words.", "Install", "winget:eSpeak-NG.eSpeak-NG", optional: !piper);
        Add(Windows, "Smart App Control", !m.AppControl, "", "It is on and can block ATLAS, which isn't signed. If a part doesn't start, this is the likely reason.", "Open", "windowsdefender://appbrowser", optional: true);

        var cards = string.Join(", ", m.Cards);
        if (m.Nvidia != null) Add(Card, "NVIDIA driver", true, $"{m.Nvidia}, {m.NvidiaGb:0} GB, {m.Driver}");
        else if (hasNvidia) Add(Card, "NVIDIA driver", false, cards, "An NVIDIA card is here, but its driver doesn't answer. Install the current driver.", "Get the driver", DriverUrl);
        else Add(Card, "Graphics card without NVIDIA", true, cards);

        Add(Sound, "Microphone", m.Microphones > 0, m.Microphones.ToString(), "No microphone was found.", "Sound settings", "ms-settings:sound");
        Add(Sound, "Microphone permission", m.MicrophoneAllowed, "", "Windows doesn't let desktop programs use the microphone.", "Open the permission", "ms-settings:privacy-microphone");
        Add(Sound, "Speaker or headphones", m.Speakers > 0, m.Speakers.ToString(), "No speaker was found.", "Sound settings", "ms-settings:sound");
        Add(Sound, "Turkish voice of Windows", m.TurkishVoice, "", "Without it, Turkish answers are only written when the internet is off.", "Add a voice", "ms-settings:speech");
        Add(Sound, "Wake word files", m.SoundFiles, "", "The small sound files that come with the program are missing. Run setup.ps1 again.");

        // Which hearing fits this PC: the card's where it can run, the processor's everywhere else.
        var heard = card ? m.HearingCard || m.HearingCpu : m.HearingCpu || (m.HearingCard && m.Nvidia != null);
        var on = card && m.HearingCard ? "on the graphics card" : m.HearingCpu ? "on the processor" : "";
        Add(Offline, "Offline hearing", heard, on, "Speech isn't understood without the internet until it is downloaded.", "Download", "part:" + (card ? "hearing" : "hearing.cpu"));
        if (card && !m.HearingCard && m.HearingCpu) made.Add(new(Offline, "Faster hearing on the graphics card", "optional", "", "This PC's card can do it faster and more exactly.", "Download", "part:hearing"));
        Add(Offline, "Offline voice", m.OfflineVoice, "", "Speaks English and Hindi without the internet. Turkish uses the Windows voice.", "Download", "part:voice", optional: true);
        Add(Offline, "Natural Turkish voice", m.VoiceHere, "", m.Voice == "windows" ? "Turkish answers use the Windows voice without the internet." : "The chosen voice isn't downloaded yet.", "Download",
            "part:voice.tr" + (piper ? "." + m.Voice[6..] : ""), optional: m.Voice == "windows");
        Add(Offline, "Offline AI", m.Mind, "", "Needs an NVIDIA card with 6 GB or more. An online AI does the same work.", "See the sizes", "page:Offline", optional: true);
        Add(Offline, "Room on the disk", m.FreeGb >= 3, $"{m.FreeGb:0} GB", "Less than 3 GB is free where the large files are kept.", "Choose another folder", "page:Offline");

        Add(Online, "Internet", m.Internet, "", "Google's address doesn't answer. Online talking and search need it.", "Network settings", "ms-settings:network");
        // A key that is there may still be wrong, so it can be tried from the same line.
        if (m.GeminiKey) made.Add(new(Online, "Gemini key", "ok", "", "", "Try it", "try:gemini"));
        else Add(Online, "Gemini key", false, "", "The natural talking voice needs it. It has a free tier.", "Enter the key", "page:AI", optional: m.AnyAi || m.Mind);
        return made;
    }

    public static async Task<List<Check>> Look(Kernel k)
    {
        var (nvidia, gb, driver) = await Task.Run(Nvidia);
        async Task<int> Count(global::Windows.Devices.Enumeration.DeviceClass c) { try { return (await global::Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(c)).Count(d => d.IsEnabled); } catch (Exception e) { Log.Error("devices", e); return 0; } }
        bool Has(string id) => Parts.Has(Parts.Standard.Single(p => p.Id == id));
        bool Turkish() { try { return new WindowsVoice().Speaks("tr"); } catch (Exception e) { Log.Error("voices", e); return false; } }
        double free = 0; try { free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Paths.Models))!).AvailableFreeSpace / 1e9; } catch (Exception e) when (e is IOException or ArgumentException) { }
        return Judge(new(Environment.OSVersion.Version.Build, Parts.Runtime, Cards(), nvidia, gb, driver, Has("hearing"), Has("hearing.cpu"),
            Parts.Standard.Any(p => p.Id.StartsWith("mind.") && Parts.Has(p)) || k.Settings.Get("mind.path") is { Length: > 0 } own && File.Exists(own),
            Has("voice"), Turkish(), await Count(global::Windows.Devices.Enumeration.DeviceClass.AudioCapture), await Count(global::Windows.Devices.Enumeration.DeviceClass.AudioRender), MicrophoneAllowed(),
            File.Exists(Where.Audio("silero_vad.onnx")) && File.Exists(Where.Kws("tokens.txt")), k.Secrets.Has("gemini"), k.Cortex.Available(), await Reachable(), OnPath("ffmpeg.exe"), free, AppControlOn(), Espeak.Find() != null, k.Settings.Get("voice.local.tr", "windows"), VoiceHere(k.Settings.Get("voice.local.tr", "windows")),
            File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe"))));
    }

    static (string?, double, string?) Nvidia()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"), "--query-gpu=name,memory.total,driver_version --format=csv,noheader,nounits") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
            var l = p.StandardOutput.ReadLine()?.Split(','); p.WaitForExit(4000);
            return l is [var name, var mb, var version] && double.TryParse(mb, System.Globalization.CultureInfo.InvariantCulture, out var m) ? (name.Trim(), Math.Round(m / 1024), version.Trim()) : (null, 0, null);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException) { return (null, 0, null); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Display { public int Size; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Card; public int Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")] static extern bool EnumDisplayDevices(string? device, int index, ref Display d, int flags);
    static string[] Cards()
    {
        var found = new List<string>(); var d = new Display { Size = Marshal.SizeOf<Display>() };
        for (var i = 0; EnumDisplayDevices(null, i, ref d, 0); i++) { if ((d.Flags & 8) == 0 && !found.Contains(d.Card)) found.Add(d.Card); d.Size = Marshal.SizeOf<Display>(); } // 8: a mirroring driver, not a card
        return [.. found];
    }

    static bool MicrophoneAllowed()
    {
        const string key = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";
        bool Denied(RegistryKey root, string at) { using var k = root.OpenSubKey(at); return k?.GetValue("Value") as string == "Deny"; }
        return !(Denied(Registry.LocalMachine, key) || Denied(Registry.CurrentUser, key) || Denied(Registry.CurrentUser, key + @"\NonPackaged"));
    }

    /// <summary>The chosen Turkish voice is on this PC; with Windows' own chosen, whether any natural one is.</summary>
    static bool VoiceHere(string chosen) => TurkishTalk.Choice(chosen).Engine != "windows" ? TurkishTalk.HasModel(chosen)
        : new[] { "atlas:0", "piper:fettah", "piper:fahrettin", "piper:dfki" }.Any(TurkishTalk.HasModel);

    static bool AppControlOn() { using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\CI\Policy"); return k?.GetValue("VerifiedAndReputablePolicyState") is 1; }

    static async Task<bool> Reachable()
    {
        try { using var c = new TcpClient(); using var soon = new CancellationTokenSource(TimeSpan.FromSeconds(3)); await c.ConnectAsync("generativelanguage.googleapis.com", 443, soon.Token); return true; }
        catch (Exception e) when (e is SocketException or OperationCanceledException) { return false; }
    }

    static bool OnPath(string exe) => (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Append(AppContext.BaseDirectory).Any(d => File.Exists(Path.Combine(d.Trim('"'), exe)));
}
