using Atlas.Core.Mind;
using Atlas.Hands;
using Atlas.Service;
using Xunit;

namespace Atlas.Tests;

/// <summary>Faults from the second trace: tabs, claims that nothing backed, and words read the wrong way.</summary>
public class TabTests
{
    static readonly string[] Open = ["G7 - Google'da Ara", "Site bazında izin ve Ares klasör hatası - Claude", "Gamesir G7 Pro - Google'da Ara", "GT 7 Pro - Google'da Ara"];

    [Fact] public void A_tab_is_found_by_a_word_of_its_title() => Assert.Equal([1], HandsService.PickTabs("Claude", Open));
    [Fact] public void A_word_no_tab_has_finds_nothing() => Assert.Empty(HandsService.PickTabs("Netflix", Open));
    [Fact] public void Several_tabs_with_the_word_are_all_given() => Assert.Equal(3, HandsService.PickTabs("Google", Open).Count);

    [Theory] [InlineData("Atlas'ı kapatıyorum. Görüşmek üzere.")] [InlineData("İzin verildi, işlem tamamlandı.")] [InlineData("İzninizle Claude hariç tüm sekmeleri kapatıyorum.")] [InlineData("Belirttiğiniz sekmeyi tutuyorum, diğerlerini hemen kapatıyorum.")] [InlineData("Anladım, hemen detaylarına bakıyorum.")]
    public void A_Turkish_claim_is_noticed(string said) => Assert.True(Assistant.Claims(said));
    [Theory] [InlineData("İzin ver düğmesine basamadım; tarayıcı kabul etmedi.")] [InlineData("Efendim, sizi dinliyorum.")] [InlineData("Kapatayım mı?")] [InlineData("Onu kapatmıyorum.")]
    public void An_answer_without_a_claim_is_left_alone(string said) => Assert.False(Assistant.Claims(said));

    [Fact] public void A_title_with_the_Turkish_word_for_mistake_is_not_a_button_that_removes() => Assert.False(Onscreen.Risky("Site bazında izin ve Ares klasör hatası - Claude", "tab"));
    [Fact] public void The_Hinglish_order_to_remove_still_counts() => Assert.True(Onscreen.Risky("hata do", "button"));

    [Fact] public void The_log_stops_only_when_asked() { Assert.True(Tools.AsksToStopTrace("İzlemeyi durdur")); Assert.False(Tools.AsksToStopTrace("atlas")); }
    [Fact] public void A_bare_close_does_not_name_Atlas() { Assert.False(Tools.Names("Kapat.")); Assert.True(Tools.Names("Atlas'ı kapat")); Assert.NotEqual("app.quit", Router.Read("Kapat.")?.Name); }
}
