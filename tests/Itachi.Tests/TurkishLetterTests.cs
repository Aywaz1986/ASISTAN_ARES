using Itachi.Core;
using Itachi.Core.Mind;
using Itachi.Core.Store;
using Itachi.Hands;
using Itachi.Service;
using Xunit;

namespace Itachi.Tests;

public sealed class TurkishLetterTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "itachi-tr-" + Guid.NewGuid().ToString("n")); readonly Kernel k;
    public TurkishLetterTests() => k = new(_dir, minds: _ => [new Scripted("local")]);
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Theory] [InlineData("IŞIK", "ışık")] [InlineData("İzmir", "izmir")] [InlineData("Isparta", "ısparta")] [InlineData("İSTANBUL", "Istanbul")]
    public void Names_match_however_their_i_is_written(string a, string b)
    {
        Assert.Equal(1, Match.Score(a, b)); Assert.Equal(Memory.Norm(a), Memory.Norm(b)); Assert.True(Onscreen.Fits(a, b) > .9);
    }

    [Theory] [InlineData("Işık Hanım", "IŞIK")] [InlineData("IŞIK", "ışık")] [InlineData("İzmir ofisi", "izmir")] [InlineData("Kırıkkale", "KIRIKKALE")]
    public void Memory_is_found_however_the_i_is_written(string saved, string asked)
    {
        var e = k.Memory.Entity("person", saved); k.Memory.Correct(e.Id, "city", "Ankara");
        Assert.NotEmpty(k.Memory.Search(asked)); Assert.Equal(e.Id, k.Memory.Find(asked)?.Id);
    }
}
