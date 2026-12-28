using Atlas.Voice;

namespace Atlas.Tests;

public class WakeWordsTests
{
    [Theory]
    [InlineData("Hey Atlas, saat kaç?", true)] [InlineData("Hey atla.", true)] [InlineData("Hey atlar", true)] [InlineData("Hey Adla.", true)]
    [InlineData("Hey aplas.", true)] [InlineData("Hey ablas!", true)] [InlineData("Atlas", true)]
    [InlineData("Hey abla", false)] [InlineData("atla ve geç", false)] [InlineData("Atlar koşuyor", false)] [InlineData("Hayatla ilgili", false)]
    [InlineData("İzlediğiniz için teşekkür ederim.", false)] [InlineData("Hey Aras, gel", false)]
    public void What_the_recogniser_writes_for_the_name(string heard, bool called) => Assert.Equal(called, WakeWords.Called(heard));

    [Theory]
    [InlineData("Hey Atlas, saat kaç?", "saat kaç")] [InlineData("Hey atla, saat kaç?", "saat kaç")] [InlineData("Atlas.", "")] [InlineData("Hey atlar", "")]
    public void What_was_asked_with_the_name(string heard, string rest) => Assert.Equal(rest, WakeWords.After(heard));
}

public class HeadsetButtonTests
{
    [Theory] [InlineData("on", true, true)] [InlineData("on", false, false)] [InlineData("off", true, false)]
    public void The_key_is_taken_only_with_a_headset_and_when_wanted(string setting, bool headset, bool wanted) => Assert.Equal(wanted, HeadsetButton.Wanted(setting, headset));
}
