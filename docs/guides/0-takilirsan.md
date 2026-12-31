# Takıldığınızda

## İlk bakılacaklar
1. Ayarlar → Bağlantılar → "Her şeyi şimdi denetle". Her bağlantının altında durumu ve nedeni yazar.
2. İnterneti ve saati denetleyin. Bilgisayarın saati yanlışsa oturum açma başarısız olabilir.
3. ATLAS'ı kapatıp yeniden açın.

## Sorunu bildirmek
1. Sorun olur olmaz "bunu hata olarak işaretle" deyin.
2. "kaydı paketle" deyin. Masaüstünde bir zip oluşur.
3. Zip'i sohbete ekleyin; ne söylediğinizi, ne olmasını beklediğinizi ve ne olduğunu yazın.
4. Gizli anahtarları, şifreleri ve şirket içeriği görünen ekran görüntülerini göndermeyin.

## Güncelleme
ATLAS'ı kapatın, PowerShell'de ATLAS klasöründe sırayla çalıştırın, sonra "Start ATLAS.cmd" ile açın:
- git switch main
- git pull
- powershell -ExecutionPolicy Bypass -File .\setup.ps1
