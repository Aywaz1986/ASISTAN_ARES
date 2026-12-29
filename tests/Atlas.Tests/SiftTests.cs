using Atlas.Core;
using Xunit;

namespace Atlas.Tests;

/// <summary>The summary of what went wrong that goes into the packed log.</summary>
public sealed class SiftTests
{
    static string Line(int s, string kind, string text, bool bad = false) => Journal.Format(new DateTime(2026, 12, 29, 14, 0, s), kind, text, bad);

    [Fact] public void Only_problems_and_what_led_to_them_are_kept()
    {
        var log = string.Concat(Enumerable.Range(0, 20).Select(i => Line(i, "GÜNLÜK", "satır" + i))) + Line(20, "SONUÇ", "olmadı", true) + Line(21, "ATLAS", "sonrası");
        var sum = Journal.Sift([("izleme-2026-12-29.log", log), ("core.log", "2026-12-29 14:00:00.000 ERROR ask: boom\n2026-12-29 14:00:01.000 ERROR ask: boom\n")]);
        Assert.Contains("olmadı", sum); Assert.Contains("satır19", sum); Assert.Contains("sonrası", sum); Assert.DoesNotContain("satır2\n", sum);
        Assert.Contains("2×  ERROR ask: boom", sum); Assert.Contains("Toplam 1 sorun", sum);
    }

    [Theory] [InlineData("Reddediyorum, yanlış yapıyorsun.", true)] [InlineData("Sayfa açılmadı", true)] [InlineData("YouTube aç", false)] [InlineData("Yenile", false)]
    public void A_complaint_is_noticed(string said, bool complaint) => Assert.Equal(complaint, Journal.Complaint(said));

    [Theory] [InlineData("press", "Several things fit, so ask which one", true)] [InlineData("press", "I couldn't press İzin ver: the browser didn't take it.", true)] [InlineData("press", "Pressed Görseller.", false)] [InlineData("screen_look", "NOT DONE", false)]
    public void A_result_that_failed_is_flagged(string tool, string back, bool trouble) => Assert.Equal(trouble, Journal.Trouble(tool, back));

    [Fact] public void The_pack_holds_the_summary_and_hides_passwords_in_the_program_log()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var core = Path.Combine(dir, "core.log"); File.WriteAllText(core, "2026-12-29 14:00:00.000 ERROR mail: ali@example.com parola: abc123\n");
            Journal.Start(Path.Combine(dir, "journal"));
            using var z = System.IO.Compression.ZipFile.OpenRead(Journal.Pack(dir, core)!);
            string Read(string n) { using var r = new StreamReader(z.GetEntry(n)!.Open()); return r.ReadToEnd(); }
            Assert.DoesNotContain("abc123", Read("core.log")); Assert.DoesNotContain("abc123", Read("hatalar.txt")); Assert.Contains("ali@example.com", Read("hatalar.txt")); // readable while ATLAS is being built
        }
        finally { Journal.On = true; }
    }
}
