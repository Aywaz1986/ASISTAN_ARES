using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Core.Planning;

namespace Atlas.Service;

/// <summary>"Drive'da bul, aç, yükle." The same code serves typed words, the local commands and the models' tools.</summary>
public sealed partial class Assistant
{
    Drive? TheDrive => k.Connectors?.Get<Drive>();

    async Task<Reply> DriveCommand(Intent i, string text, string g, CancellationToken c)
    {
        var name = i["name"]!.Trim();
        if (i.Name == "drive.upload") return await DriveUpload(name, text, g, Origin.Owner, false, c);
        var d = TheDrive; var missing = d == null ? "Needs you to sign in to Google." : d.Missing();
        if (missing != null) return new("Drive isn't connected. " + missing, null, g, Ok: false);
        _private = true; // file names are the owner's own business
        List<DriveFile> found;
        try { found = await d!.Search(name, c); } catch (Refused e) { return new("Drive isn't connected. " + e.Message, null, g, Ok: false); }
        if (found.Count == 0) return new($"No file in your Drive has “{name}” in its name.", null, g, Ok: false);
        Offer(found.Select(f => new Choice(f.Name, x => OpenDrive(f, text, g, x))));
        if (i.Name == "drive.open" && Drive.Sure(found, name) is { } one) return await OpenDrive(one, text, g, c);
        var said = found.Count == 1 ? $"Found “{found[0].Name}” in your Drive. Say “ilkini aç”." : $"{found.Count} files match in your Drive. Say which one, for example “ikincisini aç”.";
        return new(said, new("notice", [new Agenda([.. found.Select((f, n) => new AgendaItem($"{n + 1}. {f.Name}", DateTimeOffset.TryParse(f.Modified, out var t) ? Phrase.Ago(t.LocalDateTime, k.Clock.Now) : null, null))], "Drive")], null, 30), g);
    }

    async Task<Reply> OpenDrive(DriveFile f, string text, string g, CancellationToken c)
    {
        if (!Drive.Trusted(f.Link)) return new("Drive gave an address I don't trust, so I didn't open it.", null, g, Ok: false);
        _private = true;
        return await Act("url.open", new { host = "drive.google.com", q = f.Name }, $"Open “{f.Name}” from Drive", text, x => k.Hands.Browse(f.Link, x), g, c: c);
    }

    /// <summary>Finds the file on this PC and asks. Nothing leaves before the owner says yes to that very file.</summary>
    internal async Task<Reply> DriveUpload(string name, string text, string g, Origin origin, bool tainted, CancellationToken c)
    {
        var d = TheDrive; var missing = d == null ? "Needs you to sign in to Google." : d.MissingUpload();
        if (missing != null) return new("Drive isn't connected. " + missing, null, g, Ok: false);
        var (hits, _) = await Files.Find(k, name, text, Described.Folder(text), c);
        var files = hits.Where(h => h.File is FileInfo).ToList(); double S(int n) => files.Count > n ? files[n].Score : 0;
        if (files.Count == 0) return new(hits.Count > 0 ? "That is a folder. I upload one file at a time." : $"I can't find “{name}” in your usual folders.", null, g, Ok: false);
        if (!(files.Count == 1 || S(0) >= .97 && S(1) < .97 || S(0) - S(1) > .1)) { _private = true; return new($"Several files match “{name}”: {string.Join(", ", files.Take(5).Select(h => h.File.Name))}. Say the full name.", null, g, Ok: false); }
        var file = (FileInfo)files[0].File; file.Refresh(); var size = file.Length; var changed = file.LastWriteTimeUtc.Ticks;
        if (size > Drive.Largest) return new($"“{file.Name}” is larger than 100 MB, so I don't upload it.", null, g, Ok: false);
        var howBig = size < 1_000_000 ? $"{Math.Max(1, size / 1000)} KB" : $"{size / 1_000_000} MB";
        return await Act("drive.upload", new { file = file.FullName, size, changed }, $"Upload “{file.Name}” ({howBig}) to your Google Drive", text, async x =>
        {
            var now = new FileInfo(file.FullName);
            if (!now.Exists || now.Length != size || now.LastWriteTimeUtc.Ticks != changed) return new(false, "The file changed after you were asked, so I didn't upload it.");
            try
            {
                var made = await d!.Upload(file.FullName, x); var ok = made.Str("id") != null && (made.Str("size") is not { } s || s == size.ToString());
                return ok ? new(true, $"Uploaded “{file.Name}” to your Drive.", true) : new(false, "Drive didn't confirm the upload.");
            }
            catch (Exception e) when (e is Refused or HttpRequestException or IOException or UnauthorizedAccessException) { return new(false, "The upload failed. " + e.Message); }
        }, g, origin, tainted, c: c);
    }
}
