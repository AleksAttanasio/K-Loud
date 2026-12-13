# Communication protocol

The device and the desktop app exchange lines of text. The transport depends on
the hardware variant:

- **Arduino Nano + HC-05**: Bluetooth SPP profile; on Windows the HC-05 shows up
  as a COM port. HC-05 ↔ Nano baud rate: **38400 8N1**.
- **ESP32-C3**: Bluetooth Low Energy, Nordic UART service (see
  [BLE transport](#ble-transport-esp32-c3)).

The messages are identical in both variants:

- **ASCII** messages, one per line, terminated by `\n` (`\r` is ignored)
- Maximum line length: **31 characters** (excluding `\n`); longer lines are discarded
- Channel index `<i>`: **1..4** (encoders/displays from left to right)
- Unknown or malformed values are ignored without a reply

## Device → computer

| Message | Example | Meaning |
|---|---|---|
| `HELLO K-Loud <ver>` | `HELLO K-Loud 1.0.0` | Sent at startup, on wake-up from deep sleep and when the BT link is established. The computer must send the whole state again (`C`, `N`, `V`). |
| `PONG` | `PONG` | Reply to `PING`. |
| `E<i>:<delta>` | `E2:-3` | Encoder `<i>` turned by `<delta>` detents (positive = clockwise). Detents are aggregated, at most one message per channel every ~20 ms. |
| `B<i>:S` | `B1:S` | Short press of encoder `<i>`'s button. |
| `B<i>:L` | `B1:L` | Long press (≥ 600 ms). |
| `P:<mV>:<usb>:<pct>` | `P:3912:0:71` | Power state: battery voltage in mV, `usb` = 1 if powered/charging, estimated percentage. Sent every 30 s and when the USB state changes. |

> The first input received while the displays are off only wakes the device up
> and does **not** generate `E`/`B` events.

## Computer → device

| Message | Example | Meaning |
|---|---|---|
| `PING` | `PING` | Keep-alive / device detection. Reply: `PONG`. |
| `N<i>:<name>` | `N1:Spotify` | Name shown on display `<i>` (max 16 printable ASCII characters). |
| `V<i>:<vol>:<mute>` | `V1:65:0` | Volume 0..100 and mute state (0/1). `vol = -1` means target not available (e.g. app not running). |
| `C:<dim>:<off>:<sleep>:<contrast>:<usbSaver>` | `C:15:60:10:200:0` | Energy saver configuration: seconds before dimming, seconds before turning the displays off, minutes before deep sleep, contrast 1..255, `usbSaver` = 1 to apply the timeouts with USB connected too. `0` disables that single timeout. Saved in EEPROM (Nano) or NVS (ESP32-C3). |

## Typical sequence

```
PC  → PING
DEV → PONG
DEV → HELLO K-Loud 1.0.0
PC  → C:15:60:10:200:0
PC  → N1:Master       PC → V1:40:0
PC  → N2:Chrome       PC → V2:80:0
...
DEV → E1:2            (the user turns encoder 1)
PC  → V1:44:0         (the computer applies and confirms the new volume)
```

Encoder sensitivity (% step per detent, acceleration, inversion) is handled
entirely by the desktop app: the device only sends the detents.

The protocol has no language: the texts the firmware draws by itself (waiting
screen, *inactive*, low battery) depend on the [firmware language](firmware.md#display-language),
while the names (`N`) are chosen by the app.

## BLE transport (ESP32-C3)

The ESP32-C3 variant exposes the *Nordic UART Service* (NUS) as **K-Loud**,
the de facto standard for a serial link over BLE:

| | UUID | Properties |
|---|---|---|
| Service | `6E400001-B5A3-F393-E0A9-E50E24DCCA9E` | |
| RX (computer → device) | `6E400002-B5A3-F393-E0A9-E50E24DCCA9E` | Write, Write Without Response |
| TX (device → computer) | `6E400003-B5A3-F393-E0A9-E50E24DCCA9E` | Notify |

- The computer subscribes to TX notifications (by writing the CCCD descriptor)
  and writes the lines to RX. A line can arrive split over several writes or
  notifications: the receiver must accumulate bytes up to `\n`, as on serial.
- The device sends notifications of at most **20 bytes** (default MTU), so it
  works without negotiating a larger MTU.
- After connecting, the device waits for the computer's first message (usually
  `PING`) and replies with `HELLO`, as in the serial variant.
- On disconnection the device goes straight back to advertising. In deep sleep
  it isn't visible: it wakes up by turning an encoder.
- No pairing is required: the device accepts one computer at a time.

## Self-test over USB

From version 1.1.0 both firmwares also listen on the **USB serial** of the
board (Nano: hardware `Serial` on D0/D1; ESP32-C3: native USB CDC), at
**115200 baud**. It is used only by the [firmware installer](firmware.md#firmware-installer)
to check the components after writing the firmware; the Bluetooth protocol
above doesn't change.

| Computer → device | Meaning |
|---|---|
| `TEST` | Enters test mode: energy saver suspended, every display shows `TEST CHn` with a frame along the edge, then the report below. Sending it again repeats the report. |
| `TEST:END` | Leaves test mode (reply `T:BYE`). |

Report, one line per check, closed by `T:END`:

| Line | Meaning |
|---|---|
| `T:FW:<ver>:<nano\|c3>:<en\|it>` | Firmware version, board and display language |
| `T:MUX:OK\|FAIL` | TCA9548A answers at 0x70 |
| `T:OLED<i>:OK\|FAIL` | SSD1306 answers at 0x3C on multiplexer channel `<i>` (1..4) |
| `T:MCP:OK\|FAIL` | ESP32-C3 only: MCP23017 answers at 0x20 |
| `T:BLE:OK\|FAIL` | ESP32-C3 only: BLE stack started |
| `T:BT:<power>:<state>` | Nano only: HC-05 power (D13) and STATE pin. Indicative: in data mode the HC-05 doesn't answer AT commands |
| `T:PWR:<mV>:<usb>` | Battery voltage and charging USB (TP4056 input). Informative: with only the board's USB connected the battery may be missing |

While test mode is active the encoder and button events are also sent over
USB, in the same format as over Bluetooth (`E<i>:<delta>`, `B<i>:S|L`), so the
installer can check every knob.
