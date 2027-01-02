using Atlas.Core;
using Atlas.Core.Mind;
using Atlas.Service;

namespace Atlas.Tests;

public sealed class SkillTests
{
    static Kernel New(string dir) => new(dir, new FakeClock(new DateTimeOffset(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Local))), _ => [new Scripted("local")]);
    static string Dir() => Path.Combine(Path.GetTempPath(), "atlas-test-" + Guid.NewGuid().ToString("n"));

    [Theory]
    [InlineData("rapor zamanı deyince excel aç, sonra word aç", "workflow.save")]
    [InlineData("bunu sabah hazırlığı diye kaydet", "workflow.capture")]
    [InlineData("son yaptıklarını sabah hazırlığı olarak kaydet", null)]
    [InlineData("son yaptıklarını sabah hazırlığı becerisi olarak kaydet", "workflow.capture")]
    [InlineData("sabah hazırlığı becerisini göster", "workflow.show")]
    [InlineData("sabah hazırlığı becerisini sil", "workflow.forget")]
    [InlineData("sabah hazırlığı becerisini eski haline getir", "workflow.revert")]
    [InlineData("becerilerim", "workflow.list")]
    [InlineData("bunu bir hata olarak işaretle", null)]
    public void Turkish_skill_sentences_are_understood(string said, string? intent)
    {
        using var k = New(Dir());
        Assert.Equal(intent, k.Workflows.Read(said)?.Name);
    }

    [Fact] public void Turkish_steps_are_split_and_a_delay_is_not()
    {
        using var k = New(Dir());
        var (steps, wrong) = k.Workflows.Check("rapor zamanı", "excel aç, sonra word aç ardından hesap makinesini aç", true);
        Assert.Null(wrong); Assert.Equal(3, steps.Length);
        Assert.Single(k.Workflows.Check("mola", "20 dakika sonra bana su içmeyi hatırlat", true).Steps);
    }

    [Fact] public void A_skill_keeps_its_old_steps_and_other_sayings()
    {
        var dir = Dir();
        using (var k = New(dir))
        {
            k.Workflows.Save("rapor zamanı", ["excel aç"]); k.Workflows.Save("rapor zamanı", ["word aç"]);
            Assert.Equal(["ay sonu"], k.Workflows.Also("rapor zamanı", ["ay sonu", "excel aç"]));
        }
        using (var k = New(dir))
        {
            Assert.Equal("rapor zamanı", k.Workflows.Find("ay sonu")?.Name);
            Assert.True(k.Workflows.Revert("rapor zamanı"));
            Assert.Equal(["excel aç"], k.Workflows.Find("rapor zamanı")!.Steps);
        }
    }

    [Fact] public async Task What_was_asked_can_be_saved_and_listed()
    {
        using var k = New(Dir());
        await k.Assistant.Ask("bugün ne yaptık", "cli", false);
        Assert.Equal(["bugün ne yaptık"], k.Assistant.RecentSteps());
        await k.Assistant.Ask("bunu gün özeti diye kaydet", "cli", false);
        Assert.Equal("gün özeti", Assert.Single(k.Workflows.All()).Name);
        Assert.Contains("gün özeti", (await k.Assistant.Ask("becerilerim", "cli", false)).Text);
    }
}
