using Atlas.Core;

namespace Atlas.Tests;

public sealed class GuideTests
{
    [Fact] public void Every_guide_is_inside_the_program() =>
        Assert.Equal(["takilirsan", "google-drive", "gmail-takvim", "sirket-hesabi", "sahsi-microsoft", "hafiza", "beceri", "kamera"], Guides.All.Select(g => g.Id));

    [Fact] public void Each_has_a_title_and_something_to_do_when_stuck() =>
        Assert.All(Guides.All.Skip(1), g => { Assert.NotEmpty(g.Title); Assert.Contains("## Takılırsanız", g.Text); Assert.Contains("## Komutlar", g.Text); });

    /// <summary>A guide that names a button the window doesn't have leaves the owner looking for it.</summary>
    [Theory]
    [InlineData("google-drive", "Sign in to Google")] [InlineData("google-drive", "Client ID")] [InlineData("sirket-hesabi", "Find accounts in Outlook")]
    [InlineData("sahsi-microsoft", "Sign in to Microsoft")] [InlineData("sahsi-microsoft", "Application ID")] [InlineData("takilirsan", "Check everything now")] [InlineData("hafiza", "Keep a diary")] [InlineData("beceri", "Put back the way it was")] [InlineData("beceri", "Also say")] [InlineData("hafiza", "Forget the whole diary")] [InlineData("hafiza", "Memory search by meaning")]
    public void Buttons_are_called_what_the_window_calls_them(string guide, string button) => Assert.Contains(L.Turkish[button], Guides.All.Single(g => g.Id == guide).Text);
}
