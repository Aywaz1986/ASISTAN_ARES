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

    [Fact] public void Only_a_site_address_can_be_added()
    {
        using var r = new Rig();
        Assert.Throws<ArgumentException>(() => r.Guardian.SetGrant("input.act", "site:merhaba", "always", Origin.Owner));
    }
}
