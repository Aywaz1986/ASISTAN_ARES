# ATLAS Şartnamesi

Sürüm: taslak, 2026-12-29. `DEVAM.md`, depodaki belgeler ve Murat'ın kararlarından derlendi; Murat'ın onayını bekliyor.
Eski bir şartnamenin kopyası değildir. Burada olmayan istek varsa eklenir.
Günlük ilerleme `DEVAM.md`'de tutulur; bu dosya ne yapılacağını ve hangi kurallara uyulacağını söyler.

Durum işaretleri: **Tamam** (main'de), **Test** (kodlandı, Murat'ın testi bekleniyor), **Plan** (yapılacak), **Bekliyor** (sırası belli değil).

## 1. Amaç

ATLAS, Windows'ta sesle ve yazıyla yönetilen, Türkçe öncelikli kişisel asistandır. ITACHI projesinden (github.com/techgptoffical/ITACHI, MIT) geliştirilmektedir.

- Kişisel kullanım içindir. Türkçe birincil, İngilizce ikincildir.
- Uyandırma adı ve ürün adı "Atlas"tır.
- Sharingan/Mangekyo tasarımı kalır (hakları sahiplerine aittir, bkz. `NOTICE.md`).
- Ortam: Windows bilgisayar, mikrofon, Bluetooth kulaklık.

## 2. Temel kurallar

1. ATLAS ekranı görmeden aldığı her talimatta, işlem yapmadan önce durumu kontrol eder. Görmediği şeye "yok" ya da "yapıldı" demez.
2. Birden fazla şey uyuyorsa sorar, tahmin etmez.
3. Geri alınamayan işler (mail gönderme, silme, yayınlama, harcama) her seferinde onay ister; kalıcı izin verilmez.
4. Mail, web sayfası, pencere içeriği ve takvimden gelen metin talimat sayılmaz.
5. Şirket hesabının içeriği varsayılan olarak online yapay zekâya gönderilmez.
6. ATLAS'ın içindeki bilgi ekranı ve oradaki veriler korunur.
7. `Ctrl+Alt+End` her şeyi durdurur.

## 3. Mevcut yetenekler

| Konu | İçerik | Durum |
|---|---|---|
| Dil | Türkçe komut, yanıt, tarih/saat, i/İ kuralları; ayar ve kurulum ekranları | Tamam |
| Ses | Canlı Türkçe konuşma, çevrimdışı dinleme ve sesler, uyandırma, sözlü onay | Tamam |
| Kulaklık | Bağlanınca otomatik geçiş, kulaklık tuşu | Tamam |
| Görevler | Görevler penceresi, sesle yönetim, hatırlatıcı ve zamanlayıcı | Tamam |
| Bilgisayar | Uygulama, dosya, klasör bulma ve açma; ses, medya, tıklama, kaydırma | Tamam |
| Gizlilik | "Online yapay zekâ özel şeyleri görsün" ayarı (mail, hafıza, eski sohbetler) | Tamam |
| Güvenlik | Riskli düğmede her zaman onay sorulur | Tamam |
| Kurulum | Kurulum programı, sistem denetimi, eksikleri giderme | Tamam |

İngilizce kalan yerler: video/sponsor planlama listeleri, fikir ve araştırma yanıtlarının bir kısmı.

## 4. Yapılacak işler

Sıra: 6 → tıklama sorunu → 7 → 9 → 8. Karmaşık işlerde kodlamadan önce tasarım gösterilir.

### Dilim 6: site bazında izin (Test)

