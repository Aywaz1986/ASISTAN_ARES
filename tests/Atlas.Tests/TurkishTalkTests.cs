using Atlas.Service;
using Atlas.Voice;

namespace Atlas.Tests;

public sealed class TurkishTalkTests
{
    [Theory] [InlineData("atlas:3", "atlas", 3, "")] [InlineData("piper:dfki", "piper", 0, "dfki")] [InlineData("windows", "windows", 0, "")]
    [InlineData("atlas:10", "windows", 0, "")] [InlineData("piper:other", "windows", 0, "")] [InlineData(null, "windows", 0, "")]
    public void The_chosen_voice_is_read_from_the_setting(string? setting, string engine, int number, string name) => Assert.Equal((engine, number, name), TurkishTalk.Choice(setting));

    [Fact] public void Text_is_cut_at_punctuation_but_not_inside_a_number()
    {
        var made = Espeak.Pieces("Merhaba Murat, saat 14:30'da. Hazır mısınız?");
        Assert.Equal([("Merhaba Murat", ","), ("saat 14:30'da", "."), ("Hazır mısınız", "?")], made);
        Assert.Equal([("yarım kalan cümle", "")], Espeak.Pieces("yarım kalan cümle"));
    }

    [Theory] [InlineData("voice.tr")] [InlineData("voice.tr.fettah")] [InlineData("voice.tr.fahrettin")] [InlineData("voice.tr.dfki")]
    public void Every_voice_can_be_downloaded(string id) => Assert.Single(Parts.Standard, p => p.Id == id);
}
