# Device manual

This page describes how to use K-Loud once it is built and programmed. The
behaviour is the same for every variant; the few differences of the ESP32-C3
version are pointed out.

![K-Loud seen from above: the four displays and, below them, knobs 1 to 4 from left to right](images/scocca/02_dall_alto.png){ data-gallery="device" }

## Controls

| Element | Function |
|---|---|
| **Knobs 1–4** (left to right) | Turning them adjusts the volume of whatever is assigned to the channel in the app |
| **Short press** of a knob | Mute / unmute the channel |
| **Long press** (≥ 0.6 s) | Action chosen in the app: Play/Pause (default), next track, previous track or none |
| **Switch** | Turns the device on and off. When off, the battery still charges if USB is connected |
| **Charger USB-C** | Charges the battery and powers the device |

The volume step for each detent, acceleration on fast turns and the direction
are set for each knob in the app (see [Encoders page](app.md#encoders-page)).

![K-Loud enclosure: the switch and the USB-C of the charger are on the right side](images/scocca/01_assemblato.png){ data-gallery="device" }

## Displays

Each channel has its own OLED display. The texts below are those of the
firmware in English (default); with the [Italian firmware](technical/firmware.md#display-language)
they read *Attesa BT...*, *non attivo*, *Batteria scarica / Collega l'USB*.

**Waiting for the computer** — at power-on and when the Bluetooth link drops:

<div class="grid" markdown>

![Waiting screen: K-Loud, CH1, Waiting for BT and the battery icon](images/display/en/waiting.svg){ data-gallery="display" }

![Waiting screen with USB connected: the battery icon shows a +](images/display/en/waiting-usb.svg){ data-gallery="display" }

</div>

At the bottom right is the battery icon, filled in proportion to the charge;
with USB connected it shows a **+** (charging).

**Connected** — at the top the application name (or the custom name chosen in
the app, max 16 characters), the volume on the right; below it a bar:

| Display | Indication | Meaning |
|---|---|---|
| ![Spotify 65%](images/display/en/volume.svg){ .kl-oled } | `65%` and bar filled up to the level | Current volume |
| ![Discord MUTE](images/display/en/mute.svg){ .kl-oled } | `MUTE` and dashed bar | Channel muted: the bar shows the level that comes back on unmute |
| ![Spotify inactive](images/display/en/inactive.svg){ .kl-oled } | `--` and the word *inactive* | The target isn't available (e.g. assigned application not running) |
| ![Name not received yet](images/display/en/no-name.svg){ .kl-oled } | `---` instead of the name | The computer hasn't sent the channel name yet |

**Low battery** — below 3.4 V without USB, `Low battery / Plug in USB` appears
for 3 seconds, then the device goes into deep sleep.

![Low battery / Plug in USB](images/display/en/low-battery.svg){ .kl-oled data-gallery="display" }

## Connecting to the computer

The device has no settings of its own to touch: the desktop app decides what
each knob controls, and the power saving timeouts and the brightness are sent
by the app and stored in the device (EEPROM or NVS), so they stay even without
the computer.

- **Nano / PCB (HC-05)**: pair the device once in Windows with the PIN
  (default `1234`), then the app finds it by itself on the COM port.
- **ESP32-C3 (Bluetooth LE)**: no pairing, the app finds it by itself.

The details are in the [app manual](app.md#first-connection). When the link is
established the displays switch from the waiting screen to the channel names
and volumes.

## Power saving

Without input from the knobs the device reduces its consumption in four stages.
The timeouts are configurable in the app (*Settings → Displays and power
saving*); `0` disables that single stage.

| State | When (default) | What happens |
|---|---|---|
| **Active** | Last input less than 15 s ago | Displays at the set brightness |
| **Dimmed** | No input for 15 s | Displays at minimum brightness |
| **Displays off** | No input for 60 s | Displays off, Bluetooth still connected |
| **Deep sleep** | No input for 10 min **and** no computer connected | Bluetooth off, minimum consumption |

- With the displays off, the **first** detent or press only turns them back on,
  **without** changing the volume.
- If the volume changes from the computer (e.g. from the Windows mixer) the
  displays turn back on to show it.
- With USB connected the timeouts are disabled, unless the *power saving even
  with USB* option is set in the app.
- **Waking up from deep sleep**:
    - Nano / PCB: turn or press a knob;
    - ESP32-C3: **turn** a knob (pressing doesn't wake it up).

  The device restarts, the app reconnects by itself within a few seconds and
  sends names and volumes again. The detent that wakes it up doesn't change the
  volume.

## Battery and charging

- Charges from the USB-C of the charger module (TP4056), even with the device
  off. The charger LED is red while charging and turns blue/green when full.
- With USB connected the device runs from USB and the battery charges at the
  same time: you can use it normally.
- The app shows voltage and percentage in the tray icon tooltip; the device
  sends them every 30 seconds.
- For long periods without use turn it off with the switch: even in deep sleep
  the boost converter and the modules draw a few mA.

Indicative runtime with a 2000 mAh battery:

| State | Nano / PCB | ESP32-C3 |
|---|---|---|
| In use, displays on | ~20–28 h | ~17–28 h |
| Displays off, connected | ~36–55 h | ~40–65 h |
| Deep sleep | ~10–25 days (up to 3–8 weeks without the Nano's LEDs) | ~2–10 weeks |

Detailed figures are in the assembly pages:
[Nano](assembly/nano.md#estimated-consumption), [ESP32-C3](assembly/esp32c3.md#estimated-consumption).

## Common problems

| Symptom | What to do |
|---|---|
| The displays stay on `Waiting for BT` | Start the app on the computer and check the transport chosen in *Settings* (COM port for Nano/PCB, Bluetooth LE for ESP32-C3) |
| The device doesn't respond to the knobs | It may be in deep sleep: turn a knob. If it stays off check the switch and the battery |
| A knob adjusts the volume the wrong way | Turn on *Invert direction* for that channel in the app |
| The volume changes too much or too little per detent | Adjust *Sensitivity* and *Acceleration* in the app |
| `inactive` on a channel | The assigned app isn't running or hasn't produced audio yet |
| `Low battery` right after power-on | Charge over USB-C. If it happens with a charged battery, see the troubleshooting of your variant |
| Displays turning off and on while turning the knobs (on battery only) | Power supply problem: see [troubleshooting](assembly/nano.md#troubleshooting) |

For hardware problems see also the troubleshooting of the
[Nano variant](assembly/nano.md#troubleshooting) and of the
[ESP32-C3 variant](assembly/esp32c3.md#troubleshooting).
