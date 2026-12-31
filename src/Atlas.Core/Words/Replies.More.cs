using System.Text.RegularExpressions;
using Atlas.Core.Mind;

namespace Atlas.Core;

/// <summary>Errors, approvals and the rest of what is answered. A sentence with another one inside it has both turned.</summary>
public static partial class Replies
{
    static (Regex, Func<Match, string>) S(string english, string turkish) => S(english, m => m.Result(turkish));
    static (Regex, Func<Match, string>) S(string english, Func<Match, string> turn) => (new("^" + english + "$", RegexOptions.CultureInvariant | RegexOptions.Singleline), turn);
    static string G(Match m, int n) => m.Groups[n].Value;
    // Days and lengths of time as the planner words them.
    static string When(string day) => day switch { "today" => "bugün", "tomorrow" => "yarın", "yesterday" => "dün", "Monday" => "pazartesi", "Tuesday" => "salı", "Wednesday" => "çarşamba", "Thursday" => "perşembe", "Friday" => "cuma", "Saturday" => "cumartesi", "Sunday" => "pazar", _ => day };
    static string Span(string length) => length.Replace("an hour and a half", "bir buçuk saat").Replace("and a half hours", "buçuk saat").Replace("an hour", "1 saat").Replace("a minute", "1 dakika").Replace("hours", "saat").Replace("minutes", "dakika");

    /// <summary>What an action is called, put as the question asked before doing it. An unknown one stays as it was.</summary>
    static readonly (Regex, Func<Match, string>)[] Actions =
    [
        S(@"Add “(.+)”", "“$1” eklensin mi"), S(@"Rename “(.+)”", "“$1” yeniden adlandırılsın mı"), S(@"Update “(.+)”", "“$1” güncellensin mi"),
        S(@"Delete “(.+)”", "“$1” silinsin mi"), S(@"Mark “(.+)” done", "“$1” tamamlandı sayılsın mı"), S(@"Move “(.+)”", "“$1” ertelensin mi"), S(@"Bring back “(.+)”", "“$1” geri getirilsin mi"),
        S(@"Send this email", "Bu e-posta gönderilsin mi"), S(@"Save this as a Gmail draft", "Bu, Gmail taslağı olarak kaydedilsin mi"), S(@"Add this to your calendar", "Bu, takviminize eklensin mi"), S(@"Move this event", "Bu etkinlik taşınsın mı"), S(@"Delete this event", "Bu etkinlik silinsin mi"),
        S(@"Open “(.+)” from Drive", "Drive'dan “$1” açılsın mı"), S(@"Upload “(.+)” \((.+)\) to your Google Drive", "“$1” ($2) Google Drive'ınıza yüklensin mi"),
        S(@"Search (YouTube|Google) for “(.+)”", "$1 üzerinde “$2” aransın mı"), S(@"Find “(.+)” on YouTube", "YouTube'da “$1” bulunsun mu"), S(@"Play “(.+)”", "“$1” oynatılsın mı"),
        S(@"Bring (.+) to the front", "$1 öne getirilsin mi"), S(@"Close the tab in (.+)", "$1 içindeki sekme kapatılsın mı"), S(@"Close (.+)", "$1 kapatılsın mı"),
        S(@"Minimise (.+)", "$1 küçültülsün mü"), S(@"Maximise (.+)", "$1 ekranı kaplasın mı"), S(@"Put (.+) on the left", "$1 sola alınsın mı"), S(@"Put (.+) on the right", "$1 sağa alınsın mı"), S(@"Restore (.+)", "$1 geri getirilsin mi"),
        S(@"Show the desktop", "Masaüstü gösterilsin mi"), S(@"Lock the PC", "Bilgisayar kilitlensin mi"), S(@"Put the PC to sleep", "Bilgisayar uyku moduna alınsın mı"),
        S(@"Restart the PC", "Bilgisayar yeniden başlatılsın mı"), S(@"Shut down the PC", "Bilgisayar kapatılsın mı"), S(@"Cancel the shutdown", "Kapatma iptal edilsin mi"),
        S(@"Press “(.+)” in (.+)", "$2 içinde “$1” üzerine basılsın mı"), S(@"Press (.+) in (.*)", "$2 içinde $1 tuşuna basılsın mı"),
        S(@"Type “(.+)” in (.+)", "$2 içine “$1” yazılsın mı"), S(@"Type in (.+)", "$1 içine yazılsın mı"),
        S(@"Scroll .+ in (.+)", "$1 kaydırılsın mı"), S(@"Keep scrolling (.+)", "$1 sürekli kaydırılsın mı"),
        S(@"Set the volume to (\d+)", "Ses yüzde $1 yapılsın mı"), S(@"Mute the sound", "Ses kapatılsın mı"), S(@"Turn the sound on", "Ses açılsın mı"),
        S(@"Save a screenshot", "Ekran görüntüsü kaydedilsin mi"), S(@"Remember (.+)", "Şunu hatırlayayım mı: $1"),
        S(@"Save the (.+) workspace", "$1 çalışma alanı kaydedilsin mi"), S(@"Save “(.+)”", "“$1” kaydedilsin mi"), S(@"Open (.+)", "$1 açılsın mı"),
    ];

