using Atlas.Core;
using Atlas.Core.Guardian;
using Xunit;

namespace Atlas.Tests;

public sealed class SiteTests
{
    [Theory]
    [InlineData("docs.google.com/document/d/1", "docs.google.com")] [InlineData("https://www.Example.com./x", "example.com")] [InlineData("http://localhost:8080", "localhost")]
    [InlineData("google.com@evil.example", "evil.example")] [InlineData("chrome://settings", null)] [InlineData("file:///C:/a.html", null)] [InlineData("merhaba", null)] [InlineData("google arama", null)] [InlineData("", null)]
    public void A_site_is_read_from_an_address(string address, string? site) => Assert.Equal(site, Site.Of(address));

    static Dictionary<string, string> On(string site) => new() { ["app"] = "Google Chrome", ["press"] = "Kaydet", ["site"] = site };
    static Verdict Judge(Rig r, string site, Origin by = Origin.Model, bool named = false, string cap = "input.act") => r.Guardian.Evaluate(new(cap, On(site), by, "spoken", "Press", Named: named)).Verdict;

    [Fact] public void Standing_permission_for_every_app_stops_at_the_browser()
    {
        using var r = new Rig(); r.Guardian.SetGrant("input.act", "*", "always", Origin.Owner);
        Assert.Equal(Verdict.Ask, Judge(r, "docs.google.com"));
        Assert.Equal(Verdict.Allow, r.Guardian.Evaluate(new("input.act", new Dictionary<string, string> { ["app"] = "Notepad" }, Origin.Model, "spoken", "Type")).Verdict);
    }

    [Fact] public void Permission_for_a_site_covers_that_site_only()
    {
        using var r = new Rig(); r.Guardian.SetGrant("input.act", "site:https://www.docs.google.com/x", "always", Origin.Owner);
        Assert.Equal(Verdict.Allow, Judge(r, "docs.google.com"));
        Assert.Equal(Verdict.Allow, Judge(r, "docs.google.com", cap: "window.close"));
        Assert.Equal(Verdict.Ask, Judge(r, "mail.google.com"));
        Assert.Equal(Verdict.Ask, Judge(r, ""));
        Assert.Equal(Verdict.Ask, r.Guardian.Evaluate(new("input.act", On("docs.google.com"), Origin.Model, "spoken", "Press", Tainted: true)).Verdict);
    }

    [Fact] public void A_blocked_site_stays_blocked_and_an_unknown_one_is_checked()
    {
        using var r = new Rig();
        Assert.Equal(Verdict.Allow, Judge(r, "", Origin.Owner));
        r.Guardian.SetGrant("input.act", "site:bank.example", "never", Origin.Owner);
        Assert.Equal(Verdict.Deny, Judge(r, "bank.example", Origin.Owner));
        Assert.Equal(Verdict.Deny, Judge(r, "bank.example", named: true));
        Assert.Equal(Verdict.Ask, Judge(r, "", Origin.Owner));
        Assert.Equal(Verdict.Ask, Judge(r, "", named: true));
        Assert.Equal(Verdict.Allow, Judge(r, "docs.google.com", Origin.Owner));
    }

    [Fact] public void The_card_offers_the_site_only_when_that_would_help()
    {
        using var r = new Rig();
        ActionRequest Press(string label, string site = "docs.google.com", bool tainted = false) => new("input.act", new Dictionary<string, string> { ["app"] = "Google Chrome", ["press"] = label, ["site"] = site }, Origin.Model, "spoken", "Press", tainted);
        Assert.Equal("docs.google.com", r.Guardian.SiteToAllow(Press("Yorum")));
        Assert.Null(r.Guardian.SiteToAllow(Press("Gönder")));
        Assert.Null(r.Guardian.SiteToAllow(Press("Yorum", "")));
        Assert.Null(r.Guardian.SiteToAllow(Press("Yorum", tainted: true)));
        Assert.Null(r.Guardian.SiteToAllow(new("input.act", new Dictionary<string, string> { ["app"] = "Google Chrome", ["type"] = "a\n", ["site"] = "docs.google.com" }, Origin.Model, "spoken", "Type")));
        r.Guardian.SetGrant("input.act", "site:docs.google.com", "always", Origin.Owner);
        Assert.Null(r.Guardian.SiteToAllow(Press("Yorum")));
    }

