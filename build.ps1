$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSCommandPath
$src  = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$fw  = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found at $csc" }

$exe = Join-Path $dist 'JigudasStickies.exe'

$arguments = @(
    '/nologo'
    '/target:winexe'
    '/optimize+'
    '/codepage:65001'
    "/out:$exe"
    "/win32manifest:$(Join-Path $src 'app.manifest')"
    "/r:$(Join-Path $fw 'System.dll')"
    "/r:$(Join-Path $fw 'System.Core.dll')"
    "/r:$(Join-Path $fw 'System.Xml.dll')"
    "/r:$(Join-Path $fw 'System.Drawing.dll')"
    "/r:$(Join-Path $fw 'System.Windows.Forms.dll')"
)

$icon = Join-Path $src 'app.ico'
if (Test-Path $icon) { $arguments += "/win32icon:$icon" }

Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object {
    $arguments += $_.FullName
}

Write-Host "Compiling $exe ..."
& $csc $arguments
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE." }

$info = Get-Item $exe
Write-Host ("Built {0} ({1:N0} bytes)" -f $info.FullName, $info.Length)

# Headless checks for storage + backup/restore.
Write-Host "Running storage and backup/restore self-test ..."
& $exe --selftest
$code = $LASTEXITCODE

$logDir = Get-ChildItem $env:TEMP -Directory -Filter 'jigudas-stickies-selftest-*' -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($logDir) {
    $logFile = Join-Path $logDir.FullName 'selftest.log'
    if (Test-Path $logFile) { Get-Content $logFile }
}
if ($code -ne 0) { throw "Self-test failed with exit code $code." }

# --- Standalone installer ---------------------------------------------------
# The app exe and icon are embedded, so the installer is one self-contained
# file that can be copied to any Windows PC.
$installerSrc = Join-Path $root 'installer\Installer.cs'
$installerExe = Join-Path $dist 'Install-JigudasStickies.exe'
if (Test-Path $installerSrc) {
    Write-Host "Compiling $installerExe ..."
    $resExe  = '"' + $exe + '",JigudasStickies.exe'
    $resIcon = '"' + $icon + '",app.ico'
    $installerArgs = @(
        '/nologo', '/target:winexe', '/optimize+', '/codepage:65001',
        "/out:$installerExe",
        "/win32icon:$icon",
        "/resource:$resExe",
        "/resource:$resIcon",
        "/r:$(Join-Path $fw 'System.dll')",
        "/r:$(Join-Path $fw 'System.Core.dll')",
        "/r:$(Join-Path $fw 'System.Drawing.dll')",
        "/r:$(Join-Path $fw 'System.Windows.Forms.dll')",
        $installerSrc
    )
    & $csc $installerArgs
    if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed with exit code $LASTEXITCODE." }
    $i = Get-Item $installerExe
    Write-Host ("Built {0} ({1:N0} bytes)" -f $i.FullName, $i.Length)
}

# --- Portable / cloud-folder edition ----------------------------------------
# portable.txt makes the app keep every note, setting, backup and sound in
# the Data folder beside the exe, so the whole folder can live on a drive or
# in Google Drive / OneDrive / Dropbox.
$portable = Join-Path $dist 'Portable'
New-Item -ItemType Directory -Force -Path (Join-Path $portable 'Data') | Out-Null
Copy-Item $exe (Join-Path $portable 'JigudasStickies.exe') -Force
Set-Content -Path (Join-Path $portable 'portable.txt') -Encoding ASCII -Value @'
This is a portable copy of Jiguda's Stickies.
All notes, settings, backups and sounds are kept in the Data folder next to
this file. Copy the whole folder to a USB drive or a cloud-synced folder and
run JigudasStickies.exe there. Do not delete this file.
'@
Set-Content -Path (Join-Path $portable 'Data\README.txt') -Encoding UTF8 -Value @'
Jiguda's Stickies keeps its data here when portable.txt sits next to the exe:
  notes.xml            notes, formatting, alarms, sleep times
  settings.xml         preferences and cloud sync settings
  Backups\             local backups
  Sounds\              built-in alarm sounds
  jigudas-stickies.log  diagnostics

Copy the whole parent folder (exe, portable.txt and this Data folder) to
another device to take the notes with you.
'@
$zip = Join-Path $dist 'JigudasStickies-Portable.zip'
try {
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path (Join-Path $portable '*') -DestinationPath $zip -CompressionLevel Optimal
    Write-Host ("Built {0} ({1:N0} bytes)" -f $zip, (Get-Item $zip).Length)
} catch {
    Write-Host "Portable zip was not created: $($_.Exception.Message)"
}

Write-Host "OK"
