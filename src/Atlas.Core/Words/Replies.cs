using System.Text.RegularExpressions;

namespace Atlas.Core;

/// <summary>
/// What the everyday commands answer, in Turkish. The programs doing the work report in English; a command spoken or typed
/// in Turkish has its answer turned here. A sentence that isn't known stays as it was, so nothing is ever lost.
/// </summary>
public static partial class Replies
{
    static readonly (Regex Rx, string Turkish)[] Known =
    [
        // programs and windows
        R(@"(.+) is open, but Windows wouldn't let me bring it forward\.", "$1 açık, ama Windows öne getirmeme izin vermedi."),
        R(@"I can't find an app called (.+)\.", "“$1” adında bir uygulama bulamadım."),
        R(@"I started (.+), but I can't see its window, so I can't say it is open\.", "$1 başlatıldı, ama penceresini göremiyorum; açıldı diyemem."),
        R(@"That window has other tabs and I couldn't read them, so I didn't close it\.", "Bu pencerede başka sekmeler var ve onları okuyamadım; bu yüzden kapatmadım."),
        R(@"I couldn't open that tab, so I closed nothing\.", "O sekmeye geçemedim; hiçbir şeyi kapatmadım."),
        R(@"Closed the (.+) tab\.", "$1 sekmesi kapatıldı."),
        R(@"I pressed close, but the (.+) tab is still there\.", "Kapatma tuşuna bastım ama $1 sekmesi hâlâ açık."),
        R(@"Several windows fit: (.+)\. Which one\?", "Birden fazla pencere uyuyor: $1. Hangisi?"),
        R(@"(.+) isn't open\.", "$1 açık değil."),
        R(@"(.+) is open\.", "$1 açıldı."),
        R(@"(.+) is in front\.", "$1 öne getirildi."),
        R(@"Windows wouldn't let me bring (.+) forward\.", "Windows $1 penceresini öne getirmeme izin vermedi."),
        R(@"Closed (.+)\.", "$1 kapatıldı."),
        R(@"I asked (.+) to close\. It's still open, maybe asking you something\.", "$1 için kapatma isteği gönderdim. Hâlâ açık; size bir şey soruyor olabilir."),
        R(@"(.+) is out of the way\.", "$1 küçültüldü."),
        R(@"(.+) fills the screen\.", "$1 ekranı kapladı."),
        R(@"(.+) is on the left\.", "$1 sola alındı."),
        R(@"(.+) is on the right\.", "$1 sağa alındı."),
        R(@"(.+) wouldn't move\.", "$1 yerinden oynamadı."),
        R(@"(.+) is back\.", "$1 geri getirildi."),
        R(@"Here's your desktop\.", "Masaüstü gösteriliyor."),
        R(@"No window of yours is in front\.", "Önde bir pencereniz yok."),
        R(@"Closing\.", "Kapanıyorum."),

        // web
        R(@"That isn't a web address I can open\.", "Bu, açabileceğim bir web adresi değil."),
        R(@"Opened (.+)\.", "$1 açıldı."),
        R(@"I asked your browser to open (.+), but I can't confirm it loaded\.", "Tarayıcıdan $1 açmasını istedim, ama yüklendiğini doğrulayamıyorum."),
        R(@"The results are open\. Tell me which one to press\.", "Sonuçlar açıldı. Hangisine basayım?"),
        R(@"The results are open, but I couldn't pick one safely\. Which one should I press\?", "Sonuçlar açıldı, ama güvenle birini seçemedim. Hangisine basayım?"),
        R(@"I pressed the best match, but can't confirm it's playing\.", "En uygun sonuca bastım, ama oynadığını doğrulayamıyorum."),
        R(@"I couldn't find a matching result on the page\.", "Sayfada uyan bir sonuç bulamadım."),
        R(@"I don't know your favourite channel yet\..*", "Favori kanalınızı henüz bilmiyorum."),
        R(@"I couldn't tell which channel “(.+)” is, so here's the search\..*", "“$1” hangi kanal emin olamadım, arama sayfasını açtım."),
        R(@"Playing “(.+)” by (.+), from .+\.", "“$1” oynatılıyor ($2)."),
        R(@"I opened “(.+)” by (.+), but can't confirm it started playing\.", "“$1” ($2) açıldı, ama oynadığını doğrulayamıyorum."),

        // sound and players
        R(@"Windows wouldn't give me the volume control \((.+)\)\.", "Windows ses denetimine erişemedim ($1)."),
        R(@"There are no speakers connected\.", "Bağlı bir hoparlör yok."),
        R(@"The sound is off\.", "Ses kapalı."),
        R(@"It's at (\d+) percent\.", "Ses yüzde $1."),
        R(@"Muted\.", "Ses kapatıldı."),
        R(@"Sound is on, at (\d+) percent\.", "Ses açık, yüzde $1."),
        R(@"Volume (\d+) percent\.", "Ses yüzde $1 yapıldı."),
        R(@"Nothing is playing\.", "Şu anda çalan bir şey yok."),
        R(@"It's already playing\.", "Zaten çalıyor."),
        R(@"It's already paused\.", "Zaten duraklatılmış."),
        R(@"That player doesn't accept remote control\.", "Bu oynatıcı uzaktan kumandayı kabul etmiyor."),
        R(@"Playing\.", "Oynatılıyor."),
        R(@"Paused\.", "Duraklatıldı."),
        R(@"I sent it, but the player hasn't confirmed\.", "Komutu gönderdim, ama oynatıcı onaylamadı."),
        R(@"That player doesn't offer a next or previous\.", "Bu oynatıcıda sonraki veya önceki yok."),
        R(@"I asked the player to skip, but the title hasn't changed\.", "Oynatıcıdan atlamasını istedim, ama parça değişmedi."),
        R(@"That player doesn't let me move through the video\.", "Bu oynatıcı videoda ileri geri gitmeme izin vermiyor."),
        R(@"The player refused to move\.", "Oynatıcı yerini değiştirmedi."),
        R(@"Forward (\d+) seconds\.", "$1 saniye ileri alındı."),
        R(@"Back (\d+) seconds\.", "$1 saniye geri alındı."),
        R(@"Now (.+)\.", "Şimdi çalan: $1."),
        R(@"Playing (.+)\.", "Oynatılıyor: $1."),

        // files
        R(@"(.+) isn't there any more\.", "$1 artık yerinde değil."),
        R(@"(.+) could run code, so I'm showing it in its folder instead of opening it\.", "$1 kod çalıştırabilir; açmak yerine klasöründe gösteriyorum."),
        R(@"No program on this PC opens (.+) files\.", "Bu bilgisayarda $1 dosyalarını açan bir program yok."),
        R(@"I opened (.+), but no window has shown it yet\.", "$1 için açma komutu verdim, ama henüz penceresi görünmedi."),
        R(@"I can't find “(.+)” in your usual folders, though I stopped after a few seconds\.", "“$1” bulunamadı; arama süre dolduğu için yarıda kaldı."),
        R(@"I can't find “(.+)” in your usual folders\.", "“$1” her zamanki klasörlerinizde bulunamadı."),
        R(@"I don't know where your (.+) folder is\..*", "$1 klasörünüzün yerini bilmiyorum. Ayarlardan belirtebilirsiniz."),
        R(@"There's no .+ where I looked\.", "Baktığım yerde öyle bir dosya yok."),
        R(@"(\d+) match\. The closest is (.+?)\. Say “open it”, or “the second one”\.", "$1 sonuç var. En yakını: $2. Açmak istediğinizin adını söyleyin."),
        R(@"(.+), in (.+)\. Say “open it”\.", "Bulundu: $1 ($2 klasöründe)."),
        R(@"Screenshot saved in Pictures\.", "Ekran görüntüsü Resimler klasörüne kaydedildi."),

        // pressing, typing, scrolling
        R(@"No window is open to press anything in\.", "Basılacak açık bir pencere yok."),
        R(@"I can see (\d+) that fit\..*", "$1 tane uyuyor. Hangisini istediğinizi söyleyin."),
        R(@"I looked through (.+) and can't see “(.+)”\.", "$1 penceresine baktım, “$2” göremiyorum."),
        R(@"I can't see “(.+)” in this window\.", "Bu pencerede “$1” göremiyorum."),
        R(@"I can see (\d+) things called “(.+)”\. Which one\?", "“$2” adında $1 öğe görüyorum. Hangisi?"),
        R(@"I couldn't bring that window to the front\.", "O pencereyi öne getiremedim."),
        R(@"You took over, so I stopped\.", "Kontrolü siz aldınız, durdum."),
        R(@"“(.+)” moved or changed before I could press it, so I didn't\.", "“$1” ben basmadan yer değiştirdi, basmadım."),
        R(@"I pressed (.+), but I can't see that anything changed\.", "$1 üzerine bastım, ama bir değişiklik göremiyorum."),
        R(@"Created (.+) on the Desktop and opened it\.", "Masaüstünde $1 dosyasını oluşturup açtım."),
        R(@"Created (.+) on the Desktop, but it didn't open\.", "Masaüstünde $1 dosyasını oluşturdum ama açılmadı."),
        R(@"Pressed (.+)\.", "Basıldı: $1."),
        R(@"Nothing is ready to receive text\.", "Yazı alacak bir alan yok."),
        R(@"That's a password field\. Please type it yourself\.", "Bu bir şifre alanı. Lütfen kendiniz yazın."),
        R(@"That is a command window, so I don't type into it\. To run a command, say “komutu çalıştır” after copying it\.", "Bu bir komut penceresi, oraya yazmıyorum. Komut çalıştırmak için kopyalayıp “komutu çalıştır” deyin."),
        R(@"That field is read-only\.", "Bu alana yazılamıyor."),
        R(@"The window changed while I was typing, so I stopped\.", "Yazarken pencere değişti, durdum."),
        R(@"Windows blocked the keystrokes\.", "Windows tuş vuruşlarını engelledi."),
        R(@"Typed\.", "Yazıldı."),
        R(@"Typed, but I couldn't read the field back to check\.", "Yazdım, ama alanı okuyup doğrulayamadım."),
        R(@"I don't press system or approval shortcuts\.", "Sistem ve onay kısayollarına basmıyorum."),
        R(@"There's no window to scroll\.", "Kaydırılacak pencere yok."),
        R(@"You switched to another window, so I stopped scrolling\.", "Başka pencereye geçtiniz, kaydırmayı durdurdum."),
        R(@"Windows blocked the scroll\.", "Windows kaydırmayı engelledi."),
        R(@"Scrolled.*", "Kaydırıldı."),
        R(@"It won't go any further down\.", "Daha aşağı inmiyor."),
        R(@"It won't go any further up\.", "Daha yukarı çıkmıyor."),
        R(@"It keeps going, so I stopped there\.", "Sayfa devam ediyor, burada durdum."),
        R(@"That's the end of the page\.", "Sayfanın sonu."),
        R(@"You took over, so I stopped scrolling\.", "Kontrolü siz aldınız, kaydırmayı durdurdum."),
        R(@"I scrolled for a few minutes and stopped\.", "Birkaç dakika kaydırdım ve durdum."),
        R(@"I scrolled as far as I could and didn't see “(.+)”\.", "Sonuna kadar kaydırdım, “$1” göremedim."),
        R(@"There it is: (.+)\.", "İşte burada: $1."),
    ];

    static (Regex, string) R(string english, string turkish) => (new("^" + english + "$", RegexOptions.CultureInvariant | RegexOptions.Singleline), turkish);

    public static string Turkish(string english)
    {
        foreach (var (rx, turn) in More) if (rx.Match(english) is { Success: true } m) return turn(m);
        foreach (var (rx, turkish) in Known) if (rx.Match(english) is { Success: true } m) return m.Result(turkish);
        return english;
    }
}
