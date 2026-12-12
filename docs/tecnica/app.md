# Documentazione tecnica dell'applicazione

Sorgenti in [`desktop/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/desktop):
app WPF in C# per **.NET 10** (`net10.0-windows10.0.19041.0`, quindi Windows 10
2004 o successivo). Per l'uso vedi il [manuale dell'applicazione](../app.md).

| Progetto | Contenuto |
|---|---|
| `src/KLoud.Core` | Logica senza UI: protocollo, trasporti, audio, mixer, configurazione, integrazione con Windows |
| `src/KLoud.App` | UI WPF (MVVM), icona nella tray, istanza singola. Produce `K-Loud.exe` |
| `tests/KLoud.Core.Tests` | Test xUnit di `KLoud.Core` |

Dipendenze NuGet: **NAudio.Wasapi** (Core Audio API), **System.IO.Ports**
(seriale); il trasporto BLE usa le API WinRT `Windows.Devices.Bluetooth`
incluse nel target framework.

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

1. esegue i test e il `dotnet publish` single-file qui sopra, con la versione
   presa dal tag (`-p:Version=X.Y.Z`, `<Version>` nel csproj vale solo per le
   build locali);
2. crea la release `K-Loud X.Y.Z` con `K-Loud-X.Y.Z-win-x64.exe` e la segna come
   *Latest*;
3. toglie gli eseguibili dalle release `app-v*` precedenti, aggiungendo una nota:
   lì restano solo gli archivi del sorgente.

Si rifiuta di pubblicare un tag più basso dell'ultimo `app-v*` esistente, per
non lasciare l'ultima versione senza binari. Per ripubblicare un tag esistente
c'è l'avvio manuale (*Actions → Release app → Run workflow*).

Per ora la release è solo per Windows: l'app usa WPF e API di Windows (Core
Audio, Bluetooth LE WinRT), quindi una versione macOS richiede prima un porting.
La matrice del job `build` è già predisposta per aggiungere `osx-x64` e
`osx-arm64` con i relativi `.dmg`.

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
| `Protocol/ProtocolParser`, `ProtocolWriter`, `DeviceMessages` | Parsing delle righe del device e formattazione dei comandi del [protocollo](protocollo.md) |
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

`Mixer` dipende solo da interfacce (`IAudioBackend`, `IForegroundTracker`,
`IMediaKeys`, `IDeviceLink`), quindi i test usano implementazioni finte senza
hardware né audio reale.

## Contribuire

- `main`: release stabili; `develop`: integrazione. Ogni `feature/*`, `bugfix/*`
  o `docs/*` parte da `develop` e lì viene mergiato.
- Commit secondo [Conventional Commits](https://www.conventionalcommits.org/)
  (`feat`, `fix`, `docs`, `chore`, `test`, `refactor`).
- Il sito di documentazione si aggiorna da solo a ogni push su `develop` che
  modifica `docs/` o `mkdocs.yml`.
