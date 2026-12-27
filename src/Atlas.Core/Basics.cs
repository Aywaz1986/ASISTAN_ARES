using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Atlas.Core;

/// <summary>
/// Turkish has two i's, dotted and dotless, and the usual lower-casing keeps İ and ı apart from I and i. For finding things
/// all four count as one letter, so "IŞIK", "ışık" and "isik" typed with any of them meet. Nothing shown or stored as written changes.
/// </summary>
public static class Letters
{
    public static string Lower(string s) => s.Replace("I\u0307", "i").Replace("i\u0307", "i").Replace('İ', 'i').Replace('ı', 'i').ToLowerInvariant();

    /// <summary>Every way of writing the i's of an already lowered word, for an index that keeps text as it was written.</summary>
    public static List<string> Spellings(string word)
    {
        List<string> all = [""]; var open = 0;
        foreach (var c in word) all = c == 'i' && open++ < 4 ? [.. all.SelectMany(a => new[] { a + "i", a + "ı", a + "İ" })] : [.. all.Select(a => a + c)];
        return all;
    }
}

public interface IClock { DateTimeOffset Now { get; } }
public sealed class SystemClock : IClock { public DateTimeOffset Now => DateTimeOffset.Now; }
public sealed class FakeClock(DateTimeOffset start) : IClock
{
    public DateTimeOffset Now { get; set; } = start;
    public void Advance(TimeSpan by) => Now += by;
}

/// <summary>Who is speaking. Only <see cref="Owner"/> can approve, grant or change settings.</summary>
public enum Origin { Owner, System, Model, External }

/// <summary>How sure ATLAS is that something is true. Never collapse these into a plain yes/no.</summary>
public enum Certainty { Observed, Assumed, Proposed, Confirmed }

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };
    public static string Write<T>(T v) => JsonSerializer.Serialize(v, Options);
    public static T Read<T>(string s) => JsonSerializer.Deserialize<T>(s, Options)!;
    public static JsonElement Element<T>(T v) => JsonSerializer.SerializeToElement(v, Options);
    public static string? Str(this JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var p) ? p.ValueKind == JsonValueKind.String ? p.GetString() : p.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? null : p.GetRawText() : null;
    public static double? Num(this JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var p) ? p.ValueKind == JsonValueKind.Number ? p.GetDouble() : p.ValueKind == JsonValueKind.String && double.TryParse(p.GetString(), System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null : null;
    public static bool? Bool(this JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var p) ? p.ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => null } : null;
}

public static class Ids
{
    /// <summary>Sortable, unique, short enough to read aloud in a log.</summary>
    public static string New(string prefix) => $"{prefix}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds():x}{RandomNumberGenerator.GetHexString(6, true)}";
    public static string Hash(string s) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
}

public static class Paths
{
    /// <summary>All mutable state lives under one folder so it can be inspected, backed up or deleted in one move.</summary>
    public static string Data { get; set; } = Environment.GetEnvironmentVariable("ATLAS_DATA") ?? FindRoot("data");
    public static string Models { get; set; } = Environment.GetEnvironmentVariable("ATLAS_MODELS") ?? FindRoot("models");
    public static string In(params string[] parts)
    {
        var p = Path.Combine([Data, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        return p;
    }

    static string FindRoot(string leaf)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "atlas.root"))) return Path.Combine(d.FullName, leaf);
        return Path.Combine(Home(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)), leaf);
    }

    // The program was called ITACHI before. What it remembered moves to the new name once; nothing is copied or deleted.
    const string Before = "Itachi";

    /// <summary>The folder of an installed copy under <paramref name="local"/>. If it can't be moved yet, the old one stays in use.</summary>
    public static string Home(string local)
    {
        var now = Path.Combine(local, "Atlas"); var was = Path.Combine(local, Before);
        if (Directory.Exists(now) || !Directory.Exists(was)) return now;
        try { Directory.Move(was, now); return now; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Directory.Exists(now) ? now : was; }
    }

    /// <summary>The database in <paramref name="data"/>, renamed from its old name the first time.</summary>
    public static string Database(string data)
    {
        var now = Path.Combine(data, "atlas.db"); var was = Path.Combine(data, Before.ToLowerInvariant() + ".db");
        if (File.Exists(now) || !File.Exists(was)) return now;
        try { File.Move(was, now); }
        // Still open by an old copy that hasn't closed: better to go on with it than to start with an empty memory.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return File.Exists(now) ? now : was; }
        foreach (var side in new[] { "-wal", "-shm" }) if (File.Exists(was + side)) File.Move(was + side, now + side, true);
        return now;
    }

    /// <summary>A folder the owner chose inside the old installed folder is found again after the move.</summary>
    public static string Moved(string folder)
    {
        if (Directory.Exists(folder)) return folder;
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); var was = Path.Combine(local, Before);
        return folder.StartsWith(was + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? Path.Combine(local, "Atlas") + folder[was.Length..] : folder;
    }
}
