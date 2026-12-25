using Itachi.Service.Voice;
using Xunit;

namespace Itachi.Tests;

public sealed class TurkishVoiceTests
{
    [Fact]
    public void The_voice_speaks_Turkish_unless_the_interface_is_English()
    {
        Assert.Contains("Always speak Turkish", Conversation.Tongue("tr"));
        Assert.DoesNotContain("Always speak Turkish", Conversation.Tongue("en"));
    }
}
