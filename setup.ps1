# Checks this PC, builds ITACHI (again after every update), and adds shortcuts. Safe to run again. Needs no administrator rights.
#   .\setup.ps1                     check, build, add a Start menu shortcut
#   .\setup.ps1 -Desktop            also a desktop shortcut
#   .\setup.ps1 -StartWithWindows   also start when you sign in
#   .\setup.ps1 -Models             also download the local models (about 9.5 GB)
#   .\setup.ps1 -Remove             remove the shortcuts (your data stays)
param([switch]$Desktop, [switch]$StartWithWindows, [switch]$Models, [switch]$Remove, [string]$MenuFolder = [Environment]::GetFolderPath('Programs'), [string]$DesktopFolder = [Environment]::GetFolderPath('Desktop'), [string]$StartupFolder = [Environment]::GetFolderPath('Startup'))
$ErrorActionPreference = 'Stop'; $root = $PSScriptRoot; $exe = Join-Path $root 'dist\v2\ItachiSpatial.exe'
$links = @{ Menu = Join-Path $MenuFolder 'ITACHI.lnk'; Desktop = Join-Path $DesktopFolder 'ITACHI.lnk'; Startup = Join-Path $StartupFolder 'ITACHI.lnk' }
function Say($ok, $text) { Write-Host ("  {0}  {1}" -f ($(if ($ok) { 'ok  ' } else { 'need' })), $text) -ForegroundColor $(if ($ok) { 'Gray' } else { 'Yellow' }) }
function Add-Link($path, $arguments = '') { $s = (New-Object -ComObject WScript.Shell).CreateShortcut($path); $s.TargetPath = $exe; $s.Arguments = $arguments; $s.WorkingDirectory = Split-Path $exe; $s.Description = 'ITACHI'; $s.Save(); Say $true "shortcut: $path" }

if ($Remove) { foreach ($l in $links.Values) { if (Test-Path $l) { Remove-Item $l; Say $true "removed $l" } }; Write-Host "Your data is still in $root\data. Delete that folder yourself if you want it gone."; return }

Write-Host "Checking this PC"
$build = [Environment]::OSVersion.Version.Build; Say ($build -ge 19041) "Windows 11, or Windows 10 version 2004 or newer (build $build)"
$sdk = (Get-Command dotnet -ErrorAction SilentlyContinue) -and ((dotnet --list-sdks) -match '^10\.'); $run = (Get-Command dotnet -ErrorAction SilentlyContinue) -and ((dotnet --list-runtimes) -match 'WindowsDesktop\.App 10\.')
Say ([bool]$run) ".NET 10 desktop runtime (https://dotnet.microsoft.com/download/dotnet/10.0)"
Say ([bool](Get-Command ffmpeg -ErrorAction SilentlyContinue)) "FFmpeg, for removing silence and making subtitles"
$gpu = (Get-Command nvidia-smi -ErrorAction SilentlyContinue) -and [int]((nvidia-smi --query-gpu=memory.total --format=csv,noheader,nounits | Select-Object -First 1)) -ge 12000; Say ([bool]$gpu) "NVIDIA graphics card with 12 GB or more, for the local model"
Say (Test-Path (Join-Path $root 'models\llm\*.gguf')) "local reasoning model"; Say (Test-Path (Join-Path $root 'models\asr\*.bin')) "speech recognition model"; Say (Test-Path (Join-Path $root 'models\audio\kokoro-multi-lang-v1_0\model.onnx')) "offline voice"

$bash = @("$env:ProgramFiles\Git\bin\bash.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($Models) { if (-not $bash) { throw 'Downloading the models needs Git for Windows.' }; & $bash (Join-Path $root 'scripts/get-models.sh') all; if ($LASTEXITCODE) { throw 'A download failed. Run this again; it continues where it stopped.' } }
# Build every time the SDK is here: skipping an existing build left updated code unbuilt. A running copy would hold the files.
if (-not $sdk -and -not (Test-Path $exe)) { throw 'ITACHI is not built yet, and building needs the .NET 10 SDK.' }
if ($sdk) {
    $cli = Join-Path $root 'dist\app\itachi-cli.exe'; if ((Test-Path $cli) -and (Get-Process Itachi -ErrorAction SilentlyContinue)) { & $cli quit | Out-Null; Start-Sleep -Seconds 3 }
    Write-Host "Building"; foreach ($p in 'Itachi.Shell', 'Itachi.Service', 'Itachi.Cli', 'Itachi.Control') { dotnet build (Join-Path $root "src\$p") -c Release -v q --nologo -o (Join-Path $root 'dist\app'); if ($LASTEXITCODE) { throw "Building $p failed." } }
    dotnet build (Join-Path $root 'src\Itachi.Spatial') -c Release -v q --nologo -o (Join-Path $root 'dist\v2'); if ($LASTEXITCODE) { throw 'Building the screen failed.' }
}
# Offline hearing is part of the installation wherever the PC can run it: an NVIDIA card with 4 GB.
$smi = Get-Command nvidia-smi -ErrorAction SilentlyContinue
$line = if ($smi) { & $smi.Source --query-gpu=memory.total --format=csv,noheader,nounits | Select-Object -First 1 }
# A broken driver answers with a sentence instead of a number; that counts as no card.
$vram = if ("$line" -match '^\s*(\d+)') { [int]$Matches[1] } else { 0 }
if ($vram -ge 3900) {
    $core = Join-Path $root 'dist\app\ItachiCore.exe'; if (-not (Test-Path $core)) { $core = Join-Path $root 'dist\v2\ItachiCore.exe' }
    if (-not (Test-Path $core)) { throw 'ItachiCore.exe was not built, so offline hearing could not be installed.' }
    Write-Host "Offline hearing (about 1.3 GB the first time)"
    # Piping the output makes PowerShell wait for the program and shows its progress.
    & $core --install hearing | Out-Host; if ($LASTEXITCODE) { throw 'Offline hearing could not be installed. Run this again; the download continues where it stopped.' }
    Say $true "offline hearing"
    $missing = 'msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll', 'vcomp140.dll' | Where-Object { -not (Test-Path (Join-Path ([Environment]::SystemDirectory) $_)) }
    if ($missing) { Say $false "Microsoft Visual C++ runtime, needed by offline hearing: https://aka.ms/vs/17/release/vc_redist.x64.exe" }
} else {
    Say $false "offline hearing skipped: it needs an NVIDIA card with 4 GB. Talking still works online (Gemini key); typing works without it."
}
Add-Link $links.Menu; if ($Desktop) { Add-Link $links.Desktop }; if ($StartWithWindows) { Add-Link $links.Startup '--quiet-start --rest' }
Write-Host "Ready. Open ITACHI from the Start menu, then press Ctrl+Alt+Space to type (Ctrl+Alt+I if another program uses that) or Ctrl+Alt+V to talk."
