# App manual

The **K-Loud** app for Windows (Windows 10 version 2004 or later, Windows 11)
and macOS (14.2 Sonoma or later, Intel and Apple Silicon) runs in the
background with an icon in the notification area or in the menu bar, receives
the device events over Bluetooth and adjusts the volume of the applications.
Both versions have the same pages and the same features.

It supports every variant of the device; you choose the transport in Settings:

| Variant | Transport | Connection |
|---|---|---|
| Arduino Nano + HC-05 (hand-wired or PCB) | **Serial / COM port** (classic Bluetooth SPP), default | Pair in Windows, then COM port |
| ESP32-C3 SuperMini | **Bluetooth LE** (Nordic UART service) | No pairing and no COM port |

## Installation

The [latest release](https://github.com/AleksAttanasio/K-Loud/releases/latest)
has separate installers for the app and for the device firmware, and combined
ones that install both:

| | Windows 10 2004+ / 11 | macOS 14.2+ (`arm64` Apple Silicon, `x64` Intel) |
|---|---|---|
| **App + firmware** (new device) | `K-Loud-X.Y.Z-setup.exe` | `K-Loud-X.Y.Z-osx-arm64.pkg` / `…-osx-x64.pkg` |
| **App only** | `K-Loud-X.Y.Z-app-setup.exe`, or the portable `K-Loud-X.Y.Z-win-x64.exe` | `K-Loud-X.Y.Z-osx-arm64.dmg` / `…-osx-x64.dmg` |
| **Firmware only** | `K-Loud-Firmware-X.Y.Z-win-x64.exe` | `K-Loud-Firmware-X.Y.Z-osx-arm64.dmg` / `…-osx-x64.dmg` |

The **firmware installer** asks for the board (Arduino Nano or ESP32-C3) and the
display language, asks you to unplug the device and plug it back in with the USB
cable, finds its port by itself, writes the firmware and then tests the
components (displays, multiplexer, knobs…). You can skip the test, ignore its
errors and finish, or abort at any step. Details in the
[firmware documentation](technical/firmware.md#firmware-installer).

Only the latest release contains the executables: older versions can be built
from the source archive attached to their release (see
[build](technical/app.md#build)).

### Windows

**Installer** (`K-Loud-X.Y.Z-setup.exe` or `K-Loud-X.Y.Z-app-setup.exe`): run it
and follow the steps. It installs K-Loud for the current user without
administrator rights (in `%LOCALAPPDATA%\Programs\K-Loud`), with a Start menu
shortcut and, optionally, one on the desktop. The combined installer also adds
*K-Loud Firmware Installer* to the Start menu and, if *Install the firmware on
the K-Loud now* is ticked, starts it right after copying the files: keep the USB
cable at hand. If you abort the firmware installer K-Loud stays installed and
you can run it later from the Start menu. Uninstall from *Settings → Apps*.

The files are not signed with a code signing certificate: if SmartScreen stops
them, press **More info → Run anyway**.

**Portable version** (`K-Loud-X.Y.Z-win-x64.exe`): a single executable that needs
no installation and no .NET runtime; feel free to rename it to `K-Loud.exe`.

1. Copy `K-Loud.exe` to a permanent folder, for example `%LOCALAPPDATA%\K-Loud`.
2. Double-click it: the main window opens. When you close it the app keeps
   running in the notification area.
3. If you want it to start with Windows, turn on **Automatic startup** on the
   *Settings* page and press **Save**. With *Silent startup* (default) only the
   tray icon appears when Windows starts.

!!! warning
    Move the executable to its final folder **before** turning on automatic
    startup: the Windows registry points to the file path.

To uninstall: turn off automatic startup, close the app with *Quit* in the tray
menu and delete the executable and the `%APPDATA%\K-Loud` folder.

### macOS

**Combined installer** (`K-Loud-X.Y.Z-osx-*.pkg`): it copies **K-Loud** and
**K-Loud Firmware** to *Applications* and at the end opens the firmware
installer. The package is not signed with a Developer ID: if macOS blocks it,
open *System Settings → Privacy & Security* and press **Open Anyway**. The apps
installed this way open without further confirmation; the permissions in step 3
below still apply.

**Firmware only** (`K-Loud-Firmware-X.Y.Z-osx-*.dmg`): open the `.dmg` and start
*K-Loud Firmware* directly from there (confirm the first launch as in step 2).

**App only**: download the `.dmg` that fits your Mac ( menu → *About This Mac*):

| Mac | File |
|---|---|
| Apple Silicon (M1, M2, M3, M4…) | `K-Loud-X.Y.Z-osx-arm64.dmg` |
| Intel | `K-Loud-X.Y.Z-osx-x64.dmg` |

1. Open the `.dmg` and drag **K-Loud** to **Applications**.
2. The app is ad-hoc signed but not notarized by Apple, so macOS blocks it the
   first time. Open *System Settings → Privacy & Security* and press
   **Open Anyway** next to the message about K-Loud (or, from Terminal,
   `xattr -dr com.apple.quarantine /Applications/K-Loud.app`).
3. Grant the permissions macOS asks for:
    - **Bluetooth**: for the ESP32-C3 variant (Bluetooth LE);
    - **System audio recording**: to adjust the volume of individual apps
      (without it only Master, Microphone and System sounds work);
    - **Accessibility** (*Privacy & Security → Accessibility*): for Play/Pause
      and next/previous track with a long press.
4. When you close the window the app stays in the menu bar and leaves the Dock.
   **Automatic startup** on the *Settings* page creates a LaunchAgent
   (`~/Library/LaunchAgents/com.kloud.app.plist`).

Per-app volume uses Core Audio *process taps*: as long as an app is at 100% and
not muted, its audio doesn't go through K-Loud.

To uninstall: turn off automatic startup, close the app with *Quit* in the menu
bar menu, move K-Loud to the Trash and delete
`~/Library/Application Support/K-Loud`.

## Language

The app is in **English** by default. To switch to Italian open **Settings →
Language** and pick **Italiano**: the whole interface, the tray / menu bar menu
and the tooltips change immediately. Press **Save** to keep the choice
(*Revert changes* goes back to the previous language).

The generic names the app sends to the displays (*Microphone*, *System*,
*Active app*) follow the saved language too. The firmware's own messages
(*Waiting for BT*, *inactive*, *Low battery*…) are chosen when you install the
firmware: see [display language](technical/firmware.md#display-language).

## First connection

### Nano variant (COM port)

1. Turn the device on. In Windows: **Settings → Bluetooth & devices → Add device → Bluetooth**, choose **K-Loud** (PIN set on the HC-05, default `1234`).
2. Windows creates two COM ports. The right one is the **outgoing** port: *More Bluetooth settings → COM Ports*, the "Outgoing" row named K-Loud.
3. Start `K-Loud.exe`. With the port set to `auto` the app tries the last working port first, then all the others (it sends `PING` and waits for `PONG`). For a faster connection set the exact port on the **Settings** page.

On macOS pair **K-Loud** in *System Settings → Bluetooth*: the
`/dev/cu.K-Loud` port appears (or one named after the module, e.g.
`/dev/cu.HC-05`), and `auto` tries it first.

### ESP32-C3 variant (Bluetooth LE)

BLE creates no COM ports and the device must not be added from *Bluetooth &
devices*: the app finds it and connects by itself.

1. Make sure the computer's Bluetooth is on and turn the device on: the
   displays show `Waiting for BT`.
2. Start the app, open **Settings → Bluetooth connection** and choose the
   **Bluetooth LE (ESP32-C3)** transport, then **Save**.
3. The app looks for the device's advertising (Nordic UART service or the name
   `K-Loud`), connects, enables notifications and sends `PING`; on the reply the
   device sends `HELLO` and the app sends back names, volumes and configuration.
   The status bar shows *Connected (BLE)*.
4. The device address is saved (`LastBleAddress` in `config.json`) and tried
   first on the next connections; if it doesn't answer the app goes back to
   scanning. With more than one K-Loud turned on the app connects to the first
   one it finds: delete `LastBleAddress` to change it.

When the device goes into deep sleep it is no longer visible: the app keeps
looking for it with a backoff (up to 30 s between attempts) and reconnects by
itself when you wake it up by turning an encoder. *Reconnect* starts a new
search right away.

## Usage

The window has a sidebar (collapsible with «) with the **Encoders** and
**Settings** pages and, at the bottom, the **Save** button.

### Encoders page

![Encoders page: four cards, one per knob, and the pool of apps playing audio at the bottom](images/app/en/encoders.png){ data-gallery="app" }

At the top are the four encoder cards, each with a preview of its display. At
the bottom is the **pool of apps with audio**: the applications that have an
active audio session, with icon and name, refreshed every 2 seconds.

- **Drag** an icon from the pool onto an encoder to assign the app to it. If
  the encoder was controlling something else it switches to *Specific apps*.
  The same app can be assigned to more than one encoder.
- Drag an app from one encoder to another to move it, or onto the pool (or use
  ✕) to remove it.
- Apps that are assigned but not running are shown semi-transparent.

![Encoder card with the Options panel open: name on the display, sensitivity, acceleration, invert direction and long press](images/app/en/options.png){ .kl-side data-gallery="app" }

For each of the 4 encoders:

| Option | Description |
|---|---|
| **Controls** | *Master volume*, *Active application*, *Specific apps*, *Microphone*, *System sounds* |
| **Applications** | Only for *Specific apps*: one or more apps dragged from the pool; with several apps the volume is applied to all of them |
| **Options** ▾ | The following items are in the card's collapsible panel |
| **Name on the display** | Alternative text (max 16 characters) |
| **Sensitivity** | Percentage points per step (0.5 – 10%) |
| **Acceleration** | Turning fast increases the step up to ×4 |
| **Invert direction** | For encoders mounted the other way round |
| **Long press** | None, Play/Pause, Next/Previous track. A short press always toggles mute |

The black preview shows in real time what appears on the OLED.

**Active application**: follows the foreground window, but only if that app has
an audio session. When you switch to a window without audio (e.g. File
Explorer or the K-Loud window itself) the encoder keeps controlling the last
valid app.

### Settings page

![Settings page: language, Bluetooth connection, startup, displays and power saving](images/app/en/settings.png){ data-gallery="app" }

- **Language**: *English* (default) or *Italiano*, see [Language](#language).
- **Transport**: *Serial / COM port* (Nano variant, default) or *Bluetooth LE* (ESP32-C3 variant). When you change it and save, the app closes the current connection and looks for the device with the new transport.
- **Serial port** (serial transport only): `auto` or the HC-05's COM port; *Reconnect* starts a new search.
- **Startup**: automatic startup with Windows (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` key, no administrator rights) or with macOS (LaunchAgent) and silent startup in the tray / menu bar.
- **Displays and power saving**: dim, display-off and deep sleep timeouts, brightness, power saving with USB too. Sent to the device and stored in its EEPROM (Nano) or NVS (ESP32-C3).

Changes take effect with **Save**; *Revert changes* goes back to the last saved
configuration.

### Firmware page

The same procedure as the firmware installer, inside the app: choose the board
(Arduino Nano or ESP32-C3 SuperMini) and the display language, press **Next**,
unplug the K-Loud and plug it back in with the USB cable. The app finds the new
serial port, writes the firmware and then runs the component test (multiplexer,
displays, expander and Bluetooth, power; then you check the displays and turn
and press each knob). **Skip test** skips the whole test, **Ignore errors and
finish** ends it even with failed checks, **Abort** stops at any step (after
confirmation). While the procedure runs the app does not open the device's
serial ports; at the end **Install on another device** starts over.

### Tray

- Closing the window does **not** quit the app: it stays in the notification area.
- Click the icon: opens the window. Right-click: *Open K-Loud*, *Reconnect device*, *Quit*.
- The tooltip shows the connection state and the battery.
- Starting `K-Loud.exe` a second time reopens the window of the instance that is already running.
- On macOS the icon is in the menu bar, with the same menu; clicking the Dock icon or opening the app again also reopens the window.

## Files

| Path | Contents |
|---|---|
| `%APPDATA%\K-Loud\config.json` | Configuration (if corrupted it is saved as `.bak` and the app starts from the defaults) |
| `%APPDATA%\K-Loud\error.log` | Unhandled errors |

On macOS the same files are in `~/Library/Application Support/K-Loud/`.

For the internal structure of the app see the [technical documentation](technical/app.md).
