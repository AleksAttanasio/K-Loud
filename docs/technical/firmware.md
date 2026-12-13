# Firmware technical documentation

The firmware comes as two Arduino sketches with the same structure and the same
[protocol](protocol.md) messages:

| Sketch | Board | Bluetooth | Version |
|---|---|---|---|
| [`firmware/K-Loud/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/firmware/K-Loud) | Arduino Nano (ATmega328P, 5 V, 16 MHz): hand-wired and PCB variants | HC-05 on AltSoftSerial, 38400 baud | `1.1.0` |
| [`firmware/K-Loud-ESP32C3/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/firmware/K-Loud-ESP32C3) | ESP32-C3 SuperMini | Built-in BLE, Nordic UART | `1.1.0-c3` |
| [`firmware/tools/hc05_setup/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/firmware/tools/hc05_setup) | Arduino Nano | — | AT configuration of the HC-05 |

The version is in `FW_VERSION` (`config.h`) and is sent to the computer in the `HELLO` message.

## Firmware installer

The easiest way to put the firmware on the device, with no Arduino tools: the
**firmware installer** in the [release](https://github.com/AleksAttanasio/K-Loud/releases/latest)
(`K-Loud-Firmware-X.Y.Z-win-x64.exe`, `K-Loud-Firmware-X.Y.Z-osx-*.dmg`, or
included in the combined installers, see [installation](../app.md#installation)).
It contains both firmwares already compiled in English and Italian and:

1. asks for the board (Arduino Nano or ESP32-C3) and the display language;
2. asks to **unplug** the device, then to **plug it in**: it finds the new
   serial port by itself, comparing the list of ports before and after
   (Bluetooth ports are ignored). If no port appears it suggests what to check
   and lets you choose the port by hand;
3. writes the firmware: on the Nano through the bootloader (STK500 protocol, at
   115200 baud for Optiboot and 57600 for the old bootloader of many CH340
   clones), with page-by-page verification; on the ESP32-C3 with the bundled
   [esptool](https://github.com/espressif/esptool) (single image at 0x0);
4. **tests the components** through the [USB self-test](protocol.md#self-test-over-usb):
   firmware and language, multiplexer, the 4 displays, MCP23017 and BLE
   (ESP32-C3), HC-05 power and battery (Nano), then asks you to look at the
   displays and to turn and press each knob. You can skip the whole test or
   single checks, repeat it, or **ignore the errors and finish**.

**Abort** is available at every step (with confirmation): if you stop while
writing, the board stays without a working firmware until you run the installer
again; the bootloader is never touched. Exit codes: 0 completed, 1 error,
2 aborted.

## Common architecture

Both sketches are split into the same modules:

| File | Role |
|---|---|
| `config.h` | Pins, timings, battery thresholds, energy saver defaults, display language |
| `ui_strings.h` | Texts shown on the displays, in English or Italian |
| `encoders.*` | Interrupt-driven quadrature decoding (debouncing state table), buttons with short/long press |
| `displays.*` | 4 SSD1306 128×32 OLEDs through a TCA9548A with a single shared U8g2 object |
| `protocol.*` | Parser of the received lines, event sending, link detection |
| `settings.*` | Energy saver settings in non-volatile memory |
| `power.*` | Battery and USB measurement, sleep |
| `selftest.*` | [Self-test over USB](protocol.md#self-test-over-usb) for the firmware installer |
| `*.ino` | State machine and main loop |
| `expander.*` | ESP32-C3 only: minimal MCP23017 driver |

### Main loop

On every iteration the loop:

1. reads the lines from the computer (`Protocol::poll`) and updates the link
   state (no message for 12 s = computer disconnected, displays on `Waiting for BT`);
2. if there is encoder activity it wakes the displays up; if they were off it
   discards the detents and the press in progress, so the first input doesn't
   change the volume;
3. sends the button events (`B<i>:S` / `B<i>:L`, long press ≥ 600 ms,
   25 ms debounce) and, every 20 ms, the detents aggregated per channel (`E<i>:<delta>`);
4. every 2 s measures battery and USB; every 30 s, or when USB changes, sends
   `P:<mV>:<usb>:<pct>`;
5. updates the displays (at most ~30 fps, only the channels that changed);
6. handles the energy saver timeouts.

### Energy saver state machine

```mermaid
stateDiagram-v2
    [*] --> Active
    Active --> Dimmed: no input for dim s
    Dimmed --> DisplaysOff: no input for off s
    DisplaysOff --> DeepSleep: no input for sleep min, no computer
    Dimmed --> Active: input or volume changed by the computer
    DisplaysOff --> Active: input (discarded) or volume from the computer
    DeepSleep --> Active: encoder (Nano also button)
```

| State | Default | Effect |
|---|---|---|
| Active | — | Set contrast (default 200) |
| Dimmed | `dim` = 15 s | Contrast `DIM_CONTRAST` (0) |
| Displays off | `off` = 60 s | OLEDs in power-save |
| Deep sleep | `sleep` = 10 min, only without a computer | Bluetooth off, MCU in deep sleep |

- With USB connected the timeouts are disabled, unless `usbSaver` = 1.
- `0` disables that single timeout.
- Battery below `BAT_CRITICAL_MV` (3400 mV) without USB: message
  `Low battery / Plug in USB` for 3 s, then deep sleep. Readings below
  2500 mV are considered invalid (no battery) and ignored.
- The values come from the computer with the `C` command and are saved in
  non-volatile memory, so they apply even without the computer.

### Displays

The TCA9548A (0x70) selects one of channels 0–3; each has an OLED at 0x3C.
A single U8g2 object is reused for all 4 displays, selecting the multiplexer
channel before each drawing.

| Screen | Contents |
|---|---|
| Waiting | `K-Loud`, `CHn`, `Waiting for BT`, battery icon (with `+` on USB) |
| Channel | Name (truncated so it doesn't cover the volume), `NN%` / `MUTE` / `--`, full bar, dashed bar (mute) or `inactive` |
| Message | Two centred lines, e.g. `Low battery` |

## Display language

The firmware texts are in **English** by default. The language is chosen at
build time with `KLOUD_LANG` in `config.h` (the same in both sketches); the
texts live in `ui_strings.h`:

| Text | `KLOUD_LANG_EN` (default) | `KLOUD_LANG_IT` |
|---|---|---|
| Waiting for the computer | `Waiting for BT` | `Attesa BT...` |
| Target not available | `inactive` | `non attivo` |
| Low battery | `Low battery` / `Plug in USB` | `Batteria scarica` / `Collega l'USB` |
| Mute | `MUTE` | `MUTE` |

=== "Arduino IDE"

    In `config.h` change the line

    ```cpp
    #define KLOUD_LANG KLOUD_LANG_EN
    ```

    to `#define KLOUD_LANG KLOUD_LANG_IT`, then build and upload as usual.

=== "arduino-cli"

    Without touching the sources, add the definition to the build
    (`2` = `KLOUD_LANG_IT`):

    ```bash
    arduino-cli compile --fqbn arduino:avr:nano \
      --build-property "compiler.cpp.extra_flags=-DKLOUD_LANG=2" firmware/K-Loud
    arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc \
      --build-property "compiler.cpp.extra_flags=-DKLOUD_LANG=2" firmware/K-Loud-ESP32C3
    ```

    Then upload with `arduino-cli upload` as shown below.

The app language is chosen inside the app instead (see [Language](../app.md#language))
and is independent of the firmware's: the generic names the app sends to the
displays (*Microphone*, *System*…) follow the app language.

## Arduino Nano

### Libraries

Install them from the Arduino IDE Library Manager (or with `arduino-cli lib install`):

| Library | Use |
|---|---|
| **U8g2** (olikraus) | SSD1306 OLED driver in page mode |
| **AltSoftSerial** (Paul Stoffregen) | Serial to the HC-05 on D8/D9 |

`Wire`, `EEPROM` and the AVR libraries are included in the `arduino:avr` core.

### Build and upload

=== "Arduino IDE"

    1. Open `firmware/K-Loud/K-Loud.ino`.
    2. Board: **Arduino Nano**; Processor: **ATmega328P** (or **ATmega328P (Old Bootloader)** for many CH340 clones).
    3. Upload over USB. The HC-05 is on D8/D9, so there's no need to disconnect it during the upload.

=== "arduino-cli"

    ```bash
    arduino-cli core install arduino:avr
    arduino-cli lib install U8g2 AltSoftSerial
    arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
    arduino-cli upload --fqbn arduino:avr:nano -p COM4 firmware/K-Loud
    ```

    Replace `COM4` with the board's port: `arduino-cli board list` shows it as
    *Serial Port (USB)* (clones appear as *USB-SERIAL CH340*). The
    *Standard Serial over Bluetooth link* ports won't do. If the upload fails
    with `not in sync` / `programmer is not responding`, the board uses the old
    bootloader: try again with `--fqbn arduino:avr:nano:cpu=atmega328old`.

Reference footprint: ~20.7 KB of flash (67%) and ~1.3 KB of static RAM (63%).

### Pins

| Function | Pin |
|---|---|
| Encoder 1 CLK / DT / SW | D2 / D3 / D4 |
| Encoder 2 CLK / DT / SW | D5 / D6 / D7 |
| Encoder 3 CLK / DT / SW | D10 / D11 / D12 |
| Encoder 4 CLK / DT / SW | A0 / A1 / A2 |
| HC-05 TXD → / → RXD | D8 (AltSoftSerial RX) / D9 (TX, with divider) |
| HC-05 STATE | A3 (HIGH when connected: rising edge → `HELLO`) |
| HC-05 power | D13 (HIGH = on, via NPN + P-MOSFET) |
| I2C SDA / SCL | A4 / A5, **100 kHz** (more tolerant of the HC-05's noise) |
| Battery measurement | A6, 100k/100k divider |
| USB detection | A7, 10k/10k divider (USB present above 4000 mV) |

The encoder ISRs read the `PIND`/`PINB`/`PINC` registers directly through
pin-change interrupts: if you change the pins in `config.h` update the ISRs in
`encoders.cpp` too.

### Specifics

- In the loop the CPU enters `SLEEP_MODE_IDLE` between events; the ADC is on
  only during measurements; SPI and Timer2 are off.
- The U8g2 buffer is in *page mode* (128 B) to fit in the 2 KB of RAM.
- Deep sleep: HC-05 turned off by D13, MCU in `SLEEP_MODE_PWR_DOWN` with BOD
  disabled; wake-up comes from the pin-change interrupts of encoders **and**
  buttons and execution resumes from the loop (no reset).
- Settings in EEPROM with magic number `0x4B4C` ("KL") and version;
  `EEPROM.put` writes only the changed bytes.
- In deep sleep the residual consumption is dominated by the Nano board (power
  LED, CH340 USB chip) and by the MT3608 boost: see the
  [estimated consumption](../assembly/nano.md#estimated-consumption).

### HC-05 configuration

The HC-05 must be configured once (name `K-Loud`, PIN, 38400 baud) with AT
commands: the procedure and the `firmware/tools/hc05_setup` sketch are
described in [HC-05 configuration](../assembly/nano.md#hc-05-configuration).

## ESP32-C3

### Core and libraries

| Component | Use |
|---|---|
| Espressif **esp32** core, version **3.x** | Board manager URL: `https://espressif.github.io/arduino-esp32/package_esp32_index.json` |
| **U8g2** (olikraus) | SSD1306 OLED driver with full framebuffer (512 B) |

`Wire`, `Preferences` (NVS) and the `BLE` library are included in the core.

### Build and upload

=== "Arduino IDE"

    1. Open `firmware/K-Loud-ESP32C3/K-Loud-ESP32C3.ino`.
    2. Board: **ESP32C3 Dev Module** (or **Nologo ESP32C3 Super Mini**, if available).
    3. **USB CDC On Boot: Enabled** (the SuperMini has no USB-serial chip: it is programmed from the native USB).
    4. Upload. If the port doesn't show up: hold **BOOT**, press and release **RESET**, then release BOOT.

=== "arduino-cli"

    ```bash
    arduino-cli core install esp32:esp32 --additional-urls https://espressif.github.io/arduino-esp32/package_esp32_index.json
    arduino-cli lib install U8g2
    arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
    arduino-cli upload --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc -p COM5 firmware/K-Loud-ESP32C3
    ```

### Pins

| Function | Pin |
|---|---|
| Encoder 1–4 CLK | GPIO 0, 1, 3, 5 (the only ones, together with 2 and 4, that can wake from deep sleep) |
| Encoder 1–4 DT | GPIO 6, 7, 10, 20 |
| Encoder 1–4 buttons | MCP23017 (0x20) GPA0–GPA3 |
| USB detection | MCP23017 GPA4, 10k/15k divider |
| I2C SDA / SCL | GPIO21 / GPIO9, 400 kHz |
| Battery measurement | GPIO4 (ADC1_CH4), 100k/100k divider, calibrated ADC |

The reasons behind the pin choices are explained in the [ESP32-C3 assembly](../assembly/esp32c3.md#esp32-c3-supermini-pinout).

### Specifics

- **BLE**: Nordic UART service named `K-Loud`; notifications are split into
  20-byte chunks (`BLE_CHUNK`) to work with the default MTU. Details in the
  [protocol](protocol.md#ble-transport-esp32-c3).
- The buttons are read from the MCP23017 every 5 ms (`BUTTON_POLL_MS`); the
  encoders use GPIO interrupts with the same state table as the Nano.
- The encoder ISRs are in IRAM and use only data in RAM (`DRAM_ATTR`), because
  they can fire while the flash is busy saving the settings.
- CPU at 80 MHz in the active state.
- Settings in NVS through `Preferences`.
- Deep sleep: BLE off, wake-up **only by turning an encoder** (the buttons go
  through the MCP23017). On wake-up the C3 restarts from `setup()`: settings and
  state are reloaded, the computer reconnects and sends names and volumes again
  after the `HELLO`. The detent that woke the device doesn't change the volume.
