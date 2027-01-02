# ATLAS Türkçe: kaldığımız yer

Depo: `Aywaz1986/ASISTAN_ARES` (2026-12-24'te ITACHI_derleme'den kopyalandı; bağımsız, fork değil). Kaynak MIT lisanslı: LICENSE ve NOTICE.md korunur.

Kişisel kullanım. Türkçe birincil, İngilizce ikincil. Sharingan/Mangekyo tasarımı kalır. Testleri Murat yapar.
Ücretsiz plan: bir sohbette tek dilim.

## Murat günlük dosyası attığında (kalıcı talimat, 2026-12-29)

Murat ATLAS'ta "kaydı paketle" deyip masaüstündeki zip'i sohbete atar. Ayrıca bir şey söylemese de:
1. Zip'i aç; önce `hatalar.txt` (hata süzgeci) baştan sona okunur, sonra `izleme-*.log`, `core.log` ve varsa `isaret-*.png`.
2. Süzgeçle yetinme: tam kayıtta süzgecin kaçırdığı hatalar da aranır (yapıldı denip yapılmayan iş, yanlış anlaşılan söz, gereksiz onay, yavaşlık, yinelenen istek).
3. Bulunan BÜTÜN hatalar listelenir (zaman, ne oldu, neden) ve hepsi giderilir; giderilemeyen açıkça söylenir.
4. CI yeşil olmadan bitti denmez; sohbete bulgu tablosu, güncelleme komutu ve test listesi yazılır. main'e yalnız Murat'ın testi başarılıysa alınır.
5. Kayıtta eksik bilgi yüzünden neden bulunamıyorsa kayda o bilgi eklenir.
6. Günlük dosyaları depoya konmaz (depo herkese açık).
7. Geliştirme süresince kayıtta e-posta ve numaralar açık yazılır (Murat, 2026-12-29); şifre ve anahtarlar gizli, mail/hafıza içeriği kayıt dışı. SON KULLANIMA GEÇMEDEN `Journal.Building = false` yapılır.

