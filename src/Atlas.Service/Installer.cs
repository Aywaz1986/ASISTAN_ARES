using Atlas.Core;
using Atlas.Core.Store;

namespace Atlas.Service;

/// <summary>Fetches one of the large pieces for setup.ps1, with the same checks as the settings window.</summary>
public static class Installer
{
    public static async Task<int> Run(string id)
    {
        try
        {
            // The owner may keep the models on another drive.
            Directory.CreateDirectory(Paths.Data);
            using (var db = new Db(Paths.Database(Paths.Data)))
                if (new Settings(db, new SystemClock()).Get("models.folder") is { Length: > 0 } f && Directory.Exists(Paths.Moved(f))) Paths.Models = Paths.Moved(f);
            return await Get(new Parts(), id, Console.Out, TimeSpan.FromSeconds(5));
        }
        catch (Exception e) { Log.Error("install " + id, e); Console.WriteLine(e.Message); return 1; }
    }

    /// <summary>0 once every piece is in place, 1 when it could not be done. Progress is written as it goes.</summary>
    public static async Task<int> Get(Parts parts, string id, TextWriter to, TimeSpan every)
    {
        try
        {
            var work = parts.Get(id);
            while (await Task.WhenAny(work, Task.Delay(every)) != work)
                if (Row(parts, id) is var r && r.Num("total") is > 0 and var total) to.WriteLine($"  {r.Str("doing")} {r.Num("got") / 1e6:0} of {total / 1e6:0} MB");
            await work;
            var row = Row(parts, id); if (row.Bool("installed") == true) return 0;
            to.WriteLine(row.Str("failed") ?? "The download didn't finish."); return 1;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { to.WriteLine(e.Message); return 1; }
    }

    static System.Text.Json.JsonElement Row(Parts parts, string id) => Json.Element(parts.Report()).GetProperty("parts").EnumerateArray().First(x => x.Str("id") == id);
}
