# Connecting accounts

Nothing is connected until you do it. Each item below needs something only you can do. Open Settings by typing "settings" into ATLAS.

Commands below use `<ATLAS>` for the folder ATLAS is in. For an installed copy that is `%LOCALAPPDATA%\Programs\ATLAS`, with its programs in `app`; for a copy built from source it is the project folder, with its programs in `dist\app`.

## An online AI

Settings, AI. Choose a service, press "Get a key", paste the key and press Enter. ATLAS checks it and suggests a model. OpenAI and Anthropic charge your account by use, and ATLAS can't see the amount; set a limit on their site. Settings, AI also has a daily limit on the number of requests.

## Gemini, for the natural voice (about 2 minutes)

1. Go to https://aistudio.google.com/apikey and create a key in a project **without billing**. That is what keeps it free.
2. In Settings, AI (or on the Start page), paste it next to Gemini.

On the free plan Google may use what you say to improve its products. If you don't want that, leave the key out; ATLAS then uses the voice on this PC.

## Google Drive (Türkçe adımlar, yaklaşık 10 dakika, bir kez)

1. https://console.cloud.google.com adresinde ATLAS adlı bir proje oluşturun. Faturalandırma eklemeyin.
2. "APIs & Services" → "Library" → **Google Drive API** → "Enable".
3. "Google Auth Platform" → "Branding": uygulama adı ATLAS, destek ve iletişim e-postası sizinki.
4. "Audience": kullanıcı tipinde "Personal" seçeneği sunuluyorsa onu seçin. Sunulmuyorsa "External" seçin, "Test users" altına kendi adresinizi ekleyin, sonra "Publish app" ile "In production" yapın. "Testing"de kalırsa oturum 7 günde bir düşer.
5. "Clients" → "Create client" → "Desktop app". Client ID ve Client secret değerlerini kopyalayın.
6. ATLAS → Ayarlar → Bağlantılar: iki değeri yapıştırıp her birinde Enter'a basın.
7. "Google'da oturum aç" düğmesine basın. "Google bu uygulamayı doğrulamadı" uyarısı çıkarsa "Advanced" → "Go to ATLAS": uygulama sizindir. İki Drive iznini de işaretleyin.
8. "Her şeyi şimdi denetle": Google Drive "Bağlı" görünmeli.

Komutlar: "Drive'da bütçe ara", "Drive'daki bütçe dosyasını aç", "ikincisini aç", "rapor dosyasını Drive'a yükle". Yükleme her seferinde onay ister; dosya en çok 100 MB olabilir. Dosya adları, "Online yapay zekâ özel şeyleri görsün" kapalıyken online yapay zekâya gitmez. Canlı sesle söylediğiniz cümlenin kendisi Google'a gider.

## Gmail ve Google Takvim (Türkçe adımlar, yaklaşık 5 dakika, bir kez)

Drive kurulumunu yaptıysanız yeni proje veya istemci gerekmez.

1. console.cloud.google.com → ATLAS projesi → "APIs & Services" → "Library": **Gmail API** ve **Google Calendar API** için "Enable".
2. ATLAS → Ayarlar → Bağlantılar → "Google'da oturum aç". Uyarı çıkarsa "Advanced" → "Go to ATLAS". Listedeki bütün kutuları işaretleyin.
3. "Her şeyi şimdi denetle": Gmail ve Google Calendar "Bağlı" görünmeli.

"Testing" durumundaki uygulamada izin 7 günde düşer (yukarıdaki Drive adımlarına bakın).

Komutlar: "maillerime bak", "yeni maillerim var mı", "Ayşe'den gelen mailleri göster", "fatura ile ilgili mailleri bul", "ikincisini oku", "ali@ornek.com adresine mail gönder, konu Toplantı, mesaj: Yarın görüşelim", "ali@ornek.com adresine mail taslağı hazırla: …", "bugün takvimde ne var", "takvime yarın saat 15'te diş hekimi ekle", "diş hekimi randevusunu saat 16'ya al", "diş hekimi randevusunu iptal et".

Gönderme ve her takvim değişikliği onay kartı açar. Kartta tam metin görünür; 900 harften veya 14 satırdan uzun ileti gönderilmez, taslak olarak kaydedilebilir. Mail ve takvim içeriği, "Online yapay zekâ özel şeyleri görsün" kapalıyken online yapay zekâya gitmez.

## Şirket hesabı (klasik Outlook)

Önce şirketinizin kurallarının bu kullanıma izin verdiğini doğrulayın.

1. Klasik Outlook'u açın (yeni Outlook desteklenmez) ve şirket hesabının ekli olduğunu görün.
2. ATLAS → Ayarlar → Bağlantılar → "Outlook'taki hesapları bul" → şirket hesabınızı seçin.
3. "Her şeyi şimdi denetle": Outlook "Bağlı" görünmeli.

Komutlar: "iş maillerime bak", "iş maillerinde bütçe ara", "ilkini oku", "bu iş mailine cevap yaz: …", "bu iş mailini sil", "ali@ornek.com adresine iş maili gönder, konu …, mesaj: …", "… iş mail taslağı hazırla: …", "bugün iş takvimimde ne var", "iş takvimine yarın saat 15'te … ekle", "… iş toplantısını saat 16'ya al", "… iş toplantısını sil".

## Şahsi Microsoft hesabı (Türkçe adımlar, yaklaşık 20 dakika, bir kez)

Hotmail, Outlook.com veya Live hesabınız için. ATLAS şifrenizi görmez; giriş tarayıcınızda yapılır.

