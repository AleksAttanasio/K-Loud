# K-Loud

🇬🇧 [English](README.md) · 🇮🇹 **Italiano**

[![Documentazione](https://img.shields.io/badge/docs-documentazione-ff6b00?style=for-the-badge&logo=materialformkdocs&logoColor=white)](https://aleksattanasio.github.io/K-Loud/it/)
[![Scarica l'app](https://img.shields.io/github/v/release/AleksAttanasio/K-Loud?filter=app-v*&style=for-the-badge&label=app%20windows%20%7C%20macos&color=1f1f1f&logoColor=white)](https://github.com/AleksAttanasio/K-Loud/releases/latest)
[![Build e release dell'app](https://img.shields.io/github/actions/workflow/status/AleksAttanasio/K-Loud/release-app.yml?style=for-the-badge&label=build%20app&logo=githubactions&logoColor=white)](https://github.com/AleksAttanasio/K-Loud/actions/workflows/release-app.yml)

Un mixer di volume Bluetooth a 4 canali per Windows e macOS. Ogni canale ha una manopola e un display OLED che mostra
l'applicazione controllata e il suo volume; un'app nella tray (o nella barra dei menu) decide cosa controlla ogni manopola: volume
generale, applicazione in primo piano, una o più app specifiche, microfono o suoni di sistema.
Funziona a batteria, si ricarica via USB-C e si costruisce con un circuito stampato e una scocca stampata in 3D.

![K-Loud — il dispositivo nella sua scocca](docs/images/scocca/01_assemblato.png)

**📖 Documentazione completa: <https://aleksattanasio.github.io/K-Loud/it/>**

## Caratteristiche

- **4 canali** — encoder rotativo e display OLED 0,91" per canale, sensibilità e accelerazione regolabili.
- **Comandi** — pressione breve per il mute, pressione lunga per play/pausa o cambio traccia.
- **Batteria** — LiPo 1S con ricarica USB-C, attenuazione e spegnimento dei display, deep sleep con risveglio
  dalle manopole.
- **Bluetooth** — classico con HC-05 (porta COM) oppure Bluetooth LE con ESP32-C3, senza associazione.
- **App per Windows e macOS** — nella tray o nella barra dei menu, avvio automatico, assegnazione delle app alle manopole con drag & drop e
  anteprima dei display in tempo reale.
- **Hardware aperto** — PCB in KiCad, scocca parametrica in FreeCAD con STL pronti da stampare, firmware Arduino.

## Anteprime

| | |
|---|---|
| ![Vista dall'alto](docs/images/scocca/02_dall_alto.png) | ![Vista esplosa](docs/images/scocca/03_esploso.png) |
| **Dispositivo** — vista dall'alto | **Dispositivo** — vista esplosa |
| ![App, pagina Encoder](docs/images/app/encoder.png) | ![App, pagina Impostazioni](docs/images/app/impostazioni.png) |
| **App** — encoder e pool delle app con audio | **App** — impostazioni |
| ![Render 3D della PCB](docs/images/pcb/render-3d.jpg) | ![PCB vista dall'alto](docs/images/pcb/render-top.jpg) |
| **PCB v0.3.0** — render 3D | **PCB v0.3.0** — vista dall'alto |
| ![Base con PCB e batteria](docs/images/scocca/05_base.png) | ![Interno del guscio](docs/images/scocca/04_guscio_interno.png) |
| **Scocca** — base con PCB e batteria | **Scocca** — interno del guscio |
| ![Schema elettrico](docs/images/pcb/schema.svg) | ![Connettori della PCB](docs/images/pcb/connettori.svg) |
| **Schema elettrico** — variante Nano + HC-05 | **PCB** — connettori verso encoder, display e batteria |
| ![Ordine di saldatura](docs/images/pcb/panoramica.svg) | ![Cablaggio su breadboard](docs/images/layout-breadboard.svg) |
| **Assemblaggio** — ordine di saldatura della PCB | **Assemblaggio** — variante Nano su breadboard |

## Varianti

| Variante | Microcontrollore | Bluetooth | Montaggio |
|---|---|---|---|
| **PCB** | Arduino Nano | HC-05 (classico, porta COM) | [Circuito stampato](https://aleksattanasio.github.io/K-Loud/it/assembly/pcb/) con connettori JST |
| **Nano cablato** | Arduino Nano | HC-05 (classico, porta COM) | [Breadboard o millefori](https://aleksattanasio.github.io/K-Loud/it/assembly/nano/) |
| **ESP32-C3** | ESP32-C3 SuperMini | Bluetooth LE integrato | [Millefori](https://aleksattanasio.github.io/K-Loud/it/assembly/esp32c3/), con expander MCP23017 |

Tutte le varianti usano lo stesso [protocollo](https://aleksattanasio.github.io/K-Loud/it/technical/protocol/) e la
stessa app; cambia solo il trasporto Bluetooth, scelto nelle impostazioni.

## Avvio rapido

1. Monta il dispositivo seguendo il [manuale di assemblaggio](https://aleksattanasio.github.io/K-Loud/it/assembly/)
   e stampa la [scocca](https://aleksattanasio.github.io/K-Loud/it/assembly/enclosure/) (`hardware/enclosure/stl/`).
2. Installa il firmware con l'**installer del firmware** dell'[ultima
   release](https://github.com/AleksAttanasio/K-Loud/releases/latest) (`K-Loud-Firmware-…` per Windows o macOS),
   oppure dalla scheda **Firmware** dell'app: scegli la scheda (Nano o ESP32-C3) e la lingua dei display, scollega e
   ricollega il K-Loud quando richiesto, e l'installer trova la porta, scrive il firmware e prova i componenti. Non
   serve l'Arduino IDE; per compilarlo da te vedi [Sviluppo](#sviluppo).
3. Variante Nano: associa **K-Loud** dalle impostazioni Bluetooth di Windows o macOS (PIN `1234`).
   Variante ESP32-C3: nessuna associazione, scegli **Bluetooth LE** nell'app.
4. Scarica l'app dall'[ultima release](https://github.com/AleksAttanasio/K-Loud/releases/latest): su Windows 10 2004
   o successivo `K-Loud-…-setup.exe` (app + installer del firmware), `K-Loud-…-app-setup.exe` (solo app) oppure il
   portabile `K-Loud-…-win-x64.exe`; su macOS 14.2+ il `.pkg` (app + installer del firmware) oppure il `.dmg`
   (`osx-arm64` per Apple Silicon, `osx-x64` per Intel; vedi il [manuale](https://aleksattanasio.github.io/K-Loud/it/app/)
   per il primo avvio).
5. Nella pagina **Encoder** trascina le app sulle manopole e premi **Salva**.

L'app parte in inglese: per passare all'italiano apri **Settings → Language**, scegli **Italiano** e premi
**Save**. Anche il firmware è in inglese di default; per i testi dei display in italiano vedi sotto.

## Documentazione

| | |
|---|---|
| [Assemblaggio](https://aleksattanasio.github.io/K-Loud/it/assembly/) | componenti, saldatura della PCB, cablaggio delle varianti, scocca stampata in 3D, collaudo |
| [Dispositivo](https://aleksattanasio.github.io/K-Loud/it/device/) | manopole, display, batteria, risparmio energetico |
| [Come funziona](https://aleksattanasio.github.io/K-Loud/it/how-it-works/) | il circuito spiegato blocco per blocco, con schemi interattivi |
| [Applicazione](https://aleksattanasio.github.io/K-Loud/it/app/) | installazione, collegamento Bluetooth, encoder, impostazioni, tray |
| [Tecnica](https://aleksattanasio.github.io/K-Loud/it/technical/firmware/) | firmware, [protocollo](https://aleksattanasio.github.io/K-Loud/it/technical/protocol/), [architettura dell'app](https://aleksattanasio.github.io/K-Loud/it/technical/app/) |

I sorgenti del sito sono in [`docs/`](docs/) (MkDocs Material). Per vederlo in locale (http://127.0.0.1:8000):

```bash
pip install -r docs/requirements.txt
mkdocs serve
```

## Sviluppo

| Cartella | Contenuto |
|---|---|
| [`desktop/`](desktop) | App Windows (C# / WPF) e macOS (C# / Avalonia + Swift), .NET 10, e test |
| [`firmware/K-Loud/`](firmware/K-Loud) | Firmware Arduino Nano + HC-05 |
| [`firmware/K-Loud-ESP32C3/`](firmware/K-Loud-ESP32C3) | Firmware ESP32-C3 SuperMini (BLE) |
| [`firmware/tools/hc05_setup/`](firmware/tools/hc05_setup) | Configurazione dell'HC-05 con i comandi AT |
| [`hardware/pcb/`](hardware/pcb) | Progetto KiCad 10 (schema e PCB) |
| [`hardware/enclosure/`](hardware/enclosure) | Scocca: script FreeCAD parametrico, STEP e STL |

Firmware con [arduino-cli](https://arduino.github.io/arduino-cli/):

```bash
# Arduino Nano + HC-05 (librerie U8g2 e AltSoftSerial)
arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
# ESP32-C3 SuperMini (core esp32 3.x, libreria U8g2)
arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
```

I testi dei display sono in inglese di default. Per il firmware in italiano aggiungi
`--build-property "compiler.cpp.extra_flags=-DKLOUD_LANG=2"` a `arduino-cli compile`, oppure, nell'Arduino IDE,
cambia `KLOUD_LANG` in `config.h` da `KLOUD_LANG_EN` a `KLOUD_LANG_IT`.

Dettagli su flash e test del firmware nella
[documentazione tecnica](https://aleksattanasio.github.io/K-Loud/it/technical/firmware/).

## Compilare l'app

Le build ufficiali le produce la pipeline [`release-app.yml`](.github/workflows/release-app.yml): parte al push
di un tag `app-vX.Y.Z` (o a mano da *Actions → Release app → Run workflow*), esegue i test e pubblica nella
[release](https://github.com/AleksAttanasio/K-Loud/releases/latest) tre file:

| Sistema | Runner | File |
|---|---|---|
| Windows 10 2004+ / 11 | `windows-latest` | `K-Loud-X.Y.Z-win-x64.exe` (eseguibile singolo, nessuna installazione) |
| macOS 14.2+, Apple Silicon | `macos-15` | `K-Loud-X.Y.Z-osx-arm64.dmg` |
| macOS 14.2+, Intel | `macos-15` (cross-compilato) | `K-Loud-X.Y.Z-osx-x64.dmg` |

```bash
git tag app-v1.1.0
git push origin app-v1.1.0
```

Solo l'ultima release conserva i binari; per una versione precedente si compila il sorgente come sotto.
I `.dmg` sono firmati ad-hoc e non notarizzati: al primo avvio vedi il
[manuale](https://aleksattanasio.github.io/K-Loud/it/app/#macos).

### Windows

Requisiti: Windows 10 2004 o successivo e il [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
dotnet test desktop/KLoud.sln
dotnet run --project desktop/src/KLoud.App
```

Eseguibile singolo, come quello delle release (risultato in `publish/K-Loud.exe`):

```bash
dotnet publish desktop/src/KLoud.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

### macOS

Requisiti: macOS 14.2 o successivo, [.NET SDK 10](https://dotnet.microsoft.com/download) e Xcode 16 (o i
Command Line Tools, `xcode-select --install`) per la libreria Swift.

```bash
dotnet test desktop/tests/KLoud.Core.Tests -f net10.0
desktop/packaging/macos/build-macos.sh osx-arm64 1.1.0
```

Lo script compila la libreria nativa Swift, pubblica l'app Avalonia, assembla `K-Loud.app`, la firma ad-hoc e crea
`dist/K-Loud-1.1.0-osx-arm64.dmg` (il bundle resta in `desktop/artifacts/macos-osx-arm64/K-Loud.app`). Per i Mac
Intel usa `osx-x64`: funziona anche da un Mac Apple Silicon. Su macOS `dotnet build desktop/KLoud.sln` compila
anche il progetto WPF, che però si esegue solo su Windows.

Struttura del codice, libreria Swift e pipeline nella
[documentazione tecnica dell'app](https://aleksattanasio.github.io/K-Loud/it/technical/app/).

## Autori

- **Aleks Attanasio** — [@AleksAttanasio](https://github.com/AleksAttanasio)
