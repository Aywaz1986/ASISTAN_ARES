using System.Text.RegularExpressions;

namespace Atlas.Core.Store;

public sealed record Episode(long Id, DateTimeOffset At, string Via, string Request, string Steps, string Answer, bool Ok);
public sealed record DaySummary(string Day, string Summary);

/// <summary>Turns text into a direction, so that things said in other words can still be found.</summary>
public interface IEmbedder : IDisposable
{
    bool Available { get; }
    Task<float[][]> Embed(IReadOnlyList<string> texts, CancellationToken c);
    void Trim(TimeSpan idle) { }
}

/// <summary>
/// What was asked, what was done and how it ended, kept on this PC. Details stay for <see cref="KeptDays"/> days,
/// then each day becomes a short summary that stays until the owner removes it.
/// </summary>
public sealed partial class Diary(Db db, Settings settings, IClock clock)
{
    public const int KeptDays = 180;
    /// <summary>Requests further apart than this belong to different sittings.</summary>
    static readonly TimeSpan Break = TimeSpan.FromHours(2);
    public bool On => settings.Flag("diary.on", true);

    [GeneratedRegex(@"(?<!\d)\d(?:[ -]?\d){10,18}(?!\d)")] private static partial Regex LongNumber();
    static string Clean(string s, int n)
    {
        s = LongNumber().Replace(Journal.Mask((s ?? "").Trim(), false), "[numara]");
        return s.Length <= n ? s : s[..n] + "…";
    }
    static Episode Map(Row r) => new(r.Int("id"), r.Time("at"), r.Str("via"), r.Str("request"), r.Str("steps"), r.Str("answer"), r.Bool("ok"));

    public long LastId => db.Scalar("SELECT MAX(id) FROM episodes") is long v ? v : 0;

    public long? Add(string via, string request, string steps, string answer, bool ok)
    {
        if (!On || string.IsNullOrWhiteSpace(request)) return null;
        long id = 0;
        db.Tx(() =>
        {
            db.Exec("INSERT INTO episodes(at,via,request,steps,answer,ok) VALUES($now,$via,$request,$steps,$answer,$ok)",
                new { now = clock.Now, via, request = Clean(request, 600), steps = Clean(steps, 600), answer = Clean(answer, 800), ok });
            id = (long)db.Scalar("SELECT last_insert_rowid()")!;
            Index(id);
        });
        return id;
    }

    /// <summary>Adds how something ended, for work that finished after its answer: an approval given or refused.</summary>
    public void Amend(long id, string step, bool ok)
    {
        if (Get(id) is not { } e) return;
        db.Tx(() =>
        {
            db.Exec("UPDATE episodes SET steps=$steps, ok=$ok WHERE id=$id", new { id, ok, steps = Clean(e.Steps.Length == 0 ? step : e.Steps + "; " + step, 600) });
            db.Exec("DELETE FROM vectors WHERE kind='episode' AND id=$id", new { id = id.ToString() });
            Index(id);
        });
    }

    void Index(long id)
    {
        var e = Get(id)!;
        db.Exec("DELETE FROM episodes_fts WHERE id=$id", new { id });
        db.Exec("INSERT INTO episodes_fts(id,text) VALUES($id,$text)", new { id, text = $"{e.Request} {e.Steps} {e.Answer}" });
    }

    public Episode? Get(long id) => db.Query("SELECT * FROM episodes WHERE id=$id", new { id }, Map).FirstOrDefault();
    public List<Episode> Recent(int limit) => db.Query("SELECT * FROM episodes ORDER BY id DESC LIMIT $limit", new { limit }, Map);
    public List<Episode> Between(DateTimeOffset from, DateTimeOffset to) => db.Query("SELECT * FROM episodes WHERE at>=$from AND at<$to ORDER BY id", new { from, to }, Map);

    /// <summary>The last sitting, oldest first.</summary>
    public List<Episode> LastSitting(int limit = 15)
    {
        var recent = Recent(limit);
        var found = new List<Episode>();
        foreach (var e in recent)
        {
            if (found.Count > 0 && found[^1].At - e.At > Break) break;
            found.Add(e);
        }
        found.Reverse();
        return found;
    }

    /// <summary>Whether the next request starts a new sitting.</summary>
    public bool Waking => Recent(1) is [var last] && clock.Now - last.At > Break;

    public void Forget(long id)
    {
        if (Get(id) is not { } e) return;
        db.Tx(() =>
        {
            db.Exec("DELETE FROM episodes WHERE id=$id", new { id });
            db.Exec("DELETE FROM episodes_fts WHERE id=$id", new { id });
            db.Exec("DELETE FROM vectors WHERE kind='episode' AND id=$id", new { id = id.ToString() });
            // The same words are not left behind in the conversation either.
            db.Exec("DELETE FROM turns WHERE at BETWEEN $from AND $to", new { from = e.At.AddMinutes(-10), to = e.At.AddSeconds(5) });
        });
    }

    public void ForgetAll() => db.Tx(() =>
    {
        db.Exec("DELETE FROM episodes; DELETE FROM episodes_fts; DELETE FROM days; DELETE FROM turns; DELETE FROM vectors WHERE kind='episode'");
    });

