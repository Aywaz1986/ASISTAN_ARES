# ITACHI Türkçe: kaldığımız yer

Depo: `Aywaz1986/ASISTAN_ARES` (2026-12-24'te ITACHI_derleme'den kopyalandı; bağımsız, fork değil). Kaynak MIT lisanslı: LICENSE ve NOTICE.md korunur.

Kişisel kullanım. Türkçe birincil, İngilizce ikincil. Sharingan/Mangekyo tasarımı kalır. Testleri Murat yapar.
Ücretsiz plan: bir sohbette tek dilim.

## Kurallar
- Her dilim `dilim/<no>-<ad>` dalında; her adım hemen push edilir.
- main'e ancak CI yeşil ve Murat'ın testi başarılıysa alınır.
- Bu dosya her adımda güncellenir. Yeni istekler "Bekleyen istekler"e yazılır.
- Kod dosyaları çok uzun satırlı; yalnız gereken bölümler okunur.

## Durum
- [x] 1.0 Hazırlık: CI testleri, DEVAM.md. Murat test edip onayladı, main'e alındı (2026-12-24).
- Sıradaki: 1.3 (`dilim/1.3-riskli-sor`, main'den).
- [x] 1.1 Türkçe emir ve olumsuz fiiller. Murat onayladı, main'e alındı (2026-12-25).
- [x] 1.2 Türkçe riskli buton adları. Murat onayladı, main'e alındı (2026-12-25).
- [x] 4.1 Dil kataloğu (`Core/Words`) ve ayarlar penceresinin ana sayfaları. Dil seçimi: Davranış → Dil / Language (`ui.language`, varsayılan tr). Murat onayladı, main'e alındı (2026-12-25).
- [x] 4.2 Ayarlar: Başlangıç, Siz, Yapay zekâ, Çevrimdışı, Hakkında (`Control/Setup.cs`). Murat test etti, main'e alındı (2026-12-25).
- [x] 4.3 Ana ekran (`Itachi.Spatial`). Örnek/önizleme içerikleri İngilizce kaldı. Murat test etti, main'e alındı (2026-12-25).
- [x] 4.4 Shell (`Itachi.Shell`, eski arayüz). Murat test etti, main'e alındı (2026-12-25).
- [x] 4.5 Kurulum (`Itachi.Setup`). Türkçe varsayılan, `/EN` İngilizce. `package.ps1` PowerShell 5.1 hatası düzeltildi. Murat test etti, main'e alındı (2026-12-25).
- Not: servisten gelen metinler (yetenek adları, bağlantı ayrıntıları, hata iletileri) İngilizce; 3.4–3.6 ile çevrilecek.
- [ ] 1.3 Kalıcı izin olsa da riskli butonda sor. `dilim/1.3-riskli-sor` dalında kodlandı; CI ve Murat'ın testi bekleniyor. Açık kalan: klavye tuşu (Enter ile gönderme) kalıcı izinle hâlâ sorulmuyor.
- [ ] 2.1 Gizlilik ayarı, yazılı — `Service/Brain.cs`
- [ ] 2.2 Gizlilik ayarı, sesli — `Service/Voice/Conversation.cs`
- [ ] 3.1 tr-TR i/İ ı/I ve arama
- [ ] 3.2 Türkçe tarih ve saat
- [ ] 3.3 Temel Türkçe yerel komutlar — `Core/Mind/Intents.cs`
- [ ] 3.4–3.6 Türkçe yanıtlar — `Service/Assistant.cs` ve diğerleri
- [ ] 5–8 Ses, site bazında izin, Drive/vidIQ, şartnamenin kalanı (sırası gelince bölünecek)

## Notlar
- Bilgisayarda derleme: `powershell -ExecutionPolicy Bypass -File .\setup.ps1`, sonra `Start ITACHI.cmd`. PC'de testler: 502 başarılı, beklenen 8'i düşüyor.
- CI (windows-latest) 8 testi dışarıda bırakır: 5 MediaTests (ffmpeg), 3 LiveVoiceTests (ses modelleri). Neden, test koduna bakarak çıkarıldı.
- İzin bulguları: Türkçe fiil tanınmıyor; uygulamaya verilen "always" izni riskli butonları da kapsıyor; izin uygulama bazında, site bazında değil; kodda Balanced ile Autonomous arasında fark görülmedi.

## Bekleyen istekler
- Hata (2026-12-24, Murat): "Windows wouldn't let me bring Chrome forward". `Hands/Win.cs` `Focus` güçlendirildi (1.1 dalı); Murat'ın testi bekleniyor. Başka Windows erişim hatası çıkarsa mesajı buraya yazılacak.
- İstek (2026-12-24, Murat): konuşma dinlemede kalsın. Ayar var: Settings → Voice → "Keep listening after I answer" (`voice.followup`, saniye, varsayılan 8).
- Hata (2026-12-24, Murat): sesli komutta "ekrandaki onayı tamamla" deniyor ama onay kartı çıkmıyordu. `Voice/Conversation.cs` düzeltildi (1.1 dalı); Murat'ın testi bekleniyor.
- Sesle Türkçe "evet/onaylıyorum/hayır" eklendi (1.1 dalı); Murat'ın testi bekleniyor. Silme gibi geri alınamayan işler sesle onaylanmaz.
- Hata (2026-12-24, Murat): onaydan sonra tıklama engelleniyor. Günlük (`logs\core.log`) bekleniyor.
- Bulgu (2026-12-25): `setup.ps1` var olan derlemeyi yeniden derlemiyordu; 24 Aralık güncellemeleri Murat'ın bilgisayarında çalışmadı. Düzeltildi; tüm testler yeni derlemeyle tekrarlanacak.
- Hata (2026-12-24, günlük): "The local speech recogniser isn't installed". Çevrimiçi (Gemini) ses bağlantısı yokken sesli komut kayboluyor; yeni derlemeden sonra tekrar bakılacak.
- Bulgu (2026-12-25): `assets/fonts/Anek.ttf` ğ, ş, İ içermiyor. Ana ekranda Türkçede Segoe UI kullanılıyor (4.3); ayarlar penceresinde harfler farklı görünüyorsa aynı düzeltme yapılacak.
