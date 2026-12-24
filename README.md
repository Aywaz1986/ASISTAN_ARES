<div align="center">

# ITACHI

**Konuşarak ya da yazarak kullanabileceğiniz kişisel Windows yapay zekâ asistanı**

[![Sürüm](https://img.shields.io/github/v/release/techgptoffical/ITACHI)](https://github.com/techgptoffical/ITACHI/releases/latest)
[![Derleme](https://github.com/techgptoffical/ITACHI/actions/workflows/build.yml/badge.svg)](https://github.com/techgptoffical/ITACHI/actions/workflows/build.yml)
[![Lisans: MIT](https://img.shields.io/badge/lisans-MIT-blue)](LICENSE)
![Windows 10 ve 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)

### [Kurulum dosyasını indir](https://github.com/techgptoffical/ITACHI/releases/latest)

![Demo verileriyle ITACHI kokpiti](docs/images/cockpit.jpg)

</div>

ITACHI; gününüzü planlar, söylediklerinizi hatırlar, konuları görsellerle açıklar, dosya ve uygulamaları bulup açar, istediğinizde diğer pencerelerdeki düğmelere sizin yerinize basar ve tüm bunları masaüstünüzün üzerinde yarı saydam bir cam kokpitte gösterir.

**İçindekiler:** [Neler yapar](#neler-yapar) · [Kurulum](#kurulum) · [Yapay zekâ bağlantısı](#yapay-zekâ-bağlantısı) · [Kullanım](#kullanım) · [Gizlilik](#gizlilik) · [Kaynak koddan derleme](#kaynak-koddan-derleme) · [Bilinen sınırlamalar](#bilinen-sınırlamalar) · [Katkıda bulunma](#katkıda-bulunma) · [Lisans](#lisans)

Ücretsiz ve açık kaynaklıdır. Kendi yapay zekâ altyapınızı bağlayabilirsiniz: kendi API anahtarınızla çevrimiçi bir servis ya da doğrudan ekran kartınızda çalışan yerel bir model.

> Bu, tek bir kişi tarafından yapay zekâ desteğiyle geliştirilmiş erken bir sürümdür. Bazı pürüzler ve eksiklikler olabilir.

## Neler yapar

- **Konuşun veya yazın:** İngilizce, Hintçe veya Hinglish dillerinde iletişim kurabilir. İsterseniz adına seslendiğinizde yanıt verir, isterseniz bir tuşa basana kadar sessiz kalır.
- **Gününüzü planlar:** Son teslim tarihlerine göre düzenleme yapar ve zamanı geldiğinde hatırlatır.
- **Araştırır ve açıklar:** Bilgileri kaynakları, görselleri ve adım adım rehber eşliğinde sunar.
- **Bilgisayarınızı kullanır:** Uygulama ve dosyaları açar, medyayı kontrol eder ve istediğinizde diğer pencerelerdeki düğmelere basar.
- **Önce onay ister:** Geri alınamayacak her işlemden önce sorar, yapılan tüm eylemlerin kaydını tutar ve acil durdurma özelliği sunar.
- **Yapay zekâ seçimi size aittir:** Gemini, ChatGPT, Claude, OpenRouter, Groq, OpenAI biçimini destekleyen herhangi bir sunucu veya kendi ekran kartınızda çalışan bir model kullanabilirsiniz.

| Kaynaklarıyla araştırma | Derin odaklanma (özgün göz tasarımı) |
| --- | --- |
| ![Demo verileriyle araştırma penceresi](docs/images/research.jpg) | ![Demo verileriyle altın tonlarda derin odaklanma görünümü](docs/images/deep-focus.jpg) |

## Kurulum

1. [En güncel sürüm](https://github.com/techgptoffical/ITACHI/releases/latest) sayfasından `ITACHI-Setup-0.9.0.exe` dosyasını indirip çalıştırın.
   - **Gereksinimler:** 64 bit Windows 11 veya Windows 10 (sürüm 2004 ya da daha yeni), yaklaşık 300 MB disk alanı. Yönetici izni gerekmez.
2. Kurulum dosyası ücretli bir sertifikayla imzalanmadığı için Windows **"Windows kişisel bilgisayarınızı korudu"** (*Windows protected your PC*) uyarısı gösterebilir. Dosyanın SHA-256 değerini aynı sayfadaki `SHA256.txt` dosyasıyla karşılaştırın; eşleşiyorsa **Ek bilgi** > **Yine de çalıştır** yolunu izleyin. Değerler farklıysa dosyayı kesinlikle çalıştırmayın.

   ```powershell
   Get-FileHash .\ITACHI-Setup-0.9.0.exe

## Use it

| Press | To |
|---|---|
| `Ctrl+Alt+V` | talk; press again to stop |
| `Ctrl+Alt+Space` | type (`Ctrl+Alt+I` if another program uses that) |
| `Ctrl+Alt+H` | open or close the cockpit |
| `Ctrl+Alt+X` | dismiss everything and stop speaking |
| `Ctrl+Alt+Y` / `N` | yes or no when it asks for permission |
| `Ctrl+Alt+End` | emergency stop, until you type `resume` |

Things to try: "what's my plan today", "add a task: edit the video by Friday", "explain black holes visually", "open Notepad", "find my invoice", "remember that I film on Sundays". English, Hindi and Hinglish work.

## Privacy

Your memory, tasks and keys stay on your PC, in `%LOCALAPPDATA%\Itachi`. What you ask goes to the AI service you chose. Mail, memory and earlier chats are kept from an online AI unless you allow it. There is no account and no tracking. The full list is in [docs/SECURITY.md](docs/SECURITY.md).

## Build it yourself

You need Windows 10 or 11, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Git for Windows](https://git-scm.com/download/win). In Git Bash:

```bash
git clone https://github.com/techgptoffical/ITACHI.git
cd ITACHI
bash scripts/get-models.sh small   # three small voice models, about 20 MB
./run.sh                           # builds and starts ITACHI
./test.sh                          # runs the tests
```

A copy built this way keeps its data in its own `data` folder. To make the installer, in PowerShell 7:

```powershell
./scripts/package.ps1
```

How it is put together: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). Connecting Google, GitHub or a phone: [docs/INTEGRATIONS.md](docs/INTEGRATIONS.md).

## Known limits

- Developed and tested on one Windows 11 PC. Windows 10 is supported by the code but has not been tested on a real one yet; reports are welcome.
- The offline AI and hearing need an NVIDIA card. AMD and Intel cards aren't supported for those.
- The small and medium offline models are offered but have had no real testing; the large one has.
- Pressing buttons in other apps works best in ordinary Windows apps and sometimes misses.
- FFmpeg is needed for cutting silence and making subtitles, and isn't included.

## Contributing

Bug reports, ideas and pull requests are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). Report a security problem [privately](.github/SECURITY.md), not in an issue. Changes are listed in [CHANGELOG.md](CHANGELOG.md).

## Licence

The code is under the [MIT licence](LICENSE). Other people's work inside it is listed in [docs/THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md). The name and the eye design refer to an existing character and are **not** covered by the MIT licence; read [NOTICE.md](NOTICE.md) before you reuse them. An original eye design, which the MIT licence does cover, can be chosen in Settings under Behaviour.
