using System.Text.RegularExpressions;

namespace Atlas.Core.Mind;

/// <summary>
/// Everyday commands in Turkish. They become the same intents, with the same slot values, as the English ones, so the same
/// code runs them and the same permission checks apply. Matching runs on a copy without Turkish letters; names, searches
/// and titles are taken from the sentence as it was written. Every pattern covers a whole sentence.
/// </summary>
public static class TurkishCommands
{
    const string Start = @"^(?:lutfen )?(?:bana )?";
    const string End = @"(?: lutfen)?[.!?]*$";
    const string Open = @"(?:ac|acin|acsana|acar misin|acabilir misin)";
    const string Close = @"(?:kapat|kapatin|kapatsana|kapatir misin|kapatabilir misin)";
    const string Show = $@"(?:goster|gosterir misin|listele|{Open})";
    const string Find = @"(?:bul|bulun|bulsana|bulur musun|bulabilir misin)";
    const string Play = @"(?:cal|calar misin|oynat|oynatir misin|ac|acar misin|baslat)";
    const string Num = @"\d{1,3}";
    const string Drive = @"(?:google )?(?:drive|drayv)";
    const string Work = @"(?:is|sirket|outlook)";
    const string Own = @"(?:sahsi|kisisel|hotmail)(?: outlook| microsoft)?";
    // Words that are switches or parts of the PC, never the name of a program to open or close.
    const string NotAnApp = @"(?!(?:sesi?|isik\w*|wi-?fi\w*|bluetooth\w*|mikrofon\w*|kamera\w*|bilgisayar\w*|ekran\w*|muzigi?|videoyu?|sarkiyi?|bunu|sunu|onu|bu|su|o|her ?seyi|hepsini|tum\w*|butun\w*|bir|dosyayi?|klasoru?|sayfayi?|karnim)(?![\w-]))(?![^']*(?:sharingan|mod(?:u|unu)?(?!\w)))";
    const string App = $@"(?<app>{NotAnApp}[\w+.#&-]+?(?: [\w+.#&-]+?){{0,2}}?)(?:'[a-z]{{1,3}}|(?<=ri|si)ni| uygulamasini| programini)?";

    // Whose camera, if they said. The computer's own camera and the Camera app are not home cameras.
    const string Cam = @"(?:(?<name>(?!bilgisayar|web|laptop|on |arka )[a-z0-9][a-z0-9' ]{0,38}?) )?";

    static (string Name, Regex Rx, (string Slot, string Value)[] Fixed)[] Boxed(string p, string word) =>
    [
        R($"{p}.mail.list", $@"(?:(?<which>yeni|okunmamis|son|gelen) )?{word} (?:maillerim(?:i|e)?|mailleri(?:mi)?|e-?postalarim(?:i|a)?|e-?postalari(?:mi)?|gelen kutu(?:mu|ma|su(?:nu)?)?) (?:goster|gosterir misin|listele|oku|bak|kontrol et|neler)"),
        R($"{p}.mail.list", $@"(?<which>yeni|okunmamis) {word} (?:mail(?:im|ler|lerim)?|e-?posta(?:m|lar|larim)?) var mi"),
        R($"{p}.mail.find", $@"{word} (?:mailleri(?:mde|nde)|maillerde) (?<q>.{{2,}}?) (?:ara|bul|arat)"),
        R($"{p}.mail.find", $@"(?<q>.{{2,}}?)(?:'?(?:den|dan|ten|tan) gelen| ile ilgili| hakkindaki| konulu) {word} (?:mail(?:leri(?:mi|ni)?|i)?|e-?posta(?:lari(?:ni)?|yi)?) (?:goster|bul|listele|ara|oku)"),
        R($"{p}.mail.delete", $@"(?:bu|su|o) {word} (?:mailini|maili|e-?postasini|e-?postayi) sil"),
        R($"{p}.cal.list", $@"(?:(?<when>bugun|yarin|bu hafta|haftaya|gelecek hafta) )?{word} (?:takvimim|takvim)(?:de|deki|i)? (?:(?<when>bugun|yarin|bu hafta|haftaya|gelecek hafta) )?(?:ne(?:ler)? var|goster|listele|bak)"),
        R($"{p}.cal.list", $@"(?<when>bugun|yarin|bu hafta|haftaya|gelecek hafta)(?:ku|ki)? {word} (?:toplantilarim|etkinliklerim|randevularim)(?: (?:var|ne|neler|goster))?"),
        R($"{p}.cal.add", $@"{word} takvim(?:ime|ine|e) (?<what>.{{2,}}?) (?:ekle|yaz|koy|ekler misin)"),
        R($"{p}.cal.add", $@"(?<what>.{{2,}}?) {word} takvim(?:ime|ine|e) (?:ekle|yaz|koy|ekler misin)"),
        R($"{p}.cal.delete", $@"{word} takvim(?:imden|inden|den) (?<what>.{{2,}}?)(?: (?:etkinligini|toplantisini|randevusunu))? (?:sil|kaldir|iptal et)"),
        R($"{p}.cal.delete", $@"(?<what>.{{2,}}?) {word} (?:etkinligini|toplantisini|randevusunu) (?:sil|kaldir|iptal et)"),
        R($"{p}.cal.move", $@"(?<what>.{{2,}}?) {word} (?:etkinligini|toplantisini|randevusunu) (?<when>.{{2,}}?) (?:tasi|ertele|al|cek)"),
    ];

