using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Core;
using Atlas.Hands;
using Xunit;

namespace Atlas.Tests;

public sealed class FolderAndEnterTests
{
    [Theory]
    [InlineData("Ares isimli klasörü", "ares")] [InlineData("ARES klasörünü", "ares")] [InlineData("Ares adlı klasör", "ares")] [InlineData("Dosya Gezgini", "dosya gezgini")] [InlineData("klasör", "klasör")]
    public void The_name_is_found_inside_what_was_said(string said, string thing) => Assert.Equal(thing, Match.Thing(said));

    [Theory]
    [InlineData("Ares", "Ares")] [InlineData("Ares - Dosya Gezgini", "Ares")] [InlineData("Ares ve 1 sekme daha - Dosya Gezgini", "Ares")] [InlineData("Ares and 2 more tabs - File Explorer", "Ares")] [InlineData(@"C:\Projeler\Ares", "Ares")]
    public void The_folder_is_read_from_a_title(string title, string folder) => Assert.Equal(folder, Match.Folder(title));

    [Theory]
    [InlineData("Ares isimli klasörü kapat", "Ares isimli klasörü")] [InlineData("Ares klasörünü kapat", "Ares klasörünü")]
    public void Closing_a_folder_is_a_window_command(string said, string app) { var i = Router.Read(said); Assert.Equal("window", i?.Name); Assert.Equal(app, i!["app"]); }

    [Theory]
    [InlineData("klasörü", true)] [InlineData("açık klasörü", true)] [InlineData("Dosya Gezgini", true)] [InlineData("Ares klasörü", false)] [InlineData("Chrome", false)]
    public void An_unnamed_folder_is_known(string said, bool any) => Assert.Equal(any, Match.AnyFolder(said));

    [Theory]
    [InlineData("PowerShell x86", "Windows PowerShell (x86)", true)] [InlineData("PowerShell x86", "Windows PowerShell", false)] [InlineData("PowerShell", "Windows PowerShell", false)]
    public void A_title_tells_two_windows_apart(string said, string title, bool yes) => Assert.Equal(yes, Match.Names(said, title));

    [Theory]
    [InlineData("type", "merhaba\n", false)] [InlineData("type", "merhaba", true)] [InlineData("keys", "enter", false)] [InlineData("keys", "ctrl+enter", false)] [InlineData("keys", "ctrl+s", true)]
    public void Standing_permission_never_presses_Enter(string slot, string value, bool allowed)
    {
        using var r = new Rig(); r.Guardian.SetGrant("input.act", "*", "always", Origin.Owner);
        var args = new Dictionary<string, string> { ["app"] = "Google Chrome", [slot] = value };
        Assert.Equal(allowed ? Verdict.Allow : Verdict.Ask, r.Guardian.Evaluate(new("input.act", args, Origin.Model, "spoken", "Type")).Verdict);
        // The owner's own command is the approval.
        Assert.Equal(Verdict.Allow, r.Guardian.Evaluate(new("input.act", args, Origin.Owner, "typed", "Type")).Verdict);
    }
}
