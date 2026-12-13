# Compila gli installer Windows di K-Loud in dist\:
#   K-Loud-<v>-win-x64.exe            app portabile (come le release precedenti)
#   K-Loud-Firmware-<v>-win-x64.exe   installer del firmware (si lancia e basta)
#   K-Loud-<v>-app-setup.exe          installer dell'app (Inno Setup)
#   K-Loud-<v>-setup.exe              installer combinato: app + firmware
#
#   desktop\packaging\windows\build-windows.ps1 -Version 1.2.0
#   desktop\packaging\windows\build-windows.ps1 -Version 1.2.0 -AppOnly   (solo app portabile e installer dell'app)
#
# Requisiti: .NET 10 SDK, Inno Setup 6 (ISCC.exe), i firmware in desktop\src\KLoud.Flasher\Firmware
# (firmware\build-firmware.ps1) ed esptool in desktop\src\KLoud.Flasher\Tools\win
# (desktop\packaging\fetch-esptool.sh win).
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Iscc,
    [switch]$AppOnly
)
$ErrorActionPreference = 'Stop'

$Here = $PSScriptRoot
$Desktop = Resolve-Path (Join-Path $Here '..\..')
$Repo = Resolve-Path (Join-Path $Desktop '..')
$Work = Join-Path $Desktop 'artifacts\windows'
$Publish = Join-Path $Work 'publish'
$Dist = Join-Path $Repo 'dist'

$Flasher = Join-Path $Desktop 'src\KLoud.Flasher'
if (-not (Test-Path (Join-Path $Flasher 'Firmware\firmware.json'))) {
    throw "Firmware mancanti: esegui prima firmware\build-firmware.ps1"
}
if (-not (Test-Path (Join-Path $Flasher 'Tools\win\esptool.exe'))) {
    throw "esptool mancante: esegui prima desktop\packaging\fetch-esptool.sh win"
}

if (-not $Iscc) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { $Iscc = $cmd.Source }
    else {
        $Iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
            Where-Object { Test-Path $_ } | Select-Object -First 1
    }
    if (-not $Iscc) { throw "ISCC.exe non trovato: installa Inno Setup 6 (choco install innosetup)" }
}

Remove-Item -Recurse -Force $Work -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $Publish, $Dist | Out-Null

function Invoke-Publish([string]$Project) {
    & dotnet publish $Project -c Release -r win-x64 --self-contained `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
        -p:DebugType=none -p:Version=$Version -o $Publish
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish $Project non riuscito" }
}

Write-Host '==> App'
Invoke-Publish (Join-Path $Desktop 'src\KLoud.App')
Copy-Item (Join-Path $Publish 'K-Loud.exe') (Join-Path $Dist "K-Loud-$Version-win-x64.exe") -Force
if (-not $AppOnly) {
    Write-Host '==> Installer del firmware'
    Invoke-Publish $Flasher
    Copy-Item (Join-Path $Publish 'K-Loud-Firmware.exe') (Join-Path $Dist "K-Loud-Firmware-$Version-win-x64.exe") -Force
}

$Iss = Join-Path $Here 'k-loud.iss'
Write-Host '==> Installer dell''app'
& $Iscc /Q "/DAppVersion=$Version" "/DSourceDir=$Publish" "/DOutputDir=$Dist" $Iss
if ($LASTEXITCODE -ne 0) { throw 'ISCC (app) non riuscito' }
if (-not $AppOnly) {
    Write-Host '==> Installer combinato'
    & $Iscc /Q "/DAppVersion=$Version" "/DSourceDir=$Publish" "/DOutputDir=$Dist" /DWithFirmware $Iss
    if ($LASTEXITCODE -ne 0) { throw 'ISCC (combinato) non riuscito' }
}

Get-ChildItem $Dist -Filter "K-Loud*$Version*" | Format-Table Name, Length
