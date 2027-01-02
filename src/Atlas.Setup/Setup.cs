// The installer and the uninstaller. One file, compiled with the C# compiler that is part of Windows (C# 5, .NET Framework 4.8),
// so it runs on any Windows 10 or 11 PC without anything else. The installer carries the program as a zip inside itself.
// It needs no administrator rights: everything goes to the user's own account, and it removes only files it wrote itself.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ATLAS Setup")]
[assembly: AssemblyProduct("ATLAS")]
[assembly: AssemblyVersion("0.9.0.0")]
[assembly: AssemblyFileVersion("0.9.0.0")]

static class Setup
{
    // Turkish comes first; /EN shows English. This file stands alone, so it carries its own words: English sentence to Turkish.
    static bool _english;
    static readonly Dictionary<string, string> Turkish = new Dictionary<string, string>
    {
        { "This isn't an installed copy of ATLAS.", "Bu, ATLAS'ın kurulu bir kopyası değil." },
        { "ATLAS needs 64-bit Windows 11, or Windows 10 version 2004 or newer.", "ATLAS için 64 bit Windows 11 veya Windows 10 sürüm 2004 ya da daha yenisi gerekir." },
        { "That folder already has other files in it. Choose an empty one.", "Bu klasörde başka dosyalar var. Boş bir klasör seçin." },
        { "There isn't enough room on {0} ATLAS needs about {1} MB.", "{0} sürücüsünde yeterli yer yok. ATLAS yaklaşık {1} MB istiyor." },
        { "The installer is damaged. Download it again.", "Kurulum dosyası bozuk. Yeniden indirin." },
        { "Remove ATLAS", "ATLAS'ı kaldır" },
        { "ATLAS Setup", "ATLAS Kurulumu" },
        { "Remove it from this PC?", "Bu bilgisayardan kaldırılsın mı?" },
        { "Version {0}. A personal assistant for Windows.", "Sürüm {0}. Windows için kişisel asistan." },
        { "Install in", "Kurulacağı yer" },
        { "Change", "Değiştir" },
        { "Where should ATLAS be installed?", "ATLAS nereye kurulsun?" },
        { "Shortcut on the desktop", "Masaüstüne kısayol" },
        { "Start with Windows", "Windows ile başlat" },
        { "Open ATLAS when this is done", "Bitince ATLAS'ı aç" },
        { "Also delete my memory, saved keys and downloaded models", "Hafızamı, kayıtlı anahtarları ve indirilen modelleri de sil" },
        { "Files you made yourself are never touched.", "Kendi oluşturduğunuz dosyalara dokunulmaz." },
        { "No administrator rights needed. Nothing is sent anywhere.", "Yönetici izni gerekmez. Hiçbir yere bir şey gönderilmez." },
        { "Remove", "Kaldır" },
        { "Install", "Kur" },
        { "Removing.", "Kaldırılıyor." },
        { "Installing.", "Kuruluyor." },
        { "ATLAS and its data are gone.", "ATLAS ve verileri silindi." },
        { "ATLAS is removed. Your data is still in {0}", "ATLAS kaldırıldı. Verileriniz hâlâ burada: {0}" },
        { "ATLAS is installed. Find it in the Start menu.", "ATLAS kuruldu. Başlat menüsünde bulabilirsiniz." },
        { "Close", "Kapat" },
        { "Helper for the Piper Turkish voices.", "Piper Türkçe sesleri için yardımcı." },
        { "Fix what's missing", "Eksikleri gider" },
        { "Follow the windows that opened, then press Check again.", "Açılan pencerelerdeki adımları tamamlayın, sonra Yeniden denetle'ye basın." },
        { "FFmpeg", "FFmpeg" },
        { "Only for removing silence and making subtitles.", "Yalnız sessizlikleri atmak ve altyazı çıkarmak için." },
        { "Smart App Control", "Akıllı Uygulama Denetimi" },
        { "It is on and can block ATLAS, which isn't signed.", "Açık; imzasız olan ATLAS'ı engelleyebilir." },
        { "Microphone test", "Mikrofon denemesi" },
        { "Speak and watch the bar move.", "Konuşun ve çubuğun hareket ettiğini görün." },
        { "I hear you.", "Sizi duyuyorum." },
        { "Nothing yet. Speak a little louder.", "Henüz ses yok. Biraz daha yüksek konuşun." },
        { "The microphone couldn't be opened.", "Mikrofon açılamadı." },
        { "Play a sound", "Ses çal" },
        { "Before installing", "Kurulumdan önce" },
        { "Checking this PC before anything is installed.", "Bir şey kurulmadan önce bu bilgisayar denetleniyor." },
        { "Free disk space", "Boş disk alanı" },
        { "At least 2 GB is needed.", "En az 2 GB gerekir." },
        { "Internet connection", "İnternet bağlantısı" },
        { "Needed for the Gemini voice and the downloads.", "Gemini sesi ve indirmeler için gerekir." },
        { "No other copy running", "Çalışan başka kopya yok" },
        { "An older ATLAS or ITACHI is still running.", "Eski bir ATLAS veya ITACHI hâlâ çalışıyor." },
        { "Visual C++ runtime", "Visual C++ çalışma zamanı" },
        { "Speech needs it.", "Ses için gerekir." },
        { "Microphone", "Mikrofon" },
        { "Plug in or connect a microphone.", "Bir mikrofon takın veya bağlayın." },
        { "Microphone permission", "Mikrofon izni" },
        { "Allow desktop apps to use the microphone.", "Masaüstü uygulamalarının mikrofonu kullanmasına izin verin." },
        { "Speakers", "Hoparlör" },
        { "Plug in or connect speakers or a headset.", "Hoparlör veya kulaklık takın." },
        { "Turkish voice", "Türkçe ses" },
        { "Add Turkish under Speech so I can talk.", "Konuşabilmem için Konuşma ayarlarından Türkçeyi ekleyin." },
        { "Try the sound", "Sesi deneyin" },
        { "Listen for the sound, then speak and watch the input level.", "Sesi duyun, sonra konuşup giriş seviyesine bakın." },
        { "Sleep while plugged in", "Fişteyken uyku" },
        { "So that I can hear you, set it to Never.", "Sizi duyabilmem için Asla yapın." },
        { "Open", "Aç" },
        { "Get", "İndir" },
        { "Try", "Dene" },
        { "Stop it", "Kapat" },
        { "Check again", "Yeniden denetle" },
        { "Continue", "Devam" },
        { "Ready", "Hazır" },
        { "Missing", "Eksik" },
    };
    public static string T(string english) { string t; return !_english && Turkish.TryGetValue(english, out t) ? t : english; }

    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ATLAS"; const string List = "installed.txt";
    public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }
    public static string Home { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Atlas"); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ATLAS.lnk"); } }
    static string Desk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ATLAS.lnk"); } }
    static string Boot { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "ATLAS.lnk"); } }

    [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OS v);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OS { public int Size, Major, Minor, Build, Platform; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Pack; }
    static int Build() { var v = new OS(); v.Size = Marshal.SizeOf(v); return RtlGetVersion(ref v) == 0 ? v.Build : 0; }
    static Stream Payload() { return Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"); }

    // ATLAS-Setup.exe                        the normal window
    // ATLAS-Setup.exe /S [/D=folder] [/N]    without a window; /N leaves shortcuts and Windows' list of apps alone
    // Uninstall.exe [/S] [/ALL]               /ALL also deletes the memory, keys and downloaded models
    // Either one with /EN speaks English instead of Turkish.
    [STAThread] static int Main(string[] a)
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        _english = a.Contains("/EN"); var silent = a.Contains("/S"); var plain = a.Contains("/N"); var at = a.Where(x => x.StartsWith("/D=")).Select(x => x.Substring(3)).FirstOrDefault(); bool remove; using (var p = Payload()) remove = p == null;
        try
        {
            if (remove)
            {
                var here = a.Where(x => x.StartsWith("/FROM=")).Select(x => x.Substring(6)).FirstOrDefault();
                // A program can't delete itself while it runs, so a copy in the temporary folder does the work.
                if (here == null)
                {
                    here = Path.GetDirectoryName(Application.ExecutablePath); if (!File.Exists(Path.Combine(here, List))) throw new InvalidOperationException(Setup.T("This isn't an installed copy of ATLAS."));
                    var copy = Path.Combine(Path.GetTempPath(), "ATLAS-Uninstall-" + Guid.NewGuid().ToString("n").Substring(0, 8) + ".exe"); File.Copy(Application.ExecutablePath, copy);
                    Process.Start(new ProcessStartInfo(copy, "\"/FROM=" + here + "\" " + string.Join(" ", a)) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return 0; // and this one ends at once, or its own file could not go
                }
                if (silent) { Remove(here, a.Contains("/ALL"), plain); return 0; } Application.Run(new Window(true, here)); return 0;
            }
            if (!Environment.Is64BitOperatingSystem || Build() < 19041) throw new InvalidOperationException(Setup.T("ATLAS needs 64-bit Windows 11, or Windows 10 version 2004 or newer."));
            if (silent) { Install(at ?? Default(), !plain, !plain, false, delegate { }); return 0; }
            using (var first = new Checks()) if (first.ShowDialog() != DialogResult.OK) return 0;
            Application.Run(new Window(false, at ?? Default())); return 0;
        }
        catch (Exception e) { if (silent) { Console.Error.WriteLine(e.Message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "ATLAS-setup-error.txt"), e.ToString()); } else MessageBox.Show(e.Message, "ATLAS", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
    }

    public static string Default()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Key)) { var was = k == null ? null : k.GetValue("InstallLocation") as string; if (!string.IsNullOrEmpty(was) && File.Exists(Path.Combine(was, List))) return was; }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ATLAS");
    }
    /// <summary>Never mixes itself into a folder that already holds someone else's files.</summary>
    public static string Proper(string dir)
    {
        dir = Path.GetFullPath(dir.Trim()); if (File.Exists(Path.Combine(dir, List)) || !Directory.Exists(dir) || !Directory.EnumerateFileSystemEntries(dir).Any()) return dir;
        var own = Path.Combine(dir, "ATLAS"); if (File.Exists(Path.Combine(own, List)) || !Directory.Exists(own) || !Directory.EnumerateFileSystemEntries(own).Any()) return own; throw new InvalidOperationException(Setup.T("That folder already has other files in it. Choose an empty one."));
    }

    /// <summary>Asks a running copy to close, and only then ends what is left of it. Only programs from this very folder are touched.</summary>
    static void Quit(string dir)
    {
        var cli = Path.Combine(dir, "app", "atlas-cli.exe"); if (!File.Exists(cli)) cli = Path.Combine(dir, "app", Before.ToLowerInvariant() + "-cli.exe"); Func<List<Process>> mine = () => Process.GetProcesses().Where(p => { try { return p.MainModule.FileName.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) && p.Id != Process.GetCurrentProcess().Id; } catch { return false; } }).ToList();
        if (mine().Count == 0) return; if (File.Exists(cli)) try { using (var q = Process.Start(new ProcessStartInfo(cli, "quit") { UseShellExecute = false, CreateNoWindow = true })) q.WaitForExit(6000); } catch (System.ComponentModel.Win32Exception) { }
        for (int i = 0; i < 25 && mine().Count > 0; i++) Thread.Sleep(200); foreach (var p in mine()) try { p.Kill(); p.WaitForExit(4000); } catch (Exception e) { if (!(e is InvalidOperationException || e is System.ComponentModel.Win32Exception)) throw; }
    }

    // The program was called ITACHI before. An installed copy under that name is taken away, keeping the shortcuts the owner chose.
    const string Before = "ITACHI";
    static void RemoveBefore(string dir, ref bool desktop, ref bool startup)
    {
        var key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Before; string was;
        using (var k = Registry.CurrentUser.OpenSubKey(key)) was = k == null ? null : k.GetValue("InstallLocation") as string;
        if (string.IsNullOrEmpty(was)) return;
        var desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Before + ".lnk");
        var boot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Before + ".lnk");
        desktop |= File.Exists(desk); startup |= File.Exists(boot);
        Unlink(desk, was); Unlink(boot, was); Unlink(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Before + ".lnk"), was);
        var list = Path.Combine(was, List);
        if (!string.Equals(Path.GetFullPath(was).TrimEnd('\\'), dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) && File.Exists(list))
        {
            var root = Path.GetFullPath(was).TrimEnd('\\') + "\\"; Quit(was);
            foreach (var f in File.ReadAllLines(list).Where(x => x.Length > 0)) Delete(root, f); foreach (var log in new[] { "app\\spatial.log", "app\\shell.log" }) Delete(root, log);
            Delete(root, List); if (Directory.Exists(was) && !Directory.EnumerateFileSystemEntries(was).Any()) Directory.Delete(was);
        }
        Registry.CurrentUser.DeleteSubKeyTree(key, false);
    }

    public static void Install(string dir, bool menu, bool desktop, bool startup, Action<int> step)
    {
        dir = Proper(dir); var need = 0L; using (var s = Payload()) using (var z = new ZipArchive(s)) need = z.Entries.Sum(e => e.Length);
        var drive = new DriveInfo(Path.GetPathRoot(dir)); if (drive.AvailableFreeSpace < need + 200000000) throw new InvalidOperationException(string.Format(Setup.T("There isn't enough room on {0} ATLAS needs about {1} MB."), drive.Name, need / 1000000 + 200));
        var list = Path.Combine(dir, List); var before = File.Exists(list) ? File.ReadAllLines(list) : new string[0]; if (before.Length > 0) Quit(dir); Directory.CreateDirectory(dir); var root = dir.TrimEnd('\\') + "\\"; var now = new List<string>(); var done = 0L;
        // Written before the files, so that even an interrupted installation can be removed completely.
        using (var s = Payload()) using (var z = new ZipArchive(s))
        {
            foreach (var e in z.Entries) if (e.Name.Length > 0) now.Add(e.FullName.Replace('/', '\\')); File.WriteAllLines(list, before.Union(now).ToArray());
            foreach (var e in z.Entries)
            {
                if (e.Name.Length == 0) continue; var to = Path.GetFullPath(Path.Combine(dir, e.FullName.Replace('/', '\\'))); if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(Setup.T("The installer is damaged. Download it again."));
                Directory.CreateDirectory(Path.GetDirectoryName(to)); e.ExtractToFile(to, true); done += e.Length; step((int)(done * 100 / need));
            }
        }
        foreach (var old in before.Except(now, StringComparer.OrdinalIgnoreCase)) Delete(root, old); File.WriteAllLines(list, now.ToArray()); if (menu) RemoveBefore(dir, ref desktop, ref startup); var exe = Path.Combine(dir, "app", "AtlasSpatial.exe");
        if (!menu) return; Link(Menu, exe, ""); if (desktop) Link(Desk, exe, ""); if (startup) Link(Boot, exe, "--quiet-start --rest");
        using (var k = Registry.CurrentUser.CreateSubKey(Key))
        {
            var un = Path.Combine(dir, "Uninstall.exe"); k.SetValue("DisplayName", "ATLAS"); k.SetValue("DisplayVersion", Version); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", dir); k.SetValue("UninstallString", "\"" + un + "\""); k.SetValue("QuietUninstallString", "\"" + un + "\" /S"); k.SetValue("EstimatedSize", (int)(need / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static void Link(string at, string exe, string args)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell"); var shell = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { at }); Action<string, string> set = (n, v) => l.GetType().InvokeMember(n, BindingFlags.SetProperty, null, l, new object[] { v });
        set("TargetPath", exe); set("Arguments", args); set("WorkingDirectory", Path.GetDirectoryName(exe)); set("Description", "ATLAS"); l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }
    /// <summary>A shortcut is ours only if it leads into this folder.</summary>
    static void Unlink(string at, string dir)
    {
        if (!File.Exists(at)) return; var t = Type.GetTypeFromProgID("WScript.Shell"); var shell = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { at }); var to = l.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, l, null) as string ?? "";
        if (to.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) File.Delete(at);
    }

    static void Delete(string root, string f)
    {
        var p = Path.GetFullPath(Path.Combine(root, f)); if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return; for (int i = 0; File.Exists(p); i++) try { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); } catch (Exception e) { if (i > 15 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(200); }
        for (var d = Path.GetDirectoryName(p); d.Length >= root.Length && Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any(); d = Path.GetDirectoryName(d)) Directory.Delete(d);
    }

    public static void Remove(string dir, bool all, bool plain)
    {
        var list = Path.Combine(dir, List); if (!File.Exists(list)) throw new InvalidOperationException(Setup.T("This isn't an installed copy of ATLAS.")); var root = Path.GetFullPath(dir).TrimEnd('\\') + "\\"; Quit(dir);
        foreach (var f in File.ReadAllLines(list).Where(x => x.Length > 0)) Delete(root, f); foreach (var log in new[] { "app\\spatial.log", "app\\shell.log" }) Delete(root, log); Delete(root, List); if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        if (!plain) { Unlink(Menu, dir); Unlink(Desk, dir); Unlink(Boot, dir); Registry.CurrentUser.DeleteSubKeyTree(Key, false); }
        if (all && !plain) foreach (var home in new[] { Home, Path.Combine(Path.GetDirectoryName(Home), Before) }) foreach (var d in new[] { "data", "models" }) { var p = Path.Combine(home, d); if (Directory.Exists(p)) Directory.Delete(p, true); }
    }
}

