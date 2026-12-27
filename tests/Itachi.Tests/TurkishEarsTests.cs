using Itachi.Voice;

namespace Itachi.Tests;

/// <summary>Listening without the internet understands Turkish when the language setting is Turkish.</summary>
public sealed class TurkishEarsTests
{
    [Theory]
    [InlineData("turkish", true, true)]
    [InlineData("tr", true, true)]
    [InlineData("english", true, true)]
    [InlineData("azerbaijani", true, false)]
    [InlineData("hindi", true, false)]
    [InlineData("hindi", false, true)]
    [InlineData("turkish", false, false)]
    public void Another_language_is_read_again(string detected, bool turkish, bool kept) => Assert.Equal(kept, Whisper.Expected(detected, turkish));

    [Theory]
    [InlineData("turkish", "tr")]
    [InlineData("tr", "tr")]
    [InlineData("hindi", "hi")]
    [InlineData("english", "en")]
    public void The_language_heard_has_a_short_name(string detected, string code) => Assert.Equal(code, Whisper.Code(detected));

    [Theory]
    [InlineData("Altyazı M.K.")]
    [InlineData("İzlediğiniz için teşekkür ederim.")]
    [InlineData("Abone olmayı unutmayın.")]
    public void Words_made_up_from_silence_are_dropped(string made) => Assert.Equal("", Whisper.Tidy(made));

    [Fact] public void A_real_sentence_is_kept() => Assert.Equal("Teşekkür ederim, şimdi hava nasıl?", Whisper.Tidy("Teşekkür ederim, şimdi hava nasıl?"));

    [Fact] public void The_waiting_words_are_Turkish()
    {
        Assert.Equal(("Bir saniye.", "tr"), Conversation.Filler("hava nasıl", false, true));
        Assert.Equal(("Bir saniye.", "tr"), Conversation.Filler("bas", false, true));
        Assert.Equal(("One moment.", "en"), Conversation.Filler("what time is it", false, false));
    }
}
