<div align="center">

<img src="docs/assets/logo.svg" alt="Logo K-Loud" width="72">

# K-Loud

**Mixer di volume Bluetooth a 4 canali per Windows**

Quattro manopole, quattro display OLED, un'app nella tray:
il volume di ogni applicazione sotto le dita.

[![Documentazione](https://img.shields.io/badge/docs-aleksattanasio.github.io%2FK--Loud-ff6b00?style=for-the-badge&logo=materialformkdocs&logoColor=white)](https://aleksattanasio.github.io/K-Loud/)
[![Scarica l'app](https://img.shields.io/github/v/release/AleksAttanasio/K-Loud?filter=app-v*&style=for-the-badge&label=scarica%20l%27app&color=ff6b00&logo=windows&logoColor=white)](https://github.com/AleksAttanasio/K-Loud/releases/latest)

[![Hardware](https://img.shields.io/github/v/tag/AleksAttanasio/K-Loud?filter=v*&label=hardware&color=1f1f1f)](https://github.com/AleksAttanasio/K-Loud/tags)
[![Docs](https://img.shields.io/github/actions/workflow/status/AleksAttanasio/K-Loud/docs.yml?branch=develop&label=docs)](https://github.com/AleksAttanasio/K-Loud/actions/workflows/docs.yml)
[![Release app](https://img.shields.io/github/actions/workflow/status/AleksAttanasio/K-Loud/release-app.yml?label=build%20app)](https://github.com/AleksAttanasio/K-Loud/actions/workflows/release-app.yml)
![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Arduino](https://img.shields.io/badge/Arduino-Nano-00979D?logo=arduino&logoColor=white)
![ESP32-C3](https://img.shields.io/badge/ESP32--C3-BLE-E7352C?logo=espressif&logoColor=white)
![KiCad 10](https://img.shields.io/badge/KiCad-10-314CB0?logo=kicad&logoColor=white)
![FreeCAD](https://img.shields.io/badge/FreeCAD-scocca%203D-729FCF?logo=freecad&logoColor=white)

<img src="docs/images/scocca/01_assemblato.png" alt="K-Loud assemblato nella scocca stampata in 3D" width="820">

[**Documentazione**](https://aleksattanasio.github.io/K-Loud/) ·
[Assemblaggio](https://aleksattanasio.github.io/K-Loud/assemblaggio/) ·
[Dispositivo](https://aleksattanasio.github.io/K-Loud/dispositivo/) ·
[Applicazione](https://aleksattanasio.github.io/K-Loud/app/) ·
[Documentazione tecnica](https://aleksattanasio.github.io/K-Loud/tecnica/firmware/)

</div>

---

## Il prodotto

Ogni canale ha un **encoder rotativo** e un **display OLED 0,91"** che mostra il
nome dell'applicazione controllata e il suo volume. L'app per Windows decide cosa
controlla ogni manopola: volume generale, applicazione in primo piano, una o più
app specifiche, microfono o suoni di sistema.

- 🎛️ **4 canali indipendenti**, con sensibilità e accelerazione regolabili per encoder
- 🔇 **Pressione breve = mute**, pressione lunga = play/pausa o cambio traccia
- 🔋 **A batteria** (LiPo 1S, ricarica via USB-C), con attenuazione dei display e deep sleep
- 📶 **Bluetooth**: classico (HC-05, porta COM) o Bluetooth LE (ESP32-C3), senza fili
- 🖥️ **App nella tray**, avvio automatico, assegnazione delle app con drag & drop

<table>
  <tr>
    <td width="50%"><img src="docs/images/scocca/02_dall_alto.png" alt="K-Loud visto dall'alto: quattro display e quattro manopole"></td>
    <td width="50%"><img src="docs/images/scocca/03_esploso.png" alt="Vista esplosa: guscio, base, PCB e batteria"></td>
  </tr>
  <tr>
    <td align="center"><sub>Quattro canali: display sopra, manopola sotto</sub></td>
    <td align="center"><sub>Vista esplosa: guscio, base con PCB e batteria</sub></td>
  </tr>
</table>

## L'applicazione

Un'unica app per Windows 10 2004+ e Windows 11, senza installazione: si scarica
l'eseguibile dall'[ultima release](https://github.com/AleksAttanasio/K-Loud/releases/latest)
e si avvia. Trascina un'app dal pool su un encoder e premi **Salva**: l'anteprima
mostra in tempo reale cosa comparirà sul display.

<p align="center">
  <img src="docs/images/app/encoder.png" alt="App K-Loud: pagina Encoder con le quattro manopole e il pool delle app con audio" width="820">
</p>

<p align="center">
  <img src="docs/images/app/impostazioni.png" alt="App K-Loud: pagina Impostazioni con connessione Bluetooth, avvio e risparmio energetico" width="820">
</p>

➡️ [Manuale dell'applicazione](https://aleksattanasio.github.io/K-Loud/app/)

## L'hardware

Il circuito stampato (KiCad 10) raccoglie Arduino Nano, modulo Bluetooth HC-05,
caricabatterie TP4056, step-up MT3608 e connettori JST per encoder e display.
La scocca, in due pezzi stampabili in 3D, è generata da uno script parametrico
per FreeCAD che verifica giochi e ingombri attorno alla PCB.

<table>
  <tr>
    <td width="50%"><img src="docs/images/pcb/render-3d.jpg" alt="Render 3D della PCB K-Loud v0.3.0"></td>
    <td width="50%"><img src="docs/images/pcb/render-top.jpg" alt="PCB K-Loud vista dall'alto con serigrafia"></td>
  </tr>
  <tr>
    <td align="center"><sub>PCB v0.3.0, render 3D</sub></td>
    <td align="center"><sub>PCB vista dall'alto</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/images/scocca/05_base.png" alt="Base della scocca con PCB e batteria"></td>
    <td width="50%"><img src="docs/images/scocca/04_guscio_interno.png" alt="Interno del guscio con encoder e display"></td>
  </tr>
  <tr>
    <td align="center"><sub>Base con PCB e batteria</sub></td>
    <td align="center"><sub>Interno del guscio</sub></td>
  </tr>
</table>

### Varianti

| Variante | Microcontrollore | Bluetooth | Montaggio |
|---|---|---|---|
| **PCB** | Arduino Nano | HC-05 (classico, porta COM) | [Circuito stampato](https://aleksattanasio.github.io/K-Loud/assemblaggio/pcb/) con connettori JST |
| **Nano cablato** | Arduino Nano | HC-05 (classico, porta COM) | [Breadboard o millefori](https://aleksattanasio.github.io/K-Loud/assemblaggio/nano/) |
| **ESP32-C3** | ESP32-C3 SuperMini | Bluetooth LE integrato | [Millefori](https://aleksattanasio.github.io/K-Loud/assemblaggio/esp32c3/), con expander MCP23017 |

Tutte le varianti usano lo stesso [protocollo](https://aleksattanasio.github.io/K-Loud/tecnica/protocollo/)
e la stessa app; cambia solo il trasporto Bluetooth, scelto nelle impostazioni.

## Documentazione

La documentazione completa è su **<https://aleksattanasio.github.io/K-Loud/>**.

| Manuale | Contenuto |
|---|---|
| 🛠️ [Assemblaggio](https://aleksattanasio.github.io/K-Loud/assemblaggio/) | Componenti, saldatura della [PCB](https://aleksattanasio.github.io/K-Loud/assemblaggio/pcb/), cablaggio, [scocca stampata in 3D](https://aleksattanasio.github.io/K-Loud/assemblaggio/scocca/), collaudo |
| 🎛️ [Dispositivo](https://aleksattanasio.github.io/K-Loud/dispositivo/) | Manopole, display, batteria, risparmio energetico |
| ⚡ [Come funziona](https://aleksattanasio.github.io/K-Loud/circuito/) | Il circuito spiegato blocco per blocco |
| 🖥️ [Applicazione](https://aleksattanasio.github.io/K-Loud/app/) | Installazione, collegamento Bluetooth, assegnazione delle app |
| 🔧 [Firmware](https://aleksattanasio.github.io/K-Loud/tecnica/firmware/) | Compilazione, struttura del codice, macchina a stati |
| 📡 [Protocollo](https://aleksattanasio.github.io/K-Loud/tecnica/protocollo/) | Messaggi fra dispositivo e app |
| 💻 [App (tecnica)](https://aleksattanasio.github.io/K-Loud/tecnica/app/) | Architettura, trasporti, configurazione, test |

## Avvio rapido

1. Monta il dispositivo seguendo il [manuale di assemblaggio](https://aleksattanasio.github.io/K-Loud/assemblaggio/).
2. Carica il firmware (`firmware/K-Loud` per il Nano, `firmware/K-Loud-ESP32C3` per l'ESP32-C3).
3. Variante Nano: associa **K-Loud** in *Impostazioni → Bluetooth* di Windows (PIN `1234`).
   Variante ESP32-C3: nessuna associazione, scegli **Bluetooth LE** nell'app.
4. Scarica e avvia `K-Loud.exe` dall'[ultima release](https://github.com/AleksAttanasio/K-Loud/releases/latest).
5. Nella pagina **Encoder** assegna le app alle manopole e premi **Salva**.

## Struttura del repository

| Cartella | Contenuto |
|---|---|
| [`desktop/`](desktop) | App Windows (C# / WPF, .NET 10) e test |
| [`firmware/K-Loud/`](firmware/K-Loud) | Firmware per Arduino Nano + HC-05 |
| [`firmware/K-Loud-ESP32C3/`](firmware/K-Loud-ESP32C3) | Firmware per ESP32-C3 SuperMini (BLE) |
| [`firmware/tools/hc05_setup/`](firmware/tools/hc05_setup) | Sketch per configurare l'HC-05 con i comandi AT |
| [`hardware/pcb/`](hardware/pcb) | Progetto KiCad (schema e PCB) della variante Nano |
| [`hardware/enclosure/`](hardware/enclosure) | Scocca: script FreeCAD parametrico, STEP e STL pronti da stampare |
| [`docs/`](docs) | Sorgenti del sito di documentazione (MkDocs Material) |

## Compilazione

<details>
<summary><b>App desktop (Windows)</b></summary>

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

Un tag `app-vX.Y.Z` pubblica automaticamente l'eseguibile in una release GitHub.
Dettagli nella [documentazione tecnica dell'app](https://aleksattanasio.github.io/K-Loud/tecnica/app/).

</details>

<details>
<summary><b>Firmware Arduino Nano + HC-05</b></summary>

Con [arduino-cli](https://arduino.github.io/arduino-cli/) (oppure dall'Arduino IDE,
scheda *Arduino Nano*, librerie **U8g2** e **AltSoftSerial**):

```bash
arduino-cli core install arduino:avr
arduino-cli lib install U8g2 AltSoftSerial
arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
arduino-cli upload  --fqbn arduino:avr:nano -p COM4 firmware/K-Loud
```

Con i cloni che usano il bootloader vecchio usa `--fqbn arduino:avr:nano:cpu=atmega328old`.

</details>

<details>
<summary><b>Firmware ESP32-C3 SuperMini</b></summary>

Core **esp32** di Espressif 3.x e libreria **U8g2**:

```bash
arduino-cli core install esp32:esp32 --additional-urls https://espressif.github.io/arduino-esp32/package_esp32_index.json
arduino-cli lib install U8g2
arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
arduino-cli upload  --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc -p COM5 firmware/K-Loud-ESP32C3
```

</details>

<details>
<summary><b>Circuito stampato e scocca</b></summary>

- **PCB**: apri `hardware/pcb/K-Loud.kicad_pro` con [KiCad](https://www.kicad.org/)
  10 o successivo per schema, sbroglio e generazione dei Gerber.
- **Scocca**: gli STL in `hardware/enclosure/stl/` sono pronti da stampare; per
  modificarla esegui `hardware/enclosure/kloud_enclosure.py` in
  [FreeCAD](https://www.freecad.org/). Vedi il [manuale della scocca](https://aleksattanasio.github.io/K-Loud/assemblaggio/scocca/).

</details>

<details>
<summary><b>Documentazione</b></summary>

```bash
pip install -r docs/requirements.txt
mkdocs serve
```

Il sito viene pubblicato automaticamente sul branch `gh-pages` a ogni push su
`develop` che modifica `docs/` o `mkdocs.yml`.

</details>

## Autori

- **Aleks Attanasio** — [@AleksAttanasio](https://github.com/AleksAttanasio)
