using Atlas.Core.Guardian;
using Atlas.Hands;
using Atlas.Service;
using Xunit;

namespace Atlas.Tests;

/// <summary>Faults the owner marked while testing slice 6.</summary>
public sealed class ThirdTraceTests
{
    [Fact] public void Two_alike_windows_need_a_choice() => Assert.True(Tools.NeedsChoice("PowerShell'i kapat.", "PowerShell Komut Merkezi", "Windows PowerShell 5.1", ["PowerShell Komut Merkezi"]));
    [Fact] public void A_side_is_a_choice() => Assert.False(Tools.NeedsChoice("soldakini kapat", "PowerShell Komut Merkezi", "Windows PowerShell 5.1", ["PowerShell Komut Merkezi"]));
    [Fact] public void A_folder_named_by_its_title_is_a_choice() => Assert.False(Tools.NeedsChoice("HTML-Atölye klasörünü kapat.", "HTML_ATOLYE - Dosya Gezgini", "Windows Gezgini", ["Yeni klasör - Dosya Gezgini", "journal - Dosya Gezgini"]));

    [Theory]
    [InlineData("https://www.google.com/search?q=GT7+Pro", "Google'da GT7 Pro diye bir arama başlat.", true)]
    [InlineData("https://www.google.com/search?q=GT7+Pro&udm=2", "GT 7 Pro görsellerini ara", true)]
    [InlineData("https://www.google.com/search?q=hesap+sifresi", "Google'da GT7 Pro ara", false)]
    [InlineData("https://www.google.com/search?q=GT7+Pro&x=gizli", "GT7 Pro ara", false)]
    [InlineData("https://example.com/search?q=GT7+Pro", "GT7 Pro ara", false)]
    public void A_search_for_their_own_words_is_their_search(string url, string words, bool own) => Assert.Equal(own, Site.OwnSearch(url, words));

    static Target Tile(int column, int row) => new($"t{column}{row}", "button", 20 + column * 270, 350 + row * 260, 256, 200, 1, "uia");

    [Fact] public void Pictures_side_by_side_get_their_column_and_row()
    {
        var all = new List<Target>(); for (int c = 0; c < 3; c++) for (int r = 0; r < 2; r++) all.Add(Tile(c, r));
        all.Add(new("yazı", "link", 290, 815, 250, 40, 1, "uia"));   // under the second column's second picture
        var g = HandsService.Grid(all);
        Assert.Equal((2, 2, 3), g[3]); Assert.Equal((2, 2, 3), g[6]);
    }

    [Fact] public void An_ordinary_page_gets_no_columns() => Assert.Empty(HandsService.Grid([Tile(0, 0), Tile(0, 1)]));
}
