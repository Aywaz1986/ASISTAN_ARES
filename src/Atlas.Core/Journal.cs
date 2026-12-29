using System.Collections.Concurrent;
using System.IO.Compression;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Atlas.Core;

/// <summary>
/// The trace of a day while ATLAS is still being built: what the owner said and pressed, what ATLAS called, decided,
/// answered and got wrong, in the order it happened. It stays on this PC, never holds keystrokes, and hides
/// addresses, long numbers, keys and passwords.
/// </summary>
public static partial class Journal
{
    const long DayCap = 20_000_000; const int KeptDays = 14;
    static readonly BlockingCollection<string> Lines = new(8000);
    static Thread? _writer; static string? _folder; static (string Text, DateTime At) _last;
    public static volatile bool On = true;
    public static string? Folder => _folder;

    /// <summary>Nothing is written until the program says where; tests and tools never do.</summary>
    public static void Start(string folder)
    {
        _folder = folder; Directory.CreateDirectory(folder);
        foreach (var f in Directory.GetFiles(folder)) try { if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-KeptDays)) File.Delete(f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        if (_writer == null) { _writer = new(Drain) { IsBackground = true, Name = "journal" }; _writer.Start(); }
        Write("SÜRÜM", Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "bilinmiyor");
    }

    static void Drain()
    {
        foreach (var line in Lines.GetConsumingEnumerable())
        {
            var all = line; while (all.Length < 200_000 && Lines.TryTake(out var more)) all += more;
            try
            {
                var p = Path.Combine(_folder!, $"izleme-{DateTime.Now:yyyy-MM-dd}.log");
                if (!File.Exists(p) || new FileInfo(p).Length < DayCap) File.AppendAllText(p, all);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }

    public static void Write(string kind, string text, bool problem = false)
    {
        if (!On || _folder == null) return;
        Lines.TryAdd(Format(DateTime.Now, kind, text, problem));
    }

    public static string Format(DateTime at, string kind, string text, bool problem)
    {
        var body = Mask(text.Trim()); if (body.Length > 6000) body = body[..6000] + " …(kısaltıldı)";
        return $"{at:HH:mm:ss.fff} {(problem ? "[SORUN] " : "")}{kind,-8} {body.Replace("\r", "").Replace("\n", "\n              ")}{Environment.NewLine}";
    }

    /// <summary>The owner saying the same thing again within a minute usually means the first time didn't work.</summary>
    public static void Owner(string via, string text)
    {
        var said = text.Trim().ToLowerInvariant(); var again = said.Length > 3 && said == _last.Text && DateTime.UtcNow - _last.At < TimeSpan.FromMinutes(1);
        _last = (said, DateTime.UtcNow);
        Write("SİZ", $"({via}) “{text}”{(again ? " — aynı söz bir dakika içinde yinelendi" : "")}", again);
    }

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")] private static partial Regex Mail();
    [GeneratedRegex(@"(AIza[\w-]{20,}|gh[pousr]_\w{20,}|sk-[\w-]{20,}|ya29\.[\w-]{20,}|eyJ[\w-]{10,}\.[\w-]{10,}\.[\w-]+|(?<![\w/.-])(?=[\w-]*\d)(?=[\w-]*[A-Z])[\w-]{32,}(?![\w/.-]))")] private static partial Regex Key();
    [GeneratedRegex(@"\bTR\d{2}(\s?\d{4}){5}\s?\d{2}\b|\b\d{4}([ -]\d{4}){3}\b|(?<![\d.,₺])0\d{3}[ ]?\d{3}[ ]?\d{2}[ ]?\d{2}(?!\d)|(?<![\d.,₺=/-])\d{9,}(?![\d.,])")] private static partial Regex Number();
    [GeneratedRegex(@"(?<word>şifre(m|si|niz)?|parola(m|sı|nız)?|password|\bpin\b)(?<gap>\s*[:=]?\s+|\s*[:=]\s*)(?<secret>[^\s""”,}]+)", RegexOptions.IgnoreCase)] private static partial Regex Secret();

    public static string Mask(string s) => Secret().Replace(Number().Replace(Key().Replace(Mail().Replace(s, "[e-posta]"), "[anahtar]"), "[numara]"), "${word}${gap}[gizli]");

    /// <summary>One file with the trace and the program's own log, to attach to a conversation.</summary>
    public static string? Pack(string to, string? coreLog = null)
    {
        if (_folder == null) return null;
        Directory.CreateDirectory(to); var zip = Path.Combine(to, $"ATLAS kayit {DateTime.Now:yyyy-MM-dd HHmmss}.zip");
        using var z = ZipFile.Open(zip, ZipArchiveMode.Create);
        var since = DateTime.Now.AddDays(-2);
        foreach (var f in Directory.GetFiles(_folder).Where(f => File.GetLastWriteTime(f) > since).Concat(coreLog != null && File.Exists(coreLog) ? [coreLog] : []))
        {
            using var from = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var into = z.CreateEntry(Path.GetFileName(f)).Open(); from.CopyTo(into);
        }
        return zip;
    }
}
