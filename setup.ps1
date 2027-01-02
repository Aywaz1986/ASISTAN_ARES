# Checks this PC, builds ATLAS (again after every update), and adds shortcuts. Safe to run again. Needs no administrator rights.
#   .\setup.ps1                     check, build, add a Start menu shortcut
#   .\setup.ps1 -Desktop            also a desktop shortcut
#   .\setup.ps1 -StartWithWindows   also start when you sign in
#   .\setup.ps1 -Models             also download the local models (about 9.5 GB)
#   .\setup.ps1 -Remove             remove the shortcuts (your data stays)
param([switch]$Desktop, [switch]$StartWithWindows, [switch]$Models, [switch]$Remove, [string]$MenuFolder = [Environment]::GetFolderPath('Programs'), [string]$DesktopFolder = [Environment]::GetFolderPath('Desktop'), [string]$StartupFolder = [Environment]::GetFolderPath('Startup'))
$ErrorActionPreference = 'Stop'; $root = $PSScriptRoot; $exe = Join-Path $root 'dist\v2\AtlasSpatial.exe'
$links = @{ Menu = Join-Path $MenuFolder 'ATLAS.lnk'; Desktop = Join-Path $DesktopFolder 'ATLAS.lnk'; Startup = Join-Path $StartupFolder 'ATLAS.lnk' }
function Say($ok, $text) { Write-Host ("  {0}  {1}" -f ($(if ($ok) { 'ok  ' } else { 'need' })), $text) -ForegroundColor $(if ($ok) { 'Gray' } else { 'Yellow' }) }
function Add-Link($path, $arguments = '') { $s = (New-Object -ComObject WScript.Shell).CreateShortcut($path); $s.TargetPath = $exe; $s.Arguments = $arguments; $s.WorkingDirectory = Split-Path $exe; $s.Description = 'ATLAS'; $s.Save(); Say $true "shortcut: $path" }

# The program was called ITACHI before. Its shortcuts are replaced, keeping the ones the owner had chosen.
$old = @{ Menu = Join-Path $MenuFolder 'ITACHI.lnk'; Desktop = Join-Path $DesktopFolder 'ITACHI.lnk'; Startup = Join-Path $StartupFolder 'ITACHI.lnk' }
if (Test-Path $old.Desktop) { $Desktop = $true }
if (Test-Path $old.Startup) { $StartWithWindows = $true }

if ($Remove) { foreach ($l in $old.Values) { if (Test-Path $l) { Remove-Item $l; Say $true "removed $l" } } }
if ($Remove) { foreach ($l in $links.Values) { if (Test-Path $l) { Remove-Item $l; Say $true "removed $l" } }; Write-Host "Your data is still in $root\data. Delete that folder yourself if you want it gone."; return }

Write-Host "Checking this PC"
$build = [Environment]::OSVersion.Version.Build; Say ($build -ge 19041) "Windows 11, or Windows 10 version 2004 or newer (build $build)"
$sdk = (Get-Command dotnet -ErrorAction SilentlyContinue) -and ((dotnet --list-sdks) -match '^10\.'); $run = (Get-Command dotnet -ErrorAction SilentlyContinue) -and ((dotnet --list-runtimes) -match 'WindowsDesktop\.App 10\.')
Say ([bool]$run) ".NET 10 desktop runtime (https://dotnet.microsoft.com/download/dotnet/10.0)"
Say ([bool](Get-Command ffmpeg -ErrorAction SilentlyContinue)) "FFmpeg, for removing silence and making subtitles"
$smi = Get-Command nvidia-smi -ErrorAction SilentlyContinue
$line = if ($smi) { & $smi.Source --query-gpu=memory.total --format=csv,noheader,nounits | Select-Object -First 1 }
# A broken driver answers with a sentence instead of a number; that counts as no card.
$vram = if ("$line" -match '^\s*(\d+)') { [int]$Matches[1] } else { 0 }
Say ($vram -ge 12000) "NVIDIA graphics card with 12 GB or more, for the local model"
Say (Test-Path (Join-Path $root 'models\llm\*.gguf')) "local reasoning model"; Say (Test-Path (Join-Path $root 'models\asr\*.bin')) "speech recognition model"; Say (Test-Path (Join-Path $root 'models\audio\kokoro-multi-lang-v1_0\model.onnx')) "offline voice"

