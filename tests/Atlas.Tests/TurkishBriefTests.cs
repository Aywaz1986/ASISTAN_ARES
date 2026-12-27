using Atlas.Core;
using Atlas.Core.Mind;
using Atlas.Core.Planning;

namespace Atlas.Tests;

public sealed class TurkishBriefTests
{
    [Fact] public void The_opening_greeting_and_its_card_are_Turkish()
    {
        using var r = new Rig(); var b = new Briefer(r.Settings, r.Db, r.Clock).Start(r.Plan(), [], null, null);
        Assert.StartsWith("İyi günler, efendim.", b.Spoken); Assert.Contains("Listemde henüz bir şey yok", b.Spoken);
        var head = Assert.IsType<Headline>(b.Scene.Parts[0]); Assert.Equal("18 Aralık Cuma", head.Sub);
        Assert.StartsWith("Henüz proje yok.", Assert.IsType<Notice>(b.Scene.Parts[1]).Text);
    }

    [Fact] public void Warnings_about_a_late_project_are_Turkish()
    {
        using var r = new Rig(); r.Work.StartVideo("Rushed", r.At(19, 17), sponsored: true); var p = r.Plan();
        var issues = new Predictor(r.Memory).Look(p, [], [], new()); var b = new Briefer(r.Settings, r.Db, r.Clock).Start(p, issues, null, null);
        Assert.Contains("yetişmeyecek", b.Spoken); Assert.DoesNotContain("is on course", b.Spoken); Assert.DoesNotContain("of work remains", b.Spoken); Assert.DoesNotContain("Start “", b.Spoken);
    }
}
