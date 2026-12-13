# Manuale dell'applicazione

L'app **K-Loud** per Windows (Windows 10 versione 2004 o successiva, Windows 11)
e per macOS (14.2 Sonoma o successivo, Intel e Apple Silicon) gira in background
con un'icona nell'area di notifica o nella barra dei menu, riceve gli eventi del
dispositivo via Bluetooth e regola i volumi delle applicazioni. Le due versioni
hanno le stesse pagine e le stesse funzioni.

Supporta tutte le varianti del dispositivo, scegliendo il trasporto nelle
Impostazioni:

| Variante | Trasporto | Collegamento |
|---|---|---|
| Arduino Nano + HC-05 (cablato o PCB) | **Seriale / porta COM** (Bluetooth classico SPP), default | Associazione in Windows, poi porta COM |
| ESP32-C3 SuperMini | **Bluetooth LE** (servizio Nordic UART) | Nessuna associazione e nessuna porta COM |

## Installazione

L'[ultima release](https://github.com/AleksAttanasio/K-Loud/releases/latest)
contiene installer separati per l'app e per il firmware del device, e installer
combinati che installano entrambi:

| | Windows 10 2004+ / 11 | macOS 14.2+ (`arm64` Apple Silicon, `x64` Intel) |
|---|---|---|
| **App + firmware** (device nuovo) | `K-Loud-X.Y.Z-setup.exe` | `K-Loud-X.Y.Z-osx-arm64.pkg` / `…-osx-x64.pkg` |
| **Solo app** | `K-Loud-X.Y.Z-app-setup.exe`, oppure il portabile `K-Loud-X.Y.Z-win-x64.exe` | `K-Loud-X.Y.Z-osx-arm64.dmg` / `…-osx-x64.dmg` |
| **Solo firmware** | `K-Loud-Firmware-X.Y.Z-win-x64.exe` | `K-Loud-Firmware-X.Y.Z-osx-arm64.dmg` / `…-osx-x64.dmg` |

