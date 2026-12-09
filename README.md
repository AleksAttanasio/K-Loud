# K-Loud

**K-Loud** è un mixer di volume Bluetooth a 4 canali per Windows. Ogni canale ha
un encoder rotativo e un display OLED che mostra il nome dell'applicazione
controllata e il suo volume. Un'app per Windows (icona nella tray, avvio
automatico) decide cosa controlla ogni manopola: volume generale, applicazione
in primo piano, una o più app specifiche, microfono o suoni di sistema.
Funziona a batteria (LiPo, ricaricabile via USB-C) ed esiste in due varianti:
**Arduino Nano + HC-05** (anche su circuito stampato) ed **ESP32-C3 SuperMini**
con Bluetooth LE integrato.

📖 **Documentazione completa:** <https://aleksattanasio.github.io/K-Loud/>
(assemblaggio, uso del dispositivo, uso dell'app, documentazione tecnica di
firmware e applicazione).

## Struttura del repository

| Cartella | Contenuto |
|---|---|
| [`desktop/`](desktop) | App Windows (C# / WPF, .NET 10) e test |
| [`firmware/K-Loud/`](firmware/K-Loud) | Firmware per Arduino Nano + HC-05 |
| [`firmware/K-Loud-ESP32C3/`](firmware/K-Loud-ESP32C3) | Firmware per ESP32-C3 SuperMini (BLE) |
| [`firmware/tools/hc05_setup/`](firmware/tools/hc05_setup) | Sketch per configurare l'HC-05 con i comandi AT |
| [`hardware/pcb/`](hardware/pcb) | Progetto KiCad (schema e PCB) della variante Nano |
| [`docs/`](docs) | Sorgenti del sito di documentazione (MkDocs) |

## Come buildarlo

### App desktop (Windows)

Requisito: [.NET SDK 10](https://dotnet.microsoft.com/download), Windows 10 2004 o successivo.

```bash
dotnet build desktop/KLoud.sln
dotnet test desktop/KLoud.sln
```

Eseguibile singolo, senza bisogno del runtime .NET installato
(il risultato è `publish/K-Loud.exe`):

```bash
dotnet publish desktop/src/KLoud.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

### Firmware Arduino Nano + HC-05

Con [arduino-cli](https://arduino.github.io/arduino-cli/) (oppure dall'Arduino IDE,
scheda *Arduino Nano*, librerie **U8g2** e **AltSoftSerial**):

```bash
arduino-cli core install arduino:avr
arduino-cli lib install U8g2 AltSoftSerial
arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
arduino-cli upload  --fqbn arduino:avr:nano -p COM4 firmware/K-Loud
```

Con i cloni che usano il bootloader vecchio usa `--fqbn arduino:avr:nano:cpu=atmega328old`.

### Firmware ESP32-C3 SuperMini

Core **esp32** di Espressif 3.x e libreria **U8g2**:

```bash
arduino-cli core install esp32:esp32 --additional-urls https://espressif.github.io/arduino-esp32/package_esp32_index.json
arduino-cli lib install U8g2
arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
arduino-cli upload  --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc -p COM5 firmware/K-Loud-ESP32C3
```

### Circuito stampato

Apri `hardware/pcb/K-Loud.kicad_pro` con [KiCad](https://www.kicad.org/)
(versione 10 o successiva: i file sono salvati con KiCad 10) per schema, sbroglio e generazione dei Gerber.

### Documentazione

```bash
pip install -r docs/requirements.txt
mkdocs serve
```

Il sito viene pubblicato automaticamente sul branch `gh-pages` a ogni push su
`develop` che modifica `docs/` o `mkdocs.yml`.

## Autori

- **Aleks Attanasio** — [@AleksAttanasio](https://github.com/AleksAttanasio)
