using Itachi.Service;
using Itachi.Voice;

namespace Itachi.Tests;

public sealed class CpuHearingTests
{
    [Theory]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, false, true)]
    [InlineData(true, true, false, false)]
    [InlineData(false, true, true, false)]
    public void The_card_version_is_used_only_where_it_fits(bool forCard, bool forProcessor, bool card, bool expected) => Assert.Equal(expected, Whisper.UseCard(forCard, forProcessor, card));

    [Fact] public void Hearing_on_the_processor_needs_no_card_and_keeps_its_own_folder()
    {
        var card = Parts.Standard.Single(p => p.Id == "hearing"); var processor = Parts.Standard.Single(p => p.Id == "hearing.cpu");
        Assert.Equal(0, processor.GpuGb); Assert.Empty(card.Pieces.Select(x => x.To).Intersect(processor.Pieces.Select(x => x.To)));
        Assert.All(processor.Pieces, x => Assert.Equal(64, x.Sha256.Length));
    }

    [Fact] public void The_setup_script_keeps_its_byte_order_mark_so_Turkish_reads_right()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!File.Exists(Path.Combine(d.FullName, "itachi.root"))) d = d.Parent!;
        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(Path.Combine(d.FullName, "setup.ps1")).Take(3).Select(b => (int)b));
    }
}
