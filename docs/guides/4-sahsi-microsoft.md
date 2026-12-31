# Şahsi Microsoft hesabı

## Önce
- Hotmail, Outlook.com veya Live hesabı içindir. ATLAS şifrenizi görmez; giriş tarayıcınızda yapılır.
- Microsoft, uygulama kaydı için bir "dizin" istiyor. Dizini yoksa olağan yol Azure ücretsiz hesabıdır ve telefon ile banka/kredi kartı doğrulaması ister. Kartsız, doğrulanmış bir yol bulamadık.

## Kurulum (yaklaşık 20 dakika, bir kez)
1. https://portal.azure.com adresine şahsi Microsoft hesabınızla girin. Ücretli aboneliğe ("pay as you go") yükseltmeyin.
2. Üstteki aramaya "App registrations" yazın, açın, "New registration"a basın.
3. "Name" alanına ATLAS yazın.
4. "Supported account types": yalnız şahsi hesaplar ("Personal Microsoft accounts only" / "Personal accounts only").
5. "Redirect URI": platform "Public client/native (mobile & desktop)", değer http://localhost
6. "Register"a basın. "Application (client) ID" değerini kopyalayın. "Client secret" oluşturmayın.
7. ATLAS → Ayarlar → Bağlantılar → Şahsi Microsoft hesabı → "Uygulama kimliği" alanına yapıştırıp Enter'a basın.
8. "Microsoft'ta oturum aç"a basın, hesabınızı seçip izinleri onaylayın. "ATLAS is connected" yazısını görünce sekmeyi kapatın.

## Komutlar
- şahsi maillerime bak
- ilkini oku
- bu şahsi maile cevap yaz: Tamamdır.
- bu şahsi maili sil
- ali@ornek.com adresine şahsi mail gönder, konu Selam, mesaj: Yarın görüşelim.
- bugün şahsi takvimimde ne var
- şahsi takvimime yarın saat 15'te diş hekimi ekle
- diş hekimi şahsi randevusunu yarın saat 16'ya al
- diş hekimi şahsi randevusunu sil

## Onaylar ve gizlilik
- Her gönderme ve değişiklik onay ister. Silmeler yalnız ekrandan onaylanır.
- Gizlilik ayarında izin vermedikçe içerik online yapay zekâya gitmez.
- "Bu bilgisayarda oturumu kapat" yalnız bu bilgisayardaki anahtarı siler. İzni tümüyle kaldırmak için https://account.live.com/consent/Manage sayfasında ATLAS'ı kaldırın.

## Takılırsanız
- Tarayıcıda "redirect_uri" hatası: 5. adımdaki platformu ve değeri denetleyin.
- Tarayıcıda "unauthorized_client" veya hesabın kabul edilmediğini söyleyen hata: 4. adımdaki hesap türünü denetleyin.
- "Oturum geçersiz" veya erişim reddedildi: "Microsoft'ta oturum aç" ile yeniden girin.
- "Microsoft'a ulaşılamadı": interneti denetleyip yeniden deneyin.
- Microsoft'un menü adları değişmiş olabilir; uyuşmayan yerde ekran görüntüsü gönderin.