/// <summary>What this PC is missing, shown before anything is installed. Only a full disk stops the installation; the rest can be put right later.</summary>
sealed class Checks : Form
{
    sealed class Item { public string Name, Note, Button; public bool? Ok; public bool Blocks; public Action Fix; }
    static readonly Color Ground = Color.FromArgb(10, 13, 18), Ice = Color.FromArgb(241, 246, 249), Mist = Color.FromArgb(169, 176, 181), Blue = Color.FromArgb(90, 190, 255), Amber = Color.FromArgb(245, 184, 92), Green = Color.FromArgb(110, 214, 150);
    [DllImport("winmm.dll")] static extern int waveInGetNumDevs();
    [DllImport("winmm.dll")] static extern int waveOutGetNumDevs();

    public Checks()
    {
        Text = Setup.T("ATLAS Setup"); AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(640, 640); BackColor = Ground; ForeColor = Ice; Font = new Font("Segoe UI", 10f); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoScroll = true;
        Fill();
    }

    void Fill()
    {
        foreach (var old in Controls.Cast<Control>().ToArray()) old.Dispose(); Controls.Clear(); AutoScrollPosition = new Point(0, 0);
        Say(Setup.T("Before installing"), 32, 18, 18, Ice); Say(Setup.T("Checking this PC before anything is installed."), 34, 56, 10, Mist);
        var y = 92; var blocked = false;
        var items = Look().ToList();
        foreach (var i in items)
        {
            var item = i; blocked |= item.Blocks && item.Ok == false;
            Say(item.Ok == null ? "•" : item.Ok.Value ? "✓" : "!", 34, y, 12, item.Ok == null ? Blue : item.Ok.Value ? Green : Amber);
            Say(item.Name + (item.Ok == null ? "" : ": " + Setup.T(item.Ok.Value ? "Ready" : "Missing")), 60, y, 10.5f, Ice);
            if (item.Ok != true) Say(item.Note, 60, y + 20, 9, Mist);
            if (item.Ok != true && item.Fix != null) Press(Setup.T(item.Button), 500, y + 4, 100, false).Click += delegate { try { item.Fix(); } catch (Exception e) { MessageBox.Show(this, e.Message, "ATLAS"); } };
            y += 44;
        }
        if (items.Any(i => i.Ok == false && i.Fix != null)) Press(Setup.T("Fix what's missing"), 32, y + 12, 180, false).Click += delegate { FixAll(items); };
        Press(Setup.T("Check again"), 322, y + 12, 150, false).Click += delegate { Fill(); };
        var go = Press(Setup.T("Continue"), 484, y + 12, 116, true); go.Enabled = !blocked; go.Click += delegate { DialogResult = DialogResult.OK; }; AcceptButton = go;
        ClientSize = new Size(640, Math.Min(y + 62, Screen.PrimaryScreen.WorkingArea.Height - 60));
    }