$bash = @("$env:ProgramFiles\Git\bin\bash.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
# The small files that hearing and the wake word need are not in the repository, so a fresh copy fetches them here.
$smallFiles = 'silero_vad.onnx', 'gtcrn_simple.onnx', 'sherpa-onnx-kws-zipformer-gigaspeech-3.3M-2024-01-01\tokens.txt'
if (-not $Models -and ($smallFiles | Where-Object { -not (Test-Path (Join-Path $root "models\audio\$_")) })) {
    if ($bash) { Write-Host "Downloading the small voice files (wake word)"; & $bash (Join-Path $root 'scripts/get-models.sh') small; Say ($LASTEXITCODE -eq 0) "small voice files; if it says need, run this again" }
    else { Say $false "small voice files (wake word): install Git for Windows, then run this again" }
}
if ($Models) { if (-not $bash) { throw 'Downloading the models needs Git for Windows.' }; & $bash (Join-Path $root 'scripts/get-models.sh') all; if ($LASTEXITCODE) { throw 'A download failed. Run this again; it continues where it stopped.' } }
# Build every time the SDK is here: skipping an existing build left updated code unbuilt. A running copy would hold the files.
if (-not $sdk -and -not (Test-Path $exe)) { throw 'ATLAS is not built yet, and building needs the .NET 10 SDK.' }
if ($sdk) {
    # Every part that is running from this folder is closed: the screen and the core run without Atlas.exe, and left open they keep the old version.
    $mine = { Get-Process Atlas, AtlasCore, AtlasSpatial, AtlasSettings -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith("$root\", [StringComparison]::OrdinalIgnoreCase) } }
    if (& $mine) {
        $cli = Join-Path $root 'dist\app\atlas-cli.exe'; if (Test-Path $cli) { try { & $cli quit | Out-Null } catch { } ; Start-Sleep -Seconds 3 }
        & $mine | Stop-Process -Force; Start-Sleep -Seconds 1
    }
    # A copy somewhere else (an installed one) would answer instead of this build.
    Get-Process AtlasCore -ErrorAction SilentlyContinue | Where-Object { $_.Path -and -not $_.Path.StartsWith("$root\", [StringComparison]::OrdinalIgnoreCase) } | ForEach-Object { Say $false "another ATLAS is running, close it: $($_.Path)" }
    # A copy under the old name is asked to close, then its programs are removed from the build folders.
    $was = Join-Path $root 'dist\app\itachi-cli.exe'; if ((Test-Path $was) -and (Get-Process Itachi* -ErrorAction SilentlyContinue)) { & $was quit | Out-Null; Start-Sleep -Seconds 3 }
    Get-Process Itachi* -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith("$root\", [StringComparison]::OrdinalIgnoreCase) } | Stop-Process -Force; Start-Sleep -Seconds 1
    foreach ($d in 'dist\app', 'dist\v2') { Get-ChildItem (Join-Path $root $d) -Filter 'Itachi*' -ErrorAction SilentlyContinue | Remove-Item -Force -Recurse }
    Write-Host "Building"; foreach ($p in 'Atlas.Shell', 'Atlas.Service', 'Atlas.Cli', 'Atlas.Control') { dotnet build (Join-Path $root "src\$p") -c Release -v q --nologo -o (Join-Path $root 'dist\app'); if ($LASTEXITCODE) { throw "Building $p failed." } }
    dotnet build (Join-Path $root 'src\Atlas.Camera') -c Release -v q --nologo -o (Join-Path $root 'dist\v2'); if ($LASTEXITCODE) { throw 'Building the camera window failed.' }
    dotnet build (Join-Path $root 'src\Atlas.Spatial') -c Release -v q --nologo -o (Join-Path $root 'dist\v2'); if ($LASTEXITCODE) { throw 'Building the screen failed.' }
}
# Offline hearing is part of the installation on every PC: on an NVIDIA card with 4 GB, otherwise on the processor.
$card = $vram -ge 3900
$cards = @(Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue | ForEach-Object Name) -join ', '
Write-Host ""
Write-Host "Ekran kartı ve çevrimdışı özellikler (lütfen okuyun)" -ForegroundColor Cyan
if ($cards) { Write-Host "  Bulunan kart: $cards" }
Write-Host "  NVIDIA: 4 GB ve üstünde dinleme kartta, büyük ve daha isabetli modelle çalışır (yaklaşık 1,3 GB iner)."
Write-Host "          Çevrimdışı yapay zekâ 6 GB (küçük), 8 GB (orta) veya 12 GB (büyük) ister. NVIDIA sürücüsü kurulu olmalı."
Write-Host "          4 GB'tan az belleği olan NVIDIA kartta dinleme işlemcide çalışır."
Write-Host "  AMD / Intel: ATLAS bu kartları kullanmaz. Dinleme küçük modelle işlemcide çalışır (yaklaşık 0,2 GB iner):"
Write-Host "          cevaplar daha geç gelir, Türkçe daha az isabetle anlaşılır. Buradaki çevrimdışı yapay zekâ paketleri"
Write-Host "          NVIDIA içindir; çevrimiçi yapay zekâ ya da kendi sunucunuz (Ollama, LM Studio) kullanılabilir."
Write-Host "  Her kartta: Gemini anahtarı ve internetle konuşma aynı çalışır. İnternetsiz Türkçe sesli cevap için"
Write-Host "          Windows'ta Türkçe ses yüklü olmalı. Bu bilgiler Ayarlar > Çevrimdışı sayfasında da yazar."
Write-Host ""
$core = Join-Path $root 'dist\app\AtlasCore.exe'; if (-not (Test-Path $core)) { $core = Join-Path $root 'dist\v2\AtlasCore.exe' }
if (-not (Test-Path $core)) { throw 'AtlasCore.exe was not built, so offline hearing could not be installed.' }
$part = if ($card) { 'hearing' } else { 'hearing.cpu' }
Write-Host $(if ($card) { "Çevrimdışı dinleme, NVIDIA kartta (ilk seferde yaklaşık 1,3 GB)" } else { "Çevrimdışı dinleme, işlemcide (ilk seferde yaklaşık 0,2 GB)" })
# Piping the output makes PowerShell wait for the program and shows its progress.
& $core --install $part | Out-Host; if ($LASTEXITCODE) { throw 'Offline hearing could not be installed. Run this again; the download continues where it stopped.' }
Say $true $(if ($card) { "offline hearing (NVIDIA)" } else { "offline hearing (processor)" })
$missing = 'msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll', 'vcomp140.dll' | Where-Object { -not (Test-Path (Join-Path ([Environment]::SystemDirectory) $_)) }
if ($missing) { Say $false "Microsoft Visual C++ runtime, needed by offline hearing: https://aka.ms/vs/17/release/vc_redist.x64.exe" }
foreach ($l in $old.Values) { if (Test-Path $l) { Remove-Item $l } }
Add-Link $links.Menu; if ($Desktop) { Add-Link $links.Desktop }; if ($StartWithWindows) { Add-Link $links.Startup '--quiet-start --rest' }
# Which version was just built, so it can be checked against what was expected.
if (Get-Command git -ErrorAction SilentlyContinue) { $at = git -C $root log -1 --format="%h  %s" 2>$null; $on = git -C $root branch --show-current 2>$null; if ($at) { Write-Host "Sürüm: $on  $at" -ForegroundColor Cyan } }
Write-Host "Ready. Open ATLAS from the Start menu, then press Ctrl+Alt+Space to type (Ctrl+Alt+I if another program uses that) or Ctrl+Alt+V to talk."