    [Fact] public void Only_a_site_address_can_be_added()
    {
        using var r = new Rig();
        Assert.Throws<ArgumentException>(() => r.Guardian.SetGrant("input.act", "site:merhaba", "always", Origin.Owner));
    }
}

public sealed class FrontPageTests
{
    [Theory]
    [InlineData("https://www.youtube.com", true)] [InlineData("https://youtube.com/", true)] [InlineData("https://mail.google.com", true)]
    [InlineData("http://youtube.com", false)] [InlineData("https://youtube.com/watch?v=1", false)] [InlineData("https://www.google.com/search?q=secret", false)]
    [InlineData("https://youtube.com/?", false)] [InlineData("https://youtube.com/#secret", false)] [InlineData("https://secret.youtube.com", false)]
    [InlineData("https://secret@youtube.com", false)] [InlineData("https://youtube.com:444", false)] [InlineData("https://youtube.com.evil.example", false)]
    [InlineData("youtube.com", false)] [InlineData(null, false)]
    public void Only_the_bare_front_page_of_a_known_site_counts(string? address, bool front) => Assert.Equal(front, Atlas.Core.Guardian.Site.FrontPage(address));
}

public sealed class PermissionButtonTests
{
    [Theory] [InlineData("İzin ver", true)] [InlineData("Engelle", true)] [InlineData("Allow this time", true)] [InlineData("Gönder", false)] [InlineData("İzin ver ve satın al", false)]
    public void Only_a_permission_answer_may_be_clicked_again(string name, bool answer) => Assert.Equal(answer, Atlas.Hands.HandsService.Permission(name));
}

public sealed class SameNameTests
{
    [Theory]
    [InlineData("Huawei Watch GT 7 Pro\nTurkcell \u00B7 \u20BA22.999,00", "Huawei Watch GT 7 Pro Turkcell \u00B7 \u20BA22.999,00", true)]
    [InlineData("  Turkcell\u00A0 sayfas\u0131 ", "Turkcell sayfas\u0131", true)]
    [InlineData("Huawei Watch GT 7", "Huawei Watch GT 7 Pro", false)]
    public void A_link_is_the_same_thing_however_its_name_is_spaced(string live, string seen, bool same) => Assert.Equal(same, Atlas.Hands.HandsService.Same(live, seen));
}

public sealed class BrowserToolTests
{
    [Theory] [InlineData("refresh", "f5")] [InlineData("back", "alt+left")] [InlineData("new_tab", "ctrl+t")] [InlineData("close_window", null)]
    public void The_browser_tool_presses_only_navigation_keys(string what, string? keys) => Assert.Equal(keys, Atlas.Service.Tools.BrowserKeys(what));

    [Theory] [InlineData("sayfayı yenile")] [InlineData("bu sayfayı yeniler misin")] [InlineData("sayfayı yeniden yükle")]
    public void Asking_to_refresh_in_Turkish_presses_refresh(string said)
    {
        var i = Atlas.Core.Mind.Router.Read(said); Assert.Equal("keys", i?.Name); Assert.Equal("page", i!["act"]);
    }

    [Fact] public void Only_a_switched_off_site_counts_as_blocked()
    {
        using var r = new Rig(); r.Guardian.SetGrant("input.act", "site:bank.example", "never", Origin.Owner);
        Assert.True(r.Guardian.SiteBlocked("bank.example")); Assert.False(r.Guardian.SiteBlocked("example.com")); Assert.False(r.Guardian.SiteBlocked(""));
    }
}
