using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Store;
using Atlas.Service;
using SherpaOnnx;

namespace Atlas.Voice;

/// <summary>The helper program eSpeak NG, which tells the Piper voices how Turkish is pronounced. It runs on its own and is never linked in.</summary>
public static class Espeak
{
    public static string? Find() => new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
        .Select(f => Path.Combine(Environment.GetFolderPath(f), "eSpeak NG", "espeak-ng.exe")).FirstOrDefault(File.Exists);

    /// <summary>The text cut at its punctuation, which the voice needs and eSpeak leaves out. A mark inside a number (14:30, 2,5) doesn't cut.</summary>
    public static List<(string Words, string Mark)> Pieces(string text) =>
        [.. Regex.Split(text.Replace('\n', ' '), @"([.,!?;:](?!\d))").Chunk(2).Select(p => (p[0].Trim(), p.Length > 1 ? p[1] : "")).Where(p => p.Item1.Length > 0)];

    public static async Task<string> Phonemes(string text, CancellationToken c)
    {
        var exe = Find() ?? throw new InvalidOperationException("eSpeak NG isn't installed.");
        var made = new StringBuilder(); var said = Path.GetTempFileName(); var heard = Path.GetTempFileName();
        try
        {
            foreach (var (words, mark) in Pieces(text))
            {
                await File.WriteAllTextAsync(said, words, new UTF8Encoding(false), c);
                var i = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true };
                foreach (var a in (string[])["-q", "--ipa", "-v", "tr", "-b", "1", "-f", said, "--phonout=" + heard]) i.ArgumentList.Add(a);
                using var p = Process.Start(i)!; await p.WaitForExitAsync(c);
                // A word of another language comes marked "(en)"; the marks are not sounds.
                var sounds = Regex.Replace(Regex.Replace(await File.ReadAllTextAsync(heard, c), @"\([a-z-]+\)", ""), @"\s+", " ").Trim();
                if (sounds.Length > 0) made.Append(sounds).Append(mark).Append(' ');
            }
        }
        finally { File.Delete(said); File.Delete(heard); }
        return made.ToString().Trim();
    }
}

/// <summary>Natural Turkish voices on this PC: Supertonic's ten, or one of three Piper voices. Windows' own voice stays the fallback.</summary>
public sealed class TurkishTalk(Settings settings) : ITalk, IDisposable
{
    public const string Supertonic = "sherpa-onnx-supertonic-3-tts-int8-2026-05-11";
    OfflineTts? _t; string _loaded = ""; readonly SemaphoreSlim _gate = new(1); long _used;

    public string Id => "turkish";
    public static string Folder(string name) => Path.Combine(Paths.Models, "audio", name);
    /// <summary>"atlas:3" is Supertonic's voice 3, "piper:fettah" a Piper voice, anything else Windows' own.</summary>
    public static (string Engine, int Number, string Name) Choice(string? setting) => setting?.Split(':', 2) switch
    {
        ["atlas", var n] when int.TryParse(n, out var i) && i is >= 0 and < 10 => ("atlas", i, ""),
        ["piper", var n] when n is "fettah" or "fahrettin" or "dfki" => ("piper", 0, n),
        _ => ("windows", 0, ""),
    };
    (string Engine, int Number, string Name) Chosen => Choice(settings.Get("voice.local.tr", "windows"));
    static string Piper(string name) => Path.Combine(Folder($"vits-piper-tr_TR-{name}-medium"), $"tr_TR-{name}-medium.onnx");
    public static bool HasModel(string? setting) => Choice(setting) switch
    {
        ("atlas", _, _) => File.Exists(Path.Combine(Folder(Supertonic), "voice.bin")),
        ("piper", _, var n) => File.Exists(Piper(n)),
        _ => true,
    };
    public bool Available => Chosen.Engine != "windows" && HasModel(settings.Get("voice.local.tr", "windows")) && (Chosen.Engine != "piper" || Espeak.Find() != null);

    void Load((string Engine, int Number, string Name) v)
    {
        var want = v.Engine == "atlas" ? "atlas" : v.Name; if (_t != null && _loaded == want) return;
        _t?.Dispose(); _t = null; var c = new OfflineTtsConfig(); var m = c.Model; m.NumThreads = Math.Clamp(Environment.ProcessorCount / 2, 2, 4); m.Provider = "cpu";
        if (v.Engine == "atlas")
        {
            string At(string f) => Path.Combine(Folder(Supertonic), f);
            m.Supertonic.DurationPredictor = At("duration_predictor.int8.onnx"); m.Supertonic.TextEncoder = At("text_encoder.int8.onnx"); m.Supertonic.VectorEstimator = At("vector_estimator.int8.onnx"); m.Supertonic.Vocoder = At("vocoder.int8.onnx");
            m.Supertonic.TtsJson = At("tts.json"); m.Supertonic.UnicodeIndexer = At("unicode_indexer.bin"); m.Supertonic.VoiceStyle = At("voice.bin");
        }
        else { m.Vits.Model = Piper(v.Name); m.Vits.Tokens = Path.Combine(Path.GetDirectoryName(Piper(v.Name))!, "tokens.txt"); }
        c.Model = m; _t = new(c); _loaded = want;
    }

    public async IAsyncEnumerable<float[]> Speak(string text, string lang, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken c)
    {
        var v = Chosen; var speed = (float)settings.Number("voice.speed", 1);
        // Written in capitals, the name may be spelled out letter by letter.
        foreach (var sentence in Regex.Split(text.Replace("ATLAS", "Atlas"), @"(?<=[.!?])\s+").Where(s => s.Any(char.IsLetterOrDigit)))
        {
            c.ThrowIfCancellationRequested(); var sounds = v.Engine == "piper" ? await Espeak.Phonemes(sentence, c) : "";
            float[] made; await _gate.WaitAsync(c);
            try
            {
                _used = Environment.TickCount64;
                made = await Task.Run(() =>
                {
                    Load(v); var g = new OfflineTtsGenerationConfig { Speed = speed };
                    if (v.Engine == "atlas") { g.Sid = v.Number; g.NumSteps = 8; g.Extra["lang"] = "tr"; } else g.PhonemeCodepoints = [[.. sounds.Select(x => (int)x)]];
                    var a = _t!.GenerateWithConfig(sentence, g, null); return Wav.Resample(a.Samples ?? [], a.SampleRate, Speaker.Rate);
                }, c);
            }
            finally { _gate.Release(); }
            yield return made;
        }
    }

    public void Trim(TimeSpan idle) { if (_t == null || Environment.TickCount64 - _used <= idle.TotalMilliseconds || !_gate.Wait(0)) return; try { _t?.Dispose(); _t = null; } finally { _gate.Release(); } }
    public void Dispose() { _t?.Dispose(); _t = null; }
}