    public List<DaySummary> Days(int limit = 400) => db.Query("SELECT day,summary FROM days ORDER BY day DESC LIMIT $limit", new { limit }, r => new DaySummary(r.Str("day"), r.Str("summary")));
    public void ForgetDay(string day) => db.Exec("DELETE FROM days WHERE day=$day", new { day });

    /// <summary>Folds days older than the kept period into one line each.</summary>
    public int Prune()
    {
        var now = clock.Now.LocalDateTime.Date.AddDays(-KeptDays);
        var cut = new DateTimeOffset(now, TimeZoneInfo.Local.GetUtcOffset(now));
        var old = db.Query("SELECT * FROM episodes WHERE at<$cut ORDER BY id", new { cut }, Map);
        if (old.Count == 0) return 0;
        db.Tx(() =>
        {
            foreach (var day in old.GroupBy(e => e.At.LocalDateTime.ToString("yyyy-MM-dd")))
            {
                var things = string.Join("; ", day.Select(e => e.Request.Length > 80 ? e.Request[..80] + "…" : e.Request).Distinct().Take(12));
                var text = $"{day.Count()} iş, {day.Count(e => !e.Ok)} başarısız: {things}";
                db.Exec("INSERT INTO days(day,summary) VALUES($day,$text) ON CONFLICT(day) DO UPDATE SET summary=summary || ' | ' || $text", new { day = day.Key, text });
            }
            db.Exec("DELETE FROM episodes_fts WHERE id IN (SELECT id FROM episodes WHERE at<$cut)", new { cut });
            db.Exec("DELETE FROM vectors WHERE kind='episode' AND CAST(id AS INTEGER) IN (SELECT id FROM episodes WHERE at<$cut)", new { cut });
            db.Exec("DELETE FROM episodes WHERE at<$cut", new { cut });
        });
        return old.Count;
    }

    // ------------------------------------------------------------ finding

    /// <summary>By words and, when a direction for the question is given, by meaning. A record found both ways comes first.</summary>
    public List<Episode> Search(string query, float[]? meaning = null, int limit = 8)
    {
        var score = new Dictionary<long, double>();
        var terms = Memory.Norm(query).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length > 2).Take(12)
            .SelectMany(Letters.Spellings).Select(t => $"\"{t}\"*").ToArray();
        if (terms.Length > 0)
        {
            var byWords = db.Query("SELECT id FROM episodes_fts WHERE episodes_fts MATCH $q ORDER BY bm25(episodes_fts) LIMIT 30", new { q = string.Join(" OR ", terms) }, r => r.Int("id"));
            for (var i = 0; i < byWords.Count; i++) score[byWords[i]] = 1.0 / (20 + i);
        }
        if (meaning != null)
        {
            var near = Nearest("episode", meaning, 30);
            for (var i = 0; i < near.Count; i++) { var id = long.Parse(near[i]); score[id] = score.GetValueOrDefault(id) + 1.0 / (20 + i); }
        }
        return [.. score.OrderByDescending(x => x.Value).ThenByDescending(x => x.Key).Take(limit).Select(x => Get(x.Key)).OfType<Episode>()];
    }

    /// <summary>Records and facts that have no direction yet, oldest first.</summary>
    public List<(string Kind, string Id, string Text)> Unplaced(int limit) =>
    [
        .. db.Query("SELECT id,request,steps,answer FROM episodes WHERE CAST(id AS TEXT) NOT IN (SELECT id FROM vectors WHERE kind='episode') ORDER BY id LIMIT $limit",
            new { limit }, r => ("episode", r.Int("id").ToString(), $"{r.Str("request")}\n{r.Str("steps")}\n{r.Str("answer")}")),
        .. db.Query("SELECT f.id, e.name, f.key, f.value FROM facts f JOIN entities e ON e.id=f.entity WHERE f.replaced_by IS NULL AND f.id NOT IN (SELECT id FROM vectors WHERE kind='fact') LIMIT $limit",
            new { limit }, r => ("fact", r.Str("id"), $"{r.Str("name")}: {r.Str("key")} {r.Str("value")}")),
    ];

    public void Place(string kind, string id, float[] v)
    {
        var bytes = new byte[v.Length * 4];
        Buffer.BlockCopy(v, 0, bytes, 0, bytes.Length);
        db.Exec("INSERT INTO vectors(kind,id,v) VALUES($kind,$id,$bytes) ON CONFLICT(kind,id) DO UPDATE SET v=$bytes", new { kind, id, bytes });
    }

    public List<string> Nearest(string kind, float[] to, int limit, double least = .45) =>
        [.. db.Query("SELECT id,v FROM vectors WHERE kind=$kind", new { kind }, r => (Id: r.Str("id"), Like: Cosine(to, r.Bytes("v"))))
            .Where(x => x.Like >= least).OrderByDescending(x => x.Like).Take(limit).Select(x => x.Id)];

    static double Cosine(float[] a, byte[] bytes)
    {
        if (bytes.Length != a.Length * 4) return 0;
        var b = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(bytes);
        double dot = 0, x = 0, y = 0;
        for (var i = 0; i < a.Length; i++) { dot += a[i] * b[i]; x += a[i] * a[i]; y += b[i] * b[i]; }
        return x == 0 || y == 0 ? 0 : dot / Math.Sqrt(x * y);
    }
}