    Label Say(string t, int x, int y, float size, Color c) { var l = new Label { Text = t, Left = x, Top = y, AutoSize = true, ForeColor = c, Font = new Font("Segoe UI", size) }; Controls.Add(l); return l; }
    Button Press(string t, int x, int y, int w, bool main) { var b = new Button { Text = t, Left = x, Top = y, Width = w, Height = 32, FlatStyle = FlatStyle.Flat, ForeColor = main ? Ground : Ice, BackColor = main ? Blue : Ground }; b.FlatAppearance.BorderColor = main ? Blue : Color.FromArgb(60, 72, 86); Controls.Add(b); return b; }
    static void Start(string what) { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true }); }

    // Windows' own installer, in a window the owner can watch. A PC without it gets Microsoft's download instead.
    static void Winget(params string[] ids)
    {
        var there = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe"));
        if (there) Process.Start(new ProcessStartInfo("cmd.exe", "/k " + string.Join(" & ", ids.Select(i => "winget install -e --id " + i))) { UseShellExecute = true });
        else Start(ids[0].StartsWith("Microsoft") ? "https://aka.ms/vs/17/release/vc_redist.x64.exe" : ids[0].StartsWith("eSpeak") ? "https://github.com/espeak-ng/espeak-ng/releases" : "https://www.gyan.dev/ffmpeg/builds/");
    }

    /// <summary>Everything that can be put right by itself, then the first setting of Windows that only the owner can change.</summary>
    void FixAll(List<Item> items)
    {
        Func<string, bool> missing = name => items.Any(i => i.Name == name && i.Ok == false);
        var programs = new List<string>(); if (missing(Setup.T("Visual C++ runtime"))) programs.Add("Microsoft.VCRedist.2015+.x64"); if (missing("FFmpeg")) programs.Add("Gyan.FFmpeg"); if (missing("eSpeak NG")) programs.Add("eSpeak-NG.eSpeak-NG");
        try
        {
            foreach (var p in Running()) try { p.Kill(); p.WaitForExit(4000); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
            if (programs.Count > 0) Winget(programs.ToArray());
            if (missing(Setup.T("Microphone permission"))) Start("ms-settings:privacy-microphone"); else if (missing(Setup.T("Turkish voice"))) Start("ms-settings:speech"); else if (missing(Setup.T("Microphone")) || missing(Setup.T("Speakers"))) Start("ms-settings:sound");
            MessageBox.Show(this, Setup.T("Follow the windows that opened, then press Check again."), "ATLAS");
        }
        catch (Exception e) { MessageBox.Show(this, e.Message, "ATLAS"); }
        Fill();
    }
    static bool AppControlOn()
    {
        using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
        using (var k = root.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\CI\Policy")) return k != null && 1.Equals(k.GetValue("VerifiedAndReputablePolicyState"));
    }

    IEnumerable<Item> Look()
    {
        var free = new DriveInfo(Path.GetPathRoot(Setup.Home)).AvailableFreeSpace;
        yield return new Item { Name = Setup.T("Free disk space"), Note = Setup.T("At least 2 GB is needed."), Ok = free > 2000000000L, Blocks = true };
        yield return new Item { Name = Setup.T("Internet connection"), Note = Setup.T("Needed for the Gemini voice and the downloads."), Ok = System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable() };
        var running = Running();
        yield return new Item { Name = Setup.T("No other copy running"), Note = Setup.T("An older ATLAS or ITACHI is still running."), Ok = running.Count == 0, Button = "Stop it", Fix = delegate { foreach (var p in Running()) try { p.Kill(); p.WaitForExit(4000); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { } Fill(); } };
        var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
        yield return new Item { Name = Setup.T("Visual C++ runtime"), Note = Setup.T("Speech needs it."), Ok = File.Exists(Path.Combine(system, "vcruntime140.dll")) && File.Exists(Path.Combine(system, "msvcp140.dll")), Button = "Get", Fix = delegate { Winget("Microsoft.VCRedist.2015+.x64"); } };
        yield return new Item { Name = Setup.T("Microphone"), Note = Setup.T("Plug in or connect a microphone."), Ok = waveInGetNumDevs() > 0, Button = "Open", Fix = delegate { Start("ms-settings:sound"); } };
        yield return new Item { Name = Setup.T("Microphone permission"), Note = Setup.T("Allow desktop apps to use the microphone."), Ok = Allowed(), Button = "Open", Fix = delegate { Start("ms-settings:privacy-microphone"); } };
        yield return new Item { Name = Setup.T("Speakers"), Note = Setup.T("Plug in or connect speakers or a headset."), Ok = waveOutGetNumDevs() > 0, Button = "Open", Fix = delegate { Start("ms-settings:sound"); } };
        yield return new Item { Name = Setup.T("Turkish voice"), Note = Setup.T("Add Turkish under Speech so I can talk."), Ok = TurkishVoice(), Button = "Open", Fix = delegate { Start("ms-settings:speech"); } };
        yield return new Item { Name = Setup.T("Try the sound"), Note = Setup.T("Listen for the sound, then speak and watch the input level."), Button = "Try", Fix = delegate { using (var m = new Meter()) m.ShowDialog(this); } };
        var path = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        yield return new Item { Name = "FFmpeg", Note = Setup.T("Only for removing silence and making subtitles."), Ok = path.Any(d => File.Exists(d.Trim('"') + "\\ffmpeg.exe")), Button = "Get", Fix = delegate { Winget("Gyan.FFmpeg"); } };
        var espeak = new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }.Any(f => File.Exists(Path.Combine(Environment.GetFolderPath(f), @"eSpeak NG\espeak-ng.exe")));
        yield return new Item { Name = "eSpeak NG", Note = Setup.T("Helper for the Piper Turkish voices."), Ok = espeak, Button = "Get", Fix = delegate { Winget("eSpeak-NG.eSpeak-NG"); } };
        yield return new Item { Name = Setup.T("Smart App Control"), Note = Setup.T("It is on and can block ATLAS, which isn't signed."), Ok = !AppControlOn(), Button = "Open", Fix = delegate { Start("windowsdefender://appbrowser"); } };
        yield return new Item { Name = Setup.T("Sleep while plugged in"), Note = Setup.T("So that I can hear you, set it to Never."), Button = "Open", Fix = delegate { Start("ms-settings:powersleep"); } };
    }

    /// <summary>Programs of ours, under either name, still running from any folder.</summary>
    static List<Process> Running()
    {
        var names = new[] { "AtlasCore", "AtlasSpatial", "AtlasSettings", "AtlasCamera", "Atlas", "ItachiCore", "ItachiSpatial", "ItachiSettings", "Itachi" };
        return Process.GetProcesses().Where(p => { try { if (!names.Contains(p.ProcessName, StringComparer.OrdinalIgnoreCase)) return false; var at = Path.GetDirectoryName(p.MainModule.FileName); return File.Exists(Path.Combine(at, "atlas-cli.exe")) || File.Exists(Path.Combine(at, "itachi-cli.exe")) || p.ProcessName.EndsWith("Spatial", StringComparison.OrdinalIgnoreCase); } catch { return false; } }).ToList();
    }
    static bool Allowed()
    {
        foreach (var path in new[] { @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone", @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone\NonPackaged" })
            using (var k = Registry.CurrentUser.OpenSubKey(path)) if (k != null && string.Equals(k.GetValue("Value") as string, "Deny", StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }
    static bool TurkishVoice()
    {
        using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
        using (var k = root.OpenSubKey(@"SOFTWARE\Microsoft\Speech_OneCore\Voices\Tokens")) return k != null && k.GetSubKeyNames().Any(n => n.IndexOf("trTR", StringComparison.OrdinalIgnoreCase) >= 0);
    }
}

/// <summary>A live level from the microphone Windows uses, so the owner sees that they are heard. Nothing is kept.</summary>
sealed class Meter : Form
{
    [StructLayout(LayoutKind.Sequential)] struct Format { public ushort Tag, Channels; public uint Rate, Bytes; public ushort Align, Bits, Extra; }
    [StructLayout(LayoutKind.Sequential)] struct Header { public IntPtr Data; public uint Length, Recorded; public IntPtr User; public uint Flags, Loops; public IntPtr Next, Reserved; }
    [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr h, int device, ref Format f, IntPtr callback, IntPtr instance, int flags);
    [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr h, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr h, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr h, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInStart(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveInReset(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveInClose(IntPtr h);
    const int Bytes = 3200; // a tenth of a second
    IntPtr _in, _header, _data; readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 50 }; bool _heard;

    public Meter()
    {
        Text = Setup.T("Microphone test"); AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(440, 190); BackColor = Color.FromArgb(10, 13, 18); ForeColor = Color.FromArgb(241, 246, 249); Font = new Font("Segoe UI", 10.5f); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
        var say = new Label { Text = Setup.T("Speak and watch the bar move."), Left = 24, Top = 22, AutoSize = true }; var bar = new Panel { Left = 26, Top = 60, Width = 388, Height = 12, BackColor = Color.FromArgb(30, 38, 48) }; var fill = new Panel { Width = 0, Height = 12, BackColor = Color.FromArgb(90, 190, 255) }; bar.Controls.Add(fill);
        var verdict = new Label { Text = Setup.T("Nothing yet. Speak a little louder."), Left = 24, Top = 86, AutoSize = true, ForeColor = Color.FromArgb(169, 176, 181) };
        var sound = new Button { Text = Setup.T("Play a sound"), Left = 26, Top = 134, Width = 130, Height = 32, FlatStyle = FlatStyle.Flat }; sound.Click += delegate { System.Media.SystemSounds.Asterisk.Play(); };
        var close = new Button { Text = Setup.T("Close"), Left = 314, Top = 134, Width = 100, Height = 32, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.OK };
        Controls.AddRange(new Control[] { say, bar, verdict, sound, close }); CancelButton = close;
        if (!Open()) verdict.Text = Setup.T("The microphone couldn't be opened.");
        _timer.Tick += delegate
        {
            if (_in == IntPtr.Zero) return; var h = (Header)Marshal.PtrToStructure(_header, typeof(Header)); if ((h.Flags & 1) == 0) return;
            var top = 0; for (var i = 0; i + 1 < h.Recorded; i += 2) top = Math.Max(top, Math.Abs((int)Marshal.ReadInt16(_data, i)));
            fill.Width = Math.Min(bar.Width, (int)(bar.Width * Math.Sqrt(top / 32768.0))); if (top > 1500) _heard = true; if (_heard) verdict.Text = Setup.T("I hear you.");
            waveInAddBuffer(_in, _header, Marshal.SizeOf(typeof(Header)));
        };
        _timer.Start();
    }
    bool Open()
    {
        var f = new Format { Tag = 1, Channels = 1, Rate = 16000, Bytes = 32000, Align = 2, Bits = 16 }; if (waveInOpen(out _in, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) { _in = IntPtr.Zero; return false; }
        _data = Marshal.AllocHGlobal(Bytes); _header = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Header))); Marshal.StructureToPtr(new Header { Data = _data, Length = Bytes }, _header, false);
        var size = Marshal.SizeOf(typeof(Header)); return waveInPrepareHeader(_in, _header, size) == 0 && waveInAddBuffer(_in, _header, size) == 0 && waveInStart(_in) == 0;
    }
    protected override void Dispose(bool disposing)
    {
        _timer.Dispose();
        if (_in != IntPtr.Zero) { waveInReset(_in); waveInUnprepareHeader(_in, _header, Marshal.SizeOf(typeof(Header))); waveInClose(_in); _in = IntPtr.Zero; Marshal.FreeHGlobal(_header); Marshal.FreeHGlobal(_data); }
        base.Dispose(disposing);
    }
}

sealed class Window : Form
{
    static readonly Color Ground = Color.FromArgb(10, 13, 18), Ice = Color.FromArgb(241, 246, 249), Mist = Color.FromArgb(169, 176, 181), Blue = Color.FromArgb(90, 190, 255);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    readonly Label _say; readonly Button _go; readonly TextBox _dir; readonly CheckBox _a, _b, _c; readonly Panel _bar, _fill; readonly bool _remove; bool _busy, _done; string _at;

    public Window(bool remove, string dir)
    {
        _remove = remove; _at = dir; Text = remove ? Setup.T("Remove ATLAS") : Setup.T("ATLAS Setup"); AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(600, remove ? 300 : 430); BackColor = Ground; ForeColor = Ice; Font = new Font("Segoe UI", 10.5f); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Say("ATLAS", 40, 26, 24, Ice); Say(remove ? Setup.T("Remove it from this PC?") : string.Format(Setup.T("Version {0}. A personal assistant for Windows."), Setup.Version), 42, 78, 10.5f, Mist);
        if (!remove)
        {
            Say(Setup.T("Install in"), 42, 124, 10.5f, Mist); _dir = new TextBox { Text = dir, Left = 44, Top = 152, Width = 410, BackColor = Color.FromArgb(22, 28, 36), ForeColor = Ice, BorderStyle = BorderStyle.FixedSingle, AccessibleName = Setup.T("Install in") }; Controls.Add(_dir);
            var other = Press(Setup.T("Change"), 466, 148, 92, false); other.Click += delegate { using (var d = new FolderBrowserDialog { Description = Setup.T("Where should ATLAS be installed?") }) if (d.ShowDialog(this) == DialogResult.OK) try { _dir.Text = Setup.Proper(d.SelectedPath); } catch (Exception e) { _say.Text = e.Message; } };
            _a = Tick(Setup.T("Shortcut on the desktop"), 198, true); _b = Tick(Setup.T("Start with Windows"), 230, false); _c = Tick(Setup.T("Open ATLAS when this is done"), 262, true);
        }
        else { _a = Tick(Setup.T("Also delete my memory, saved keys and downloaded models"), 124, false); }
        _bar = new Panel { Left = 44, Top = ClientSize.Height - 122, Width = 512, Height = 4, BackColor = Color.FromArgb(30, 38, 48), Visible = false }; _fill = new Panel { Left = 0, Top = 0, Width = 0, Height = 4, BackColor = Blue }; _bar.Controls.Add(_fill); Controls.Add(_bar);
        _say = Say(remove ? Setup.T("Files you made yourself are never touched.") : Setup.T("No administrator rights needed. Nothing is sent anywhere."), 42, ClientSize.Height - 104, 10, Mist); _say.AutoSize = false; _say.Size = new Size(516, 44); _go = Press(remove ? Setup.T("Remove") : Setup.T("Install"), 418, ClientSize.Height - 54, 140, true); _go.Click += async delegate { await Go(); }; AcceptButton = _go;
        HandleCreated += delegate { int on = 1, ground = 0x120D0A; DwmSetWindowAttribute(Handle, 20, ref on, 4); DwmSetWindowAttribute(Handle, 35, ref ground, 4); }; FormClosing += (s, e) => { if (_busy) e.Cancel = true; };
    }
    Label Say(string t, int x, int y, float size, Color c) { var l = new Label { Text = t, Left = x, Top = y, AutoSize = true, ForeColor = c, Font = new Font("Segoe UI", size) }; Controls.Add(l); return l; }
    CheckBox Tick(string t, int y, bool on) { var c = new CheckBox { Text = t, Left = 44, Top = y, AutoSize = true, Checked = on, ForeColor = Ice }; Controls.Add(c); return c; }
    Button Press(string t, int x, int y, int w, bool main) { var b = new Button { Text = t, Left = x, Top = y, Width = w, Height = 34, FlatStyle = FlatStyle.Flat, ForeColor = main ? Ground : Ice, BackColor = main ? Blue : Ground }; b.FlatAppearance.BorderColor = main ? Blue : Color.FromArgb(60, 72, 86); Controls.Add(b); return b; }

    async Task Go()
    {
        if (_done) { Close(); return; } _busy = true; foreach (Control c in Controls) if (c is Button || c is CheckBox || c is TextBox) c.Enabled = false; _bar.Visible = !_remove; _say.ForeColor = Mist; _say.Text = _remove ? Setup.T("Removing.") : Setup.T("Installing."); Exception bad = null;
        try
        {
            if (_remove) { var all = _a.Checked; await Task.Run(() => Setup.Remove(_at, all, false)); _say.Text = all ? Setup.T("ATLAS and its data are gone.") : string.Format(Setup.T("ATLAS is removed. Your data is still in {0}"), Setup.Home); }
            else
            {
                _at = Setup.Proper(_dir.Text); _dir.Text = _at; bool desk = _a.Checked, boot = _b.Checked; var last = -1; Action<int> step = n => { if (n == last) return; last = n; BeginInvoke((Action)(() => _fill.Width = _bar.Width * n / 100)); };
                await Task.Run(() => Setup.Install(_at, true, desk, boot, step)); _say.Text = Setup.T("ATLAS is installed. Find it in the Start menu."); if (_c.Checked)
                {
                    var app = Path.Combine(_at, "app"); Process.Start(new ProcessStartInfo(Path.Combine(app, "AtlasSpatial.exe")) { UseShellExecute = false, WorkingDirectory = app });
                    // ATLAS's own check, with downloads and the key, follows the one the installer made.
                    var settings = Path.Combine(app, "AtlasSettings.exe"); if (File.Exists(settings)) Process.Start(new ProcessStartInfo(settings, "\"System check\"") { UseShellExecute = false, WorkingDirectory = app });
                }
            }
            _done = true; _go.Text = Setup.T("Close");
        }
        catch (Exception e) { bad = e; }
        if (bad != null) { _say.ForeColor = Color.FromArgb(245, 184, 92); _say.Text = bad.Message; foreach (Control c in Controls) c.Enabled = true; }
        _busy = false; _go.Enabled = true;
    }
}
