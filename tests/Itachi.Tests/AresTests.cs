using Itachi.Core.Mind;
using Itachi.Voice;
using Xunit;

namespace Itachi.Tests;

public sealed class AresTests
{
    [Theory] [InlineData("Ares", true)] [InlineData("Hey Ares, saat kaç", true)] [InlineData("Arries", true)] [InlineData("अरेस", true)]
    [InlineData("ara sıra uğra", false)] [InlineData("Aras nehri", false)] [InlineData("these areas", false)]
    public void The_name_Ares_is_recognised(string heard, bool called) => Assert.Equal(called, Conversation.Called(heard));

    [Fact] public void The_name_is_not_part_of_the_command() => Assert.Equal("saat kaç", Router.Strip("Hey Ares, saat kaç"));
}
