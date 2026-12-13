# Documentazione tecnica dell'applicazione

Sorgenti in [`desktop/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/desktop):
C# per **.NET 10**: app WPF per Windows (`net10.0-windows10.0.19041.0`, quindi
Windows 10 2004 o successivo) e app Avalonia per macOS 14.2+ (`net10.0`, Intel e
Apple Silicon) con la stessa UI. Per l'uso vedi il [manuale dell'applicazione](../app.md).

| Progetto | Contenuto |
|---|---|
| `src/KLoud.Core` | Logica senza UI: protocollo, trasporti, audio, mixer, configurazione, testi dell'interfaccia, integrazione con Windows |
| `src/KLoud.App` | UI WPF (MVVM), icona nella tray, istanza singola. Produce `K-Loud.exe` |
| `src/KLoud.Mac` | UI Avalonia per macOS: stessa finestra e stesso tema, barra dei menu, istanza singola. Riusa `ChannelViewModel` e `SettingsViewModel` di `KLoud.App` |
| `src/KLoud.Platform.Mac` | Implementazioni macOS delle interfacce di `KLoud.Core` (audio, BLE, foreground, tasti multimediali, avvio automatico) via P/Invoke |
| `native/KLoudMacNative` | Libreria Swift (`libKLoudMacNative.dylib`) con API C: Core Audio, process tap, CoreBluetooth, AppKit |
| `src/KLoud.Flasher.Core` | Logica dell'installer del firmware: Intel HEX, programmazione STK500 del Nano, esptool per l'ESP32-C3, rilevamento della porta, autotest, view model della procedura (`Wizard/`). Incorpora i firmware compilati e, su Windows, esptool |
| `src/KLoud.Flasher.Ui` | Vista Avalonia della procedura, condivisa dall'installer del firmware e dalla pagina **Firmware** dell'app macOS; l'app Windows ne ha la copia WPF (`KLoud.App/FirmwarePage.xaml`) |
| `src/KLoud.Flasher` | UI dell'installer del firmware (Avalonia, Windows e macOS). Produce `K-Loud-Firmware(.exe)` |
| `packaging/macos` | `Info.plist`, entitlements, icona; `build-macos.sh` (`.app`/`.dmg` dell'app), `build-flasher-macos.sh` (installer del firmware), `build-pkg-macos.sh` (`.pkg` combinato) |
| `packaging/windows` | Script Inno Setup `k-loud.iss`, icona e `build-windows.ps1` (exe portabile, installer del firmware, installer dell'app e combinato) |
| `tests/KLoud.Core.Tests` | Test xUnit di `KLoud.Core` e `KLoud.Flasher.Core` |

`KLoud.Core` e i test sono multi-target (`net10.0-windows10.0.19041.0;net10.0`):
sul target `net10.0` mancano solo le implementazioni Windows (Core Audio
NAudio, BLE WinRT, Win32), escluse dal csproj.

Dipendenze NuGet: **NAudio.Wasapi** (Core Audio API, solo Windows),
**System.IO.Ports** (seriale), **Avalonia** (solo macOS); il trasporto BLE su
Windows usa le API WinRT `Windows.Devices.Bluetooth` incluse nel target
framework.

Su macOS la libreria Swift regola il volume delle singole app con un *process
tap* di Core Audio (macOS 14.2+): per ogni app con volume diverso da 100% o muta
crea un tap che silenzia l'audio originale e un aggregate device privato che lo
riproduce sull'uscita con il guadagno richiesto. Le app sono raggruppate per
bundle `.app` (il nome è il `CFBundleExecutable` in minuscolo, come il nome del
processo su Windows), quindi la configurazione ha lo stesso formato.

## Compilazione

Requisito: [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
dotnet build desktop/KLoud.sln
```
```bash
dotnet test desktop/KLoud.sln
```
```bash
dotnet run --project desktop/src/KLoud.App
```

Eseguibile singolo, senza bisogno di installare il runtime .NET:

```bash
dotnet publish desktop/src/KLoud.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

Il risultato è `publish/K-Loud.exe` (vedi [installazione](../app.md#installazione)).

### macOS

Requisiti: .NET SDK 10 e Xcode 16 (o i Command Line Tools con Swift 5.9+), su un
Mac con macOS 14.2 o successivo. Su macOS `dotnet build desktop/KLoud.sln`
compila anche l'app WPF (`EnableWindowsTargeting` in `Directory.Build.props`),
ma la esegue solo Windows.

```bash
desktop/packaging/macos/build-macos.sh osx-arm64 1.0.0
```

Lo script compila la libreria Swift per l'architettura richiesta (`osx-arm64` o
`osx-x64`, anche in cross-compilazione), pubblica `KLoud.Mac` single-file
self-contained, assembla `K-Loud.app`, la firma ad-hoc con hardened runtime ed
entitlements e crea `dist/K-Loud-1.0.0-osx-arm64.dmg`. I file intermedi vanno
in `desktop/artifacts/`.

### Installer del firmware e installer

L'installer del firmware incorpora i firmware compilati, quindi prima vanno
compilati (serve [arduino-cli](https://arduino.github.io/arduino-cli/); `--setup`
installa core e librerie alle versioni delle release):

```bash
firmware/build-firmware.sh --setup
```

I file (`nano-en.hex`, `nano-it.hex`, `c3-en.bin`, `c3-it.bin` e `firmware.json`
con le versioni) vanno in `desktop/src/KLoud.Flasher/Firmware/`, non versionata (li incorpora
`KLoud.Flasher.Core`, così li hanno sia l'installer sia la pagina **Firmware** dell'app);
su Windows c'è `firmware\build-firmware.ps1`. esptool (il binario standalone di
Espressif, GPLv2) lo scarica, verificandone il checksum,
`desktop/packaging/fetch-esptool.sh <win|macos-arm64|macos-amd64>` in
`desktop/src/KLoud.Flasher/Tools/`. Poi:

```bash
dotnet run --project desktop/src/KLoud.Flasher
```

Pacchetti (l'installer del firmware separato e quelli combinati si compilano solo
in locale: la [release](#release) pubblica solo l'app):

- **Windows** (serve [Inno Setup 6](https://jrsoftware.org/isinfo.php)):
  `desktop\packaging\windows\build-windows.ps1 -Version 1.0.0` crea in `dist\`
  l'app portabile, `K-Loud-Firmware-1.0.0-win-x64.exe` (eseguibile unico, esptool
  incorporato ed estratto in `%LOCALAPPDATA%\K-Loud` al primo uso),
  `K-Loud-1.0.0-app-setup.exe` e `K-Loud-1.0.0-setup.exe`. I due installer nascono
  da `k-loud.iss` (`/DWithFirmware` per il combinato), hanno lo stesso `AppId` e
  installano per l'utente senza privilegi di amministratore; il combinato avvia
  l'installer del firmware alla fine e ne legge il codice di uscita
  (0 completato, 1 errore, 2 interrotto). Con `-AppOnly` compila solo l'app portabile
  e `K-Loud-1.0.0-app-setup.exe`, come fa la release.
- **macOS**: dopo `build-macos.sh`, `build-flasher-macos.sh osx-arm64 1.0.0` crea
  `K-Loud Firmware.app` (esptool in `Contents/MacOS`) e
  `K-Loud-Firmware-1.0.0-osx-arm64.dmg`; `build-pkg-macos.sh osx-arm64 1.0.0`
  mette le due app in `K-Loud-1.0.0-osx-arm64.pkg` (`pkgbuild` + `productbuild`,
  componenti non rilocabili in `/Applications`, uno script `postinstall` che apre
  l'installer del firmware nella sessione dell'utente).

## Release

Le release dell'app sono automatiche, con il workflow
[`release-app.yml`](https://github.com/AleksAttanasio/K-Loud/blob/develop/.github/workflows/release-app.yml).
Si avvia con un tag `app-vX.Y.Z` (i tag `vX.Y.Z` senza prefisso sono le
versioni della PCB):

```bash
git tag app-v1.0.0
```
```bash
git push origin app-v1.0.0
```

Il workflow:

1. compila i firmware su `ubuntu-latest` (`build-firmware.sh --setup`: Nano ed
   ESP32-C3, inglese e italiano);
2. compila in parallelo, con la versione presa dal tag (`-p:Version=X.Y.Z`,
   `<Version>` nel csproj vale solo per le build locali) e i firmware incorporati
   nella pagina **Firmware** dell'app:
    - `windows-latest`: test e `build-windows.ps1 -AppOnly` →
      `K-Loud-X.Y.Z-win-x64.exe` (portabile) e `K-Loud-X.Y.Z-app-setup.exe`;
    - `macos-15`, `osx-arm64` e `osx-x64` (cross-compilato): test (`net10.0`)
      e `build-macos.sh` → `K-Loud-X.Y.Z-osx-*.dmg`;
3. crea la release `K-Loud X.Y.Z` con questi quattro file e la segna come
   *Latest*. La pagina [Scarica](../download.md) del sito la legge con l'API di
   GitHub e sceglie il file dal nome: non cambiare questi nomi;
4. toglie gli eseguibili dalle release `app-v*` precedenti, aggiungendo una nota:
   lì restano solo gli archivi del sorgente.

Si rifiuta di pubblicare un tag più basso dell'ultimo `app-v*` esistente, per
non lasciare l'ultima versione senza binari. Per ripubblicare un tag esistente
c'è l'avvio manuale (*Actions → Release app → Run workflow*); con **publish**
spento l'avvio manuale compila solo gli artefatti del branch scelto, senza
pubblicare nulla (utile per provare gli installer).

I `.dmg` sono firmati ad-hoc e non notarizzati: al primo avvio macOS chiede
conferma (vedi [installazione su macOS](../app.md#macos)).

## Architettura

```mermaid
flowchart LR
    subgraph App[KLoud.App]
        UI[MainWindow + ViewModels]
        Tray[TrayIcon]
    end
    subgraph Core[KLoud.Core]
        Host[MixerHost<br/>thread MTA, tick 250 ms]
        Mixer
        Audio[CoreAudioBackend]
        Fg[ForegroundTracker]
        Keys[MediaKeys]
        Conn[SwitchableDeviceConnection]
        Ser[DeviceConnection<br/>porta COM]
        Ble[BleDeviceConnection<br/>Nordic UART]
        Proto[ProtocolParser / Writer]
        Cfg[ConfigStore]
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
```

| Componente | Ruolo |
|---|---|
| `Protocol/ProtocolParser`, `ProtocolWriter`, `DeviceMessages` | Parsing delle righe del device e formattazione dei comandi del [protocollo](protocol.md) |
| `Device/IDeviceConnection` | Astrazione comune ai trasporti: eventi messaggi/stato, `Send`, `Reconnect`; l'app dipende solo da questa |
| `Device/SwitchableDeviceConnection` | Usa il trasporto scelto in configurazione e lo sostituisce quando cambia, senza ricreare mixer e UI |
| `Device/DeviceConnection` | Trasporto seriale: thread dedicato, rilevamento porta, heartbeat `PING` ogni 5 s, riconnessione con backoff |
| `Device/BleDeviceConnection` | Trasporto BLE: scansione, GATT Nordic UART, stesso handshake, heartbeat e backoff (fino a 30 s) |
| `Device/NordicUart` | UUID del servizio, suddivisione delle scritture in blocchi da 20 byte, `LineAssembler` per ricomporre le righe dalle notifiche |
| `Audio/IAudioBackend`, `CoreAudioBackend` | Volumi master/microfono/suoni di sistema e sessioni per applicazione (NAudio) |
| `Mixing/Mixer` | Applica encoder e pulsanti, segue l'app attiva, invia al device solo i cambiamenti |
| `Mixing/MixerHost` | Esegue il mixer su un thread MTA dedicato (gli oggetti COM restano sempre sullo stesso thread), tick ogni 250 ms |
| `Mixing/VolumeMath` | Calcolo del nuovo volume da scatti, sensibilità, accelerazione e inversione |
| `Platform/ForegroundTracker` | Processo della finestra in primo piano (Win32) |
| `Platform/MediaKeys` | Invio dei tasti multimediali (Play/Pausa, traccia successiva/precedente) |
| `Platform/AutoStart` | Avvio automatico nella chiave `HKCU\...\Run`, senza privilegi amministrativi |
| `Config/AppConfig`, `ConfigStore` | Modello della configurazione e salvataggio JSON |
| `Localization/Strings`, `Loc` | Testi dell'interfaccia in inglese e italiano e lingua corrente (vedi [Localizzazione](#localizzazione)) |
| `KLoud.App` | Finestra (pagine Encoder e Impostazioni), drag & drop delle app (`Behaviors/AppDragDrop`), cache delle icone, tray, istanza singola |

### Flusso di un evento

1. Il device invia `E2:3` (encoder 2, tre scatti).
2. Il trasporto ricompone la riga e la passa a `ProtocolParser`; l'evento arriva
   a `MixerHost`, che lo accoda sul suo thread.
3. `Mixer` risolve il target del canale (per *Applicazione attiva* usa l'ultimo
   processo in primo piano con una sessione audio), calcola il nuovo volume con
   `VolumeMath.Apply` e lo imposta tramite `IAudioBackend`.
4. Al tick successivo il mixer confronta lo stato con quello già inviato e manda
   al device solo ciò che è cambiato (`V2:47:0`, eventuale `N2:...`).
5. `ChannelChanged` aggiorna l'anteprima del display nella UI.

Con l'`HELLO` del device lo stato inviato viene azzerato e il mixer rinvia
configurazione (`C`), nomi (`N`) e volumi (`V`) di tutti i canali.

### Calcolo del volume

```
nuovo = attuale + scatti × StepPercent × fattore / 100   (limitato a 0..1)
```

Con *Accelerazione* attiva il fattore dipende dal tempo trascorso dall'evento
precedente dello stesso encoder (il device aggrega gli scatti ogni ~20 ms):

| Intervallo | Fattore |
|---|---|
| < 40 ms | 4 |
| < 80 ms | 2,5 |
| < 150 ms | 1,5 |
| altrimenti | 1 |

*Inverti direzione* cambia il segno degli scatti prima del calcolo.

### Trasporti

| | Seriale (`DeviceConnection`) | BLE (`BleDeviceConnection`) |
|---|---|---|
| Ricerca | Porta configurata, altrimenti ultima porta funzionante e poi tutte le altre | Indirizzo salvato, altrimenti scansione dell'advertising (servizio NUS o nome `K-Loud`) |
| Handshake | `PING` → `PONG`, poi `HELLO` dal device | Abilitazione notifiche TX, `PING` → `PONG`, `HELLO` |
| Heartbeat | `PING` ogni 5 s | `PING` ogni 5 s |
| Dato salvato | `LastWorkingPort` | `LastBleAddress` |

Il device considera perso il collegamento dopo 12 s senza messaggi dal PC.

## Configurazione

`%APPDATA%\K-Loud\config.json`, scritto da `ConfigStore`. Se il file è corrotto
viene rinominato in `.bak` e si riparte dai default. Gli errori non gestiti
finiscono in `%APPDATA%\K-Loud\error.log`.

| Campo | Default | Significato |
|---|---|---|
| `Transport` | `Serial` | `Serial` (porta COM) o `Ble` |
| `PortName` | `auto` | Porta COM fissa o ricerca automatica |
| `LastWorkingPort`, `LastBleAddress` | — | Ultimo device trovato, provato per primo |
| `StartWithWindows` | `false` | Avvio automatico |
| `StartMinimized` | `true` | Avvio automatico solo nella tray |
| `Language` | `English` | Lingua dell'app: `English` o `Italian` |
| `Device.DimSeconds` / `OffSeconds` / `SleepMinutes` | 15 / 60 / 10 | Tempi dell'energy saver (comando `C`) |
| `Device.Contrast` | 200 | Luminosità dei display 1..255 |
| `Device.EnergySaverOnUsb` | `false` | Timeout attivi anche con USB |
| `Channels[0..3].Target` | `Master` | `Master`, `ActiveApplication`, `Applications`, `Microphone`, `SystemSounds` |
| `Channels[].Applications` | `[]` | Nomi processo per `Applications` |
| `Channels[].Label` | — | Nome alternativo sul display (max 16 caratteri) |
| `Channels[].StepPercent` | 2 | Punti percentuali per scatto (0,5–10) |
| `Channels[].Acceleration` | `true` | Accelerazione |
| `Channels[].Invert` | `false` | Inversione del verso |
| `Channels[].LongPress` | `MediaPlayPause` | `None`, `MediaPlayPause`, `MediaNextTrack`, `MediaPreviousTrack` |

## Localizzazione

L'interfaccia è in inglese per default, con l'italiano selezionabile da
*Settings → Language*. Tutti i testi stanno in
`KLoud.Core/Localization/Strings.cs`: due dizionari (`English`, `Italian`) con le
stesse chiavi, condivisi dall'app WPF e da quella Avalonia. Le varianti di
piattaforma hanno il suffisso `Windows` / `Mac` (es. `SettingsStartWithOsMac`).

- `Loc.Instance` è la lingua corrente: indicizzatore `Loc.Instance["Chiave"]`,
  `Format(chiave, args)` con la cultura della lingua (orari, decimali) ed
  evento `LanguageChanged`.
- Nelle viste i testi sono binding all'indicizzatore, uguali in XAML e AXAML:

    ```xml
    <TextBlock Text="{Binding [SettingsLanguage], Source={x:Static loc:Loc.Instance}}" />
    ```

    Al cambio di lingua `Loc` notifica `Item[]` e tutti i binding si aggiornano
    senza riavviare l'app.
- I testi costruiti nel codice (titolo della pagina, stato della connessione,
  messaggi di salvataggio, voci delle ComboBox `Option<T>`, menu della tray e
  della barra dei menu) si ricalcolano su `LanguageChanged`.
- `SettingsViewModel.Language` applica subito la lingua come anteprima; viene
  salvata in `config.json` con **Salva** e ripristinata da *Annulla modifiche*.
- Il `Mixer` gira su un altro thread e usa la lingua della configurazione
  salvata (`Strings.Get(config.Language, …)`) per i nomi generici inviati ai
  display (`DeviceMicrophone`, `DeviceSystem`, `DeviceActiveApp`).

Per aggiungere un testo: nuova chiave in entrambi i dizionari (il test
`LocalizationTests` fallisce se ne manca una), poi il binding nella vista.

## Test

```bash
dotnet test desktop/KLoud.sln
```

| File | Copertura |
|---|---|
| `ProtocolTests` | Parsing e formattazione dei messaggi |
| `NordicUartTests` | Suddivisione in blocchi da 20 byte e ricomposizione delle righe |
| `SwitchableDeviceConnectionTests` | Scelta e cambio del trasporto |
| `MixerTests` | Applicazione di encoder e pulsanti, sincronizzazione col device |
| `VolumeMathTests` | Passo, accelerazione, inversione, limiti |
| `ConfigTests` | Normalizzazione e salvataggio della configurazione |
| `SerialPortNamesTests` | Filtro e ordinamento delle porte `/dev/cu.*` su macOS |
| `LocalizationTests` | Stesse chiavi e segnaposto nelle due lingue, nomi per i display ASCII ≤ 16 caratteri, notifica del cambio di lingua |
| `FlasherTests` | Intel HEX, STK500 contro un bootloader simulato (ripiego sul vecchio bootloader, chip sbagliato, verifica, annullamento), avanzamento di esptool, rilevamento della porta, resoconto e sessione dell'autotest |

`Mixer` dipende solo da interfacce (`IAudioBackend`, `IForegroundTracker`,
`IMediaKeys`, `IDeviceLink`), quindi i test usano implementazioni finte senza
hardware né audio reale.

## Contribuire

- `main`: release stabili; `develop`: integrazione. Ogni `feature/*`, `bugfix/*`
  o `docs/*` parte da `develop` e lì viene mergiato.
- Commit secondo [Conventional Commits](https://www.conventionalcommits.org/)
  (`feat`, `fix`, `docs`, `chore`, `test`, `refactor`).
- Il sito di documentazione si aggiorna da solo a ogni push su `develop` che
  modifica `docs/` o `mkdocs.yml`. È bilingue (plugin `mkdocs-static-i18n`):
  ogni pagina ha la versione inglese `pagina.md` e quella italiana
  `pagina.it.md`, da aggiornare insieme. Anteprima locale:
  `pip install -r docs/requirements.txt && mkdocs serve`.