**Önce bilin:** Microsoft, uygulama kaydı için bir "dizin" istiyor. Dizini yoksa olağan yol Azure ücretsiz hesabıdır ve **telefon ile banka/kredi kartı doğrulaması ister**. Kartsız, doğrulanmış bir yol bulamadık. Kart vermek istemiyorsanız bu kurulumu yapmayın.

1. `portal.azure.com` adresine şahsi Microsoft hesabınızla girin. Dizininiz yoksa sizi ücretsiz hesap açmaya yönlendirir. Ücretli aboneliğe ("pay as you go") yükseltmeyin; uygulama kaydı ücretsizdir.
2. Üstteki aramaya **App registrations** yazın, açın, **New registration** deyin.
3. **Name:** `ATLAS`.
4. **Supported account types:** yalnız şahsi hesaplar (**Personal Microsoft accounts only** / **Personal accounts only**).
5. **Redirect URI:** platform olarak **Public client/native (mobile & desktop)**, değer olarak `http://localhost`.
6. **Register**. Açılan sayfadaki **Application (client) ID** değerini kopyalayın. "Client secret" oluşturmayın.
7. ATLAS: **Ayarlar → Bağlantılar → Şahsi Microsoft hesabı → Uygulama kimliği** alanına yapıştırıp Enter'a basın.
8. **Microsoft'ta oturum aç**'a basın, tarayıcıda hesabınızı seçin, izinleri (posta, takvim, profil) onaylayın.

Komutlarda "şahsi" (veya "kişisel", "hotmail") deyin: "şahsi maillerime bak", "ilkini oku", "bu şahsi maile cevap yaz: …", "bu şahsi maili sil", "ali@ornek.com adresine şahsi mail gönder, konu …, mesaj: …", "bugün şahsi takvimimde ne var", "şahsi takvimime yarın saat 15'te … ekle".

İzni tümüyle geri almak için: `account.live.com/consent/Manage` sayfasında ATLAS'ı kaldırın. ATLAS'taki "Bu bilgisayarda oturumu kapat" yalnız bu bilgisayardaki anahtarı siler.

## Google: Gmail, Calendar, Drive, Sheets, YouTube (about 10 minutes, once)

Sign-in asks for Drive, Gmail and Calendar; YouTube is switched on in a later step. Sponsorship mail is scanned only with “Look for sponsorship mail” on.

Google requires your own app registration for this.

1. Open https://console.cloud.google.com, create a project called ATLAS. Do not add billing.
2. APIs and Services, Library: enable Gmail API, Google Calendar API, Google Drive API, Google Sheets API, YouTube Data API v3.
3. Google Auth Platform, Branding: fill in the app name and your email. Audience: External. Add yourself as a test user.
4. Clients, Create client, Desktop app. Copy the client ID and secret into Settings, Connections.
5. Press Sign in. Google warns that the app isn't verified; it is yours, so continue.

While the app stays in "Testing", Google ends the sign-in after 7 days. Choosing "In production" avoids that; for your own use it does not need Google's review, but the warning page stays.

| Account | ATLAS may | ATLAS can't |
|---|---|---|
| Gmail | read mail; write drafts; send after showing the whole message and asking, every time; recognise sponsorships if you turn that on | delete or change mail, send attachments |
| Calendar | read events and plan around them; add, move and delete after asking, every time | change anything without asking |
| Drive | find files by name and open them; upload a file after asking, every time | read the contents, delete or change your files |
| Sheets | keep one sponsorship sheet that it created; off until you turn it on | see your other sheets |
| YouTube | read your channel's public figures and uploads | upload, edit or comment |

## GitHub (1 minute)

https://github.com/settings/personal-access-tokens, new fine-grained token, public repositories read-only. Paste it in Settings. Shows issues and pull requests assigned to you.

## Your phone (about 15 minutes, once)

You need a free Cloudflare account and [Node.js](https://nodejs.org). In a terminal:

```powershell
cd <ATLAS>\cloud
npx wrangler login
npx wrangler d1 create atlas
```

Copy the `database_id` it prints into `<ATLAS>\cloud\wrangler.toml`, then:

```powershell
npx wrangler d1 execute atlas --remote --file schema.sql
npx wrangler deploy
```

Put the address it prints into Settings, Connections, Phone. ATLAS shows two values and a QR code:

```powershell
npx wrangler secret put PC_HASH
npx wrangler secret put PHONE_HASH
```

Scan the code with the phone's camera, then use "Add to Home screen". The code is the key, so don't show it on stream.

## Other AI assistants

| Service | Bringing earlier conversations in | While you chat |
|---|---|---|
| ChatGPT | Settings, Data controls, Export. Then `atlas-cli import <file>` | not possible |
| Claude | Settings, Privacy, Export. Same import | through MCP, see below |
| Gemini | Google Takeout, My Activity, Gemini Apps, JSON | not possible |
| Any of them | the "Save to ATLAS" browser button, one page at a time | no |

**MCP** lets Claude Desktop or Claude Code read your plan and memory and add tasks. Turn on "Let them use ATLAS" in Settings, Connections, then:

```powershell
claude mcp add atlas -- <ATLAS>\app\atlas-cli.exe mcp
```

**Browser button (prototype):** in Chrome open `chrome://extensions`, turn on Developer mode, Load unpacked, choose `<ATLAS>\extension`. It saves the page you're on to Downloads\ATLAS, only when you press it. Tested on imitation pages, not yet on the real sites.

## Not available

- **vidIQ**: no sign-in exists that ATLAS could use. Shown as "Not available".
- **YouTube Studio**: private analytics (revenue, retention) aren't read. Shown as "Limited".
- **Instagram, WhatsApp, Discord, Notion**: not built.
