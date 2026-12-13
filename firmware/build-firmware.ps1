# Compila i firmware per l'installer (versione Windows di build-firmware.sh).
#   firmware\build-firmware.ps1 [-Setup] [-Out <cartella>]
# Uscita (default desktop\src\KLoud.Flasher\Firmware): nano-en.hex, nano-it.hex, c3-en.bin, c3-it.bin
# e firmware.json. -Setup installa prima core e librerie alle versioni usate per le release.
param(
    [switch]$Setup,
    [string]$Out = (Join-Path $PSScriptRoot '..\desktop\src\KLoud.Flasher\Firmware')
)
$ErrorActionPreference = 'Stop'

$AvrCore = 'arduino:avr@1.8.8'
$Esp32Core = 'esp32:esp32@3.3.12'
$Esp32Url = 'https://espressif.github.io/arduino-esp32/package_esp32_index.json'
$Libs = @('U8g2@2.36.19', 'AltSoftSerial@1.4')

function Invoke-Cli {
    & arduino-cli @args
    if ($LASTEXITCODE -ne 0) { throw "arduino-cli $($args -join ' ') non riuscito ($LASTEXITCODE)" }
}

if ($Setup) {
    Invoke-Cli core update-index --additional-urls $Esp32Url
    Invoke-Cli core install $AvrCore
    Invoke-Cli core install $Esp32Core --additional-urls $Esp32Url
    Invoke-Cli lib install @Libs
}

New-Item -ItemType Directory -Force $Out | Out-Null
$Build = Join-Path ([IO.Path]::GetTempPath()) ("k-loud-fw-" + [guid]::NewGuid().ToString('N'))

function Get-FwVersion([string]$ConfigH) {
    $m = Select-String -Path $ConfigH -Pattern '^#define FW_VERSION "(.*)"'
    return $m.Matches[0].Groups[1].Value
}
$NanoVersion = Get-FwVersion (Join-Path $PSScriptRoot 'K-Loud\config.h')
$C3Version = Get-FwVersion (Join-Path $PSScriptRoot 'K-Loud-ESP32C3\config.h')

try {
    foreach ($lang in 'en', 'it') {
        $num = if ($lang -eq 'it') { 2 } else { 1 }
        $flags = "compiler.cpp.extra_flags=-DKLOUD_LANG=$num"

        Write-Host "==> Nano ($lang)"
        Invoke-Cli compile --fqbn arduino:avr:nano --build-property $flags --output-dir "$Build\nano-$lang" (Join-Path $PSScriptRoot 'K-Loud')
        Copy-Item "$Build\nano-$lang\K-Loud.ino.hex" (Join-Path $Out "nano-$lang.hex") -Force

        Write-Host "==> ESP32-C3 ($lang)"
        Invoke-Cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc --build-property $flags --output-dir "$Build\c3-$lang" (Join-Path $PSScriptRoot 'K-Loud-ESP32C3')
        # merged.bin arriva a 4 MB riempiti di 0xFF dopo l'app: si toglie il riempimento finale.
        $bytes = [IO.File]::ReadAllBytes("$Build\c3-$lang\K-Loud-ESP32C3.ino.merged.bin")
        $len = $bytes.Length
        while ($len -gt 0 -and $bytes[$len - 1] -eq 0xFF) { $len-- }
        $len = [Math]::Min($bytes.Length, [int]([Math]::Ceiling($len / 4) * 4))
        [IO.File]::WriteAllBytes((Join-Path $Out "c3-$lang.bin"), $bytes[0..($len - 1)])
    }
}
finally {
    Remove-Item -Recurse -Force $Build -ErrorAction SilentlyContinue
}

$manifest = [ordered]@{
    versions = [ordered]@{ nano = $NanoVersion; c3 = $C3Version }
    files    = [ordered]@{ 'nano-en' = 'nano-en.hex'; 'nano-it' = 'nano-it.hex'; 'c3-en' = 'c3-en.bin'; 'c3-it' = 'c3-it.bin' }
}
$manifest | ConvertTo-Json | Set-Content -Encoding utf8 (Join-Path $Out 'firmware.json')
Get-ChildItem $Out
