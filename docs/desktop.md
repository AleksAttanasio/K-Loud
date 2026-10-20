# App desktop (Windows)

App WPF in `desktop/` (.NET 10, Windows 10 versione 2004 o successiva / Windows 11).
Gira in background con un'icona nell'area di notifica, riceve gli eventi del
device via Bluetooth e regola i volumi tramite le Core Audio API di Windows.

Supporta entrambe le varianti del device, scegliendo il trasporto nelle
Impostazioni:

| Variante | Trasporto | Collegamento |
|---|---|---|
| Arduino Nano + HC-05 | **Seriale / porta COM** (Bluetooth classico SPP), default | Associazione in Windows, poi porta COM |
| ESP32-C3 SuperMini | **Bluetooth LE** (servizio Nordic UART) | Nessuna associazione e nessuna porta COM |

## Compilazione

Requisito: [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
dotnet build desktop/KLoud.sln
```
```bash
dotnet test desktop/KLoud.sln
```

Eseguibile singolo, senza bisogno di installare il runtime .NET:

```bash
dotnet publish desktop/src/KLoud.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

Copia `publish/K-Loud.exe` in una cartella stabile (es. `%LOCALAPPDATA%\K-Loud`)
**prima** di attivare l'avvio automatico: il registro punta al percorso dell'eseguibile.

## Primo collegamento

### Variante Nano (porta COM)

1. Accendi il device. In Windows: **Impostazioni → Bluetooth e dispositivi → Aggiungi dispositivo → Bluetooth**, scegli **K-Loud** (PIN impostato sull'HC-05, default `1234`).
2. Windows crea due porte COM. Quella giusta è la porta **in uscita**: *Altre impostazioni Bluetooth → Porte COM*, riga "Uscita" con nome K-Loud.
3. Avvia `K-Loud.exe`. Con la porta su `auto` l'app prova prima l'ultima porta funzionante, poi tutte le altre (invia `PING`, attende `PONG`). Per un collegamento più rapido imposta la porta esatta nel pannello **Impostazioni**.

### Variante ESP32-C3 (Bluetooth LE)

Il BLE non crea porte COM e il device non va aggiunto da *Bluetooth e
dispositivi*: l'app lo trova e si collega da sola.

1. Verifica che il Bluetooth del PC sia acceso e accendi il device: i display
   mostrano `Attesa BT...`.
2. Avvia `K-Loud.exe`, apri **Impostazioni → Connessione Bluetooth** e scegli
   il trasporto **Bluetooth LE (ESP32-C3)**, poi **Salva**.
3. L'app cerca l'advertising del device (servizio Nordic UART o nome `K-Loud`),
   si collega, abilita le notifiche e invia `PING`; alla risposta il device manda
   `HELLO` e l'app gli rinvia nomi, volumi e configurazione. La barra di stato
   mostra *Connesso (BLE)*.
4. L'indirizzo del device viene salvato (`LastBleAddress` in `config.json`) e
   provato per primo ai collegamenti successivi; se non risponde l'app torna a
   cercare con una scansione. Con più K-Loud accesi l'app si collega al primo
   trovato: cancella `LastBleAddress` per cambiarlo.

Se il device va in deep sleep non è più visibile: l'app continua a cercarlo con
backoff (fino a 30 s fra un tentativo e l'altro) e si ricollega da sola quando
lo risvegli ruotando un encoder. *Riconnetti* forza subito una nuova ricerca.

## Uso

La finestra ha una barra laterale (comprimibile con «) con le pagine **Encoder**
e **Impostazioni** e, in basso, il pulsante **Salva**.

### Pagina Encoder
In basso c'è il **pool delle app con audio**: le applicazioni che hanno una
sessione audio attiva, con icona e nome, aggiornato ogni 2 secondi.

- **Trascina** un'icona dal pool su un encoder per assegnargli l'app. Se l'encoder
  controllava altro passa ad *App specifiche*. La stessa app può essere assegnata
  a più encoder.
- Trascina un'app da un encoder a un altro per spostarla, oppure sul pool (o usa ✕)
  per toglierla.
- Le app assegnate ma non in esecuzione appaiono semitrasparenti.

Per ciascuno dei 4 encoder:

| Opzione | Descrizione |
|---|---|
| **Controlla** | *Volume generale*, *Applicazione attiva*, *App specifiche*, *Microfono*, *Suoni di sistema* |
| **Applicazioni** | Solo per *App specifiche*: una o più app trascinate dal pool; con più app il volume viene applicato a tutte |
| **Opzioni** ▾ | Le voci seguenti sono nel pannello comprimibile della card |
| **Nome sul display** | Testo alternativo (max 16 caratteri) |
| **Sensibilità** | Punti percentuali per scatto (0,5 – 10%) |
| **Accelerazione** | Ruotando velocemente il passo aumenta fino a ×4 |
| **Inverti direzione** | Per encoder montati al contrario |
| **Pressione lunga** | Nessuna, Play/Pausa, Traccia successiva/precedente. La pressione breve fa sempre mute/unmute |

L'anteprima nera mostra in tempo reale ciò che compare sull'OLED.

**Applicazione attiva**: segue la finestra in primo piano, ma solo se quell'app ha
una sessione audio. Passando a una finestra senza audio (es. Esplora risorse o la
finestra di K-Loud stessa) l'encoder continua a controllare l'ultima app valida.

### Pagina Impostazioni
- **Trasporto**: *Seriale / porta COM* (variante Nano, default) oppure *Bluetooth LE* (variante ESP32-C3). Cambiandolo e salvando, l'app chiude il collegamento corrente e cerca il device con il nuovo trasporto.
- **Porta seriale** (solo trasporto seriale): `auto` o la porta COM dell'HC-05; *Riconnetti* forza una nuova ricerca.
- **Avvio**: avvio automatico con Windows (chiave `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, nessun privilegio amministrativo) e avvio silenzioso nella tray.
- **Display e risparmio energetico**: tempi di attenuazione, spegnimento display e deep sleep, luminosità, risparmio anche con USB. Inviati al device e salvati nella sua EEPROM (Nano) o NVS (ESP32-C3).

Le modifiche diventano effettive con **Salva**; *Annulla modifiche*
torna all'ultima configurazione salvata.

### Tray
- Chiudere la finestra **non** termina l'app: resta nell'area di notifica.
- Click sull'icona: apre la finestra. Tasto destro: *Apri*, *Riconnetti dispositivo*, *Esci*.
- Il tooltip mostra stato della connessione e batteria.
- Avviare `K-Loud.exe` una seconda volta riapre la finestra dell'istanza già attiva.

## File

| Percorso | Contenuto |
|---|---|
| `%APPDATA%\K-Loud\config.json` | Configurazione (se corrotta viene salvata come `.bak` e si riparte dai default) |
| `%APPDATA%\K-Loud\error.log` | Errori non gestiti |

## Architettura

| Componente | Ruolo |
|---|---|
| `KLoud.Core/Protocol` | Parser e writer del [protocollo](protocol.md) |
| `KLoud.Core/Device/IDeviceConnection` | Astrazione comune ai trasporti: eventi messaggi/stato, `Send`, `Reconnect`; l'app dipende solo da questa |
| `KLoud.Core/Device/SwitchableDeviceConnection` | Usa il trasporto scelto in configurazione e lo sostituisce quando cambia, senza ricreare mixer e UI |
| `KLoud.Core/Device/DeviceConnection` | Trasporto seriale: thread dedicato, rilevamento porta, heartbeat `PING` ogni 5 s, riconnessione con backoff |
| `KLoud.Core/Device/BleDeviceConnection` | Trasporto BLE (API WinRT `Windows.Devices.Bluetooth`): scansione, GATT Nordic UART, stesso handshake, heartbeat e backoff |
| `KLoud.Core/Device/NordicUart` | UUID del servizio, suddivisione delle scritture in blocchi da 20 byte, `LineAssembler` per ricomporre le righe dalle notifiche |
| `KLoud.Core/Audio/CoreAudioBackend` | Volumi master/microfono e sessioni per applicazione (NAudio) |
| `KLoud.Core/Mixing/Mixer` | Applica encoder e pulsanti, segue l'app attiva, invia al device solo i cambiamenti |
| `KLoud.Core/Mixing/MixerHost` | Esegue il mixer su un thread MTA dedicato (oggetti COM sempre sullo stesso thread), tick ogni 250 ms |
| `KLoud.App` | UI WPF (MVVM), tray icon, istanza singola, avvio automatico |
