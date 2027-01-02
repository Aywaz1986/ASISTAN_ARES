# Proves that the installed camera window really shows a password-protected RTSP stream, and says so when the password is wrong.
# Used by the build; needs the internet (MediaMTX and ffmpeg are fetched into a temporary folder).
param([Parameter(Mandatory)][string]$App, [Parameter(Mandatory)][string]$Work)
$ErrorActionPreference = 'Stop'; New-Item -ItemType Directory -Force $Work | Out-Null
gh release download --repo bluenviron/mediamtx --pattern '*windows_amd64.zip' --dir $Work --clobber; if ($LASTEXITCODE) { throw 'MediaMTX did not download.' }
gh release download latest --repo BtbN/FFmpeg-Builds --pattern 'ffmpeg-master-latest-win64-gpl.zip' --dir $Work --clobber; if ($LASTEXITCODE) { throw 'ffmpeg did not download.' }
Get-ChildItem $Work -Filter *.zip | ForEach-Object { Expand-Archive $_.FullName -DestinationPath (Join-Path $Work $_.BaseName) -Force }
$mtx = (Get-ChildItem $Work -Recurse -Filter mediamtx.exe)[0].FullName; $ffmpeg = (Get-ChildItem $Work -Recurse -Filter ffmpeg.exe)[0].FullName
@"
authInternalUsers:
- user: any
  permissions:
  - action: publish
- user: ev
  pass: gizli123
  permissions:
  - action: read
paths:
  all_others:
"@ | Set-Content (Join-Path $Work 'test.yml') -Encoding ascii
$server = Start-Process $mtx (Join-Path $Work 'test.yml') -PassThru -NoNewWindow; Start-Sleep 3
$picture = Start-Process $ffmpeg '-loglevel error -re -f lavfi -i testsrc=size=640x360:rate=15 -c:v libx264 -preset ultrafast -pix_fmt yuv420p -g 15 -rtsp_transport tcp -f rtsp rtsp://127.0.0.1:8554/stream1' -PassThru -NoNewWindow; Start-Sleep 5

function Show-Camera($password, [switch]$Zoom) {
    $s = New-Object System.Diagnostics.ProcessStartInfo (Join-Path $App 'AtlasCamera.exe'); $s.UseShellExecute = $false; $s.RedirectStandardInput = $true; $s.RedirectStandardOutput = $true
    $p = [System.Diagnostics.Process]::Start($s)
    $p.StandardInput.WriteLine((@{ title = 'Deneme'; url = 'rtsp://127.0.0.1:8554/stream1'; user = 'ev'; password = $password } | ConvertTo-Json -Compress)); $p.StandardInput.Flush()
    $line = $p.StandardOutput.ReadLineAsync(); $word = if ($line.Wait(30000)) { $line.Result } else { 'nothing' }
    if ($Zoom -and $word -eq 'playing') {
        Start-Sleep 3   # as a person would: a few seconds after the picture appears
        foreach ($step in @(@('zoom in', 'zoom 1.5 426x240+107+60'), @('zoom in', 'zoom 2 320x180+160+90'), @('zoom reset', 'zoom 1 '))) {
            $p.StandardInput.WriteLine($step[0]); $p.StandardInput.Flush()
            $said = $p.StandardOutput.ReadLineAsync(); if (-not $said.Wait(10000) -or $said.Result -ne $step[1]) { $p.Kill(); throw "After '$($step[0])' the window said '$($said.Result)', not '$($step[1])'." }
        }
    }
    if ($p.HasExited) { $word = "$word (exit $($p.ExitCode))" }
    if (-not $p.HasExited) { $p.StandardInput.WriteLine('close'); if (-not $p.WaitForExit(10000)) { $p.Kill(); throw 'The camera window did not close.' } }
    return $word
}
try {
    $right = Show-Camera 'gizli123' -Zoom; if ($right -ne 'playing') { throw "With the right password the window said: $right" }
    $wrong = Show-Camera 'yanlis'; if ($wrong -ne 'error') { throw "With a wrong password the window said: $wrong" }
    'The camera window shows the stream.'
} finally { Stop-Process -Id $picture.Id, $server.Id -Force -ErrorAction SilentlyContinue }
