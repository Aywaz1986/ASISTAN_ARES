using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Atlas.Service;

/// <summary>A command for PowerShell or CMD, and the folder it is to run in, as the owner named it.</summary>
public sealed record ShellCommand(bool Cmd, string? Folder, string Text)
{
    public string Shell => Cmd ? "CMD" : "PowerShell";
    /// <summary>The way it is written as a step of a skill.</summary>
    public string Step => $"{(Cmd ? "cmd" : "powershell")}{(Folder is { Length: > 0 } f ? $" [{f}]" : "")}: {Text}";
}

/// <summary>
/// The owner's commands. They only ever come from the owner's own words, clipboard or saved skills: no AI has a tool
/// for this. Every run is shown in full and approved on screen, and nothing asks for administrator rights.
/// </summary>
public static partial class Commands
{
    public const int MostLetters = 1000, MostLines = 15;

    [GeneratedRegex(@"^(?<sh>komut|(?:powershell|cmd)(?:\s+komutu)?)(?:\s*\[(?<dir>[^\]\r\n]+)\])?\s*:\s*(?<c>.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline)] private static partial Regex Written();
    /// <summary>"komut: …", "cmd: …", "powershell [C:\x]: …" — a skill step, or typed as it is.</summary>
    public static ShellCommand? Parse(string step)
    {
        var m = Written().Match(step.Trim());
        return m.Success ? new(m.Groups["sh"].Value.StartsWith("cmd", StringComparison.OrdinalIgnoreCase), m.Groups["dir"].Success ? m.Groups["dir"].Value.Trim() : null, Clean(m.Groups["c"].Value)) : null;
    }

    const string In = @"(?:klasöründe|klasorunde|klasörünün içinde|dizininde|dosyasının klasöründe|dosyasinin klasorunde)";
    const string With = @"(?:(?<sh>cmd|powershell|komut istemi)(?:['’]?(?:de|da|te|ta)|nde)?\s+)?";
    [GeneratedRegex(@"^(?:(?<dir>.+?)\s+" + In + @"\s+)?" + With + @"(?:(?:şu|su|bu|kopyaladığım|kopyaladigim|kopyalanan|panodaki)\s+)?komutu\s+(?:(?<dir>.+?)\s+" + In + @"\s+)?" + With + @"(?:çalıştır|calistir)(?:\s*:\s*(?<c>.+))?$", RegexOptions.IgnoreCase | RegexOptions.Singleline)] private static partial Regex Asked();
    [GeneratedRegex(@"^(?<dir>.+?)\s+" + In + @"\s+(?<rest>(?:komut|powershell|cmd)(?:\s+komutu)?\s*:.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline)] private static partial Regex Placed();

    // “dir cmd komutu olarak çalıştır”, “get-date cmd de çalıştır”, “Get-Process komutunu çalıştır”.
    [GeneratedRegex(@"^(?:(?<dir>.+?)\s+" + In + @"\s+)?(?<c>.+?)(?:\s+komutunu)?\s+(?<sh>cmd|powershell|komut istemi)(?:['’]?(?:de|da|te|ta)|\s+(?:de|da|te|ta)|nde)?(?:\s+komutu)?(?:\s+olarak)?\s+(?:çalıştır|calistir)$|^(?<c>(?:get|set|dir|ipconfig|ping|tasklist|systeminfo|netstat|whoami|hostname|ver)(?:[ -][^\s]+){0,3}?)\s+(?<sh>cmd|powershell)['’]?(?:yi|yı|i|ı)\s+(?:çalıştır|calistir)$", RegexOptions.IgnoreCase)] private static partial Regex Shelled();
    [GeneratedRegex(@"^(?:(?<dir>.+?)\s+" + In + @"\s+)?(?<c>.+?)\s+komutunu\s+(?:çalıştır|calistir)$", RegexOptions.IgnoreCase)] private static partial Regex Named();
    [GeneratedRegex(@"^(?:(?:bu|şu|su|o|bir|aynı|ayni|son|kod|komut|kopyaladığım|panodaki)\s*)+$", RegexOptions.IgnoreCase)] private static partial Regex Pointing();

    [GeneratedRegex(@"^get[ -](?<n>[A-Za-z]+)$", RegexOptions.IgnoreCase)] private static partial Regex Cmdlet();

    // “Get-Date'i CMD'de başlat”, “PowerShell'de ipconfig /all çalıştır”: only words that can be nothing but a command.
    [GeneratedRegex(@"^(?:(?<sh>cmd|powershell|komut istemi)(?:['’]?(?:de|da|te|ta)|nde)\s+)?(?<c>get[ -][a-z]+|(?:ipconfig|whoami|hostname|systeminfo|tasklist|netstat|dir)(?:\s+/[a-z]+)?|ping\s+[\w.\-]+)(?:['’](?:y?[iıuü]))?(?:\s+komutunu)?(?:\s+(?<sh>cmd|powershell|komut istemi)(?:['’]?(?:de|da|te|ta)|nde))?\s+(?:çalıştır|calistir|başlat|baslat)$", RegexOptions.IgnoreCase)] private static partial Regex Plainly();

    /// <summary>A request to run something. Text is empty when it is to be taken from the clipboard.</summary>
    public static ShellCommand? Read(string said)
    {
        var t = said.Trim();
        if (Parse(t) is { } written) return written;
        if (Placed().Match(t) is { Success: true } p && Parse(p.Groups["rest"].Value) is { } there) return there with { Folder = p.Groups["dir"].Value.Trim() };
        var m = Asked().Match(t); if (!m.Success) m = Asked().Match(t.TrimEnd('.', '!', '?'));
        if (!m.Success)
        {
            var bare = t.TrimEnd('.', '!', '?'); m = Plainly().Match(bare); if (!m.Success) m = Shelled().Match(bare); if (!m.Success) m = Named().Match(bare);
            if (!m.Success) return null;
            var what = m.Groups["c"].Value.Trim().TrimEnd('.', ',');
            var shell = m.Groups["sh"].Value;
            // “Get Date” as it is heard is Get-Date, and CMD has no Get- commands.
            var got = Cmdlet().Match(what); if (got.Success) what = "Get-" + got.Groups["n"].Value;
            return new(!got.Success && shell.Length > 0 && !shell.StartsWith("power", StringComparison.OrdinalIgnoreCase), m.Groups["dir"].Success ? m.Groups["dir"].Value.Trim() : null, Pointing().IsMatch(what) ? "" : Clean(what));
        }
        var dir = m.Groups["dir"].Success ? m.Groups["dir"].Value.Trim() : null;
        var cmd = m.Groups["sh"].Value is { Length: > 0 } sh && !sh.StartsWith("power", StringComparison.OrdinalIgnoreCase);
        return new(cmd, dir, m.Groups["c"].Success ? Clean(m.Groups["c"].Value) : "");
    }

    [GeneratedRegex(@"^(?:PS [^>\r\n]*> ?|[A-Za-z]:\\[^>\r\n]*> ?|[>$] )", RegexOptions.Multiline)] private static partial Regex Prompt();
    /// <summary>What is copied from a page often brings code fences and the prompt along.</summary>
    public static string Clean(string text)
    {
        var lines = text.Replace("\r", "").Split('\n').Where(x => !x.TrimStart().StartsWith("```", StringComparison.Ordinal));
        return Prompt().Replace(string.Join("\n", lines), "").Trim();
    }

    [GeneratedRegex(@"(?<![\w-])(?:runas|gsudo|sudo)(?![\w-])|-verb\s*:?\s*[""']?runas", RegexOptions.IgnoreCase)] private static partial Regex Admin();
    /// <summary>Why this will not be run at all, or null.</summary>
    public static string? Refusal(string text)
    {
        if (text.Length == 0) return "Çalıştıracak bir komut yok.";
        if (text.Length > MostLetters || text.Split('\n').Length > MostLines) return $"Komut çok uzun: onay kartında tamamını gösteremediğim komutu çalıştırmam (en çok {MostLetters} harf, {MostLines} satır).";
        // Characters that don't show, or that turn the reading order round, would make the card lie.
        if (text.Any(c => c is not ('\n' or '\t') && (char.IsControl(c) || c is >= '\u200B' and <= '\u200F' or >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069'))) return "Komutta görünmeyen karakterler var, çalıştırmadım.";
        return Admin().IsMatch(text) ? "Bu komut yönetici yetkisi istiyor. Yönetici olarak komut çalıştırmıyorum." : null;
    }

    [GeneratedRegex(@"(?<![\w-])(?:rm|del|erase|rd|ri|rmdir|format|diskpart|remove-\w+|clear-\w+|stop-process|spps|kill|taskkill|shutdown|stop-computer|restart-computer|reg\s+delete|move|mv|move-item|set-itemproperty|git\s+(?:reset\s+--hard|clean|push\s+.*(?:--force|-f\b)))(?![\w-])", RegexOptions.IgnoreCase)] private static partial Regex Harmful();
    public static bool Destructive(string text) => Harmful().IsMatch(text);

    /// <summary>A plain hint for the failures that come up most.</summary>
    public static string Hint(string output) =>
        Regex.IsMatch(output, "is not recognized|tanınmıyor|CommandNotFound", RegexOptions.IgnoreCase) ? "İpucu: komut bulunamadı. Program kurulu mu, adı doğru yazılmış mı bakın; CMD komutuysa “cmd'de” deyin." :
        Regex.IsMatch(output, "access is denied|erişim engellendi|UnauthorizedAccess|PermissionDenied", RegexOptions.IgnoreCase) ? "İpucu: erişim reddedildi. Yönetici yetkisi gerektiriyor olabilir; ben yönetici olarak çalıştırmam." :
        Regex.IsMatch(output, "cannot find (?:the )?(?:path|file)|bulunamıyor|bulamıyor|PathNotFound|does not exist", RegexOptions.IgnoreCase) ? "İpucu: dosya ya da klasör bulunamadı. “… klasöründe komutu çalıştır” diyerek yeri belirtin." : "";

    static readonly Dictionary<string, Func<string, string>> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["masaüstü"] = h => Special(Environment.SpecialFolder.DesktopDirectory, h, "Desktop"), ["masaustu"] = h => Special(Environment.SpecialFolder.DesktopDirectory, h, "Desktop"),
        ["belgeler"] = h => Special(Environment.SpecialFolder.MyDocuments, h, "Documents"), ["belgelerim"] = h => Special(Environment.SpecialFolder.MyDocuments, h, "Documents"),
        ["indirilenler"] = h => Path.Combine(h, "Downloads"), ["resimler"] = h => Special(Environment.SpecialFolder.MyPictures, h, "Pictures"),
        ["müzik"] = h => Special(Environment.SpecialFolder.MyMusic, h, "Music"), ["videolar"] = h => Special(Environment.SpecialFolder.MyVideos, h, "Videos"),
    };
    static string Special(Environment.SpecialFolder f, string home, string name) => Environment.GetFolderPath(f) is { Length: > 0 } p ? p : Path.Combine(home, name);

    /// <summary>
    /// The folders a name can mean: a full path, one of the usual places, or folders (or a file's folder) of that name
    /// found under the usual places, three levels deep.
    /// </summary>
    public static List<string> Places(string? named, string home)
    {
        if (string.IsNullOrWhiteSpace(named)) return [home];
        var n = named.Trim().Trim('"', '“', '”', '\'');
        n = Regex.Replace(n, @"['’](?:n[ıiuü]n|[ıiuü]n)$", "");
        if (Path.IsPathFullyQualified(n)) return Directory.Exists(n) ? [Path.GetFullPath(n)] : File.Exists(n) ? [Path.GetDirectoryName(Path.GetFullPath(n))!] : [];
        if (Known.TryGetValue(n, out var usual) || Known.TryGetValue(n.ToLower(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), out usual)) return [usual(home)];
        var want = Fold(n); var found = new List<string>(); var watch = Stopwatch.StartNew();
        var level = new List<string> { Special(Environment.SpecialFolder.DesktopDirectory, home, "Desktop"), Special(Environment.SpecialFolder.MyDocuments, home, "Documents"), Path.Combine(home, "Downloads"), home };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // A whole level is looked at before the next, so that two of the same name at one depth are both seen.
        for (var depth = 0; depth < 3 && found.Count == 0 && watch.Elapsed.TotalSeconds < 6; depth++)
        {
            var next = new List<string>();
            foreach (var at in level)
            {
                if (watch.Elapsed.TotalSeconds >= 6) break;
                try
                {
                    foreach (var d in Directory.EnumerateDirectories(at))
                    {
                        if (Path.GetFileName(d).StartsWith('.') || !seen.Add(d)) continue;
                        if (Fold(Path.GetFileName(d)) == want) found.Add(d); next.Add(d);
                    }
                    if (n.Contains('.')) foreach (var f in Directory.EnumerateFiles(at)) if (Fold(Path.GetFileName(f)) == want) found.Add(at);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            level = next;
        }
        return [.. found.Distinct(StringComparer.OrdinalIgnoreCase)];
    }
    static string Fold(string s) => Regex.Replace(s.Replace('İ', 'i').Replace('I', 'i').Replace('ı', 'i').ToLowerInvariant(), @"\s+", " ").Trim();

    public static async Task<(int Code, string Output, bool TimedOut)> Run(ShellCommand command, string folder, TimeSpan limit, CancellationToken c)
    {
        var lines = command.Text.Replace("\r", "").Replace("\n", "\r\n"); string? script = null;
        var i = new ProcessStartInfo { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = folder };
        try
        {
            if (command.Cmd)
            {
                i.FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe");
                if (!command.Text.Contains('\n')) i.Arguments = $"/d /s /c \"chcp 65001 >nul & {command.Text}\"";
                else { script = Temp(".cmd"); File.WriteAllText(script, "@echo off\r\nchcp 65001 >nul\r\n" + lines + "\r\n", new UTF8Encoding(false)); i.Arguments = $"/d /s /c \"\"{script}\"\""; }
            }
            else
            {
                script = Temp(".ps1");
                File.WriteAllText(script, "[Console]::OutputEncoding=[Text.Encoding]::UTF8\r\n$ProgressPreference='SilentlyContinue'\r\ntrap { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }\r\n" + lines + "\r\n$__ok=$?\r\nif ($LASTEXITCODE) { exit $LASTEXITCODE }\r\nif (-not $__ok) { exit 1 }\r\n", new UTF8Encoding(true));
                i.FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
                foreach (var a in new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", script }) i.ArgumentList.Add(a);
            }
            var said = new StringBuilder();
            void Keep(object _, DataReceivedEventArgs e) { if (e.Data == null) return; lock (said) { said.AppendLine(e.Data); if (said.Length > 20_000) said.Remove(0, said.Length - 10_000); } }
            using var p = new Process { StartInfo = i };
            p.OutputDataReceived += Keep; p.ErrorDataReceived += Keep;
            p.Start(); p.StandardInput.Close(); // nothing can be typed to it, so a question ends it instead of hanging
            p.BeginOutputReadLine(); p.BeginErrorReadLine();
            var watch = Stopwatch.StartNew(); var late = false;
            while (!p.HasExited)
            {
                if (c.IsCancellationRequested || watch.Elapsed > limit) { late = !c.IsCancellationRequested; try { p.Kill(true); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { } break; }
                await Task.Delay(100, CancellationToken.None);
            }
            // A program it started may keep the pipes open; the rest of the output gets a moment and no more.
            await Task.WhenAny(p.WaitForExitAsync(CancellationToken.None), Task.Delay(1500, CancellationToken.None));
            c.ThrowIfCancellationRequested();
            lock (said) return (p.HasExited ? p.ExitCode : -1, said.ToString().Trim(), late);
        }
        finally { if (script != null) try { File.Delete(script); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }
    static string Temp(string ext) => Path.Combine(Path.GetTempPath(), "atlas-komut-" + Guid.NewGuid().ToString("n") + ext);

    /// <summary>The text on the clipboard, or null.</summary>
    public static string? Clipboard()
    {
        for (var tries = 0; tries < 5; tries++)
        {
            if (!OpenClipboard(0)) { Thread.Sleep(60); continue; } // another program is holding it
            try
            {
                var h = GetClipboardData(13); if (h == 0) return null; // Unicode text
                var p = GlobalLock(h); if (p == 0) return null;
                try { return Marshal.PtrToStringUni(p); } finally { GlobalUnlock(h); }
            }
            finally { CloseClipboard(); }
        }
        return null;
    }
    [DllImport("user32.dll")] static extern bool OpenClipboard(nint owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern nint GetClipboardData(uint format);
    [DllImport("kernel32.dll")] static extern nint GlobalLock(nint h);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(nint h);
}
