# K-Loud

**K-Loud** is a 4-channel Bluetooth volume mixer for Windows and macOS. Each
channel has a rotary encoder and a 0.91" OLED display showing the name of the
controlled application and a bar with the current volume. A desktop app (tray /
menu bar icon, automatic startup) decides what each knob controls: master
volume, the active foreground application, one or more specific applications,
the microphone or the system sounds.

![K-Loud in its 3D-printed enclosure](images/scocca/01_assemblato.png){ data-gallery="home" }

- Runs on battery (1S LiPo) and while charging over USB-C
- Energy saver: dims and turns off the displays, deep sleep with wake-up from the encoders
- Short press = mute, long press = play/pause or track change (configurable)
- Per-encoder sensitivity with acceleration, configuration saved and applied from the Settings page
- English or Italian: in the app (language selector) and on the displays (chosen when installing the firmware)

## Hardware variants

| Variant | Microcontroller | Bluetooth | Build |
|---|---|---|---|
| **PCB** | Arduino Nano | HC-05 (classic, COM port) | [Printed circuit board](assembly/pcb.md) with JST connectors for encoders and displays |
| **Hand-wired Nano** | Arduino Nano | HC-05 (classic, COM port) | [Breadboard or perfboard](assembly/nano.md) |
| **ESP32-C3** | ESP32-C3 SuperMini | Built-in Bluetooth LE | [Perfboard](assembly/esp32c3.md), with an MCP23017 expander |

All three variants use the same messages and the same desktop app; only the
Bluetooth transport changes, and you pick it in the app settings.

<div class="grid" markdown>

![3D render of PCB v0.3.0](images/pcb/render-3d.jpg){ data-gallery="home" }

![Exploded view of the enclosure with PCB and battery](images/scocca/03_esploso.png){ data-gallery="home" }

</div>

## The app

The desktop app assigns applications to the knobs with drag and drop and shows
a preview of what will appear on the displays. All the details are in the
[app manual](app.md).

![Encoders page of the K-Loud app](images/app/en/encoders.png){ data-gallery="home" }

## Manuals

<div class="grid cards" markdown>

- :material-screwdriver: **[Assembly manual](assembly/index.md)**

    Parts, soldering, wiring and testing of each variant.

- :material-knob: **[Device manual](device.md)**

    Knobs, displays, battery, power saving.

- :material-monitor: **[App manual](app.md)**

    Installation, Bluetooth connection, assigning apps to the encoders, language.

- :material-chip: **[Firmware technical documentation](technical/firmware.md)**

    Building, display language, code structure, state machine, [protocol](technical/protocol.md).

- :material-code-braces: **[App technical documentation](technical/app.md)**

    Build, architecture, transports, configuration, localization, tests.

</div>

## Quick start (Nano / PCB variant)

1. Build the device following the [assembly manual](assembly/index.md) and configure the HC-05.
2. Upload `firmware/K-Loud/K-Loud.ino` to the Nano (see [firmware](technical/firmware.md#arduino-nano)); the displays are in English unless you [choose Italian](technical/firmware.md#display-language).
3. Pair "K-Loud" in Windows (*Settings → Bluetooth*), PIN `1234`.
4. Start the `K-Loud.exe` app (see [build](technical/app.md#build)).
5. On the **Encoders** page choose what each knob controls, then **Save**.

The ESP32-C3 variant doesn't need pairing: just pick the **Bluetooth LE**
transport in the app (see [first connection](app.md#esp32-c3-variant-bluetooth-le)).

## Authors

- **Aleks Attanasio** — [@AleksAttanasio](https://github.com/AleksAttanasio)

Sources, firmware and KiCad project: [github.com/AleksAttanasio/K-Loud](https://github.com/AleksAttanasio/K-Loud).