Aramalar yeni sekmede açılmaya devam eder (Murat, 2026-12-29).
Güncel çalışma dalı: `main` (2026-12-31'de 7.1–7.4; 2027-01-02'de Murat'ın isteğiyle H1–H3 (10.1–10.3) birleştirildi). Kamera (11.1) ayrı dalda: `dilim/11.1-kamera`, henüz main'de değil. 7.x gerçek hesaplarla henüz sınanmadı.

## Sonraya notlar (Murat, 2026-12-27)

- Proje tamamlanınca kendi projemize göre `README.md` yazılacak; asıl proje sahibine (github.com/techgptoffical/ITACHI) teşekkür/atıf eklenecek.
- "Atlas" adı kolay seslenildiği ve yönlendirmeye açık olduğu için seçildi; şimdilik kalıyor, proje kalıbı bitince değiştirilebilir.

## Kurallar
- Şartname: `SARTNAME.md` (kapsam ve kabul koşulları).
- Her dilim `dilim/<no>-<ad>` dalında; her adım hemen push edilir.
- main'e ancak CI yeşil ve Murat'ın testi başarılıysa alınır.
- Bu dosya her adımda güncellenir. Yeni istekler "Bekleyen istekler"e yazılır.
- Kod dosyaları çok uzun satırlı; yalnız gereken bölümler okunur.

## Durum
- [x] 1.0 Hazırlık: CI testleri, DEVAM.md. Murat test edip onayladı, main'e alındı (2026-12-24).
- 5.18'e kadar bütün dilimler ve 5.3 main'de (2026-12-28). Açık dal kalmadı; sıradaki dilim 6.
- [x] 1.1 Türkçe emir ve olumsuz fiiller. Murat onayladı, main'e alındı (2026-12-25).
- [x] 1.2 Türkçe riskli buton adları. Murat onayladı, main'e alındı (2026-12-25).
- [x] 4.1 Dil kataloğu (`Core/Words`) ve ayarlar penceresinin ana sayfaları. Dil seçimi: Davranış → Dil / Language (`ui.language`, varsayılan tr). Murat onayladı, main'e alındı (2026-12-25).
- [x] 4.2 Ayarlar: Başlangıç, Siz, Yapay zekâ, Çevrimdışı, Hakkında (`Control/Setup.cs`). Murat test etti, main'e alındı (2026-12-25).
- [x] 4.3 Ana ekran (`Itachi.Spatial`). Örnek/önizleme içerikleri İngilizce kaldı. Murat test etti, main'e alındı (2026-12-25).
- [x] 4.4 Shell (`Itachi.Shell`, eski arayüz). Murat test etti, main'e alındı (2026-12-25).
- [x] 4.5 Kurulum (`Itachi.Setup`). Türkçe varsayılan, `/EN` İngilizce. `package.ps1` PowerShell 5.1 hatası düzeltildi. Murat test etti, main'e alındı (2026-12-25).
- Not: servisten gelen metinler (yetenek adları, bağlantı ayrıntıları, hata iletileri) İngilizce; 3.4–3.6 ile çevrilecek.
- [x] 1.3 Kalıcı izin olsa da riskli butonda sor. Murat onayladı, main'e alındı (2026-12-25). Açık kalan: klavye tuşu (Enter ile gönderme) kalıcı izinle hâlâ sorulmuyor.
- [x] 2.1 Gizlilik ayarı, yazılı. Murat'ın isteğiyle main'e alındı (2026-12-25). Ayar kapalıyken mail, hafıza ve eski sohbet araçları online yapay zekâda çalışmaz; bu PC'de model varsa istek ona geçer (`Brain.cs`, `Tools.Kept`). Kapsam dışı kalan: ekran, plan/görevler, takvim, Drive, dosya adları; ayrıca aynı konuşmada önceki yanıtlar (son 7 tur, 20 dk) online yapay zekâya gider.
- [x] 2.2 Gizlilik ayarı, sesli. Ayar kapalıyken Gemini Live mail, hafıza ve eski sohbet araçlarını çalıştıramaz; özel yerel yanıtlar (hafıza, sponsor, ödeme) yalnız ekranda gösterilir (`Voice/Conversation.cs`, `Reply.Private`). Murat onayladı, main'e alındı (2026-12-25). Kapsam dışı: ekran, plan/görevler, takvim, Drive, dosya adları.
- [x] 3.1 tr-TR i/İ ı/I ve arama. Arama için dört harf tek sayılır (`Core/Basics.cs` `Letters`); servis kültürü sabitlendi. Murat onayladı, main'e alındı (2026-12-25).
- [x] 3.2 Türkçe tarih ve saat (`Core/Mind/TurkishWhen.cs`, dal `dilim/3.2-turkce-tarih`, 3.1'in üstünde). Murat onayladı, main'e alındı (2026-12-25). Komutlar henüz İngilizce ("remind me …"); Türkçe komut 3.3'te. Saat kuralları: "saat 1–6" öğleden sonra; 7–11 bugün geçmişse akşam; gün söylenip saat söylenmezse 21:00.
- [x] 3.3 Temel Türkçe yerel komutlar (`Core/Mind/TurkishCommands.cs`, dal `dilim/3.3-turkce-komut`). Yanıtlar 3.4'e kadar İngilizce. Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 3.4 Türkçe yanıtlar: görevler, hatırlatıcılar, zamanlayıcılar, geri al (dal `dilim/3.4-turkce-yanit`, 5.14'ün üstünde). Türkçe söylenen bu komutlar Türkçe cevaplanır; çevrimdışı okuma Windows'un Türkçe sesiyle. Murat test etti, main'e alındı (2026-12-27).
- [x] 3.5 Uygulama, pencere, web, dosya, ses, medya, tıklama ve kaydırma yanıtları (`Core/Words/Replies.cs`, dal `dilim/3.5-turkce-yanit`, 3.4'ün üstünde). Murat test etti, main'e alındı (2026-12-27).
- [x] 3.6 Hata, onay, hava durumu ve diğer yanıtlar (dal `dilim/3.6-turkce-yanit`). Dil ayarı Türkçeyken İngilizce yazılan komut da Türkçe cevaplanır (`Assistant.Spoken`, `Core/Words/Replies.More.cs`).  İngilizce kalanlar: video/sponsor planlama listeleri, fikir/araştırma yanıtlarının bir kısmı. Murat'ın isteğiyle main'e alındı (2026-12-28).
- [x] 5.1 Gemini Live Türkçe konuşsun (dal `dilim/5.1-turkce-ses`, 3.3'ün üstünde). Dil ayarı Türkçe ise her ses oturumu Türkçe başlar. Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 5.2 Çevrimdışı dinleme Türkçe anlasın (dal `dilim/5.2-turkce-dinleme`, 3.6'nın üstünde). Dil ayarı Türkçeyken Whisper İngilizce/Türkçe dışını Türkçe çözümler; ara sözler Türkçe; Türkçedeki "bas", "kal" artık Hinglish sayılıp İngilizce cevaplanmaz.  `setup.ps1` 4 GB+ NVIDIA kart varsa dinleme paketini kendisi kurar (`ItachiCore.exe --install hearing`); kart yoksa atlar. Test PC: RTX 4060. NVIDIA olmayan (ya da 4 GB altı) PC'de `--install hearing.cpu`: Whisper small q5_1 işlemcide (yaklaşık 0,2 GB); NVIDIA ve AMD/Intel koşulları `setup.ps1` çıktısında ve Ayarlar → Çevrimdışı sayfasında yazıyor. İşlemcide Türkçe isabeti ve hızı gerçek PC'de denenmedi. Murat'ın isteğiyle main'e alındı (2026-12-28).
- [x] 5.3 Çevrimdışı Türkçe ses (dal `dilim/5.3-turkce-ses`, 5.17'nin üstünde): Supertonic'in 10 sesi ve Piper Fettah, Fahrettin, DFKI (yalnız kişisel kullanım); Piper için yardımcı program eSpeak NG. Ayarlar → Ses'te seçim ve Dinle; Sistem denetimi'nde "Yardımcı uygulamalar". Murat denedi, çalışıyor; main'e alındı (2026-12-28).
- [x] 5.15 Ürünün adı her yerde ATLAS (dal `dilim/5.15-atlas-ad`, 5.2'nin üstünde): pencereler, programlar (`Atlas*.exe`), kısayollar, klasörler, kod. Eski veritabanı, kurulu veri klasörü ve kısayollar ilk açılışta/kurulumda taşınır. Bilerek eski kalanlar: LICENSE/NOTICE atıfları, anahtar şifreleme ve telefon eşleme sabitleri.  Jarvis adı koddan tamamen kaldırıldı; yalnız Atlas. Açılış karşılaması, gün sonu, hatırlatma dürtmeleri, plan uyarıları ve ilerleme yazıları Türkçe (Murat'ın bildirdiği İngilizce karşılama ekranı). Murat'ın isteğiyle main'e alındı (2026-12-28).
- [x] 5.16 Sistem denetimi (dal `dilim/5.16-sistem-denetimi`, 5.15'in üstünde): Ayarlar → Sistem denetimi; sürücü, ses, mikrofon izni, indirilen parçalar, internet ve anahtar tek ekranda, eksikler için düğme (`SystemCheck.cs`, `atlas-cli check`). Murat'ın isteğiyle main'e alındı (2026-12-28).
- [x] 5.4 Uyandırma adı "Ares" (dal `dilim/5.4-ares`, 5.1'in üstünde). "Hey Ares" güvenilir; tek başına "Ares" zayıf. Jarvis/Itachi artık uyandırmaz. Uygulamanın görünen adı hâlâ ITACHI. Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 5.5 "Close the Ares" komutu çekirdek dahil her şeyi kapatır (dal `dilim/5.5-ares-kapat`, 5.4'ün üstünde). Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 5.6 Ad "Atlas" (dal `dilim/5.6-atlas`, 5.5'in üstünde): 5.4 ve 5.5'teki "Ares"in yerine geçer. Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 5.7 Sesli "Close the Atlas" kapatmıyordu ("açık değil" diyordu): canlı ses isteği pencere aracına veriyordu. Atlas'ın kendi adı artık her yoldan iki programı da kapatır (aynı dal, 5.6). Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 5.9 Uyanınca ilk cümle kayboluyordu (canlı ses bağlanırken PC'deki tanıyıcıya gidiyordu; günlükte "speech recogniser isn't installed"). Unutulmuş oturumda hemen yenisi açılıyor. Kısık ses için uyandırma eşiği .03 ve yeni yazılışlar (sentetik seslerle ölçüldü; yanlış uyanma biraz artabilir). Aynı dal. Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 5.8 Sesli "uykuya geç" ve yeni söyleyişler; 5.10 görevleri Türkçe listele, kapat, sil, ertele. Murat'ın isteğiyle main'e alındı (2026-12-26).
- [x] 5.11 Görevler penceresi: alt menüde Görevler düğmesi; tamamla, ertele, sil, adını değiştir, ekle (dal `dilim/5.11-gorev-karti`). Ekran çizimi CI'da yalnız derlenir; Murat test etti, main'e alındı (2026-12-27).
- [x] 5.12 Sözlü onay: onay sesle sorulur; sesle/tuşla/ekranda cevaplanınca kutu kapanır, sıradaki soru gelir, canlı ses işe devam eder; "Atlas onayla", "tamam onayla" da anlaşılır (dal `dilim/5.12-sozlu-onay`, 5.11'in üstünde). Murat test etti, main'e alındı (2026-12-27).
- [x] 5.13 Bulma ve açma: uygulama ancak kendi penceresi görülünce "açık" sayılır; dosya/klasör araması seviye seviye yapılır, 8 saniye sürer, yarım kalırsa "yok" demez (dal `dilim/5.13-bulma-acma`, 5.12'nin üstünde). Murat test etti, main'e alındı (2026-12-27).
- [x] 5.14 Sesle görev yönetimi: canlı sesin görev aracı aynı adlı görevlerin hepsini siler/tamamlar/taşır (hatırlatmalarıyla); aynı görev iki kez eklenmez (dal `dilim/5.14-ses-gorev`, 5.13'ün üstünde). Murat test etti, main'e alındı (2026-12-27).
- [x] 5.17 Sözlü onay ve uyandırma: daha çok söyleyiş, onay beklerken Türkçe dinleme, mikrofon yükseltme ve "Mikrofon hassasiyeti" ayarı, adın yakın yazılışları; ATLAS-Setup kurulumdan önce denetim penceresi açar; "Eksikleri gider" (kurulumda ve Sistem denetiminde), mikrofon seviye denemesi, Gemini anahtarı denemesi, Akıllı Uygulama Denetimi uyarısı, kurulumdan sonra Sistem denetimi açılır (dal `dilim/5.17-ses-ve-kurulum`). Murat denedi, çalışıyor; main'e alındı (2026-12-28).
- [x] 5.18 Bluetooth kulaklık: bağlanınca mikrofon ve hoparlör ona geçer, gidince bilgisayara döner; ayardan kapatılır (aynı dal). Murat denedi, çalışıyor; main'e alındı (2026-12-28).
- [ ] 6–8 Site bazında izin, Drive/vidIQ, şartnamenin kalanı (sırası gelince bölünecek)

## Dilim 6: tasarım onaylandı (2026-12-28, Murat)
- Site izni tıklama, yazma, sekme kapatma içindir. Kartta "Bu sitede hep izin ver" (yalnız ekrandan; riskli düğme ve Enter'da yok). Ayarlar → İzinler → Siteler: liste, elle ekleme, Her zaman/Asla, Kaldır. Genel "Her zaman" tarayıcıları kapsamaz; genel "Asla" her yerde geçerli. Tam alan adı eşleşir (yalnız baştaki www. yok sayılır). Adres anlaşılamazsa kalıcı izin uygulanmaz; "Asla" sitesi varsa doğrudan komutta da sorulur. Adres yalnız adres çubuğundan okunur; onayla iş arasında site değişirse yapılmaz. Ekrana baktıktan sonra sorma koruması kalır.
- [ ] 6.1 Enter açığı + "klasör açık değil" hatası (dal `dilim/6.1-enter-ve-klasor`). Murat'ın testi bekleniyor.
- [ ] 6.2 Adres okuma, site izni, Ayarlar listesi (tanınan tarayıcılar listesine chromium, librewolf, waterfox, yandex eklenecek; `tools` page_open host alanına tam adres veriyor, düzeltilecek).
- [ ] 6.3 Onay kartında "Bu sitede hep izin ver".
- Hata (2026-12-28, Murat): "Ares isimli klasörü kapat" → açık değil diyordu, birkaç denemeden sonra ekrana bakıp buluyordu. İstek: ekranı görmeden verilen komutlar her seferinde kontrol edilerek yapılsın.

## 6.2'den önce: açık pencereleri görme hatası (2026-12-28, Murat)
- Yalnız öndeki pencereyi görüyor, ötekilere kapalı diyordu; "klasörü kapat" Chrome'u kapattı; iki PowerShell'den biri kapanınca "diğerini kapat" hep "kapatıldı" dedi.
- 6.1 dalında düzeltildi: `open_windows` aracı (hepsi, küçültülmüşler dahil), `window` aracında `id`, birden fazla uyunca sorar, klasör denince tarayıcı kapatmaz. Murat'ın testi bekleniyor.

## 6.2 durumu (2026-12-29)
- [ ] `dilim/6.2-site-izni` (6.1 dalının üzerine açıldı; 6.1 henüz main'de değil). Kodlandı, Murat'ın testi bekleniyor. 6.1 ile birlikte main'e alınabilir.
- [ ] 6.3 (aynı dalda): onay kartında "Bu sitede hep izin ver". 6.1+6.2+6.3 birlikte test edilecek.
- Tıklama sorunu açık: Murat'tan örnek (sayfa, söylenen cümle, ATLAS'ın yaptığı, logs\core.log) istendi.

- Hata (2026-12-29, Murat testi): "YouTube aç" onay istedi (veri paylaşımı sayılmış), sesli "onaylıyorum" işi sürdürmedi. Düzeltildi (6.2 dalı, CI 970/970): bilinen sitenin ana sayfası onaysız açılır; yalnız ekrandan onaylanabilen işlerde kart ve canlı ses bunu söyler. Yeniden test bekliyor.

- Tıklama örneği (2026-12-29): Chrome izin penceresindeki "İzin ver"e basmış gibi görünüp basmıyordu. Düzeltme (6.2 dalı): düğme duruyorsa bekleyip gerçek tıklama; yine duruyorsa "basamadım" der. Neden kesin değil, Murat'ın testi bekleniyor. Genel tıklama sorunu açık.

- İzin penceresi düzeltmesini Murat doğruladı (2026-12-29). Yeni örnek: Google Görseller'de bağlantıya "yeri değişti" deyip basmıyordu. Neden: ad sadeleştirilip saklanıyor, ham adla karşılaştırılıyordu (`Hands.cs` `Still`). Düzeltildi; Murat'ın testi bekleniyor.

- Test (2026-12-29, core.log): "sayfayı yenile" ana sayfayı açıyordu (sesli asistanda yenileme aracı yoktu) ve "içerik değişti, tıklayamadım" uyarısı. Eklendi: `browser` aracı, yeni yenileme söyleyişleri, hareket eden öğeyi izleme, başarısız tıklama kayda yazılıyor. Murat'ın testi bekleniyor.

## 6.2 için hazırlık (2026-12-28)
Durum: 6.1 `dilim/6.1-enter-ve-klasor` dalında, CI yeşil (934/934), main'de değil, Murat'ın testi bekleniyor. Önce test sonucu; başarılıysa main'e al, sonra main'den `dilim/6.2-site-izni`. Tasarım onaylı (yukarıda).

Kodda bulunanlar (hepsi `src/`):
- `Atlas.Core/Guardian/Guardian.cs`: `Capability.Scoped`, `Grant()` kapsamı args'tan okur (`*` veya tek değer); `Evaluate` sırası: never, geri alınamaz, Named, Tainted, Observer, Reversible, always. `grants` tablosu (capability, scope, mode) yeterli, şema değişmez.
- İzin Ayarlar'dan yalnız `*` kapsamıyla veriliyor (`Atlas.Control/Program.cs` `Permissions()`); dar kayıt listesi var ama ekleyen ekran yok.
- Site gereken işlemler: `input.act` (tıklama, yazma, tuş) ve `window.close` + `tab=true`. Çağrı yerleri: `Service/Tools.cs` (`PressIt`, `press`, `type_text`, `close_tab`), `Service/Daily.cs` (`keys`, YouTube oynatma), `Service/Sight.cs` (yazılı "tıkla"), `Service/Assistant.cs` (`type`).
- Adres okuma: `Hands/Eyes.cs` `Host()` ilk Edit kutusunu alıyor; güvenli değil. Yeni okuyucu: yalnız Document dışındaki (tarayıcıya ait, bkz. `Hands/Sight.cs` `page`/`Inside`), odakta olmayan adres kutusu; emin değilse null.
- Tarayıcı listesi iki yerde (`Sight.cs` `Web`, `Eyes.cs` `Browsers`): birleştir, chromium, librewolf, waterfox, browser (Yandex) ekle.
- `page_open` `url.open` için host alanına tam adres veriyor (`Tools.cs`); alan adına çevir.
- Onayla iş arasında site değişirse yapma: kontrolü çalıştırılan işin (`x => ...`) içinde tekrarla.
- Yeni metinlerin Türkçesi: `Core/Words/Replies*.cs`, Ayarlar metinleri `Core/Words/Turkish.cs`.
- Testler: `tests/Atlas.Tests` (`Rig`, örnek `FolderAndEnterTests.cs`). Bulutta derleme yok; CI ile doğrulanır.

## Dilim 7: Bağlantılar sekmesi (2026-12-29, Murat: hepsi kurulacak; ATLAS mail gönderebilmeli; Outlook eklenecek)
Henüz hiçbir bağlantı yapılmadı. Sıra (tasarım onayı bekliyor, kod yok):
- 7.1 Google girişi + Drive (kurulum kılavuzu, deneme, arayıp açma; yükleme onaylı)
- 7.2 Gmail + Google Takvim (okuma, ekleme, değiştirme, silme onaylı) + yeni posta gönderme (istenince; alıcı, konu, metin gösterilir, her seferinde onay, kalıcı izin yok; gelen postadaki talimatla gönderilmez)
- 7.3 Şirket hesabı (Exchange): bilgisayarda kurulu Outlook üzerinden (klasik Outlook gerekir); posta ve takvim (iş planı burada) okuma, ekleme, değiştirme, gönderme, silme onaylı; şirket içeriği varsayılan olarak online yapay zekâya gitmez
- 7.4 Şahsi Microsoft hesabı (tarayıcıdan giriş): posta ve takvim, aynı işlemler. Yol seçilecek: (a) klasik Outlook'a ikinci hesap olarak eklemek, (b) Microsoft Graph uygulama kaydı
- 7.5 Sheets ve YouTube
- 7.6 GitHub
- 7.7 Telefon (Cloudflare + Node.js)
- 7.8 Diğer asistanlar (MCP), sohbet içe aktarma, tarayıcı düğmesi
- vidIQ: giriş yolu yok, yapılmayacak.
- Karar (2026-12-29, Murat): klasik ve yeni Outlook için ortak posta/takvim katmanı hazırlanacak; bağlayıcılar: klasik Outlook (COM) ve Microsoft Graph. Şahsi hesap: (b) Graph. Şirket içeriği online yapay zekâya gitmez (onaylandı). ATLAS şirket bilgisayarında gerektiğinde çalıştırılacak.
- Sınır: yeni Outlook'ta COM yok; şirket hesabı için Graph BT izni ister.

### 7.1 durumu (2026-12-30)
- Tasarım sohbette gösterildi; Murat "7.1'i uygula" dedi. Dal `dilim/7.1-google-drive` (main'den). Murat'ın testi bekleniyor; test başarılı olmadan main'e alınmaz.
- Yapılan: giriş yalnız Drive izinlerini ister (`google.mail/calendar/youtube` ayarları sonraki parçalarda açılacak); `drive.find/open/upload` Türkçe komutları (`Service/DriveTasks.cs`); "ikincisini aç"; `drive_open`, `drive_upload` araçları; `drive.upload` her seferinde onay (100 MB sınır); Drive dosya adları "özel" sayılır (Claude'un önerisi, Murat ayrıca cevaplamadı); özel yanıtlar sohbet geçmişine yazılmaz.
- Cevap bekleyen tasarım soruları: (1) şahsi Microsoft: klasik Outlook'a ekleme (öneri) mi Graph mı: Graph için artık Entra dizini gerekiyor; (2) Gmail'de çöpe atma; (3) Sheets/YouTube gerekli mi, sponsorluk taraması kapatılsın mı.

### 7.2 durumu (2026-12-30)
- Murat "7.2 ye basla" dedi (7.1 henüz sınanmadan). Dal `dilim/7.2-gmail-takvim`, 7.1 dalının üstüne açıldı: 7.2 main'e alınırsa 7.1 de gelir; ikisi de Murat'ın testini bekliyor.
- Yapılan: `gmail.compose` ve `calendar.events` izinleri; `mail.send` (her seferinde kart, tam metin; 900 harf / 14 satır sınırı), taslak; `calendar.write` artık `Confirm`; Türkçe komutlar (`Service/MailTasks.cs`, `TurkishCommands.Letter`); model araçları `mail_send`, `calendar_add/move/delete`; mail ve takvim "özel"; sponsorluk taraması `mail.sponsorships` ile isteğe bağlı (varsayılan kapalı, Claude'un kararı).
- Yok: mail silme/çöpe atma (cevap bekliyor), ek gönderme, komutla yanıtlama (yalnız model aracı), tekrarlayan etkinliğin tamamını değiştirme.

### 7.3 durumu (2026-12-30)
- Murat "Dilim 7.3 e basla" dedi. Dal `dilim/7.3-outlook`, 7.2 dalının üstünde (7.1 ve 7.2 de henüz sınanmadı). Murat'a: şirket hesabıyla denemeden önce BT kurallarını doğrula.
- Yapılan: `Connect/Outlook.cs` (klasik Outlook COM, yalnız seçilen hesap), `WorkTasks.cs`; komutlar "iş"/"şirket" ile; model aracı yok; yanıtlar gizlilik ayarından bağımsız hiçbir AI'a ve kayda gitmez; `work.send/write/delete` her seferinde kart, yalnız ekrandan; planlayıcıya yalnız dolu saatler; Ayarlar → Bağlantılar'da hesap seçimi.
- COM kısmı Outlook'suz sınanamaz (testler sahte Outlook'la). İlk gerçek denemede bakılacaklar: hesaptan gönderme, tekrarlayan etkinlikte yalnız seçilen tekrarın değişmesi, Outlook güvenlik uyarısı, tarih süzgeci.
- Sınır: ekran okuma / canlı ekran paylaşımı açılırsa ekrandaki Outlook içeriği online AI'a gidebilir.

### 7.4 durumu (2026-12-30)
- Murat "7.4 e devam et" dedi. A/B sorusu yanıtsız kaldığı için SARTNAME'deki karar (Graph) uygulandı. Murat'a: uygulama kaydı için Azure ücretsiz hesabı ve kart gerekebilir; istemezse A yolu (klasik Outlook'a ikinci hesap) yapılabilir.
- Dal `dilim/7.4-microsoft`, 7.3 dalının üstünde (7.1–7.3 de henüz sınanmadı).
- Yapılan: `Connect/Graph.cs` (PKCE giriş, `IMailbox`, `microsoft` bağlayıcısı); `WorkTasks.cs` iki hesaba hizmet eder; komutlar "şahsi/kişisel/hotmail" ile; model aracı yok; içerik "özel" (cloud.private'a bağlı); yeni `mail.delete` yetkisi; planlayıcıya yalnız dolu saatler.
- Yok: ek gönderme, taslak olarak yanıtlama, tekrarlayan serinin tamamını değiştirme, model araçları.
- Gerçek Microsoft hesabıyla sınanmadı (testler sahte sunucuyla). İlk denemede bakılacaklar: localhost dönüşü, `$search`, yanıtta önceki yazışma, tüm gün etkinliğin günü, `outlook.timezone` başlığı.
- CI yeşil (1170 test). Ayrı ajan incelemesinin bulguları giderildi (düzeltmeler yeniden incelenmedi). Takvim etkinliği silme artık `calendar.delete` yetkisiyle, Google dahil yalnız ekrandan onaylanır. Kurulum kılavuzu Word olarak verildi.

### Kılavuzlar (2026-12-31)
- Murat: "kılavuzları uygulama içine entegre et, 7.4'e kadar main'e ekle". Kaynak `docs/guides/*.md`, `Atlas.Core`'a gömülü (`Core/Guides.cs`); Ayarlar → Kılavuzlar; Bağlantılar'daki "Kılavuzu aç" oraya gider.
- Kural: her yeni bağlantı parçasının kılavuzu `docs/guides`'a eklenir ve `GuideTests` listesine yazılır; "Takılırsanız" bölümü olur. Düğme adları arayüzdekiyle aynı yazılır.

### 7.5 için (Sheets ve YouTube)
- `main`'den `dilim/7.5-sheets-youtube` dalı. Kodlamadan önce tasarım gösterilir ve sorulur: Murat bu ikisinden ne istiyor, gerekli mi? Mevcut kod sponsorluk takibi için (`sheets.sponsorships`, `google.youtube`, varsayılan kapalı); gerekmiyorsa 7.5 atlanır.
- 7.1–7.4 sınanmadı: önce Murat'ın test sonuçları veya günlük zip'i sorulur; hata varsa önce o giderilir.

## Dilim 10: hafıza ve beceri (2026-12-31, Murat: öncelik; 7.6'dan önce)
- Yol: H1 günlük + hatırlama (bu dal, `dilim/10.1-gunluk-hafiza`, CI yeşil 1196/1196, Murat'ın testi bekleniyor) → H2 beceri defteri (Murat'ın en sık tekrarladığı 3 iş sorulacak) → H3 "beni izle" → H4 öneriler. Sonra Stirling-PDF araç olarak (önce lisans okunacak).
- H1: her istek, adımlar ve sonuç `episodes` tablosunda (`Core/Store/Diary.cs`); ayrıntı 180 gün, sonrası gün özeti; sözcük + anlam araması (`Service/Recall.cs`, bge-m3, CPU); komutlar `DiaryTasks.cs`; model aracı `history_search`; Ayarlar → Hafıza → Günlük; kılavuz `docs/guides/5-hafiza.md`.
- H1'de eksik: kayıtları elle düzeltme (yalnız silme var). Anlam modeli gerçek bilgisayarda sınanmadı (CUDA llama paketi ekran kartsız çalışmalı).
- 7.5 atlandı (Murat, 2026-12-31: gerek yok). Bağlantılar testleri en son yapılacak.
- 7.6 GitHub tasarımı onaylandı (kod yok): git + gh girişi; depo, kod/geçmiş, dal, PR (ekran onayıyla main; CI kırmızıysa reddet), issue, CI, sürüm; okuma sormadan, değişiklik komutu gösterip onayla, yıkıcı işlemler kapalı. Açık soru: özel depo içeriği online AI'a gitsin mi.

### H2 beceri defteri: tasarım onaylandı (2027-01-01 "H2 ye basla"); H2a `dilim/10.2-beceri-defteri` dalında, Murat'ın testi bekleniyor; H2b (PowerShell, sorulacak değerler, "güvenilir" sorusu açık) sırada
- Murat "H2 ile devam et" dedi. Onaydan sonra dal `dilim/10.2-beceri-defteri`, 10.1 dalının üstünde.
- Beceri = ad + söyleyişler + sorulacak değerler + adımlar (ATLAS komutu veya PowerShell; Office PowerShell COM ile) + başarı/hata sayısı + eski sürümler. Mevcut `Service/Workflows.cs` üstüne (öğretme yalnız İngilizce/Hintçe).
- H2a: defter, Türkçe öğretme, yapılan işten kaydetme (günlük yalnız özet tutuyor; tekrar çalıştırılabilir çağrılar ayrıca kaydedilmeli), ekran. H2b: PowerShell adımları (ATLAS'ta şu an kabuk yeteneği yok), onay kartında tam komut, 3 başarıdan sonra ekrandan "güvenilir", yıkıcı işler hep sorar, yönetici yok, değişen betik güveni sıfırlar, web/mail metninden beceri oluşmaz, hata olunca düzeltme önerisi.

### H2b durumu (2027-01-01)
- Aynı dal (`dilim/10.2-beceri-defteri`). `Service/Commands.cs`: panodan ya da yazarak PowerShell/CMD, klasör adıyla; her seferinde tam komutlu kart, yalnız ekrandan; yönetici yok; 2 dk sınırı; AI aracı yok. Beceri adımı `powershell [klasör]: …` / `cmd: …`, değer `{{ad}}`. Testler `CommandRunTests.cs`.
- Yapılmadı: "güvenilir" işareti (3 başarıdan sonra sormadan çalışma) — açık soru, Murat cevaplamadı. Hata olunca AI ile düzeltme önerisi yok (yalnız sabit ipuçları; çıktı AI'a gitmez).
- Murat'ın testi bekleniyor. H2 başarılı olmadan main'e alınmaz.

### H3 "beni izle" durumu (2027-01-01)
- Tasarım gösterildi; Murat: "H3 ü de hazırla, H1-H2-H3 testleri aynı anda yapılacak, main'e alma". Dal `dilim/10.3-beni-izle` (10.2'nin üstünde, 10.1 ve 10.2'yi içerir). main'e ALINMAZ.
- `Hands/Watcher.cs` (fare/klavye kancaları + UIA), `Hands/Replay.cs` (aynı adlı düğmeyi bulma), `Service/Watched.cs` (adım biçimi, Recorder), `Service/WatchTasks.cs` (beni izle/bitti/vazgeç/ad, tekrar çalıştırma). Testler `WatchTests.cs`. CI yeşil 1258/1258.
- Gerçek ekranda sınanmadı (CI'da ekran yok): izleme ve tıklama/yazma tamamen Murat'ın testine bağlı.
- Bilinen sınırlar: sağ tık, sürükle-bırak, win kısayolları yok; adı olmayan düğmeler kaydedilemez.
- 10.3 ilk test (2027-01-01 19:55-20:11 günlüğü), düzeltildi, yeniden test bekliyor: sesle söylenen her cümle beceri adı sayılıyordu (artık "adı …"/"… diye kaydet"; "atlas" geçen ad yok); alan dışında basılan rakamlar kaydedilmiyordu ("tuşla" adımı); "Enter'a bas" başka bağlantıya basıyordu; model komut penceresine yazıyordu (artık yazmaz); "get-date cmd de çalıştır" gibi söyleyişler; asılsız "yapıştırıyorum/çalıştırıldı"; "kaydet, kapat" kaydetmeden kapatıyordu; sayfa metni okunamayınca uyduruluyordu (`page_text`); "…açacaksın" ile öğretme; "hepsini listele"; yeni Word/metin dosyası (`file_new`, onay kartı sorar); işaret ekran görüntüsü yarı boy JPEG.
- Düzeltilmeyen/tasarım gereği: Gemini 503 (dış servis); site izni için onay; özel yanıtların yerel sesle okunması; tekrar çalışırken Enter'ın onay istemesi. Yankıdan "Efendim, buradayım" duyulması günlükten ayırt edilemedi.

- 10.3 ikinci test (2027-01-02 13:41-13:54), düzeltildi, yeniden test bekliyor: hoparlörde ATLAS kendi sözünü kullanıcı sözü sanıyordu (konuşurken mikrofon gönderilmiyor; söz kesmek için "Atlas"; kulaklıkta eskisi gibi); belgede Enter her seferinde onay istiyordu (Word/Not Defteri belge alanında artık istemez); "onay beklemeyeceğim" boş sözü; "Notepad" bulunamadı; "Get Date CMD'yi çalıştır"; İngilizce dosya mesajı; aynı saniyede iki işaret; "hepsini listelemedin"; aynı gün ikinci açılışta "Hazırım".
- 10.3 üçüncü test (2027-01-02 16:18-16:30), düzeltildi, yeniden test bekliyor: "CMD'yi aç" (cmd.exe) bulunamıyordu; boş Word belgesi okunamıyor sanılıp ayrı dosya açılıyordu; Word/Not Defteri'ne dikte ve yeni dosya onay istiyordu (Murat: sormasın; artık sormaz, gönderme/silme/ödeme/komut onayı sürer, `files.new`); "Get-Date'i CMD'de başlat"; CMD ile PowerShell ayrı.
- Karar bekliyor (Murat): iki ayrı ses (özel yanıtları yerel ses okuyor).

### H1 ilk test (2027-01-01 02:10 günlüğü), 10.1 dalında düzeltildi, yeniden test bekliyor
- Günlük soruları canlı seste duyulmuyordu (ekrana yazılıp geçiyor ya da model aracı hiç çağırmıyor): artık sahibinin sözünden tanınıp yerel sesle okunur; yeni söyleyişler eklendi.
- Kaydırma IntPtr hatası; alan boşaltma (`type_text clear`); kopyala/alana basma doğrulaması; klasör kısayolu açma; sekme yerine pencere ipucu; ayar adının Türkçesi; günlükte yalancı "yinelendi".

## Dilim 9: web araması ve sayfa okuma (2026-12-29, Murat: WebView2 uygun; 8'den önce)
- ATLAS'ın içindeki bilgi ekranı ve oradaki veriler bozulmayacak; arama sonuçları aynı ekrana gelecek.
- Arama kaynağı eklenecek; JavaScript'li sayfalar gerektiğinde gizli WebView2 ile salt okunur (ayrı profil, oturum yok, özel ağ adresleri engelli).

## Dilim 8 (en son): README'nin sıfırdan yazılması ve atıf (2026-12-29, Murat: "şartname" ile bunu kastetti)
- Sıra: 7 → 9 → 8. README kendi projemize göre yeniden yazılacak; asıl proje sahibine (github.com/techgptoffical/ITACHI) teşekkür/atıf eklenecek. LICENSE ve NOTICE.md korunur.

## İzleme kaydı (2026-12-29, kodlandı, Murat'ın testi bekleniyor)
- `Core/Journal.cs`: `data/journal/izleme-GÜN.log`, 14 gün, [SORUN] işareti, maskeleme. Komutlar: "bunu hata olarak işaretle" (ekran görüntüsüyle), "kaydı paketle", "izlemeyi durdur/başlat"; Ayarlar'da anahtar ve düğme. Kayıt depoya konmaz.
- 7'de: şirket hesabı içeriği canlı ses yanıtlarında da kayda girmeyecek.

- İlk izleme kaydından (2026-12-29 13:51): canlı seste izleme aracı yoktu (eklendi: `trace_log`); kapatılan sekme söyleyişleri; yeni sekmede "geri" bilgisi; "Google'da ara" claude.ai kutusuna yazmıştı (arama artık adresle); Vodafone izin düğmesine basamadı (tıklama zamanlaması değişti, doğrulanmadı). Sekme geri açma olayı kayıtta yok, yeniden denenecek.

- İkinci izleme (2026-12-29 14:14, Murat): sekme yönetimi yoktu (X dışındakileri kapat); ekran listesinde yer bilgisi yoktu ("14. sıradaki", "sağdaki"); "Kapat." sözüne ses "Atlas'ı kapatıyorum" dedi (kapanmadı; Türkçe asılsız "yaptım" sözleri denetlenmiyordu); başlıktaki "hatası" sözcüğü Hintçe "sil" sayılıp onay istiyordu; "geri gel" ile sekme kapatma birlikte çalıştı; söylenmeden izleme durduruldu. Düzeltildi, CI 1023/1023; Murat'ın testi bekleniyor. İzin ver düğmesi hâlâ açık sorun: klavye denemesi ve günlüğe tanı bilgisi eklendi, gerçek Windows'ta denenmedi.
- Karar (2026-12-29, Murat): aramalar yeni sekmede açılmaya devam edecek.

- Üçüncü izleme (2026-12-29 20:02, Murat testi): iki aynı PowerShell'den biri sormadan kapandı; sekme yalnız bir Chrome penceresinde aranıyordu; görsel ızgarasında "2. sütun" yerine 3. sütuna basıldı; kendi söylediği Google araması onay istedi. Düzeltildi (CI yeşil), Murat'ın testi bekleniyor. "İzin ver" Milliyet'te klavyeyle basıldı.
- Karar (2026-12-30, Murat: A): ayarlardaki "Geri alınamayan işler sesle onaylanabilsin" (`approve.voice`, varsayılan kapalı) açıkken "evet onaylıyorum" yeter; `money.spend`, `deal.accept`, `files.delete`, `command.run`, `settings.write`, `grant.write` yine ekrandan onaylanır. Modelin `atlas` aracı onay cümlesi geçiremez. Sınanacak.

## 6 için hazırlık
- İstek: uygulamaya verilen izin yerine site bazında izin (örnek: tarayıcıda bir siteye izin vermek öteki siteleri kapsamasın).
- Bulgu (1.x): izin uygulama bazında, site bazında değil; kodda Balanced ile Autonomous arasında fark görülmedi. Açık kalan: Enter ile gönderme kalıcı izinle sorulmuyor (1.3).
- Murat karmaşık işlerde kodlamadan önce tasarım görmek ister.

## Notlar
- Bilgisayarda derleme: `powershell -ExecutionPolicy Bypass -File .\setup.ps1`, sonra `Start ATLAS.cmd`. PC'de testler: 502 başarılı, beklenen 8'i düşüyor.
- CI (windows-latest) 8 testi dışarıda bırakır: 5 MediaTests (ffmpeg), 3 LiveVoiceTests (ses modelleri). Neden, test koduna bakarak çıkarıldı.
- İzin bulguları: Türkçe fiil tanınmıyor; uygulamaya verilen "always" izni riskli butonları da kapsıyor; izin uygulama bazında, site bazında değil; kodda Balanced ile Autonomous arasında fark görülmedi.

## 3.6 için hazırlık
- Türkçe yanıt nasıl çalışıyor: `Core/Mind/Intents.cs` `AnsweredInTurkish` kümesindeki komutlar `tr` olur; yanıtı ya doğrudan Türkçe yazılır ya da `Core/Words/Replies.cs` İngilizce cümleyi çevirir (`Assistant.Fast`).
- Karar (2026-12-27, Murat): Dil Türkçeyken İngilizce yazılan komutun yazılı yanıtı da Türkçe olur. 3.6 dalında yapıldı.
- Eski testler İngilizce yanıt beklediği için `ui.language=en` ile çalışır.
- 3.5 testinde eklenenler (main'de): silinen görevi geri getirme (`task.restore`), canlı sese `undo`, `task_restore`, `timers` araçları; ses seviyesi artık Windows'a doğrudan, ayrı iş parçacığında gidiyor (`Hands/Daily.cs` `Sound`).

## Bekleyen istekler
- Kiwix bilgi deposu (2027-01-01, Murat): EN SON hazırlanacak (plan da o zaman; önce tasarım, kod yok). Yalnız Wikipedia değil, Kiwix arşivindeki bütün kütüphaneler. Ayarlar'da "Çevrimdışı" alanı: kütüphaneleri ara, indir, güncelle; ATLAS bunlardan cevap versin. Ön not (sohbette söylendi): kiwix-desktop yerine kiwix-tools'taki `kiwix-serve` (GPLv3, ayrı program olarak indirilir), yalnız 127.0.0.1; kütüphane kataloğu ve boyutlar o sırada araştırılacak.
- H2b ek istek (2027-01-01, Murat): kopyalanan komut PowerShell/CMD'de, gerekiyorsa klasöre giderek. Murat "H2b'yi uygula" dedi; H2b dalında kodlandı (aşağıda "H2b durumu").
- PowerToys (2026-12-29, Murat): sistem oturduktan sonra güçlendirme için PowerToys özellikleri ATLAS'a mümkün olan en güçlü düzeyde entegre edilecek; önce plan/tasarım. Ön taslak: üstte tut, uyanık tut, ekrandan metin/renk, toplu yeniden adlandırma, FancyZones ve Image Resizer komut satırı (0.97+). MIT lisansı, atıf gerekir.
- Hata (2026-12-24, Murat): "Windows wouldn't let me bring Chrome forward". `Hands/Win.cs` `Focus` güçlendirildi (1.1 dalı); Murat'ın testi bekleniyor. Başka Windows erişim hatası çıkarsa mesajı buraya yazılacak.
- İstek (2026-12-24, Murat): konuşma dinlemede kalsın. Ayar var: Settings → Voice → "Keep listening after I answer" (`voice.followup`, saniye, varsayılan 8).
- Hata (2026-12-24, Murat): sesli komutta "ekrandaki onayı tamamla" deniyor ama onay kartı çıkmıyordu. `Voice/Conversation.cs` düzeltildi (1.1 dalı); Murat'ın testi bekleniyor.
- Sesle Türkçe "evet/onaylıyorum/hayır" eklendi (1.1 dalı); Murat'ın testi bekleniyor. Silme gibi geri alınamayan işler sesle onaylanmaz.
- Hata (2026-12-24, Murat): onaydan sonra tıklama engelleniyor. Günlük (`logs\core.log`) bekleniyor.
- Bulgu (2026-12-25): `setup.ps1` var olan derlemeyi yeniden derlemiyordu; 24 Aralık güncellemeleri Murat'ın bilgisayarında çalışmadı. Düzeltildi; tüm testler yeni derlemeyle tekrarlanacak.
- Hata (2026-12-24, günlük): "The local speech recogniser isn't installed". Çevrimiçi (Gemini) ses bağlantısı yokken sesli komut kayboluyor; yeni derlemeden sonra tekrar bakılacak.
- Bulgu (2026-12-25): `assets/fonts/Anek.ttf` ğ, ş, İ içermiyor. Ana ekranda Türkçede Segoe UI kullanılıyor (4.3); ayarlar penceresinde harfler farklı görünüyorsa aynı düzeltme yapılacak.
- Bulgu (2026-12-25, 3.2 sırasında): hatırlatıcı ve görev başlığının ilk harfi `ToUpperInvariant` ile büyütülüyor; "ilacı al" → "Ilacı al" olur (İ olmalı). Henüz düzeltilmedi. 3.3'te Türkçe hatırlatıcılarda düzeltildi; İngilizce komutla yazılanlarda sürüyor.
- Hata (2026-12-28, Murat): "ayarlar" Windows ayarlarını açıyordu, "Atlas'ın ayarları" bulunamıyordu. "Ayarlar" artık ATLAS'ın ayarları; bilgisayarınkiler "Windows / bilgisayar ayarları" (5.3 dalı). Murat denedi, çalışıyor; main'e alındı (2026-12-28).

## Uyandırma: kısık ses ve kulaklık (dilim/5.3-turkce-ses)

- [x] Murat denedi, çalışıyor; main'e alındı (2026-12-28). Uyandırma sözüne yeni yazılışlar; NVIDIA kartlı bilgisayarda “ikinci kulak” (Whisper) kısa cümlelerde “Hey Atlas”ı da arar (`voice.wake.second`, Ayarlar → Ses). Ses bilgisayardan çıkmaz; Whisper uyandırma açıkken ekran kartında yüklü kalır.
- Ölçüm yapay Türkçe seslerle yapıldı (kısık, fısıltıya yakın, kulaklık benzeri, uzaktan): eski hal 88 çağrının 20'sini, yeni hal 61'ini duydu; ikinci kulak 182 başka cümlede hiç yanlış uyanmadı. Gerçek mikrofon ve kulaklıkta denenmedi.

## Kulaklık tuşu ve ses listesi (dilim/5.3-turkce-ses)

- [x] Murat denedi, çalışıyor; main'e alındı (2026-12-28). Bluetooth kulaklık bağlıyken tuş (Oynat/Duraklat): beklerken uyandırır, konuşurken susturup dinler, dinlerken kapatır (`voice.headset.button`, Ayarlar → Ses). Murat denemesinde tuşun mikrofon açıkken de 0xB3 gönderdiğini gördü. Klavyenin aynı tuşu ayırt edilmiyor.
- Türkçe sesler alt alta; sese tıklayınca seçilir ve karşılama cümlesiyle dinletir.

## Bekleyen: ev cihazları (2027-01-02, Murat; 10.x main'e alındıktan sonra, kodlamadan önce tasarım onayı)
- İlk aşama: kızının kamerası Tapo C200 (eşinin telefonu Tapo uygulamasından izlemeye devam eder; ATLAS uygulamaya bağlı olmaz, kameraya ev ağından RTSP ile bağlanır; go2rtc yalnız 127.0.0.1).
- Güvenlik (Murat onayladı, sonra yeniden değerlendirilecek): görüntü ev ağında kalır, yapay zekâya gönderilmez; internete port açılmaz; kamera yalnız istenince açılır; güvenlik alarmı sayılmaz. Kamera penceresi ekran görüntülerine girmemeli; parola günlüğe yazılmaz.
- Sonra: TV / Android Box (marka-model bekleniyor, ADB).

## 11.1 Ev kameraları (dal: dilim/11.1-kamera, 10.3 üzerinden; 2027-01-02, Murat "ilk etapta uygulayalım" dedi)
- "kızımın kamerasını aç / kapat / büyüt / küçült"; Ayarlar > Kameralar; her RTSP kamera (yalnız IP yazılırsa Tapo: rtsp://IP:554/stream1).
- go2rtc yerine libVLC (ayrı AtlasCamera.exe): port açmaz, şifre dosyaya ya da komut satırına yazılmaz. Pencere ekran görüntüsüne girmez; ses kapalı başlar.
- Yalnız Murat'ın sözüyle açılır (modelin aracı yok, telefondan açılmaz); yalnız ev ağı adresleri; kayıt ve yapay zekâ yok.
- Test: CI derler; gerçek kamerayla Murat deneyecek. Main'e alınmadı. Sonra: TV / Android Box, döndürme, hareket uyarısı.

### 11.1 döndürme ve yakınlaştırma (2027-01-02, Murat "detayları kodla")
- Döndürme ONVIF ile (Tapo port 2020; şifre yalnız özet olarak gider, yalnız yazılan adrese). Sesle, yazıyla ve penceredeki oklarla. Yalnız kamera penceresi açıkken.
- C200'de optik zoom yok: yakınlaştırma penceredeki görüntünün ortasını büyütür (1,5–4×). "Normal" yalnız yakınlaştırmayı geri alır; kamerayı ilk konumuna döndürmez.
- ONVIF gerçek kamerayla sınanmadı (testte sahte kamera). H1–H3 2027-01-02'de main'e alındı.