L'**installer del firmware** chiede la scheda (Arduino Nano o ESP32-C3) e la
lingua dei display, chiede di scollegare il device e di ricollegarlo con il cavo
USB, ne trova da solo la porta, scrive il firmware e poi prova i componenti
(display, multiplexer, manopole…). Puoi saltare il test, ignorarne gli errori e
concludere, oppure interrompere in qualsiasi passo. Dettagli nella
[documentazione del firmware](technical/firmware.md#installer-del-firmware).

Solo l'ultima release contiene gli eseguibili: le versioni precedenti si
ottengono compilando l'archivio sorgente allegato alla loro release (vedi
[compilazione](technical/app.md#compilazione)).

### Windows

**Installer** (`K-Loud-X.Y.Z-setup.exe` o `K-Loud-X.Y.Z-app-setup.exe`): avvialo e
segui i passi. Installa K-Loud per l'utente corrente senza privilegi di
amministratore (in `%LOCALAPPDATA%\Programs\K-Loud`), con un collegamento nel menu
Start e, se vuoi, sul desktop. L'installer combinato aggiunge anche *Installer
del firmware K-Loud* al menu Start e, se *Installa ora il firmware sul K-Loud* è
spuntato, lo avvia subito dopo la copia dei file: tieni a portata di mano il cavo
USB. Se interrompi l'installer del firmware K-Loud resta installato e puoi
lanciarlo più tardi dal menu Start. Si disinstalla da *Impostazioni → App*.

I file non sono firmati con un certificato di firma del codice: se SmartScreen
li blocca premi **Ulteriori informazioni → Esegui comunque**.

**Versione portabile** (`K-Loud-X.Y.Z-win-x64.exe`): un unico eseguibile che non
richiede installazione né il runtime .NET; rinominalo pure in `K-Loud.exe`.

1. Copia `K-Loud.exe` in una cartella stabile, ad esempio `%LOCALAPPDATA%\K-Loud`.
2. Avvialo con un doppio click: si apre la finestra principale. Chiudendola
   l'app resta attiva nell'area di notifica.
3. Se vuoi che parta con Windows attiva **Avvio automatico** nella pagina
   *Impostazioni* e premi **Salva**. Con *Avvio silenzioso* (default) all'avvio
   di Windows compare solo l'icona nella tray.

!!! warning
    Sposta l'eseguibile nella cartella definitiva **prima** di attivare l'avvio
    automatico: il registro di Windows punta al percorso del file.

Per disinstallare: disattiva l'avvio automatico, chiudi l'app da *Esci* nel menu
della tray e cancella l'eseguibile e la cartella `%APPDATA%\K-Loud`.

### macOS

**Installer combinato** (`K-Loud-X.Y.Z-osx-*.pkg`): copia **K-Loud** e **K-Loud
Firmware** in *Applicazioni* e alla fine apre l'installer del firmware. Il
pacchetto non è firmato con un Developer ID: se macOS lo blocca apri
*Impostazioni di Sistema → Privacy e sicurezza* e premi **Apri comunque**. Le app
installate così si aprono senza altre conferme; restano validi i permessi del
punto 3 qui sotto.

**Solo firmware** (`K-Loud-Firmware-X.Y.Z-osx-*.dmg`): apri il `.dmg` e avvia
*K-Loud Firmware* direttamente da lì (conferma il primo avvio come al punto 2).

**Solo app**: scarica il `.dmg` adatto al tuo Mac (menu  → *Informazioni su questo Mac*):

| Mac | File |
|---|---|
| Apple Silicon (M1, M2, M3, M4…) | `K-Loud-X.Y.Z-osx-arm64.dmg` |
| Intel | `K-Loud-X.Y.Z-osx-x64.dmg` |

1. Apri il `.dmg` e trascina **K-Loud** in **Applicazioni**.
2. L'app è firmata ad-hoc ma non notarizzata da Apple, quindi al primo avvio
   macOS la blocca. Apri *Impostazioni di Sistema → Privacy e sicurezza* e
   premi **Apri comunque** accanto al messaggio su K-Loud (oppure, da Terminale,
   `xattr -dr com.apple.quarantine /Applications/K-Loud.app`).
3. Concedi i permessi che macOS chiede:
    - **Bluetooth**: per la variante ESP32-C3 (Bluetooth LE);
    - **Registrazione audio di sistema**: per regolare il volume delle singole
      app (senza questo permesso funzionano solo Master, Microfono e Suoni di sistema);
    - **Accessibilità** (*Privacy e sicurezza → Accessibilità*): per Play/Pausa e
      brano successivo/precedente con la pressione lunga.
4. Chiudendo la finestra l'app resta nella barra dei menu e sparisce dal Dock.
   **Avvio automatico** nella pagina *Impostazioni* crea un LaunchAgent
   (`~/Library/LaunchAgents/com.kloud.app.plist`).

Il volume per-app usa i *process tap* di Core Audio: finché un'app è al 100% e
non è muta il suo audio non passa da K-Loud.

Per disinstallare: disattiva l'avvio automatico, chiudi l'app da *Esci* nel menu
della barra dei menu, sposta K-Loud nel Cestino e cancella
`~/Library/Application Support/K-Loud`.

## Lingua

L'app è in **inglese** per default. Per passare all'italiano apri **Settings →
Language** e scegli **Italiano**: tutta l'interfaccia, il menu della tray / barra
dei menu e i tooltip cambiano subito. Premi **Salva** per mantenere la scelta
(*Annulla modifiche* torna alla lingua precedente).

Anche i nomi generici che l'app invia ai display (*Microfono*, *Sistema*,
*App attiva*) seguono la lingua salvata. I messaggi propri del firmware
(*Attesa BT...*, *non attivo*, *Batteria scarica*…) si scelgono quando installi
il firmware: vedi [lingua dei display](technical/firmware.md#lingua-dei-display).

## Primo collegamento

### Variante Nano (porta COM)

1. Accendi il device. In Windows: **Impostazioni → Bluetooth e dispositivi → Aggiungi dispositivo → Bluetooth**, scegli **K-Loud** (PIN impostato sull'HC-05, default `1234`).
2. Windows crea due porte COM. Quella giusta è la porta **in uscita**: *Altre impostazioni Bluetooth → Porte COM*, riga "Uscita" con nome K-Loud.

Su macOS associa **K-Loud** da *Impostazioni di Sistema → Bluetooth*: compare la
porta `/dev/cu.K-Loud` (o col nome del modulo, es. `/dev/cu.HC-05`), che con
`auto` viene provata per prima.
3. Avvia `K-Loud.exe`. Con la porta su `auto` l'app prova prima l'ultima porta funzionante, poi tutte le altre (invia `PING`, attende `PONG`). Per un collegamento più rapido imposta la porta esatta nel pannello **Impostazioni**.

### Variante ESP32-C3 (Bluetooth LE)

Il BLE non crea porte COM e il device non va aggiunto da *Bluetooth e
dispositivi*: l'app lo trova e si collega da sola.

1. Verifica che il Bluetooth del PC sia acceso e accendi il device: i display
   mostrano `Attesa BT...` (`Waiting for BT` con il firmware in inglese).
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

![Pagina Encoder: quattro card, una per manopola, e in basso il pool delle app con audio](images/app/encoder.png){ data-gallery="app" }

In alto ci sono le quattro card degli encoder, ognuna con l'anteprima del display.
In basso c'è il **pool delle app con audio**: le applicazioni che hanno una
sessione audio attiva, con icona e nome, aggiornato ogni 2 secondi.

- **Trascina** un'icona dal pool su un encoder per assegnargli l'app. Se l'encoder
  controllava altro passa ad *App specifiche*. La stessa app può essere assegnata
  a più encoder.
- Trascina un'app da un encoder a un altro per spostarla, oppure sul pool (o usa ✕)
  per toglierla.
- Le app assegnate ma non in esecuzione appaiono semitrasparenti.

![Card di un encoder con il pannello Opzioni aperto: nome sul display, sensibilità, accelerazione, inversione del verso e pressione lunga](images/app/opzioni.png){ .kl-side data-gallery="app" }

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

![Pagina Impostazioni: connessione Bluetooth, avvio, display e risparmio energetico](images/app/impostazioni.png){ data-gallery="app" }

- **Lingua**: *English* (default) o *Italiano*, vedi [Lingua](#lingua).
- **Trasporto**: *Seriale / porta COM* (variante Nano, default) oppure *Bluetooth LE* (variante ESP32-C3). Cambiandolo e salvando, l'app chiude il collegamento corrente e cerca il device con il nuovo trasporto.
- **Porta seriale** (solo trasporto seriale): `auto` o la porta COM dell'HC-05; *Riconnetti* forza una nuova ricerca.
- **Avvio**: avvio automatico con Windows (chiave `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, nessun privilegio amministrativo) o con macOS (LaunchAgent) e avvio silenzioso nella tray / barra dei menu.
- **Display e risparmio energetico**: tempi di attenuazione, spegnimento display e deep sleep, luminosità, risparmio anche con USB. Inviati al device e salvati nella sua EEPROM (Nano) o NVS (ESP32-C3).

Le modifiche diventano effettive con **Salva**; *Annulla modifiche*
torna all'ultima configurazione salvata.

### Pagina Firmware

La stessa procedura dell'installer del firmware, dentro l'app: scegli la scheda
(Arduino Nano o ESP32-C3 SuperMini) e la lingua dei display, premi **Avanti**,
scollega il K-Loud e ricollegalo con il cavo USB. L'app trova la nuova porta
seriale, scrive il firmware e poi fa il test dei componenti (multiplexer,
display, espansore e Bluetooth, alimentazione; poi controlli tu i display e giri
e premi ogni manopola). **Salta test** salta tutto il test, **Ignora errori e
concludi** lo chiude anche con controlli falliti, **Interrompi** ferma la
procedura in qualunque passo (dopo una conferma). Mentre la procedura è in corso
l'app non apre le porte seriali del dispositivo; alla fine **Installa su un altro device**
ricomincia.

### Tray
- Chiudere la finestra **non** termina l'app: resta nell'area di notifica.
- Click sull'icona: apre la finestra. Tasto destro: *Apri*, *Riconnetti dispositivo*, *Esci*.
- Il tooltip mostra stato della connessione e batteria.
- Avviare `K-Loud.exe` una seconda volta riapre la finestra dell'istanza già attiva.
- Su macOS l'icona è nella barra dei menu, con lo stesso menu; anche un click sull'icona nel Dock o una nuova apertura dell'app riaprono la finestra.

## File

| Percorso | Contenuto |
|---|---|
| `%APPDATA%\K-Loud\config.json` | Configurazione (se corrotta viene salvata come `.bak` e si riparte dai default) |
| `%APPDATA%\K-Loud\error.log` | Errori non gestiti |

Su macOS gli stessi file sono in `~/Library/Application Support/K-Loud/`.

Per la struttura interna dell'app vedi la [documentazione tecnica](technical/app.md).
