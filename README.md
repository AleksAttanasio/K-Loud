# K-Loud

🇬🇧 **English** · 🇮🇹 [Italiano](README.it.md)

[![Documentation](https://img.shields.io/badge/docs-documentation-ff6b00?style=for-the-badge&logo=materialformkdocs&logoColor=white)](https://aleksattanasio.github.io/K-Loud/)
[![Download the app](https://img.shields.io/github/v/release/AleksAttanasio/K-Loud?filter=app-v*&style=for-the-badge&label=app%20windows%20%7C%20macos&color=1f1f1f&logoColor=white)](https://github.com/AleksAttanasio/K-Loud/releases/latest)
[![App build and release](https://img.shields.io/github/actions/workflow/status/AleksAttanasio/K-Loud/release-app.yml?style=for-the-badge&label=build%20app&logo=githubactions&logoColor=white)](https://github.com/AleksAttanasio/K-Loud/actions/workflows/release-app.yml)

A 4-channel Bluetooth volume mixer for Windows and macOS. Each channel has a knob and an OLED display showing the
controlled application and its volume; a tray (or menu bar) app decides what each knob controls: master volume,
the foreground application, one or more specific apps, the microphone or system sounds.
It runs on battery, charges over USB-C and is built from a printed circuit board and a 3D-printed enclosure.

![K-Loud — the device in its enclosure](docs/images/scocca/01_assemblato.png)

**📖 Full documentation: <https://aleksattanasio.github.io/K-Loud/>** (also [in Italian](https://aleksattanasio.github.io/K-Loud/it/))

## Features

- **4 channels** — rotary encoder and 0.91" OLED display per channel, adjustable sensitivity and acceleration.
- **Controls** — short press to mute, long press for play/pause or next/previous track.
- **Battery** — 1S LiPo with USB-C charging, display dimming and power-off, deep sleep with wake-up from the knobs.
- **Bluetooth** — classic with an HC-05 (COM port) or Bluetooth LE with an ESP32-C3, no pairing needed.
- **Windows and macOS app** — in the tray or menu bar, autostart, drag & drop assignment of apps to the knobs and a
  live preview of the displays. English and Italian, selectable inside the app.
- **Open hardware** — KiCad PCB, parametric FreeCAD enclosure with ready-to-print STLs, Arduino firmware in English
  or Italian.

## Previews

| | |
|---|---|
| ![Top view](docs/images/scocca/02_dall_alto.png) | ![Exploded view](docs/images/scocca/03_esploso.png) |
| **Device** — top view | **Device** — exploded view |
| ![App, Encoders page](docs/images/app/en/encoders.png) | ![App, Settings page](docs/images/app/en/settings.png) |
| **App** — encoders and the pool of apps playing audio | **App** — settings |
| ![3D render of the PCB](docs/images/pcb/render-3d.jpg) | ![PCB top view](docs/images/pcb/render-top.jpg) |
| **PCB v0.3.0** — 3D render | **PCB v0.3.0** — top view |
| ![Base with PCB and battery](docs/images/scocca/05_base.png) | ![Inside the shell](docs/images/scocca/04_guscio_interno.png) |
| **Enclosure** — base with PCB and battery | **Enclosure** — inside the shell |
| ![Schematic](docs/images/pcb/schema.svg) | ![PCB connectors](docs/images/pcb/connettori.svg) |
| **Schematic** — Nano + HC-05 variant | **PCB** — connectors to encoders, displays and battery |
| ![Soldering order](docs/images/pcb/panoramica.svg) | ![Breadboard wiring](docs/images/layout-breadboard.svg) |
| **Assembly** — PCB soldering order | **Assembly** — Nano variant on a breadboard |

## Variants

| Variant | Microcontroller | Bluetooth | Build |
|---|---|---|---|
| **PCB** | Arduino Nano | HC-05 (classic, COM port) | [Printed circuit board](https://aleksattanasio.github.io/K-Loud/assembly/pcb/) with JST connectors |
| **Hand-wired Nano** | Arduino Nano | HC-05 (classic, COM port) | [Breadboard or perfboard](https://aleksattanasio.github.io/K-Loud/assembly/nano/) |
| **ESP32-C3** | ESP32-C3 SuperMini | Built-in Bluetooth LE | [Perfboard](https://aleksattanasio.github.io/K-Loud/assembly/esp32c3/), with an MCP23017 expander |

All variants use the same [protocol](https://aleksattanasio.github.io/K-Loud/technical/protocol/) and the same
app; only the Bluetooth transport changes, chosen in the settings.

## Quick start

1. Build the device following the [assembly manual](https://aleksattanasio.github.io/K-Loud/assembly/)
   and print the [enclosure](https://aleksattanasio.github.io/K-Loud/assembly/enclosure/) (`hardware/enclosure/stl/`).
2. Install the firmware with the **firmware installer** from the
   [latest release](https://github.com/AleksAttanasio/K-Loud/releases/latest) (`K-Loud-Firmware-…` for Windows or
   macOS), or from the **Firmware** tab of the app: choose the board (Nano or ESP32-C3) and the display language,
   unplug and plug the K-Loud back in when asked, and the installer finds the port, writes the firmware and tests the
   components. No Arduino IDE needed; to build it yourself see [Development](#development).
3. Nano variant: pair **K-Loud** from the Bluetooth settings of Windows or macOS (PIN `1234`).
   ESP32-C3 variant: no pairing, choose **Bluetooth LE** in the app.
4. Download the app from the [latest release](https://github.com/AleksAttanasio/K-Loud/releases/latest): on Windows
   10 2004 or later `K-Loud-…-setup.exe` (app + firmware installer), `K-Loud-…-app-setup.exe` (app only) or the
   portable `K-Loud-…-win-x64.exe`; on macOS 14.2+ the `.pkg` (app + firmware installer) or the `.dmg` (`osx-arm64`
   for Apple Silicon, `osx-x64` for Intel; see the [manual](https://aleksattanasio.github.io/K-Loud/app/) for the
   first launch).
5. On the **Encoders** page drag the apps onto the knobs and press **Save**.

The app starts in English: to switch to Italian open **Settings → Language**, choose **Italiano** and press **Save**.

## Documentation

| | |
|---|---|
| [Assembly](https://aleksattanasio.github.io/K-Loud/assembly/) | components, PCB soldering, wiring of the variants, 3D-printed enclosure, testing |
| [Device](https://aleksattanasio.github.io/K-Loud/device/) | knobs, displays, battery, energy saving |
| [How it works](https://aleksattanasio.github.io/K-Loud/how-it-works/) | the circuit explained block by block, with interactive diagrams |
| [App](https://aleksattanasio.github.io/K-Loud/app/) | installation, Bluetooth connection, encoders, settings, language, tray |
| [Technical](https://aleksattanasio.github.io/K-Loud/technical/firmware/) | firmware, [protocol](https://aleksattanasio.github.io/K-Loud/technical/protocol/), [app architecture](https://aleksattanasio.github.io/K-Loud/technical/app/) |

The site sources are in [`docs/`](docs/) (MkDocs Material with
[mkdocs-static-i18n](https://github.com/ultrabug/mkdocs-static-i18n)): `page.md` is the English page,
`page.it.md` the Italian one, published under `/it/`. To view it locally (http://127.0.0.1:8000):

```bash
pip install -r docs/requirements.txt
mkdocs serve
```

## Development

| Folder | Content |
|---|---|
| [`desktop/`](desktop) | Windows (C# / WPF) and macOS (C# / Avalonia + Swift) app, .NET 10, and tests |
| [`firmware/K-Loud/`](firmware/K-Loud) | Arduino Nano + HC-05 firmware |
| [`firmware/K-Loud-ESP32C3/`](firmware/K-Loud-ESP32C3) | ESP32-C3 SuperMini (BLE) firmware |
| [`firmware/tools/hc05_setup/`](firmware/tools/hc05_setup) | HC-05 configuration with AT commands |
| [`hardware/pcb/`](hardware/pcb) | KiCad 10 project (schematic and PCB) |
| [`hardware/enclosure/`](hardware/enclosure) | Enclosure: parametric FreeCAD script, STEP and STL |

Firmware with [arduino-cli](https://arduino.github.io/arduino-cli/):

```bash
# Arduino Nano + HC-05 (U8g2 and AltSoftSerial libraries)
arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
# ESP32-C3 SuperMini (esp32 core 3.x, U8g2 library)
arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
```

The display texts are in English by default. For the Italian firmware add
`--build-property "compiler.cpp.extra_flags=-DKLOUD_LANG=2"` to `arduino-cli compile`, or, in the Arduino IDE,
change `KLOUD_LANG` in `config.h` from `KLOUD_LANG_EN` to `KLOUD_LANG_IT`.

Details on flashing and testing the firmware in the
[technical documentation](https://aleksattanasio.github.io/K-Loud/technical/firmware/).

## Building the app

Official builds are produced by the [`release-app.yml`](.github/workflows/release-app.yml) pipeline: it runs when an
`app-vX.Y.Z` tag is pushed (or manually from *Actions → Release app → Run workflow*), runs the tests and publishes
three files in the [release](https://github.com/AleksAttanasio/K-Loud/releases/latest):

| System | Runner | File |
|---|---|---|
| Windows 10 2004+ / 11 | `windows-latest` | `K-Loud-X.Y.Z-win-x64.exe` (single executable, no installation) |
| macOS 14.2+, Apple Silicon | `macos-15` | `K-Loud-X.Y.Z-osx-arm64.dmg` |
| macOS 14.2+, Intel | `macos-15` (cross-compiled) | `K-Loud-X.Y.Z-osx-x64.dmg` |

```bash
git tag app-v1.1.0
git push origin app-v1.1.0
```

Only the latest release keeps its binaries; for an earlier version build from source as below.
The `.dmg` files are ad-hoc signed and not notarized: for the first launch see the
[manual](https://aleksattanasio.github.io/K-Loud/app/#macos).

### Windows

Requirements: Windows 10 2004 or later and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test desktop/KLoud.sln
dotnet run --project desktop/src/KLoud.App
```

Single executable, like the release one (output in `publish/K-Loud.exe`):

```bash
dotnet publish desktop/src/KLoud.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

### macOS

Requirements: macOS 14.2 or later, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Xcode 16 (or the
Command Line Tools, `xcode-select --install`) for the Swift library.

```bash
dotnet test desktop/tests/KLoud.Core.Tests -f net10.0
desktop/packaging/macos/build-macos.sh osx-arm64 1.1.0
```

The script builds the native Swift library, publishes the Avalonia app, assembles `K-Loud.app`, signs it ad-hoc and
creates `dist/K-Loud-1.1.0-osx-arm64.dmg` (the bundle stays in `desktop/artifacts/macos-osx-arm64/K-Loud.app`). For
Intel Macs use `osx-x64`: it works from an Apple Silicon Mac too. On macOS `dotnet build desktop/KLoud.sln` also
builds the WPF project, which only runs on Windows.

Code structure, Swift library and pipeline in the
[app technical documentation](https://aleksattanasio.github.io/K-Loud/technical/app/).

## Authors

- **Aleks Attanasio** — [@AleksAttanasio](https://github.com/AleksAttanasio)