    static readonly (string Name, Regex Rx, (string Slot, string Value)[] Fixed)[] Rules =
    [
        // The home cameras come first: "kamerayı kapat" is no window and "kızımın kamerasını aç" no program.
        R("camera.open", $@"{Cam}(?:kamerasini|kamerayi|kamera goruntusunu|kamerasinin goruntusunu) (?:{Show}|izle|izlet|getir)"),
        R("camera.open", $@"{Cam}(?:kameraya|kamerasina) (?:baglan|bak)"),
        R("camera.close", $@"{Cam}(?:kameralari|kamerasini|kamerayi|kamera goruntusunu|kamera penceresini) {Close}"),
        R("camera.size", $@"{Cam}(?:kamerasini|kamerayi|kamera goruntusunu|kamera penceresini) buyut", ("op", "big")),
        R("camera.size", $@"{Cam}(?:kamerasini|kamerayi|kamera goruntusunu|kamera penceresini) kucult", ("op", "small")),
        R("camera.move", $@"{Cam}(?:kamerayi|kamerasini|kamera)(?: (?<amount>biraz daha|biraz|azicik|daha|cok|iyice))? (?<dir>saga|sola|yukari|asagi)(?:ya)?(?: dogru)?(?: (?:cevir|cevirir misin|dondur|dondurur misin|don|cek|al|kaydir|bak|baktir|oynat|getir))?"),
        R("camera.zoom", $@"{Cam}(?:kamerayi|kamerasini|kamerada|kameranin|kamera goruntusunu|kamera) (?:(?:biraz|daha|biraz daha) )?(?:yakinlastir|zoom ?(?:yap|in)|zumla|yaklastir)", ("op", "in")),
        R("camera.zoom", $@"{Cam}(?:kamerayi|kamerasini|kamerada|kameranin|kamera goruntusunu|kamera) (?:(?:biraz|daha|biraz daha) )?(?:uzaklastir|zoom out(?: yap)?)", ("op", "out")),
        R("camera.zoom", $@"{Cam}(?:kamerayi|kamerasini|kamera goruntusunu|kamera) (?:normal|normale)(?: (?:yap|dondur|don|getir|al|gorunum|boyut|goruntu))?", ("op", "reset")),
        R("camera.zoom", $@"{Cam}(?:kamerada|kameranin|kamerayi) (?:zoomu|zumu|yakinlastirmayi) (?:kapat|kaldir|sifirla|iptal et)", ("op", "reset")),
        R("journal", @"(?:(?:bunu|bu islemi|bu kaydi) )?(?:bir )?hata(?:li)? (?:olarak )?(?:isaretle|kaydet)", ("op", "mark")),
        R("journal", @"(?:bu )?(?:izleme )?kaydi(?:ni)? paketle", ("op", "pack")),
        R("journal", @"(?:izlemeyi|izleme kaydini|kayit tutmayi|kaydi) (?:durdur|kapat)", ("op", "off")),
        R("journal", @"(?:izlemeyi|izleme kaydini|kayit tutmayi|kaydi) (?:baslat|ac)", ("op", "on")),
        // Drive comes early: "Drive'da … ara" is not a web search, and "ikincisini aç" is not a program.
        R("drive.upload", $@"(?<name>.{{2,}}?)(?: (?:dosyasini|belgesini|pdf'?ini|videosunu|resmini|fotografini))? {Drive}(?:['’]?y?[ae])? (?:yukle|yukler misin|yukleyebilir misin|gonder|at|kaydet)"),
        R("drive.find", $@"{Drive}(?:['’]?(?:da|de|daki|deki))? (?<name>.{{2,}}?)(?: (?:dosyasini|dosyasi|belgesini|belgesi|klasorunu))? (?:{Find}|ara|arat|var mi)"),
        R("drive.open", $@"{Drive}(?:['’]?(?:daki|deki|dan|den)) (?<name>.{{2,}}?)(?: (?:dosyasini|belgesini|klasorunu))? {Open}"),
        R("drive.open", $@"{Drive}(?:['’]?(?:da|de)) (?<name>.{{2,}}?) (?:dosyasini|belgesini|klasorunu) {Open}"),
        R("refer", $@"(?:birincisini|birinciyi|ilkini) (?:{Open}|sec|oku)", ("n", "first")),
        R("refer", $@"(?:ikincisini|ikinciyi) (?:{Open}|sec|oku)", ("n", "second")),
        R("refer", $@"(?:ucuncusunu|ucuncuyu) (?:{Open}|sec|oku)", ("n", "third")),
        R("refer", $@"(?:dorduncusunu|dorduncuyu) (?:{Open}|sec|oku)", ("n", "fourth")),
        R("refer", $@"(?:besincisini|besinciyi) (?:{Open}|sec|oku)", ("n", "fifth")),
        // The company account is always named ("iş", "şirket"), and comes before the same words about Google.
        // The personal account is asked first: "şahsi outlook …" must not be taken for the company one.
        .. Boxed("ms", Own),
        .. Boxed("work", Work),
        // Mail and the calendar. Sending a new message is read by Letter below, which has no length limit.
        R("mail.list", @"(?:(?<which>yeni|okunmamis|son|gelen) )?(?:maillerim(?:i|e)?|mailleri|e-?postalarim(?:i|a)?|e-?postalari|gelen kutu(?:mu|ma|su(?:nu)?)?) (?:goster|gosterir misin|listele|oku|bak|kontrol et|neler)"),
        R("mail.list", @"(?<which>yeni|okunmamis) (?:mail(?:im|ler|lerim)?|e-?posta(?:m|lar|larim)?) var mi"),
        R("mail.find", @"(?<from>.{2,}?)'?(?:den|dan|ten|tan) gelen (?:mail(?:leri|ler|i)?|e-?posta(?:lari|lar|yi)?) (?:goster|bul|listele|oku|var mi)"),
        R("mail.find", @"(?<q>.{2,}?) (?:ile ilgili|hakkindaki|konulu) (?:mail(?:leri|i)?|e-?posta(?:lari|yi)?) (?:goster|bul|listele|ara|oku)"),
        R("mail.find", @"maillerde (?<q>.{2,}?) (?:ara|bul|arat)"),
        R("calendar.list", @"(?:(?<when>bugun|yarin|bu hafta|haftaya|gelecek hafta) )?(?:takvimim|takvim)(?:de|deki|i)? (?:(?<when>bugun|yarin|bu hafta|haftaya|gelecek hafta) )?(?:ne(?:ler)? var|goster|listele|bak)"),
        R("calendar.list", @"(?<when>bugun|yarin|bu hafta|haftaya|gelecek hafta)(?:ku|ki)? (?:(?:hangi )?(?:toplantilarim|etkinliklerim|randevularim))(?: (?:var|ne|neler|goster))?"),
        R("calendar.add", @"takvim(?:ime|e) (?<what>.{2,}?) (?:ekle|yaz|koy|ekler misin)"),
        R("calendar.add", @"(?<what>.{2,}?) takvim(?:ime|e) (?:ekle|yaz|koy|ekler misin)"),
        R("calendar.delete", @"takvimden (?<what>.{2,}?)(?: (?:etkinligini|toplantisini|randevusunu))? (?:sil|kaldir|iptal et)"),
        R("calendar.delete", @"(?<what>.{2,}?) (?:etkinligini|toplantisini|randevusunu) (?:takvimden )?(?:sil|kaldir|iptal et)"),
        R("calendar.move", @"(?<what>.{2,}?) (?:etkinligini|toplantisini|randevusunu) (?<when>.{2,}?) (?:tasi|ertele|al|cek)"),
        // Tasks come first: "… görevini kapat" is about the task, not a program window.
        R("task.list", $@"(?:(?:acik|bekleyen|tum) )?(?:gorevler|gorevleri|gorevlerim|gorevlerimi) (?:{Show}|neler)"),
        R("task.drop", @"(?:tum|butun) (?:gorevleri|hatirlatmalari) (?:sil|temizle|iptal et|kaldir)", ("all", "1")),
        R("task.restore", @"(?:(?:son )?(?:silinen|sildigim|sildigin) |(?:bu|o) )?(?:gorevi|gorevimi) geri (?:getir|al|yukle)"),
        R("task.restore", @"(?<task>.+?) (?:gorevini|gorevi) geri (?:getir|al|yukle)"),
        R("task.done", @"(?:bu )?(?:gorevi|hatirlatmayi) (?:kapat|tamamla|bitir)"),
        R("task.drop", @"(?:bu )?(?:gorevi|hatirlatmayi) (?:sil|iptal et|kaldir)"),
        R("task.done", @"(?<task>.+?) (?:gorevini|gorevi|isini|hatirlatmasini|hatirlaticisini) (?:kapat|kapatin|tamamla|bitir|tamamlandi)"),
        R("task.done", @"(?<task>(?!(?:bunu|onu|sunu) ).+?) (?:gorevini )?(?:tamamladim|bitirdim)"),
        R("task.drop", @"(?<task>.+?) (?:gorevini|gorevi|hatirlatmasini|hatirlaticisini) (?:sil|iptal et|kaldir)"),
        R("task.move", @"(?<task>.+?) (?:gorevini|gorevi|hatirlatmasini) (?<when>.+?) (?:ertele|tasi)"),
        R("stop", @"(?:dur|durdur|yeter|her ?seyi (?:durdur|iptal et)|hepsini (?:durdur|iptal et))"),
        R("rest", @"(?:(?:artik|simdi|tamam) )?(?:dinlemeyi (?:birak(?:abilirsin)?|kes|durdur)|uyu(?:yabilirsin)?|uyku(?:ya| moduna) (?:gec(?:ebilirsin|in|sene)?|don)|bekleme moduna gec|beni dinleme|bu kadar)(?: artik)?"),
        R("resume", @"(?:calismaya devam et|tekrar calismaya basla)"),
        R("continue", @"(?:devam et|devam|kaldigin yerden devam et)"),
        R("undo", @"(?:(?:onu |bunu |son islemi |yaptigini |sildigini )?geri (?:al|getir)|(?:son )?(?:silineni|sildigini|sildigimi) geri (?:al|getir))"),
        R("quiet.on", @"(?:sessiz ol|sus|sessiz moda gec|sessiz modu ac|rahatsiz etme)"),
        R("quiet.off", @"(?:konusabilirsin|sessiz modu kapat|sesini ac)"),
        // "Ayarlar" means my own; the PC's are meant only when the PC or Windows is named.
        R("settings.open", $@"(?:(?:windows|bilgisayar|pc|sistem)(?:['’]?(?:un|in))? ayarlar(?:ini|in|i)?(?: {Show})?)", ("of", "windows")),
        R("settings.open", $@"(?:(?:(?:(?:atlas(?:['’]?(?:in|nin))?|senin|kendi) )*ayarlar(?:ini|in|i)?(?: (?:menusu(?:nu)?|ekrani(?:ni)?|penceresi(?:ni)?|sayfasi(?:ni)?))?(?: {Show})?)|(?:atlas )?ayarlara (?:git|gir))"),
        R("time", @"(?:saat kac(?: oldu)?|bugun (?:gunlerden ne|ayin kaci|hangi gun)|bugunun tarihi(?: ne)?|tarih ne)"),
        R("agenda", @"(?:bugun (?:ne yapmaliyim|ne yapacagim|neler yapmaliyim|ne is var|planim ne)|bugunku (?:planim|islerim|gorevlerim)(?: (?:ne|neler|goster))?|gunun plani)"),
        R("status", @"(?:nasilsin|durum ne|sistem durumu|orada misin|calisiyor musun)"),
        R("help", @"(?:yardim|neler yapabilirsin|ne yapabilirsin|komutlar)"),
        R("hide", @"(?:tesekkurler|tesekkur ederim|sag ?ol|gizlen)"),
        R("panels", @"(?:(?:tum |butun )?(?:pencereleri|panelleri)|her ?seyi|hepsini) kapat", ("all", "1")),
        R("remind.list", @"(?:(?<all>tum|butun) )?(?:(?:kurdugum|kurdugun|kurulu|aktif|bekleyen|son|su|bu) )?(?:(?:\d+|yarim) (?:saniye|dakika|dk|saat)(?:lik)? )?(?:hatirlatici|zamanlayici|sayac|alarm|geri sayim)(?:lar)?(?:imi|ini|yi|mi|i|ciyi)? (?:iptal et|iptal edin|iptal eder misin|iptal edebilir misin|sil|kapat|durdur|kaldir)", ("cancel", "1")),

        R("volume", @"(?:sesi|ses seviyesini) (?:biraz )?(?:yukselt|artir|arttir|yukseltir misin|artirir misin)(?: biraz)?", ("dir", "up")),
        R("volume", @"(?:sesi|ses seviyesini) (?:biraz )?(?:kis|azalt|dusur|kisar misin|azaltir misin)(?: biraz)?", ("dir", "down")),
        R("volume", $@"(?:sesi {Close}|sesi kes|sessize al)", ("dir", "mute")),
        R("volume", $@"sesi {Open}", ("dir", "unmute")),
        R("volume", $@"(?:sesi|ses seviyesini) (?:yuzde )?(?<set>{Num})(?:'[a-z]{{1,3}})? (?:yap|olsun|ayarla|getir|cikar|indir)"),
        R("volume", @"(?:ses (?:seviyesi )?(?:kac|ne kadar))"),

        R("media.pause", @"(?:(?:videoyu|muzigi|sarkiyi) (?:durdur|duraklat|beklet)|duraklat)", ("hold", "1")),
        R("media.pause", @"(?:(?:videoyu|muzigi|sarkiyi) (?:oynat|baslat|devam ettir|cal)|oynat)", ("play", "1")),
        R("media.skip", @"(?:sonraki|siradaki)(?: (?:sarki|parca|video))?(?:ya|yi|ye)?(?: gec)?", ("next", "1")),
        R("media.skip", @"onceki(?: (?:sarki|parca|video))?(?:ya|yi|ye)?(?: (?:gec|don))?", ("prev", "1")),
        R("media.skip", $@"(?<n>{Num}) saniye ileri(?: (?:sar|al|git))?", ("unit", "seconds"), ("fwd", "1")),
        R("media.skip", $@"(?<n>{Num}) saniye geri(?: (?:sar|al|git))?", ("unit", "seconds"), ("back", "1")),
        R("media.skip", $@"(?<n>{Num}) dakika ileri(?: (?:sar|al|git))?", ("unit", "minutes"), ("fwd", "1")),
        R("media.skip", $@"(?<n>{Num}) dakika geri(?: (?:sar|al|git))?", ("unit", "minutes"), ("back", "1")),

        R("screenshot", @"(?:ekran goruntusu|ekran resmi) (?:al|alir misin|cek|kaydet)"),
        R("scroll", @"(?:(?:sayfayi )?(?:biraz )?asagi(?: dogru)? (?:kaydir|in))", ("dir", "down")),
        R("scroll", @"(?:(?:sayfayi )?(?:biraz )?yukari(?: dogru)? (?:kaydir|cik))", ("dir", "up")),
        R("keys", @"(?:klavyeden )?(?:enter|giris)(?:['’]?(?:a|e|ya|ye))?(?: tusuna)? bas(?:ar misin)?", ("combo", "enter")),
        R("keys", @"(?:klavyeden )?(?:esc|escape)(?:['’]?(?:a|e|ya|ye))?(?: tusuna)? bas(?:ar misin)?", ("combo", "esc")),
        R("keys", @"(?:klavyeden )?tab(?:['’]?(?:a|e|ya|ye))?(?: tusuna)? bas(?:ar misin)?", ("combo", "tab")),
        R("keys", $@"yeni (?:bir )?sekme {Open}", ("act", "new tab")),
        R("keys", $@"(?:bu )?sekmeyi {Close}", ("act", "close")),
        R("keys", @"(?:(?:son )?(?:kapatilan|kapattigin|kapattigim) |son |o )?(?:kapali )?sekmeyi (?:tekrar|yeniden|geri) (?:ac|getir)", ("act", "reopen")),
        R("keys", @"(?:son )?(?:kapatilan|kapattigin|kapattigim) sekmeyi (?:ac|getir)", ("act", "reopen")),
        R("keys", @"sonraki sekme(?:ye gec)?", ("act", "next tab")),
        R("keys", @"onceki sekme(?:ye gec)?", ("act", "previous tab")),
        R("keys", @"(?:geri git|onceki sayfaya don)", ("act", "go back")),
        R("keys", @"(?:bu )?(?:sayfayi|sekmeyi) (?:bir )?(?:yenile(?:r misin|yin)?|yeniden yukle|tazele)", ("act", "page")),
        R("keys", @"tam ekran(?: yap| ac)?", ("act", "full screen")),

        R("power", $@"(?:bilgisayari|pc'yi) {Close}", ("op", "shut down")),
        R("power", @"(?:bilgisayari|pc'yi) yeniden baslat", ("op", "restart")),
        R("power", @"(?:bilgisayari (?:uyut|uyku(?: modu)?na al))", ("op", "sleep")),
        R("power", @"(?:bilgisayari|ekrani) kilitle", ("op", "lock")),
        R("power", @"(?:kapatmayi|yeniden baslatmayi) (?:iptal et|durdur)", ("op", "cancel")),

        R("window", @"(?:masaustunu goster|masaustune don|(?:her ?seyi|tum pencereleri) (?:kucult|asagi al))", ("op", "show")),

        R("file.open", $@"(?:indirilenler|indirilenleri|indirilenler klasorunu) {Open}", ("folder", "downloads")),
        R("file.open", $@"(?:belgeler|belgelerim|belgeleri|belgelerimi|belgeler klasorunu) {Open}", ("folder", "documents")),
        R("file.open", $@"masaustu klasorunu {Open}", ("folder", "desktop")),
        R("file.open", $@"(?:resimler|resimlerim|resimlerimi|resimler klasorunu|fotograflarimi) {Open}", ("folder", "pictures")),
        R("file.open", $@"(?:ekran goruntuleri(?:ni| klasorunu)?) {Open}", ("folder", "screenshots")),
        R("file.open", $@"(?:son|en son|en yeni) ekran goruntusunu {Show}", ("thing", "screenshot"), ("latest", "1")),
        R("file.open", $@"(?:son|en son|en yeni) (?:indirileni|indirdigim dosyayi|indirilen dosyayi) {Open}", ("thing", "download"), ("latest", "1")),
        R("file.open", $@"(?:son|en son|en yeni) (?:kaydi|kaydimi|videoyu cekimi) {Open}", ("thing", "recording"), ("latest", "1")),
        R("file.open", $@"dunku kaydi {Open}", ("thing", "recording"), ("when", "yesterday")),
        R("file.find", $@"(?<name>.{{2,}}?) (?:dosyasini|belgesini|klasorunu|pdf'?ini) {Find}"),
        R("file.open", $@"(?<name>.{{2,}}?) (?:dosyasini|belgesini|pdf'?ini) {Open}"),

        R("diary.off", @"(?:hafiza|gunluk) kaydini (?:durdur|kapat)"),
        R("diary.on", @"(?:hafiza|gunluk) kaydini (?:baslat|ac)"),
        R("diary.forget", @"son (?:gunluk )?kaydi(?:ni)? unut"),
        R("diary.day", @"(?<when>dun|bugun|gecen hafta|bu hafta) (?:ne|neler) (?:yaptik|yaptim|yapmistik|yapmistim)"),
        R("diary.left", @"(?:en son )?(?:nerede|nerde) kalmistik|en son (?:ne|neler) (?:yaptik|yapmistik|yapiyorduk)|kaldigimiz yer(?:i(?: (?:goster|soyle|hatirlat|oku))?| neresi(?:ydi)?)?|kaldigimiz notlari (?:oku|goster|soyle)|hafizana aldigin notlari (?:oku|goster|soyle)|gunlukte ara|gunlugu (?:ac|oku|goster)|gunluk listesini (?:ac|oku|goster)"),
        R("diary.search", @"(?:gunlukte|gecmiste) (?<q>.+?) (?:ara|bul)"),
        R("diary.search", @"(?<q>.{3,}?) nasil yapmistik"),
        R("search", @"(?<where>google|youtube)(?:'?d[ae])? (?<q>.+?) (?:ara|arat|aratir misin)"),
        R("search", @"internette (?<q>.+?) (?:ara|arat|aratir misin)"),
        R("youtube", $@"youtube'?d[ae]n? (?<q>.+?) {Play}"),

        R("window", $@"{App} {Close}", ("op", "close")),
        R("window", $@"{App} (?:kucult|simge durumuna kucult|asagi al)", ("op", "minimize")),
        R("window", $@"{App} (?:buyut|ekrani kapla|tam ekran yap)", ("op", "maximize")),
        R("window", $@"(?<app>{NotAnApp}[\w+.#& -]{{2,30}}?)(?:'y?[ae]) gec", ("op", "switch to")),

        R("url.open", $@"(?<site>(?:https?://)?[\w-]+(?:\.[\w-]+)+(?:/[^\s']*)?)(?:'[a-z]{{1,3}})? {Open}"),
        R("app.open", $@"{App} {Open}"),
        R("click", @"(?<label>.+?)(?:'?y?[ae])? (?:dugmesine|butonuna|sekmesine|baglantisina|linkine) (?:tikla|bas)(?:r misin)?"),
        R("click", @"(?<label>.+?)'y?[ae] (?:tikla|bas)(?:r misin)?"),

        R("weather", @"(?:(?:bugun|yarin) )?hava (?:nasil|durumu(?: ne| nasil)?|kac derece)(?: olacak)?"),
        R("weather", @"(?:(?:bugun|yarin) )?(?<place>[a-z][a-z ]{1,30}?)(?:'[dt][ae]| icin) (?:(?:bugun|yarin) )?hava(?: durumu)?(?: nasil| ne)?(?: olacak)?"),
        R("city", @"(?:sehrim|yasadigim sehir) (?<place>[a-z][a-z .-]{1,38}?)"),
        R("remember", @"(?:unutma|aklinda tut|hafizana (?:al|kaydet)|not al)(?: ki)?[ :,]+(?<fact>.+?)"),

        R("remind.list", $@"(?:(?:aktif|bekleyen) )?(?:hatirlaticilar|hatirlaticilari|hatirlaticilarim|hatirlaticilarimi|zamanlayicilar|zamanlayicilari|alarmlar|alarmlari) (?:{Show}|neler)"),
        R("remind", @"(?:(?:\d+|yarim) (?:saniye|dakika|dk|saat)(?:lik)? )?(?:bir )?(?:zamanlayici|sayac|geri sayim) (?:kur|baslat|ayarla)", ("timer", "1")),
        R("remind", @".+? (?:zamanlayici|sayac|geri sayim) (?:kur|baslat|ayarla)", ("timer", "1")),
        R("remind", @".*?(?:beni .*uyandir(?:in)?|uyandir beni|alarm (?:kur|ayarla))", ("wake", "1")),
        R("task.add", @"(?:yeni )?(?:gorev|is|yapilacak) ekle[ :,]+(?<title>.+?)"),
        R("task.add", @"(?<title>.+?)(?: diye)? (?:gorevlere ekle|gorev olarak ekle|yapilacaklara ekle)"),
    ];