    /// <summary>"Open Word" becomes "Word açılsın mı?".</summary>
    public static string Question(string summary)
    {
        var s = summary.TrimEnd('?'); foreach (var (rx, turn) in Actions) if (rx.Match(s) is { Success: true } m) return turn(m) + "?";
        return s + "?";
    }

    static readonly (Regex, Func<Match, string>)[] More =
    [
        // what the planner warns about
        S(@"(.+) is on course to miss (.+)\.", m => $"“{G(m, 1)}” teslimine yetişmeyecek gibi görünüyor ({When(G(m, 2))})."),
        S(@"About (.+) of work remains and it runs over by (.+) of working time\.", m => $"Yaklaşık {Span(G(m, 1))} iş kaldı; çalışma süresini {Span(G(m, 2))} aşıyor."),
        S(@"Move “(.+)” after it, and start with “(.+)”\.", "“$1” işini sonraya alın, “$2” ile başlayın."),
        S(@"Start “(.+)” now, or ask for a later date\.", "“$1” işine şimdi başlayın ya da daha geç bir tarih isteyin."),
        S(@"(.+) has almost no slack before (.+)\.", m => $"“{G(m, 1)}” için neredeyse hiç boşluk yok ({When(G(m, 2))})."),
        S(@"Keep today clear for it\.", "Bugünü ona ayırın."),
        S(@"(.+) still has no thumbnail\.", "“$1” için küçük resim hâlâ yok."),
        S(@"Make it before the final export\.", "Son dışa aktarmadan önce hazırlayın."),
        S(@"Still waiting(?: on (.+?))?: (.+)\.", m => G(m, 1).Length > 0 ? $"Hâlâ {G(m, 1)} bekleniyor: {G(m, 2)}." : $"Hâlâ bekleniyor: {G(m, 2)}."),
        S(@"Send a short follow-up\.", "Kısa bir hatırlatma gönderin."),
        S(@"(.+) is waiting for your reply\.", "$1 cevabınızı bekliyor."),
        S(@"Answer today\.", "Bugün cevaplayın."),
        S(@"(.+)’s terms aren’t confirmed\.", "$1 ile şartlar onaylanmadı."),
        S(@"Check the deliverables and date\.", "Teslim edilecekleri ve tarihi kontrol edin."),
        S(@"(.+) has a deadline but no video yet\.", "$1 için teslim tarihi var ama henüz video yok."),
        S(@"Choose the video for it\.", "Bunun için bir video seçin."),
        S(@"(.+) hasn’t paid (.+)\.", "$1 henüz $2 ödemedi."),
        S(@"Only (\d+) GB free on your working drive\.", "Çalışma diskinizde yalnız $1 GB boş yer var."),
        S(@"Clear old render folders before the next export\.", "Sonraki dışa aktarmadan önce eski render klasörlerini temizleyin."),
        S(@"(.+) stopped syncing\.", "$1 eşitlemeyi durdurdu."),
        S(@"Reconnect it\.", "Yeniden bağlayın."),
        // stopping, voice and the steps shown while working
        S(@"Everything is stopped\. Say or type “resume” when you want me back\.", "Her şey durduruldu. Devam etmemi istediğinizde “resume” yazın ya da söyleyin."),
        S(@"Voice isn't running\. Type with Ctrl\+Alt\+Space, or Ctrl\+Alt\+I if that one is taken\.", "Ses çalışmıyor. Ctrl+Alt+Space ile yazın; o tuş doluysa Ctrl+Alt+I."),
        S(@"Ctrl\+Alt\+X dismisses this for half an hour\.", "Ctrl+Alt+X bunu yarım saat susturur."),
        S(@"Checking the weather", "Hava durumuna bakılıyor"), S(@"Looking at the screen", "Ekrana bakılıyor"), S(@"Preparing your workspace", "Çalışma alanınız hazırlanıyor"),
        S(@"Finding (.+)", "$1 aranıyor"), S(@"Looking for (.+)", "$1 aranıyor"), S(@"Removing pauses from (.+)", "$1 içindeki duraklamalar siliniyor"),
        S(@"Writing subtitles for (.+)", "$1 için altyazı yazılıyor"), S(@"Writing subtitles, (.+)", "Altyazı yazılıyor, $1"), S(@"Writing from (\d+) sources", "$1 kaynaktan yazılıyor"), S(@"Weighing (\d+) signals", "$1 işaret değerlendiriliyor"),
        S(@"The trace log is on\.", "İzleme kaydı açık."), S(@"The trace log is off\.", "İzleme kaydı kapalı."), S(@"There is no trace log yet\.", "Henüz izleme kaydı yok."),
        S(@"The trace log is packed on your desktop\.", "İzleme kaydı masaüstünüze paketlendi."), S(@"Marked it in the trace log\.", "Kayda hata olarak işaretledim."),
        S(@"Working the trace log", "İzleme kaydı işleniyor"),
        S(@"Working the browser", "Tarayıcıda işlem yapılıyor"),
        S(@"Checking the claims", "İddialar kontrol ediliyor"), S(@"Choosing the best match", "En uygunu seçiliyor"), S(@"Gathering sources", "Kaynaklar toplanıyor"), S(@"Opening (.+)", "$1 açılıyor"), S(@"Pressing “(.+)”", "“$1” basılıyor"),
        // approvals and permission
        S(@"(.+)\? I need your approval\.", m => $"{Question(G(m, 1))} Onayınız gerekiyor."),
        S(@"There's nothing waiting for approval\.", "Onay bekleyen bir şey yok."),
        S(@"Understood\. I won't\.", "Anlaşıldı, yapmıyorum."),
        S(@"That approval is from before I restarted, so please ask me again\.", "Bu onay ben yeniden başlamadan öncesine ait; lütfen tekrar isteyin."),
        S(@"(\d+) things are waiting: (.+)\. Which one\?", "$1 iş onay bekliyor: $2. Hangisi?"),
        S(@"I couldn't press (.+): the browser didn't take it\. Please click it yourself\.", "$1 düğmesine basamadım; tarayıcı kabul etmedi. Lütfen siz tıklayın."),
        S(@"To approve that by voice, say “evet onaylıyorum” in one go\.", "Bunu sesle onaylamak için “evet onaylıyorum” cümlesini tek seferde söyleyin."),
        S(@"That can't be undone, so please approve it on screen or with Ctrl\+Alt\+Y\.", "Bu geri alınamaz; lütfen ekrandan veya Ctrl+Alt+Y ile onaylayın."),
        S(@"That approval doesn't match this action, was already used, or has expired\.", "Bu onay bu işle eşleşmiyor, kullanılmış veya süresi dolmuş."),
        S(@"You approved exactly this\.", "Bunu onayladınız."),
        S(@"Emergency stop is active\.", "Acil durdurma açık."),
        S(@"Only you can do this, from ATLAS itself\.", "Bunu yalnız siz, ATLAS içinden yapabilirsiniz."),
        S(@"That instruction came from outside content, which has no authority here\.", "Bu talimat dış bir içerikten geldi; burada yetkisi yok."),
        S(@"You've switched off my permission for this in settings\.", "Bunun iznini ayarlardan kapatmışsınız."),
        S(@"This can't be undone, so it needs your approval every time\.", "Bu geri alınamaz; her seferinde onayınız gerekir."),
        S(@"This interrupts everything you have open, so I always check first\.", "Bu, açık olan her şeyi kesintiye uğratır; önce hep sorarım."),
        S(@"This follows from something I read, so please check it first\.", "Bu, okuduğum bir şeyden kaynaklanıyor; önce kontrol edin."),
        S(@"I'm in observer mode\.", "Gözlemci modundayım."),
        S(@"That button is a weighty one, so standing permission doesn't cover it\.", "Bu önemli bir düğme; kalıcı izin bunu kapsamaz."),
        S(@"That presses Enter, which can send, so standing permission doesn't cover it\.", "Bu Enter'a basar ve bir şeyi gönderebilir; kalıcı izin bunu kapsamaz."),
        S(@"I can't tell which site this is and you've blocked some sites, so please check it\.", "Bunun hangi site olduğunu anlayamadım ve engellediğiniz siteler var; lütfen kontrol edin."),
        S(@"The site changed, so I didn't do it\.", "Site değiştiği için yapmadım."),
        S(@"That isn't a site address\.", "Bu bir site adresi değil."),
        S(@"This changes something, so it needs your OK\.", "Bu bir şeyi değiştiriyor; onayınız gerekiyor."),
        S(@"You get 40 seconds to change your mind, and apps with unsaved work can still object\.", "Vazgeçmek için 40 saniyeniz var; kaydedilmemiş işi olan uygulamalar itiraz edebilir."),
        S(@"Stopped by you\.", "Siz durdurdunuz."), S(@"Cancelled\.", "İptal edildi."),

        // errors
        S(@"I can't reach that service right now\. Nothing was changed\.", "Şu anda o hizmete ulaşamıyorum. Hiçbir şey değişmedi."),
        S(@"That took too long, so I stopped\.", "Çok uzun sürdü, durdurdum."),
        S(@"Something went wrong doing that: (.+)", "Bunu yaparken bir hata oldu: $1"),
        S(@"That needs my thinking model, and none is available right now\..*", "Bunun için düşünme modeli gerekiyor, şu anda yok. Ayarlar → Yapay zekâ bölümünden kurabilirsiniz. Doğrudan komutlar çalışır."),
        S(@"I haven't done that\. I couldn't turn it into an action, so please say it more directly\.", "Bunu yapmadım. Bir işe dönüştüremedim; lütfen daha açık söyleyin."),
        S(@"I worked on it but have nothing useful to say\.", "Uğraştım ama işe yarar bir şey bulamadım."),
        S(@"I couldn't do that\. (.*)", m => $"Bunu yapamadım. {Turkish(G(m, 1))}"),
        S(@"(.*?) One part didn't work: (.*)", m => $"{G(m, 1)} Bir kısmı olmadı: {Turkish(G(m, 2))}"),
        S(@"No thinking model is available right now\.", "Şu anda kullanılabilir bir düşünme modeli yok."),
        S(@"Add the key and choose a model first\.", "Önce anahtarı ekleyip bir model seçin."), S(@"Add the key first\.", "Önce anahtarı ekleyin."),
        S(@"No model is chosen for (.+)\. Open settings, AI\.", "$1 için model seçilmemiş. Ayarlar → Yapay zekâ."),
        S(@"(.+) didn't answer in time\.", "$1 zamanında yanıt vermedi."), S(@"(.+) sent no answer\.", "$1 yanıt göndermedi."), S(@"(.+) answered with something I can't read\.", "$1 okuyamadığım bir yanıt gönderdi."),
        S(@"The local model isn't installed\.", "Yerel model kurulu değil."), S(@"The local model took too long to load\.", "Yerel modelin yüklenmesi çok uzun sürdü."),
        S(@"Control of windows is off in this copy of ATLAS\.", "Bu kopyada pencere denetimi kapalı."), S(@"Power control is off in this copy of ATLAS\.", "Bu kopyada güç denetimi kapalı."),
        S(@"Something is covering it\.", "Üstünü bir şey kapatıyor."),
        S(@"That window runs with higher privileges than mine, so Windows won't let me act on it\.", "O pencere benden yüksek yetkiyle çalışıyor; Windows müdahale etmeme izin vermiyor."),
        S(@"That's my own window; only you can press things there\.", "Bu benim penceremdir; orada yalnız siz basabilirsiniz."),
        S(@"Windows has no text-recognition language installed\.", "Windows'ta metin tanıma dili kurulu değil."),
        S(@"I don't know the key “(.+)”\.", "“$1” tuşunu bilmiyorum."),
        S(@"I can't see a field called “(.+)”\.", "“$1” adında bir alan göremiyorum."),
        S(@"Windows wouldn't lock\.", "Windows kilitlenmedi."),
        S(@"That file isn't a video I can read\.", "Bu dosya okuyabildiğim bir video değil."), S(@"That file doesn't exist\.", "Böyle bir dosya yok."),
        S(@"I couldn't analyse its audio\.", "Sesini çözümleyemedim."), S(@"The whole recording is silent, so I left it alone\.", "Kaydın tamamı sessiz, dokunmadım."),
        S(@"There are no long pauses to remove\.", "Çıkarılacak uzun sessizlik yok."), S(@"That file has no picture I can read\.", "Dosyada okuyabildiğim görüntü yok."),
        S(@"FFmpeg couldn't write the edited copy\.", "FFmpeg düzenlenmiş kopyayı yazamadı."),
        S(@"I can't find a recording to work on\. Add your recordings folder in settings\.", "Üzerinde çalışacak kayıt bulamadım. Ayarlardan kayıt klasörünü ekleyin."),
        S(@"The settings window isn't installed next to me\.", "Ayarlar penceresi yanımda kurulu değil."),
        S(@"I no longer understand that step\.", "Bu adımı artık anlayamıyorum."),
        S(@"I couldn't reach any sources, so I have nothing reliable to tell you\.", "Hiçbir kaynağa ulaşamadım; güvenilir bir şey söyleyemem."),

        // help and how I am
        S(@"Ask what to do today, plan a video.*", "Bugün ne yapacağınızı sorun, görev ekleyin veya bitirin, uygulama açın, düğmelere bastırın, bir şey araştırın ya da düşünmem için zor bir iş verin."),
        S(@"I'm well\. (.+) needs attention\.", "İyiyim. $1 ilgi istiyor."), S(@"I'm well\. (.+) connected\.", "İyiyim. Bağlı: $1."), S(@"I'm well\. No accounts are connected yet\.", "İyiyim. Henüz bağlı hesap yok."),
        S(@"(.+) didn't open(?:; (.+) did)?\.", m => $"{G(m, 1)} açılmadı.{(m.Groups[2].Success ? $" Açılan: {G(m, 2)}." : "")}"),
        S(@"Ready for (.+)\. (.+) (?:is|are) open\.", "Hazır. Açılanlar: $2."),
        S(@"I don't know which apps you use for (\S+) yet\..*", "“$1” için hangi uygulamaları kullandığınızı henüz bilmiyorum. Bir kez “set $1 workspace: …” deyin."),

        // listening
        S(@"The local speech recogniser isn't installed\.", "Yerel konuşma tanıyıcı kurulu değil. Ayarlar → Çevrimdışı bölümünden indirebilirsiniz."),
        S(@"The speech recogniser (?:stopped while starting|took too long to start)\.", "Konuşma tanıyıcı başlatılamadı."),
        S(@"I couldn't process that\. (.*)", m => $"Bunu işleyemedim. {Turkish(G(m, 1))}"),

        // several steps
        S(@"(\d+) things to do", "$1 iş"),
        S(@"(?:I|“(.+)”) stopped at “(.+?)”\. (.*?)( I didn't do the .+ after it\. Say “continue” to do (?:it|them) anyway\.)?", m => $"“{G(m, 2)}” adımında durdum. {Turkish(G(m, 3))}{(m.Groups[4].Success ? " Sonraki adımları yapmadım. Yine de yapmam için “continue” deyin." : "")}"),
        S(@"Stopped at “(.+?)”\. (.*)", m => $"“{G(m, 1)}” adımında durdu. {Turkish(G(m, 2))}"),
        S(@"“(.+)” is done, (\d+) steps?\.", "“$1” tamamlandı ($2 adım)."),
        S(@"Done\.", "Tamam."), S(@"Stopped\.", "Durduruldu."), S(@"Closing\.", "Kapanıyorum."), S(@"ATLAS is closing\.", "ATLAS kapanıyor."),

        // everyday
        S(@"I'm working again\.", "Tekrar çalışıyorum."), S(@"Nothing was left unfinished\.", "Yarım kalan bir iş yok."), S(@"Okay\.", "Tamam."),
        S(@"Quiet until (.+)\.", "$1 saatine kadar sessizim."), S(@"Quiet\. Say “you can talk” when you want me back\.", "Sessizim. Geri dönmemi isteyince “you can talk” deyin."),
        S(@"I'm back\.", "Buradayım."), S(@"Enjoy it\. I'll leave you alone until (.+)\.", "İyi dinlenmeler. $1 saatine kadar rahatsız etmem."),
        S(@"Got it\. (.+) is your favourite channel\.", "Tamam, favori kanalınız $1."), S(@"Got it, (.+)\.", "Tamam, $1."),
        S(@"Which city\?.*", "Hangi şehir? Bir kez “my city is …” deyin, hatırlarım."), S(@"I can't find a place called (.+)\.", "“$1” adında bir yer bulamadım."),
        S(@"Which one do you mean\? I have no list open right now\.", "Hangisi? Şu anda açık bir listem yok."),
        S(@"There was only one: (.+)\.", "Yalnız bir tane vardı: $1."), S(@"There are only (.+)\.", "Yalnız $1 tane var."), S(@"Which one\?", "Hangisi?"),
        // Google Drive
        S(@"Drive isn't connected\. (.+)", m => "Drive bağlı değil. " + Turkish(G(m, 1))),
        S(@"Needs your Google client ID\. See docs/INTEGRATIONS\.md\.", "Google istemci kimliğiniz gerekiyor. docs/INTEGRATIONS.md dosyasına bakın."),
        S(@"Needs you to sign in to Google\.", "Google'da oturum açmanız gerekiyor."),
        S(@"This permission wasn't granted at sign-in\.", "Bu izin oturum açarken verilmedi. Yeniden oturum açın."),
        S(@"Google Drive refused access\. Please sign in again\.", "Google Drive erişimi reddetti. Yeniden oturum açın."),
        S(@"Google sign-in has expired\. Please sign in again\.", "Google oturumunun süresi dolmuş. Yeniden oturum açın."),
        S(@"The Google Drive API isn't switched on in your Google Cloud project\.", "Google Cloud projenizde Google Drive API etkin değil."),
        S(@"Google Drive asked me to slow down\.", "Google Drive yavaşlamamı istedi. Biraz sonra yeniden deneyin."),
        S(@"No file in your Drive has “(.+)” in its name\.", "Drive'ınızda adında “$1” geçen dosya yok."),
        S(@"Found “(.+)” in your Drive\. Say “ilkini aç”\.", "Drive'ınızda “$1” bulundu. Açmak için “ilkini aç” deyin."),
        S(@"(\d+) files match in your Drive\. Say which one, for example “ikincisini aç”\.", "Drive'ınızda $1 dosya uyuyor. Hangisi olduğunu söyleyin, örneğin “ikincisini aç”."),
        S(@"Drive gave an address I don't trust, so I didn't open it\.", "Drive güvenmediğim bir adres verdi, açmadım."),
        S(@"This sends a file from this PC to your Google Drive, so I always check first\.", "Bu, bilgisayarınızdaki bir dosyayı Google Drive'ınıza gönderir; o yüzden her seferinde soruyorum."),
        S(@"That is a folder\. I upload one file at a time\.", "Bu bir klasör. Her seferinde tek dosya yüklerim."),
        S(@"I can't find “(.+)” in your usual folders\.", "“$1” adlı dosyayı her zamanki klasörlerinizde bulamadım."),
        S(@"Several files match “(.+)”: (.+)\. Say the full name\.", "“$1” için birden çok dosya var: $2. Tam adını söyleyin."),
        S(@"“(.+)” is larger than 100 MB, so I don't upload it\.", "“$1” 100 MB'tan büyük, yüklemiyorum."),
        S(@"The file changed after you were asked, so I didn't upload it\.", "Dosya size sorduktan sonra değişti, yüklemedim."),
        S(@"Uploaded “(.+)” to your Drive\.", "“$1” Drive'ınıza yüklendi."),
        S(@"Drive didn't confirm the upload\.", "Drive yüklemeyi doğrulamadı."),
        S(@"The upload failed\. (.+)", m => "Yükleme başarısız oldu. " + Turkish(G(m, 1))),
        // Gmail and the calendar
        S(@"Gmail isn't connected\. (.+)", m => "Gmail bağlı değil. " + Turkish(G(m, 1))),
        S(@"The calendar isn't connected\. (.+)", m => "Takvim bağlı değil. " + Turkish(G(m, 1))),
        S(@"(Gmail|Google Calendar) refused access\. Please sign in again\.", "$1 erişimi reddetti. Yeniden oturum açın."),
        S(@"The (Gmail|Google Calendar) API isn't switched on in your Google Cloud project\.", "Google Cloud projenizde $1 API etkin değil."),
        S(@"(Gmail|Google Calendar) asked me to slow down\.", "$1 yavaşlamamı istedi. Biraz sonra yeniden deneyin."),
        S(@"No mail matches that\.", "Buna uyan e-posta yok."), S(@"One message\. Say “ilkini oku”\.", "Bir ileti bulundu. Okumak için “ilkini oku” deyin."),
        S(@"The newest (\d+) messages are on screen\. Say which one, for example “ikincisini oku”\.", "En yeni $1 ileti ekranda. Hangisi olduğunu söyleyin, örneğin “ikincisini oku”."),
        S(@"The message is on screen\.", "İleti ekranda."),
        S(@"What should it say\?.*", "Ne yazılsın? Örneğin “ali@ornek.com adresine mail gönder, konu Toplantı, mesaj: Yarın görüşelim”."),
        S(@"That address doesn't look right, so I didn't do anything\.", "Bu adres doğru görünmüyor, hiçbir şey yapmadım."),
        S(@"The message is empty, so I didn't do anything\.", "İleti boş, hiçbir şey yapmadım."),
        S(@"That is too long to show whole on the approval card.*", "Onay kartında tamamını gösteremeyecek kadar uzun, bu yüzden göndermiyorum. “Gönder” yerine “taslağı hazırla” deyip Gmail'den gönderin."),
        S(@"That is too long for a draft\.", "Taslak için bile çok uzun."),
        S(@"Sent\.", "Gönderildi."), S(@"The draft is in Gmail\. Nothing has been sent\.", "Taslak Gmail'de. Hiçbir şey gönderilmedi."),
        S(@"Gmail didn't confirm that it was sent\..*", "Gmail gönderildiğini doğrulamadı. Yeniden denemeden önce Gönderilmiş klasörüne bakın."), S(@"Gmail didn't confirm the draft\.", "Gmail taslağı doğrulamadı."),
        S(@"I couldn't confirm that it was sent\. Look in Sent before trying again\. (.+)", m => "Gönderildiğini doğrulayamadım. Yeniden denemeden önce Gönderilmiş klasörüne bakın. " + Turkish(G(m, 1))),
        S(@"The draft wasn't saved\. (.+)", m => "Taslak kaydedilemedi. " + Turkish(G(m, 1))),
        S(@"This changes your calendar, so I always check first\.", "Bu takviminizi değiştirir; o yüzden her seferinde soruyorum."),
        S(@"The guest list doesn't fit on the approval card.*", "Davetli listesi onay kartına sığmıyor; bunu Google Takvim'den yapın."), S(@"Nothing on the calendar then\.", "O aralıkta takvimde bir şey yok."), S(@"(\d+) events; the first five are on screen\.", "$1 etkinlik var; ilk beşi ekranda."), S(@"(\d+) events? (?:is|are) on screen\.", "$1 etkinlik ekranda."),
        S(@"When is it\?.*", "Ne zaman? Gün veya saatle söyleyin, örneğin “takvime yarın saat 15'te diş hekimi ekle”."), S(@"What should I call it\?", "Etkinliğin adı ne olsun?"),
        S(@"To when\?.*", "Ne zamana? Örneğin “yarın saat 16'ya”."), S(@"I can't find an event called “(.+)”\.", "“$1” adında bir etkinlik bulamadım."),
        S(@"Several events match\. Say which one, for example “ikincisini seç”\.", "Birden çok etkinlik uyuyor. Hangisi olduğunu söyleyin, örneğin “ikincisini seç”."),
        S(@"Added to your calendar\.", "Takviminize eklendi."), S(@"Google didn't confirm the event\.", "Google etkinliği doğrulamadı."), S(@"Google didn't confirm the change\.", "Google değişikliği doğrulamadı."),
        S(@"The event was moved\.", "Etkinlik taşındı."), S(@"The event was deleted\.", "Etkinlik silindi."), S(@"The event changed after you were asked, so I didn't change it\.", "Etkinlik size sorduktan sonra değişmiş, dokunmadım."),
        S(@"I couldn't confirm the change\. Look at your calendar before trying again\. (.+)", m => "Değişikliği doğrulayamadım. Yeniden denemeden önce takvime bakın. " + Turkish(G(m, 1))),
        S(@"Signing out closes everything you have open, so I leave that one to you\.", "Oturumu kapatmak açık olan her şeyi kapatır; onu size bırakıyorum."),
        S(@"Cancelled\. The PC stays on\.", "İptal edildi. Bilgisayar açık kalacak."), S(@"No shutdown was running\.", "Bekleyen bir kapatma yoktu."),
        S(@"Restarting in 40 seconds\..*", "40 saniye içinde yeniden başlatılacak. Durdurmak için “cancel the restart” deyin."),
        S(@"Shutting down in 40 seconds\..*", "40 saniye içinde kapanacak. Durdurmak için “cancel the shutdown” deyin."),
        S(@"Locked\.", "Kilitlendi."), S(@"Going to sleep\.", "Uyku moduna geçiliyor."),
        S(@"No window is open\.", "Açık pencere yok."),
        S(@"(.+) is in front, but it doesn't show me any text or buttons\.", "$1 önde, ama bana yazı veya düğme göstermiyor."),
        S(@"You're in (.+)\. I can see (\d+) things, such as (.+)\. Tell me which one to press\.", "$1 penceresindesiniz. $2 öğe görüyorum, örneğin $3. Hangisine basayım?"),
        S(@"Scrolled (down|up)\.", "Kaydırıldı."), S(@"That's the bottom\.", "Sayfanın en altı."), S(@"That's the top\.", "Sayfanın en üstü."),
        S(@"The latest is (.+), from (.+)\.", "En son kayıt: $1."),
        S(@"Deep focus\.", "Derin odak."), S(@"Back to normal\.", "Normale dönüldü."),
        S(@"I'll remember that\.", "Bunu hatırlayacağım."), S(@"Corrected\. It was (.+); now it's (.+)\.", "Düzelttim. Eskisi $1, yenisi $2."),
        S(@"About what\?", "Ne hakkında?"), S(@"I have nothing saved about (.+)\.", "$1 hakkında kayıtlı bir şeyim yok."),
        S(@"Which apps\?", "Hangi uygulamalar?"), S(@"Saved\. Your (.+) workspace is (.+)\.", "Kaydedildi. $1 çalışma alanınız: $2."),
        S(@"Saved\. “(.+)” now means: (.+)\.", "Kaydedildi. “$1” artık şu demek: $2."),
        S(@"Forgotten\.", "Silindi."), S(@"I don't have one called “(.+)”\.", "“$1” adında bir kayıt yok."), S(@"None yet\..*", "Henüz yok."),
        S(@"Settings are open\.", "Ayarlar açıldı."), S(@"Windows settings are open\.", "Windows ayarları açıldı."), S(@"Here\.", "İşte burada."),
        S(@"I found nothing on “(.+)” to show you\.", "“$1” için gösterecek bir şey bulamadım."),

        // planning
        S(@"What's the title\?", "Başlık ne?"), S(@"Which task or video do you mean\?", "Hangi görev veya video?"),
        S(@"No videos are planned yet\..*", "Henüz planlanmış video yok."), S(@"Nothing is blocking you\.", "Sizi engelleyen bir şey yok."),
        S(@"Nothing I can see\.", "Gördüğüm bir sorun yok."), S(@"No sponsor is waiting on you, as far as my records show\.", "Kayıtlarıma göre yanıt bekleyen sponsor yok."),
        S(@"No sponsorships are recorded yet\.", "Henüz kayıtlı sponsorluk yok."), S(@"No payments are outstanding in my records\.", "Kayıtlarımda bekleyen ödeme yok."),
        S(@"No accounts are connected yet, so there's nothing to sync\..*", "Henüz bağlı hesap yok; eşitlenecek bir şey yok. Ayarlardan bağlayabilirsiniz."),
        S(@"Checking (.+) now\.", "$1 kontrol ediliyor."),
    ];

    /// <summary>The words of a card in Turkish. Names of tasks, files and the like in its lists are left alone.</summary>
    public static Scene Turkish(Scene s) => s with
    {
        Parts = [.. s.Parts.Select(p => p switch
        {
            Notice n => n.Text.StartsWith("Gönderen: ") ? n : n with { Text = Turkish(n.Text) }, // a message is shown as it was written
            Ask a => a with { Text = Question(a.Text), Detail = a.Detail == null ? null : a.Detail.Contains('\n') ? a.Detail : Turkish(a.Detail) },
            Agenda a => a with { Heading = a.Heading switch { "Found" => "Bulunanlar", "Which one?" => "Hangisi?", "Tasks" => "Görevler", _ => a.Heading } },
            _ => p,
        })]
    };
}
