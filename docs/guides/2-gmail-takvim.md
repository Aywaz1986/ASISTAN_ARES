# Gmail ve Google Takvim

## Kurulum (yaklaşık 5 dakika, bir kez)
Önce Google Drive kılavuzundaki kurulumu yapın; aynı proje ve istemci kullanılır.
1. console.cloud.google.com → ATLAS projesi → "APIs & Services" → "Library": Gmail API ve Google Calendar API için "Enable".
2. ATLAS → Ayarlar → Bağlantılar → "Google'da oturum aç". Uyarı çıkarsa "Advanced" → "Go to ATLAS". Bütün kutuları işaretleyin.
3. "Her şeyi şimdi denetle": Gmail ve Google Calendar "Bağlı" görünmeli.

## Komutlar
- maillerime bak
- yeni maillerim var mı
- Ayşe'den gelen mailleri göster
- fatura ile ilgili mailleri bul
- ikincisini oku
- ali@ornek.com adresine mail gönder, konu Toplantı, mesaj: Yarın görüşelim
- ali@ornek.com adresine mail taslağı hazırla: Selam
- bugün takvimde ne var
- takvime yarın saat 15'te diş hekimi ekle
- diş hekimi randevusunu saat 16'ya al
- diş hekimi randevusunu iptal et

## Onaylar ve gizlilik
- Gönderme ve her takvim değişikliği onay ister. Etkinlik silme yalnız ekrandan onaylanır.
- Onay kartında metnin tamamı görünür. 900 harften veya 14 satırdan uzun ileti gönderilmez; taslak yapılabilir.
- Gizlilik ayarında izin vermedikçe mail ve takvim içeriği online yapay zekâya gitmez.

## Takılırsanız
- "API açık değil": 1. adımdaki iki API'yi etkinleştirin.
- "Bu izin verilmedi": yeniden oturum açıp bütün kutuları işaretleyin.
- Her 7 günde oturum düşüyor: uygulama "Testing" durumunda; Google Drive kılavuzunun 4. adımına bakın.
- "Gönderildiğini doğrulayamadım": yeniden denemeden önce Gmail'de Gönderilenler'e bakın.