    static (string, Regex, (string, string)[]) R(string name, string pattern, params (string, string)[] slots) => (name, new(Start + pattern + End, RegexOptions.Compiled | RegexOptions.CultureInvariant), slots);

    static readonly Regex Remind = new(@"(?<!\w)hatirlat(?:ir misin|in|sana)?(?!\w)", RegexOptions.Compiled);

    /// <summary>Whose settings a program name given to "open" stands for: "atlas", "windows", or null when it is some other program.</summary>
    public static string? SettingsNamed(string app)
    {
        var f = When.Fold(app).Trim(' ', '.', '!');
        if (Regex.IsMatch(f, @"^(?:windows|bilgisayar|pc|sistem|system)(?:['’]?(?:un|in|s))? (?:ayarlar(?:ini|in|i)?|settings)$")) return "windows";
        return Regex.IsMatch(f, @"^(?:(?:atlas(?:['’]?(?:in|nin|s))?|senin|kendi|your) )*(?:ayarlar(?:ini|in|i)?|atlas settings|settings)$") && f != "settings" ? "atlas" : null;
    }

    const string Mailbox = @"[\w.+-]+@[\w-]+(?:\.[\w-]+)+";
    static readonly Regex Message = new($@"^(?:lutfen )?(?<to>{Mailbox}(?:(?: ?[,;] ?| ve ){Mailbox})*)(?:'?y?[ae]| adresine| adreslerine)? (?:bir )?(?:(?:(?<own>(?:sahsi|kisisel|hotmail)(?:'?den)?(?: (?:outlook|microsoft)(?:'?tan)?)?)|(?<work>is|sirket|sirketten|outlook(?:'?tan)?)) )?(?:bir )?(?:mail|e-?posta)i?(?:(?<draft> taslagi (?:hazirla|olustur|yaz|kaydet))| (?:gonder|gonderir misin|at|yolla))"
        + @"(?:(?:[ ,;.]+konu(?:su)?[ :]+(?<subject>[^:]{1,150}?))?(?:[ ,;.]+(?:mesaj|metin|icerik)(?:i)?[ :]+|[ ]?:[ ]*)(?<body>[\s\S]+)|[.!]*)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static readonly Regex Answer = new(@"^(?:bu|su|o) (?:(?<own>(?:sahsi|kisisel|hotmail)(?: outlook| microsoft)?)|is|sirket|outlook) (?:mailine|maile|e-?postasina|e-?postaya) (?:cevap|yanit) (?:yaz|ver|gonder)[ ,]*(?::|mesaj[ :])[ ]*(?<body>[\s\S]+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>"ali@… adresine mail gönder, konu …, mesaj: …". The message keeps its own capitals and punctuation, however long it is.</summary>
    public static (string Name, Dictionary<string, string> Slots)? Letter(string t)
    {
        t = t.Trim(); var folded = When.Fold(t);
        if (Answer.Match(folded) is { Success: true } a) return (a.Groups["own"].Success ? "ms.reply" : "work.reply", new() { ["body"] = t.Substring(a.Groups["body"].Index, a.Groups["body"].Length).Trim() });
        var m = Message.Match(folded); if (!m.Success) return null;
        string Said(string group) => m.Groups[group] is { Success: true } x ? t.Substring(x.Index, x.Length).Trim() : "";
        var box = m.Groups["own"].Success ? "ms." : m.Groups["work"].Success ? "work." : "mail.";
        return (box + (m.Groups["draft"].Success ? "draft" : "send"), new() { ["to"] = Said("to"), ["subject"] = Said("subject").TrimEnd(',', ';', '.'), ["body"] = Said("body") });
    }

    public static (string Name, Dictionary<string, string> Slots)? Read(string t)
    {
        var f = When.Fold(t).TrimEnd();
        // "… hatırlat": a reminder when an hour is named, otherwise something to do.
        if (Remind.Match(f) is { Success: true } r)
        {
            if (When.Parse(t, DateTimeOffset.Now).HasTime || Regex.IsMatch(f, @"(?<![\w.:])\d{1,2}(?::\d\d)?'(?:de|da|te|ta)(?!\w)")) return ("remind", new());
            var title = Regex.Replace(t.Remove(r.Index, r.Length), @"(?<!\w)(?:[Bb]ana|[Ll]ütfen)(?!\w)", " ");
            title = Regex.Replace(title, @"\s{2,}", " ").Trim(' ', ',', '.', '!', '?', ':');
            return title.Length < 2 ? null : ("task.add", new() { ["title"] = title });
        }
        foreach (var (name, rx, given) in Rules)
        {
            var m = rx.Match(f);
            if (!m.Success) continue;
            var slots = new Dictionary<string, string>();
            foreach (var g in rx.GetGroupNames())
                if (!char.IsDigit(g[0]) && m.Groups[g] is { Success: true, Length: > 0 } v) slots[g] = g is "where" or "all" ? v.Value : t.Substring(v.Index, v.Length).Trim();
            foreach (var (slot, value) in given) slots[slot] = value;
            return (name, slots);
        }
        return null;
    }
}
