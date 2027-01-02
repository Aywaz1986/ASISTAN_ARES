using System.Collections.Concurrent;
using System.IO.Compression;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Atlas.Core;

/// <summary>
/// The trace of a day while ATLAS is still being built: what the owner said and pressed, what ATLAS called, decided,
/// answered and got wrong, in the order it happened. It stays on this PC, never holds keystrokes, and hides
/// keys and passwords; addresses and long numbers too once <see cref="Building"/> is over.
/// </summary>
public static partial class Journal
{
    const long DayCap = 20_000_000; const int KeptDays = 14;
    static readonly BlockingCollection<string> Lines = new(8000);
    static Thread? _writer; static string? _folder; static (string Text, DateTime At) _last;
    public static volatile bool On = true;
    /// <summary>While ATLAS is being built, addresses and numbers are left readable so faults can be traced. Set to false before everyday use (DEVAM.md).</summary>
    public const bool Building = true;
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
        var body = Mask(text.Trim(), !Building); if (body.Length > 24000) body = body[..24000] + " …(kısaltıldı)";
        return $"{at:HH:mm:ss.fff} {(problem ? "[SORUN] " : "")}{kind,-8} {body.Replace("\r", "").Replace("\n", "\n              ")}{Environment.NewLine}";
    }

    static string _via = "";

    /// <summary>The owner saying the same thing again within a minute usually means the first time didn't work.</summary>
    public static void Owner(string via, string text)
    {
        var said = text.Trim().ToLowerInvariant(); // One sentence reaches the record twice when the live voice and ATLAS both hear it; that is not the owner repeating it.
        var bare = said.TrimEnd('.', '!', '?'); var echo = bare == _last.Text && via != _via && DateTime.UtcNow - _last.At < TimeSpan.FromSeconds(10);
        var again = !echo && bare.Length > 3 && bare == _last.Text && DateTime.UtcNow - _last.At < TimeSpan.FromMinutes(1);
        _last = (bare, DateTime.UtcNow); _via = via;
        var unhappy = Complaint(text);
        Write("SİZ", $"({via}) “{text}”{(again ? " — aynı söz bir dakika içinde yinelendi" : "")}{(unhappy ? " — şikâyet gibi" : "")}", again || unhappy);
    }

    /// <summary>Words the owner uses when something went wrong, so it is found even if nothing else noticed.</summary>
    public static bool Complaint(string said) => Unhappy().IsMatch(said);
    [GeneratedRegex(@"(?<!\w)(yanl[ıi]ş|olmad[ıi]|olmuyor|yapamad[ıi]n|yapm[ıi]yorsun|yapmad[ıi]n|açmad[ıi]n|açılmad[ıi]|kapanmad[ıi]|kapatmad[ıi]n|basmad[ıi]n|tıklamad[ıi]n|çalışmıyor|bulamad[ıi]n|anlamad[ıi]n|reddediyorum|hatalı|sorun var)(?!\w)", RegexOptions.IgnoreCase)] private static partial Regex Unhappy();

    /// <summary>Whether what a tool gave back means the thing asked for did not happen. Screen contents are never judged by their words.</summary>
    public static bool Trouble(string tool, string back)
    {
        if (tool is "screen_look" or "web_read" or "news_search" or "look_up") return false;
        if (back.StartsWith("NOT DONE") || back.StartsWith("Sent, but not confirmed") || back.StartsWith("Several ") || back.StartsWith("That number")) return true;
        var head = back.Length > 200 ? back[..200] : back;
        return head.Contains("I couldn't") || head.Contains("I can't see") || head.Contains("Couldn't close") || head.StartsWith("No tab fits") || head.Contains("so I didn't") || head.Contains("so I stopped");
    }

    [GeneratedRegex(@"^\d\d:\d\d:\d\d\.\d{3} ")] private static partial Regex Start_();

    /// <summary>Only what went wrong, each with what led up to it, so a long day can be read in one go.</summary>
    public static string Sift(IEnumerable<(string Name, string Text)> files, int before = 6, int after = 2)
    {
        var o = new System.Text.StringBuilder("ATLAS hata süzgeci: [SORUN] satırları, öncesi ve sonrasıyla. Tam kayıt izleme-*.log dosyalarında.\n"); int total = 0; var program = new Dictionary<string, int>();
        foreach (var (name, text) in files)
        {
            var lines = text.Replace("\r", "").Split('\n');
            if (!name.StartsWith("izleme-")) { foreach (var l in lines) { var at = l.IndexOf(" ERROR ", StringComparison.Ordinal); if (at < 0) at = l.IndexOf(" FATAL ", StringComparison.Ordinal); if (at >= 0) { var what = l[(at + 1)..]; program[what] = program.GetValueOrDefault(what) + 1; } } continue; }
            var entries = new List<List<string>>(); foreach (var l in lines) if (Start_().IsMatch(l)) entries.Add([l]); else if (entries.Count > 0 && l.Length > 0) entries[^1].Add(l);
            var bad = Enumerable.Range(0, entries.Count).Where(i => entries[i][0].Contains(" [SORUN] ")).ToList(); if (bad.Count == 0) continue;
            total += bad.Count; o.Append($"\n===== {name}: {bad.Count} sorun =====\n"); int shown = 0;
            foreach (var i in bad)
            {
                var from = Math.Max(shown, i - before); var to = Math.Min(entries.Count, i + after + 1); if (from >= to) continue; if (from > shown) o.Append("…\n");
                // The entry itself is given in full; its neighbours only by their first lines.
                for (int e = from; e < to; e++) foreach (var l in entries[e].Take(entries[e][0].Contains(" [SORUN] ") ? 30 : 3)) o.Append(l.Length > 400 ? l[..400] + "…" : l).Append('\n');
                shown = to;
            }
        }
        if (program.Count > 0) { o.Append("\n===== program günlüğü (core.log) hataları =====\n"); foreach (var (what, n) in program.OrderByDescending(x => x.Value).Take(40)) o.Append($"{n}×  {(what.Length > 300 ? what[..300] + "…" : what)}\n"); }
        o.Append($"\nToplam {total} sorun satırı.\n"); return o.ToString();
    }

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")] private static partial Regex Mail();
    [GeneratedRegex(@"(AIza[\w-]{20,}|gh[pousr]_\w{20,}|sk-[\w-]{20,}|ya29\.[\w-]{20,}|eyJ[\w-]{10,}\.[\w-]{10,}\.[\w-]+|(?<![\w/.-])(?=[\w-]*\d)(?=[\w-]*[A-Z])[\w-]{32,}(?![\w/.-]))")] private static partial Regex Key();
    [GeneratedRegex(@"\bTR\d{2}(\s?\d{4}){5}\s?\d{2}\b|\b\d{4}([ -]\d{4}){3}\b|(?<![\d.,₺])0\d{3}[ ]?\d{3}[ ]?\d{2}[ ]?\d{2}(?!\d)|(?<![\d.,₺=/-])\d{9,}(?![\d.,])")] private static partial Regex Number();
    [GeneratedRegex(@"(?<word>şifre(m|si|niz)?|parola(m|sı|nız)?|password|\bpin\b)(?<gap>\s*[:=]?\s+|\s*[:=]\s*)(?<secret>[^\s""”,}]+)", RegexOptions.IgnoreCase)] private static partial Regex Secret();

    /// <param name="all">Addresses and long numbers as well. Keys and passwords are hidden either way: they never help to find a fault.</param>
    public static string Mask(string s, bool all = true)
    {
        if (all) s = Mail().Replace(s, "[e-posta]");
        s = Key().Replace(s, "[anahtar]"); if (all) s = Number().Replace(s, "[numara]");
        return Secret().Replace(s, "${word}${gap}[gizli]");
    }

    /// <summary>One file with the trace and the program's own log, to attach to a conversation.</summary>
    public static string? Pack(string to, string? coreLog = null)
    {
        if (_folder == null) return null;
        Directory.CreateDirectory(to); var zip = Path.Combine(to, $"ATLAS kayit {DateTime.Now:yyyy-MM-dd HHmmss}.zip");
        using var z = ZipFile.Open(zip, ZipArchiveMode.Create);
        var since = DateTime.Now.AddDays(-2); var texts = new List<(string, string)>();
        foreach (var f in Directory.GetFiles(_folder).Where(f => File.GetLastWriteTime(f) > since).Concat(coreLog != null && File.Exists(coreLog) ? [coreLog] : []))
        {
            var name = Path.GetFileName(f);
            using var from = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var into = z.CreateEntry(name).Open();
            if (!f.EndsWith(".log", StringComparison.OrdinalIgnoreCase)) { from.CopyTo(into); continue; }
            // The program's own log is written as things are, so it is masked on its way out.
            using var read = new StreamReader(from); var text = read.ReadToEnd(); if (!name.StartsWith("izleme-")) text = Mask(text, !Building); texts.Add((name, text));
            var bytes = System.Text.Encoding.UTF8.GetBytes(text); into.Write(bytes);
        }
        { using var sum = z.CreateEntry("hatalar.txt").Open(); sum.Write(System.Text.Encoding.UTF8.GetBytes(Sift(texts.OrderBy(t => t.Item1)))); }
        return zip;
    }
}
