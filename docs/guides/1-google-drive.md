# Google Drive

## Kurulum (yaklaşık 10 dakika, bir kez)
1. https://console.cloud.google.com adresinde ATLAS adlı bir proje oluşturun. Faturalandırma eklemeyin.
2. "APIs & Services" → "Library" → Google Drive API → "Enable".
3. "Google Auth Platform" → "Branding": uygulama adı ATLAS, destek ve iletişim e-postası sizinki.
4. "Audience": "Personal" kullanıcı tipi sunuluyorsa seçin. Sunulmuyorsa "External" seçin, "Test users" altına kendi adresinizi ekleyin, sonra "Publish app" ile "In production" yapın.
5. "Clients" → "Create client" → "Desktop app". Client ID ve Client secret değerlerini kopyalayın.
6. ATLAS → Ayarlar → Bağlantılar: "İstemci kimliği" ve "İstemci gizli anahtarı" alanlarına yapıştırıp her birinde Enter'a basın.
7. "Google'da oturum aç" düğmesine basın. "Google bu uygulamayı doğrulamadı" uyarısı çıkarsa "Advanced" → "Go to ATLAS". İzin kutularının hepsini işaretleyin.
8. "Her şeyi şimdi denetle": Google Drive "Bağlı" görünmeli.

## Komutlar
- Drive'da bütçe ara
- Drive'daki bütçe dosyasını aç
- ikincisini aç
- rapor dosyasını Drive'a yükle

## Gizlilik ve sınırlar
- Drive'da yalnız dosya adları aranır; içerik okunmaz, silme ve değiştirme yoktur.
- Yükleme her seferinde onay ister. Dosya en çok 100 MB olabilir.
- "Online yapay zekâ özel şeyleri görsün" kapalıyken dosya adları online yapay zekâya gitmez.
- İstemci gizli anahtarını sohbete veya ekran görüntüsüne koymayın.

## Takılırsanız
- "Publish app" düğmesi kapalı: "Testing" durumunda devam edebilirsiniz; 7 günde bir yeniden oturum açmanız gerekir.
- "Oturum süresi doldu" veya erişim reddedildi: "Google'da oturum aç" ile yeniden girin.
- "API açık değil" (switched on): 2. adımdaki API'yi etkinleştirin, birkaç dakika bekleyin.
- "Bu izin verilmedi": yeniden oturum açın ve bütün kutuları işaretleyin.
- Google'ın ekran adları değişmiş olabilir; uyuşmayan yerde ekran görüntüsü gönderin.
