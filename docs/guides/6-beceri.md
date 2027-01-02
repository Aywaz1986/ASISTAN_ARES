# Beceri defteri

## Ne yapar
Sık yaptığınız bir işi bir ad altında saklar. Sonra adını söylemeniz yeter.

## Nasıl öğretirsiniz
- **Yaptırdıktan sonra:** işleri ATLAS'a yaptırın, sonra "bunu sabah hazırlığı diye kaydet" deyin. Son işler (aralarında en çok 5 dakika olanlar, en fazla 10 adım) kaydedilir.
- **Anlatarak:** "rapor zamanı deyince excel aç, sonra word aç".

- **Göstererek:** "beni izle" deyin, işi kendiniz yapın, "bitti" deyin. Ayrıntısı aşağıda.

## Komutlar
- beni izle (bitince "bitti", iptal için "vazgeç")
- sabah hazırlığı (beceri adı tek başına çalıştırır)
- sabah hazırlığı becerisini çalıştır
- sabah hazırlığı becerisini göster
- sabah hazırlığı becerisini sil
- sabah hazırlığı becerisini eski haline getir
- becerilerim
- komutu çalıştır (panodaki komut, PowerShell)
- cmd'de komutu çalıştır
- indirilenler klasöründe komutu çalıştır
- komut: Get-Date (yazarak)
- cmd komutu: ipconfig /all (yazarak)

## Komut çalıştırma
- Komutu bir yerden kopyalayın, sonra "komutu çalıştır" deyin. Yazarak da verebilirsiniz.
- Klasör söylemezseniz kullanıcı klasörünüzde çalışır. Klasör adı, tam yol ya da "belgeler", "masaüstü", "indirilenler" olabilir.
- Her seferinde komutun tamamı ve klasör kartta görünür. Yalnız ekrandan (ya da Ctrl+Alt+Y ile) onaylanır; sesle onaylanmaz.
- Yönetici yetkisi isteyen komutlar ve ATLAS yönetici olarak açıksa hiçbir komut çalışmaz.
- Komut 2 dakikada bitmezse durdurulur. Soru soran komutlar cevap alamaz.
- Yapay zekânın komut çalıştıracak bir aracı yoktur.

## Komutlu beceri
- Komutu çalıştırın, sonra "bunu ağ bilgisi diye kaydet" deyin.
- Ya da: "ağ bilgisi deyince cmd komutu: ipconfig /all". Komut en son adım olmalı.
- Her seferinde değişen yeri {{ad}} diye yazın: "komut: ping {{adres}}". Beceri çalışırken ATLAS sorar. Ayarlar → Hafıza → "Beceriler" içinden de düzeltilebilir.

## Beni izle
- "beni izle" deyin. Ekranda "İzliyorum" kartı durur ve gördüğü adımlar yazılır.
- İşi kendiniz yapın. "bitti" deyince adımlar listelenir; ardından ad verin: sesle "adı sabah notu" ya da "bunu sabah notu diye kaydet" (yazıyorsanız yalnız adı yeter). İçinde "Atlas" geçen ad kabul edilmez. "vazgeç" her şeyi siler.
- Kaydedilenler: açılan program, klasör ve dosyalar; basılan düğme, menü ve sekmelerin adları; yazdığınız alanın son metni; kısayollar; hesap makinesi gibi yazı alanı olmayan yerde bastığınız rakam ve işlem tuşları ("tuşla" adımı). Ekran videosu alınmaz.
- Kaydedilmeyenler: parola alanları, kart ve kimlik numarasına benzeyen metinler, parola programları, komut pencereleri, ATLAS'ın kendi pencereleri, sağ tık.
- Tekrar çalışırken aynı adlı düğme bulunamazsa durur. Gönderme, silme, ödeme düğmeleri ve Enter tuşu onay ister.
- Her seferinde değişecek metni Ayarlar'da {{ad}} diye değiştirin; çalışırken sorulur.
- Sınırlar: en fazla 30 adım ve 10 dakika. Düğme adı vermeyen programlar ve yönetici pencereleri izlenemez.

## Görmek ve düzeltmek
Ayarlar → Hafıza → "Beceriler":
- "Adımlar": noktalı virgülle ayırıp Enter'a basın.
- "Şöyle de söylenir": beceriyi istemenin başka yolları.
- "Eski haline getir": son değişikliği geri alır.
- "Unut": beceriyi siler.

## Neler adım olabilir
Program ve sayfa açma, arama, dosya açma, ses ve medya, pencere, hatırlatma, görev, hava durumu, ekran görüntüsü, kaydırma gibi ATLAS'ın zaten anladığı cümleler. PowerShell ve CMD komutları da adım olur. Yazı yazma ve tıklama adımları yalnız "beni izle" ile oluşur, cümleyle öğretilmez; onay verme ve ayar değiştirme adım olamaz. "beni izle" demediğiniz sürece elle yaptıklarınız kaydedilmez.

## Takılırsanız
- "Kaydedecek bir şey görmedim": program düğme adı vermiyor olabilir, ya da yönetici olarak açık.
- "… penceresinde … yok, durdum": düğmenin adı değişmiş ya da başka bir ekran açık; Ayarlar'da adımı düzeltin ya da yeniden gösterin.
- "Kaydedecek yeni bir iş bulamadım": iş 15 dakikadan eski ya da elle yapılmış.
- "Panoda metin yok": komutu yeniden kopyalayın.
- "Komut hata verdi": kartın altındaki hata satırını ve ipucunu okuyun.
- "… adımını anlamadım": o adımı ATLAS'a tek başına söyleyip çalıştığı biçimi kullanın.
- "… zaten bir anlama geliyor": başka bir ad seçin.
- Sorun sürerse ATLAS günlük zip'ini gönderin.
