using Itachi.Core.Mind;
using Itachi.Voice;
using Xunit;

namespace Itachi.Tests;

public sealed class AtlasTests
{
    [Theory] [InlineData("Atlas", true)] [InlineData("Hey Atlas, saat kaç", true)] [InlineData("एटलस", true)]
    [InlineData("ara sıra uğra", false)] [InlineData("Aras nehri", false)] [InlineData("at last", false)]
    public void The_name_Atlas_is_recognised(string heard, bool called) => Assert.Equal(called, Conversation.Called(heard));

    [Fact] public void The_name_is_not_part_of_the_command() => Assert.Equal("saat kaç", Router.Strip("Hey Atlas, saat kaç"));
}
