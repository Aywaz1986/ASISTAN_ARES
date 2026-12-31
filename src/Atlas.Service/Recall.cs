using System.Diagnostics;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Atlas.Core;
using Atlas.Core.Store;

namespace Atlas.Service;

/// <summary>A small multilingual model, run on the processor by llama.cpp, that only places text by its meaning. Nothing leaves this PC.</summary>
public sealed class LocalEmbedder : IEmbedder
{
    public const string File_ = "embed/bge-m3-q8_0.gguf";
    readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(2) }; readonly SemaphoreSlim _gate = new(1); readonly string _key = Ids.New("k"); Process? _p; int _port; long _used;
    static string Exe => Path.Combine(Paths.Models, "bin", "llama", "llama-server.exe");
    static string Model => Path.Combine(Paths.Models, "embed", "bge-m3-q8_0.gguf");
    public bool Available => System.IO.File.Exists(Exe) && System.IO.File.Exists(Model);

    async Task Ready(CancellationToken c)
    {
        if (_p is { HasExited: false }) return;
        var l = new TcpListener(System.Net.IPAddress.Loopback, 0); l.Start(); _port = ((System.Net.IPEndPoint)l.LocalEndpoint).Port; l.Stop();
        var i = new ProcessStartInfo(Exe) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(Exe)!, RedirectStandardError = true, RedirectStandardOutput = true };
        foreach (var a in new[] { "-m", Model, "--embedding", "--pooling", "cls", "-ngl", "0", "-c", "4096", "-b", "4096", "-ub", "4096", "--host", "127.0.0.1", "--port", _port.ToString() }) i.ArgumentList.Add(a);
        i.Environment["LLAMA_API_KEY"] = _key;
        _p = Process.Start(i)!; Leash.Hold(_p); _p.PriorityClass = ProcessPriorityClass.BelowNormal; _p.ErrorDataReceived += (_, _) => { }; _p.OutputDataReceived += (_, _) => { }; _p.BeginErrorReadLine(); _p.BeginOutputReadLine();
        var w = Stopwatch.StartNew();
        while (w.Elapsed < TimeSpan.FromMinutes(2))
        {
            if (_p.HasExited) throw new InvalidOperationException($"The memory search model stopped while loading (code {_p.ExitCode}).");
            try { if ((await _http.GetAsync($"http://127.0.0.1:{_port}/health", c)).IsSuccessStatusCode) return; } catch (HttpRequestException) { }
            await Task.Delay(200, c);
        }
        Stop(); throw new TimeoutException("The memory search model took too long to load.");
    }

    public async Task<float[][]> Embed(IReadOnlyList<string> texts, CancellationToken c)
    {
        await _gate.WaitAsync(c);
        try
        {
            Volatile.Write(ref _used, Environment.TickCount64); await Ready(c);
            using var q = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{_port}/v1/embeddings") { Content = new StringContent(Json.Write(new { input = texts }), Encoding.UTF8, "application/json") };
            q.Headers.Authorization = new("Bearer", _key);
            using var r = await _http.SendAsync(q, c); r.EnsureSuccessStatusCode();
            var d = await r.Content.ReadFromJsonAsync<JsonElement>(c);
            return [.. d.GetProperty("data").EnumerateArray().Select(x => x.GetProperty("embedding").EnumerateArray().Select(n => n.GetSingle()).ToArray())];
        }
        finally { _gate.Release(); }
    }

    public void Trim(TimeSpan idle) { if (_p is { HasExited: false } && Environment.TickCount64 - Volatile.Read(ref _used) > idle.TotalMilliseconds) Stop(); }
    void Stop() { var p = _p; _p = null; if (p is { HasExited: false }) { p.Kill(); p.WaitForExit(4000); } p?.Dispose(); }
    public void Dispose() { Stop(); _http.Dispose(); }
}

/// <summary>Finds what was done or said, by words and, when the small model is installed, by meaning.</summary>
public sealed class Recall(Kernel k) : IDisposable
{
    public IEmbedder Embedder { get; set; } = new LocalEmbedder();
    DateOnly _pruned;

    /// <summary>The direction of a question, or nothing when the model isn't there or isn't quick enough: words alone then do.</summary>
    async Task<float[]?> Direction(string text, CancellationToken c)
    {
        if (!Embedder.Available || string.IsNullOrWhiteSpace(text)) return null;
        try { return (await Embedder.Embed([text], c).WaitAsync(TimeSpan.FromSeconds(4), c))[0]; }
        catch (Exception e) when (e is TimeoutException or HttpRequestException or InvalidOperationException or System.ComponentModel.Win32Exception) { Log.Info("memory search by meaning: " + e.Message); return null; }
    }

    public async Task<List<Episode>> Episodes(string query, int limit, CancellationToken c) => k.Diary.Search(query, await Direction(query, c), limit);

    public async Task<List<(Entity Entity, Fact Fact)>> Facts(string query, int limit, CancellationToken c)
    {
        var found = k.Memory.Search(query, limit);
        if (await Direction(query, c) is not { } v) return found;
        var near = k.Diary.Nearest("fact", v, limit);
        var more = k.Memory.Entities().SelectMany(e => k.Memory.About(e.Id).Select(f => (Entity: e, Fact: f))).Where(x => near.Contains(x.Fact.Id)).OrderBy(x => near.IndexOf(x.Fact.Id));
        return [.. more.Concat(found).DistinctBy(x => x.Fact.Id).Take(limit)];
    }

    /// <summary>Places what is new, a few at a time.</summary>
    public async Task<int> Index(CancellationToken c)
    {
        if (!Embedder.Available) return 0;
        var todo = k.Diary.Unplaced(8); if (todo.Count == 0) return 0;
        var v = await Embedder.Embed([.. todo.Select(x => x.Text.Length > 1500 ? x.Text[..1500] : x.Text)], c);
        for (var i = 0; i < todo.Count && i < v.Length; i++) k.Diary.Place(todo[i].Kind, todo[i].Id, v[i]);
        return todo.Count;
    }

    /// <summary>Runs beside ATLAS: folds old days once a day and places new records.</summary>
    public async Task Keep(CancellationToken c)
    {
        while (!c.IsCancellationRequested)
        {
            var more = 0;
            try
            {
                var today = DateOnly.FromDateTime(k.Clock.Now.LocalDateTime); if (_pruned != today) { k.Diary.Prune(); _pruned = today; }
                more = await Index(c); Embedder.Trim(TimeSpan.FromMinutes(5));
            }
            catch (OperationCanceledException) when (c.IsCancellationRequested) { return; }
            catch (Exception e) { Log.Info("memory keeping: " + e.Message); }
            try { await Task.Delay(more > 0 ? 500 : 30_000, c); } catch (OperationCanceledException) { return; }
        }
    }

    public void Dispose() => Embedder.Dispose();
}
