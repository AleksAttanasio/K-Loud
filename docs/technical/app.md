# App technical documentation

Sources in [`desktop/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/desktop):
C# for **.NET 10**: a WPF app for Windows (`net10.0-windows10.0.19041.0`, so
Windows 10 2004 or later) and an Avalonia app for macOS 14.2+ (`net10.0`, Intel
and Apple Silicon) with the same UI. For usage see the [app manual](../app.md).

| Project | Contents |
|---|---|
| `src/KLoud.Core` | Logic without UI: protocol, transports, audio, mixer, configuration, interface texts, Windows integration |
| `src/KLoud.App` | WPF UI (MVVM), tray icon, single instance. Produces `K-Loud.exe` |
| `src/KLoud.Mac` | Avalonia UI for macOS: same window and same theme, menu bar, single instance. Reuses `ChannelViewModel` and `SettingsViewModel` from `KLoud.App` |
| `src/KLoud.Platform.Mac` | macOS implementations of the `KLoud.Core` interfaces (audio, BLE, foreground, media keys, automatic startup) via P/Invoke |
| `native/KLoudMacNative` | Swift library (`libKLoudMacNative.dylib`) with a C API: Core Audio, process tap, CoreBluetooth, AppKit |
| `src/KLoud.Flasher.Core` | Firmware installer logic: Intel HEX, STK500 programming of the Nano, esptool for the ESP32-C3, port detection, self-test, wizard view model (`Wizard/`). Embeds the compiled firmware and, on Windows, esptool |
| `src/KLoud.Flasher.Ui` | Avalonia view of the wizard, shared by the firmware installer and the **Firmware** page of the macOS app; the Windows app has its WPF copy (`KLoud.App/FirmwarePage.xaml`) |
| `src/KLoud.Flasher` | Firmware installer UI (Avalonia, Windows and macOS). Produces `K-Loud-Firmware(.exe)` |
| `packaging/macos` | `Info.plist`, entitlements, icon; `build-macos.sh` (app `.app`/`.dmg`), `build-flasher-macos.sh` (firmware installer), `build-pkg-macos.sh` (combined `.pkg`) |
| `packaging/windows` | Inno Setup script `k-loud.iss`, icon and `build-windows.ps1` (portable exe, firmware installer, app and combined installers) |
| `tests/KLoud.Core.Tests` | xUnit tests of `KLoud.Core` and `KLoud.Flasher.Core` |

`KLoud.Core` and the tests are multi-target (`net10.0-windows10.0.19041.0;net10.0`):
the `net10.0` target only lacks the Windows implementations (NAudio Core Audio,
WinRT BLE, Win32), excluded in the csproj.

NuGet dependencies: **NAudio.Wasapi** (Core Audio API, Windows only),
**System.IO.Ports** (serial), **Avalonia** (macOS only); the BLE transport on
Windows uses the WinRT `Windows.Devices.Bluetooth` APIs included in the target
framework.

On macOS the Swift library adjusts the volume of individual apps with a Core
Audio *process tap* (macOS 14.2+): for each app whose volume is not 100% or that
is muted it creates a tap that silences the original audio and a private
aggregate device that plays it on the output with the requested gain. Apps are
grouped by `.app` bundle (the name is the lowercase `CFBundleExecutable`, like
the process name on Windows), so the configuration has the same format.

## Build

Requirement: [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
dotnet build desktop/KLoud.sln
```
```bash
dotnet test desktop/KLoud.sln
```
```bash
dotnet run --project desktop/src/KLoud.App
```

Single executable, no need to install the .NET runtime:

```bash
dotnet publish desktop/src/KLoud.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

The result is `publish/K-Loud.exe` (see [installation](../app.md#installation)).

### macOS

Requirements: .NET SDK 10 and Xcode 16 (or the Command Line Tools with Swift
5.9+), on a Mac with macOS 14.2 or later. On macOS `dotnet build desktop/KLoud.sln`
also builds the WPF app (`EnableWindowsTargeting` in `Directory.Build.props`),
but only Windows runs it.

```bash
desktop/packaging/macos/build-macos.sh osx-arm64 1.0.0
```

The script builds the Swift library for the requested architecture
(`osx-arm64` or `osx-x64`, cross-compiling too), publishes `KLoud.Mac` as a
self-contained single file, assembles `K-Loud.app`, signs it ad-hoc with
hardened runtime and entitlements and creates `dist/K-Loud-1.0.0-osx-arm64.dmg`.
Intermediate files go to `desktop/artifacts/`.

### Firmware installer and installers

The firmware installer embeds the compiled firmware, so build it first
(requires [arduino-cli](https://arduino.github.io/arduino-cli/); `--setup`
installs cores and libraries at the release versions):

```bash
firmware/build-firmware.sh --setup
```

The files (`nano-en.hex`, `nano-it.hex`, `c3-en.bin`, `c3-it.bin` and
`firmware.json` with the versions) go to `desktop/src/KLoud.Flasher/Firmware/`,
which is not versioned (they are embedded by `KLoud.Flasher.Core`, so both the installer and the app's
**Firmware** page carry them); on Windows there is `firmware\build-firmware.ps1`.
esptool (Espressif's standalone binary, GPLv2) is downloaded with its checksum
verified by `desktop/packaging/fetch-esptool.sh <win|macos-arm64|macos-amd64>`
into `desktop/src/KLoud.Flasher/Tools/`. Then:

```bash
dotnet run --project desktop/src/KLoud.Flasher
```

Packages (the separate firmware installer and the combined installers are built only
locally: the [release](#release) publishes the app alone):

- **Windows** (needs [Inno Setup 6](https://jrsoftware.org/isinfo.php)):
  `desktop\packaging\windows\build-windows.ps1 -Version 1.0.0` creates in `dist\`
  the portable app, `K-Loud-Firmware-1.0.0-win-x64.exe` (single executable,
  esptool embedded and extracted to `%LOCALAPPDATA%\K-Loud` on first use),
  `K-Loud-1.0.0-app-setup.exe` and `K-Loud-1.0.0-setup.exe`. Both installers come
  from `k-loud.iss` (`/DWithFirmware` for the combined one), have the same
  `AppId` and install per user without administrator rights; the combined one
  starts the firmware installer at the end and reads its exit code
  (0 completed, 1 error, 2 aborted). With `-AppOnly` it builds only the portable app
  and `K-Loud-1.0.0-app-setup.exe`, as the release does.
- **macOS**: after `build-macos.sh`, `build-flasher-macos.sh osx-arm64 1.0.0`
  creates `K-Loud Firmware.app` (esptool in `Contents/MacOS`) and
  `K-Loud-Firmware-1.0.0-osx-arm64.dmg`; `build-pkg-macos.sh osx-arm64 1.0.0`
  puts both apps into `K-Loud-1.0.0-osx-arm64.pkg` (`pkgbuild` + `productbuild`,
  non-relocatable components in `/Applications`, a `postinstall` that opens the
  firmware installer in the user's session).

## Release

App releases are automatic, with the
[`release-app.yml`](https://github.com/AleksAttanasio/K-Loud/blob/develop/.github/workflows/release-app.yml)
workflow. It starts with an `app-vX.Y.Z` tag (`vX.Y.Z` tags without prefix are
PCB versions):

```bash
git tag app-v1.0.0
```
```bash
git push origin app-v1.0.0
```

The workflow:

1. compiles the firmware on `ubuntu-latest` (`build-firmware.sh --setup`: Nano
   and ESP32-C3, English and Italian);
2. builds in parallel, with the version taken from the tag
   (`-p:Version=X.Y.Z`; `<Version>` in the csproj only applies to local builds)
   and the firmware embedded in the app's **Firmware** page:
    - `windows-latest`: tests and `build-windows.ps1 -AppOnly` →
      `K-Loud-X.Y.Z-win-x64.exe` (portable) and `K-Loud-X.Y.Z-app-setup.exe`;
    - `macos-15`, `osx-arm64` and `osx-x64` (cross-compiled): tests (`net10.0`)
      and `build-macos.sh` → `K-Loud-X.Y.Z-osx-*.dmg`;
3. creates the `K-Loud X.Y.Z` release with these four files and marks it as
   *Latest*. The [Download](../download.md) page of this site reads it through the
   GitHub API and picks the file by name, so keep these name patterns;
4. removes the executables from the previous `app-v*` releases, adding a note:
   only the source archives remain there.

It refuses to publish a tag lower than the latest existing `app-v*`, so the
latest version is never left without binaries. To republish an existing tag
there is the manual run (*Actions → Release app → Run workflow*); with
**publish** turned off the manual run only builds the artifacts of the chosen
branch, without publishing anything (handy to try the installers).

The `.dmg` files are ad-hoc signed and not notarized: macOS asks for
confirmation on first launch (see [installation on macOS](../app.md#macos)).

## Architecture

```mermaid
flowchart LR
    subgraph App[KLoud.App]
        UI[MainWindow + ViewModels]
        Tray[TrayIcon]
    end
    subgraph Core[KLoud.Core]
        Host[MixerHost<br/>MTA thread, 250 ms tick]
        Mixer
        Audio[CoreAudioBackend]
        Fg[ForegroundTracker]
        Keys[MediaKeys]
        Conn[SwitchableDeviceConnection]
        Ser[DeviceConnection<br/>COM port]
        Ble[BleDeviceConnection<br/>Nordic UART]
        Proto[ProtocolParser / Writer]
        Cfg[ConfigStore]
        Loc[Loc / Strings]
    end
    UI <--> Host
    Tray --> Conn
    Host --> Mixer
    Mixer --> Audio
    Mixer --> Fg
    Mixer --> Keys
    Mixer <--> Conn
    Conn --> Ser
    Conn --> Ble
    Ser --> Proto
    Ble --> Proto
    UI --> Cfg
    UI --> Loc
```

| Component | Role |
|---|---|
| `Protocol/ProtocolParser`, `ProtocolWriter`, `DeviceMessages` | Parsing of the device lines and formatting of the [protocol](protocol.md) commands |
| `Device/IDeviceConnection` | Abstraction shared by the transports: message/state events, `Send`, `Reconnect`; the app depends only on this |
| `Device/SwitchableDeviceConnection` | Uses the transport chosen in the configuration and swaps it when it changes, without recreating mixer and UI |
| `Device/DeviceConnection` | Serial transport: dedicated thread, port detection, `PING` heartbeat every 5 s, reconnection with backoff |
| `Device/BleDeviceConnection` | BLE transport: scanning, Nordic UART GATT, same handshake, heartbeat and backoff (up to 30 s) |
| `Device/NordicUart` | Service UUIDs, splitting writes into 20-byte chunks, `LineAssembler` to rebuild lines from notifications |
| `Audio/IAudioBackend`, `CoreAudioBackend` | Master/microphone/system sounds volumes and per-application sessions (NAudio) |
| `Mixing/Mixer` | Applies encoders and buttons, follows the active app, sends only the changes to the device |
| `Mixing/MixerHost` | Runs the mixer on a dedicated MTA thread (COM objects always stay on the same thread), tick every 250 ms |
| `Mixing/VolumeMath` | Computes the new volume from detents, sensitivity, acceleration and inversion |
| `Platform/ForegroundTracker` | Process of the foreground window (Win32) |
| `Platform/MediaKeys` | Sends the media keys (Play/Pause, next/previous track) |
| `Platform/AutoStart` | Automatic startup in the `HKCU\...\Run` key, without administrator rights |
| `Config/AppConfig`, `ConfigStore` | Configuration model and JSON saving |
| `Localization/Strings`, `Loc` | Interface texts in English and Italian and current language (see [Localization](#localization)) |
| `KLoud.App` | Window (Encoders and Settings pages), app drag & drop (`Behaviors/AppDragDrop`), icon cache, tray, single instance |

### Flow of an event

1. The device sends `E2:3` (encoder 2, three detents).
2. The transport rebuilds the line and hands it to `ProtocolParser`; the event
   reaches `MixerHost`, which queues it on its thread.
3. `Mixer` resolves the channel target (for *Active application* it uses the
   last foreground process with an audio session), computes the new volume with
   `VolumeMath.Apply` and sets it through `IAudioBackend`.
4. On the next tick the mixer compares the state with what was already sent and
   sends the device only what changed (`V2:47:0`, possibly `N2:...`).
5. `ChannelChanged` updates the display preview in the UI.

On the device's `HELLO` the sent state is reset and the mixer sends the
configuration (`C`), names (`N`) and volumes (`V`) of all channels again.

### Volume computation

```
new = current + detents × StepPercent × factor / 100   (clamped to 0..1)
```

With *Acceleration* on, the factor depends on the time since the previous event
of the same encoder (the device aggregates detents every ~20 ms):

| Interval | Factor |
|---|---|
| < 40 ms | 4 |
| < 80 ms | 2.5 |
| < 150 ms | 1.5 |
| otherwise | 1 |

*Invert direction* flips the sign of the detents before the computation.

### Transports

| | Serial (`DeviceConnection`) | BLE (`BleDeviceConnection`) |
|---|---|---|
| Discovery | Configured port, otherwise last working port and then all the others | Saved address, otherwise advertising scan (NUS service or name `K-Loud`) |
| Handshake | `PING` → `PONG`, then `HELLO` from the device | Enable TX notifications, `PING` → `PONG`, `HELLO` |
| Heartbeat | `PING` every 5 s | `PING` every 5 s |
| Saved data | `LastWorkingPort` | `LastBleAddress` |

The device considers the link lost after 12 s without messages from the computer.

## Configuration

`%APPDATA%\K-Loud\config.json`, written by `ConfigStore`. If the file is
corrupted it is renamed to `.bak` and the app starts from the defaults.
Unhandled errors end up in `%APPDATA%\K-Loud\error.log`.

| Field | Default | Meaning |
|---|---|---|
| `Transport` | `Serial` | `Serial` (COM port) or `Ble` |
| `PortName` | `auto` | Fixed COM port or automatic search |
| `LastWorkingPort`, `LastBleAddress` | — | Last device found, tried first |
| `StartWithWindows` | `false` | Automatic startup |
| `StartMinimized` | `true` | Automatic startup in the tray only |
| `Language` | `English` | App language: `English` or `Italian` |
| `Device.DimSeconds` / `OffSeconds` / `SleepMinutes` | 15 / 60 / 10 | Energy saver timeouts (`C` command) |
| `Device.Contrast` | 200 | Display brightness 1..255 |
| `Device.EnergySaverOnUsb` | `false` | Timeouts active with USB too |
| `Channels[0..3].Target` | `Master` | `Master`, `ActiveApplication`, `Applications`, `Microphone`, `SystemSounds` |
| `Channels[].Applications` | `[]` | Process names for `Applications` |
| `Channels[].Label` | — | Alternative name on the display (max 16 characters) |
| `Channels[].StepPercent` | 2 | Percentage points per detent (0.5–10) |
| `Channels[].Acceleration` | `true` | Acceleration |
| `Channels[].Invert` | `false` | Direction inversion |
| `Channels[].LongPress` | `MediaPlayPause` | `None`, `MediaPlayPause`, `MediaNextTrack`, `MediaPreviousTrack` |

## Localization

The interface is in English by default, with Italian selectable from
*Settings → Language*. All the texts live in
`KLoud.Core/Localization/Strings.cs`: two dictionaries (`English`, `Italian`)
with the same keys, shared by the WPF and the Avalonia app. Platform variants
have the `Windows` / `Mac` suffix (e.g. `SettingsStartWithOsMac`).

- `Loc.Instance` is the current language: indexer `Loc.Instance["Key"]`,
  `Format(key, args)` with the language's culture (times, decimals) and the
  `LanguageChanged` event.
- In the views the texts are bindings to the indexer, the same in XAML and AXAML:

    ```xml
    <TextBlock Text="{Binding [SettingsLanguage], Source={x:Static loc:Loc.Instance}}" />
    ```

    When the language changes `Loc` notifies `Item[]` and every binding updates
    without restarting the app.
- Texts built in code (page title, connection state, save messages, items of
  the `Option<T>` combo boxes, tray and menu bar menus) are recomputed on
  `LanguageChanged`.
- `SettingsViewModel.Language` applies the language immediately as a preview;
  it is saved to `config.json` with **Save** and restored by *Revert changes*.
- The `Mixer` runs on another thread and uses the saved configuration's language
  (`Strings.Get(config.Language, …)`) for the generic names sent to the displays
  (`DeviceMicrophone`, `DeviceSystem`, `DeviceActiveApp`).

To add a text: new key in both dictionaries (the `LocalizationTests` test fails
if one is missing), then the binding in the view.

## Tests

```bash
dotnet test desktop/KLoud.sln
```

| File | Coverage |
|---|---|
| `ProtocolTests` | Parsing and formatting of the messages |
| `NordicUartTests` | Splitting into 20-byte chunks and rebuilding the lines |
| `SwitchableDeviceConnectionTests` | Choosing and changing the transport |
| `MixerTests` | Applying encoders and buttons, sync with the device, language of the generic names |
| `VolumeMathTests` | Step, acceleration, inversion, limits |
| `ConfigTests` | Normalization and saving of the configuration |
| `SerialPortNamesTests` | Filtering and sorting of the `/dev/cu.*` ports on macOS |
| `LocalizationTests` | Same keys and placeholders in both languages, ASCII display names ≤ 16 characters, language change notification |
| `FlasherTests` | Intel HEX, STK500 against a simulated bootloader (old bootloader fallback, wrong chip, verify, cancellation), esptool progress, port detection, self-test report and session |

`Mixer` depends only on interfaces (`IAudioBackend`, `IForegroundTracker`,
`IMediaKeys`, `IDeviceLink`), so the tests use fake implementations without
hardware or real audio.

## Contributing

- `main`: stable releases; `develop`: integration. Every `feature/*`, `bugfix/*`
  or `docs/*` branch starts from `develop` and is merged back there.
- Commits follow [Conventional Commits](https://www.conventionalcommits.org/)
  (`feat`, `fix`, `docs`, `chore`, `test`, `refactor`).
- The documentation site updates itself on every push to `develop` that changes
  `docs/` or `mkdocs.yml`. It is bilingual (`mkdocs-static-i18n` plugin): each
  page has an English version `page.md` and an Italian one `page.it.md`, to be
  updated together. Local preview:
  `pip install -r docs/requirements.txt && mkdocs serve`.