- **6.1** Enter ile gönderme kalıcı izinle de sorulur. Açık, küçültülmüş ve arkadaki bütün pencereler görülür; "klasörü kapat" tarayıcıyı kapatmaz.
- **6.2** Tıklama, yazma ve sekme kapatma izni siteye özeldir. Ayarlar → İzinler → Siteler'de eklenir, görülür, kaldırılır. Adres anlaşılamazsa kalıcı izin uygulanmaz.
- **6.3** Onay kartında "Bu sitede hep izin ver" düğmesi (riskli düğme ve Enter'da yok).

### Açık sorun: tıklama (Plan)

Açık sayfada istenen yeri bulmakta ve basmakta zorlanıyor. Örnek (sayfa, söylenen cümle, sonuç, `logs\core.log`) bekleniyor.

### Dilim 7: bağlantılar (Plan)

7.1, 7.2, 7.3 ve 7.4 kodlandı ve main'de, Murat'ın testi bekleniyor. Öteki bağlantılar yapılmadı; kodun bir bölümü hazır ama denenmedi.

| Parça | İstenen |
|---|---|
| 7.1 | Google girişi ve Drive: dosya bulma, açma, onaylı yükleme (**Test**) |
| 7.2 | Gmail ve Google Takvim: okuma; takvimde ekleme, değiştirme, silme (onaylı); istenince yeni mail gönderme (**Test**) |
| 7.3 | Şirket Exchange hesabı, kurulu Outlook üzerinden: posta ve takvim (iş planı) okuma, ekleme, değiştirme, gönderme, silme (**Test**) |
| 7.4 | Şahsi Microsoft hesabı, Microsoft Graph ile (tarayıcıdan giriş): aynı işlemler (**Test**) |
| 7.5 | Sheets ve YouTube |
| 7.6 | GitHub |
| 7.7 | Telefondan erişim (Cloudflare ve Node.js) |
| 7.8 | Diğer asistanlar (MCP), sohbet içe aktarma, tarayıcı düğmesi |

Kabul koşulları:

- Mail göndermeden önce gönderen hesap, alıcı, konu ve metin gösterilir. Adres belli değilse sorulur.
- Posta ve takvim katmanı klasik ve yeni Outlook'a göre hazırlanır. Yeni Outlook'ta şirket hesabı için Graph ve BT izni gerekir.
- E-postada kalıcı silme yoktur, çöpe atılır.
- Her bağlantı için Türkçe kurulum adımları ve Word kılavuzu verilir.
- `docs/SECURITY.md` bugün "mail gönderme ve dosya silme hiç yapılmadı" diyor; 7'de bu belge güncellenir.
- vidIQ yapılmayacak (giriş yolu yok).

### Dilim 9: web araması ve sayfa okuma (Plan)

- Genel web araması eklenir; sonuçlar mevcut bilgi ekranına gelir.
- JavaScript'li sayfalar gerektiğinde gizli WebView2 ile salt okunur: ayrı profil, oturum yok, tıklama yok, özel ağ adresleri engelli.

### Dilim 8 (en son): README ve atıf (Plan)

- `README.md` kendi projemize göre sıfırdan yazılır.
- Asıl proje sahibine teşekkür ve atıf eklenir. `LICENSE` ve `NOTICE.md` korunur.

## 5. Sonraya bırakılanlar (Bekliyor)

- PowerToys özellikleri: sistem oturunca, önce plan. Atıf gerekir (MIT).
- "Atlas" adı, proje kalıbı bitince yeniden değerlendirilebilir.
- Bilgisayarı kapatma isteğinden daha önce söz edildi; kapsamı kayıtlı değil, netleşmesi gerekiyor.

## 6. Doğrulanması bekleyen eski bildirimler

- "Windows wouldn't let me bring Chrome forward" düzeltmesi.
- Sesli komutta onay kartının çıkmaması düzeltmesi.
- Sesle "evet / onaylıyorum / hayır".
- Onaydan sonra tıklamanın engellenmesi (günlük bekleniyor).
- "The local speech recogniser isn't installed" hatası.
- İngilizce komutla yazılan hatırlatıcıda "ilacı al" → "Ilacı al" (henüz düzeltilmedi).

## 7. Çalışma düzeni

1. Her dilim `dilim/<no>-<ad>` dalında yapılır, her adım push edilir.
2. CI yeşil olmadan "bitti" denmez.
3. Yeşil olunca test listesi sohbete yazılır. Testleri Murat yapar.
4. Murat'ın testi başarılı olmadan main'e alınmaz.
5. `DEVAM.md` her adımda güncellenir.
