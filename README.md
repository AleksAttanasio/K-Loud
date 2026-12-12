# K-Loud

[![Documentazione](https://img.shields.io/badge/docs-documentazione-ff6b00?style=for-the-badge&logo=materialformkdocs&logoColor=white)](https://aleksattanasio.github.io/K-Loud/)
[![Scarica l'app](https://img.shields.io/github/v/release/AleksAttanasio/K-Loud?filter=app-v*&style=for-the-badge&label=app%20windows%20%7C%20macos&color=1f1f1f&logoColor=white)](https://github.com/AleksAttanasio/K-Loud/releases/latest)

Un mixer di volume Bluetooth a 4 canali per Windows e macOS. Ogni canale ha una manopola e un display OLED che mostra
l'applicazione controllata e il suo volume; un'app nella tray (o nella barra dei menu) decide cosa controlla ogni manopola: volume
generale, applicazione in primo piano, una o più app specifiche, microfono o suoni di sistema.
Funziona a batteria, si ricarica via USB-C e si costruisce con un circuito stampato e una scocca stampata in 3D.

![K-Loud — il dispositivo nella sua scocca](docs/images/scocca/01_assemblato.png)

**📖 Documentazione completa: <https://aleksattanasio.github.io/K-Loud/>**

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
| **PCB** | Arduino Nano | HC-05 (classico, porta COM) | [Circuito stampato](https://aleksattanasio.github.io/K-Loud/assemblaggio/pcb/) con connettori JST |
| **Nano cablato** | Arduino Nano | HC-05 (classico, porta COM) | [Breadboard o millefori](https://aleksattanasio.github.io/K-Loud/assemblaggio/nano/) |
| **ESP32-C3** | ESP32-C3 SuperMini | Bluetooth LE integrato | [Millefori](https://aleksattanasio.github.io/K-Loud/assemblaggio/esp32c3/), con expander MCP23017 |

Tutte le varianti usano lo stesso [protocollo](https://aleksattanasio.github.io/K-Loud/tecnica/protocollo/) e la
stessa app; cambia solo il trasporto Bluetooth, scelto nelle impostazioni.

## Avvio rapido

1. Monta il dispositivo seguendo il [manuale di assemblaggio](https://aleksattanasio.github.io/K-Loud/assemblaggio/)
   e stampa la [scocca](https://aleksattanasio.github.io/K-Loud/assemblaggio/scocca/) (`hardware/enclosure/stl/`).
2. Carica il firmware: `firmware/K-Loud` per il Nano, `firmware/K-Loud-ESP32C3` per l'ESP32-C3.
3. Variante Nano: associa **K-Loud** dalle impostazioni Bluetooth di Windows o macOS (PIN `1234`).
   Variante ESP32-C3: nessuna associazione, scegli **Bluetooth LE** nell'app.
4. Scarica l'app dall'[ultima release](https://github.com/AleksAttanasio/K-Loud/releases/latest): `K-Loud-…-win-x64.exe`
   per Windows 10 2004 o successivo (nessuna installazione), oppure il `.dmg` per macOS 14.2+ (`osx-arm64` per Apple
   Silicon, `osx-x64` per Intel; vedi il [manuale](https://aleksattanasio.github.io/K-Loud/app/) per il primo avvio).
5. Nella pagina **Encoder** trascina le app sulle manopole e premi **Salva**.

## Documentazione

| | |
|---|---|
| [Assemblaggio](https://aleksattanasio.github.io/K-Loud/assemblaggio/) | componenti, saldatura della PCB, cablaggio delle varianti, scocca stampata in 3D, collaudo |
| [Dispositivo](https://aleksattanasio.github.io/K-Loud/dispositivo/) | manopole, display, batteria, risparmio energetico |
| [Come funziona](https://aleksattanasio.github.io/K-Loud/circuito/) | il circuito spiegato blocco per blocco, con schemi interattivi |
| [Applicazione](https://aleksattanasio.github.io/K-Loud/app/) | installazione, collegamento Bluetooth, encoder, impostazioni, tray |
| [Tecnica](https://aleksattanasio.github.io/K-Loud/tecnica/firmware/) | firmware, [protocollo](https://aleksattanasio.github.io/K-Loud/tecnica/protocollo/), [architettura dell'app](https://aleksattanasio.github.io/K-Loud/tecnica/app/) |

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

App desktop ([.NET SDK 10](https://dotnet.microsoft.com/download)):

```bash
dotnet build desktop/KLoud.sln
dotnet test desktop/KLoud.sln
dotnet publish desktop/src/KLoud.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

Firmware con [arduino-cli](https://arduino.github.io/arduino-cli/):

```bash
# Arduino Nano + HC-05 (librerie U8g2 e AltSoftSerial)
arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
# ESP32-C3 SuperMini (core esp32 3.x, libreria U8g2)
arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
```

Un tag `app-vX.Y.Z` pubblica l'eseguibile in una release GitHub. Dettagli su build, flash e test nella
[documentazione tecnica](https://aleksattanasio.github.io/K-Loud/tecnica/firmware/).

## Autori

- **Aleks Attanasio** — [@AleksAttanasio](https://github.com/AleksAttanasio)
