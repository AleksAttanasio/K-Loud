# Protocollo di comunicazione

Il device e l'app desktop si scambiano righe di testo. Il trasporto dipende
dalla variante hardware:

- **Arduino Nano + HC-05**: profilo Bluetooth SPP, su Windows l'HC-05 appare
  come porta COM. Baud rate HC-05 ↔ Nano: **38400 8N1**.
- **ESP32-C3**: Bluetooth Low Energy, servizio Nordic UART (vedi
  [Trasporto BLE](#trasporto-ble-esp32-c3)).

I messaggi sono identici nelle due varianti:

- Messaggi in **ASCII**, uno per riga, terminati da `\n` (il `\r` viene ignorato)
- Lunghezza massima di una riga: **31 caratteri** (escluso `\n`); righe più lunghe vengono scartate
- Indice canale `<i>`: **1..4** (encoder/display da sinistra a destra)
- Valori sconosciuti o malformati vengono ignorati senza risposta

## Device → PC

| Messaggio | Esempio | Significato |
|---|---|---|
| `HELLO K-Loud <ver>` | `HELLO K-Loud 1.0.0` | Inviato all'avvio, al risveglio dal deep sleep e quando il collegamento BT si stabilisce. Il PC deve rinviare tutto lo stato (`C`, `N`, `V`). |
| `PONG` | `PONG` | Risposta a `PING`. |
| `E<i>:<delta>` | `E2:-3` | Rotazione dell'encoder `<i>` di `<delta>` scatti (positivo = orario). Gli scatti vengono aggregati, al massimo un messaggio per canale ogni ~20 ms. |
| `B<i>:S` | `B1:S` | Pressione breve del pulsante dell'encoder `<i>`. |
| `B<i>:L` | `B1:L` | Pressione lunga (≥ 600 ms). |
| `P:<mV>:<usb>:<pct>` | `P:3912:0:71` | Stato alimentazione: tensione batteria in mV, `usb` = 1 se alimentato/in carica, percentuale stimata. Inviato ogni 30 s e quando cambia lo stato USB. |

> Il primo input ricevuto mentre i display sono spenti serve solo a risvegliare
> il device e **non** genera eventi `E`/`B`.

## PC → Device

| Messaggio | Esempio | Significato |
|---|---|---|
| `PING` | `PING` | Keep-alive / rilevamento device. Risposta: `PONG`. |
| `N<i>:<nome>` | `N1:Spotify` | Nome mostrato sul display `<i>` (max 16 caratteri ASCII stampabili). |
| `V<i>:<vol>:<mute>` | `V1:65:0` | Volume 0..100 e stato mute (0/1). `vol = -1` indica target non disponibile (es. app non in esecuzione). |
| `C:<dim>:<off>:<sleep>:<contrast>:<usbSaver>` | `C:15:60:10:200:0` | Configurazione energy saver: secondi prima dell'attenuazione, secondi prima dello spegnimento display, minuti prima del deep sleep, contrasto 1..255, `usbSaver` = 1 per applicare i timeout anche con USB collegato. `0` disabilita il singolo timeout. Salvata in EEPROM (Nano) o nella NVS (ESP32-C3). |

## Sequenza tipica

```
PC  → PING
DEV → PONG
DEV → HELLO K-Loud 1.0.0
PC  → C:15:60:10:200:0
PC  → N1:Master       PC → V1:40:0
PC  → N2:Chrome       PC → V2:80:0
...
DEV → E1:2            (l'utente ruota l'encoder 1)
PC  → V1:44:0         (il PC applica e conferma il nuovo volume)
```

La sensibilità degli encoder (passo % per scatto, accelerazione, inversione)
è gestita interamente dall'app desktop: il device invia solo gli scatti.

Il protocollo non ha una lingua: i testi che il firmware disegna da solo
(schermata di attesa, *non attivo*, batteria scarica) dipendono dalla
[lingua del firmware](firmware.md#lingua-dei-display), mentre i nomi (`N`) li
sceglie l'app.

## Trasporto BLE (ESP32-C3)

La variante ESP32-C3 espone come **K-Loud** il servizio *Nordic UART Service*
(NUS), lo standard di fatto per una seriale su BLE:

| | UUID | Proprietà |
|---|---|---|
| Servizio | `6E400001-B5A3-F393-E0A9-E50E24DCCA9E` | |
| RX (PC → device) | `6E400002-B5A3-F393-E0A9-E50E24DCCA9E` | Write, Write Without Response |
| TX (device → PC) | `6E400003-B5A3-F393-E0A9-E50E24DCCA9E` | Notify |

- Il PC si abbona alle notifiche di TX (scrivendo il descrittore CCCD) e scrive
  le righe su RX. Una riga può arrivare spezzata su più scritture o notifiche:
  il ricevente deve accumulare i byte fino a `\n`, come sulla seriale.
- Il device invia notifiche da al massimo **20 byte** (MTU di default), quindi
  funziona senza negoziare un MTU più grande.
- Dopo la connessione il device attende il primo messaggio del PC (di solito
  `PING`) e risponde con `HELLO`, come nella variante seriale.
- Alla disconnessione il device torna subito in advertising. In deep sleep non è
  visibile: si risveglia ruotando un encoder.
- Non è richiesto l'accoppiamento (pairing): il device accetta un PC alla volta.

## Autotest su USB

Dalla versione 1.1.0 i due firmware ascoltano anche sulla **seriale USB** della
scheda (Nano: `Serial` hardware su D0/D1; ESP32-C3: USB CDC nativa), a
**115200 baud**. La usa solo l'[installer del firmware](firmware.md#installer-del-firmware)
per controllare i componenti dopo la scrittura; il protocollo Bluetooth sopra
non cambia.

| PC → device | Significato |
|---|---|
| `TEST` | Entra in modalità test: risparmio energetico sospeso, ogni display mostra `TEST CHn` con una cornice lungo il bordo, poi il resoconto qui sotto. Rinviandolo si ripete il resoconto. |
| `TEST:END` | Esce dalla modalità test (risposta `T:BYE`). |

Resoconto, una riga per controllo, chiuso da `T:END`:

| Riga | Significato |
|---|---|
| `T:FW:<ver>:<nano\|c3>:<en\|it>` | Versione del firmware, scheda e lingua dei display |
| `T:MUX:OK\|FAIL` | Il TCA9548A risponde a 0x70 |
| `T:OLED<i>:OK\|FAIL` | L'SSD1306 risponde a 0x3C sul canale `<i>` (1..4) del multiplexer |
| `T:MCP:OK\|FAIL` | Solo ESP32-C3: il MCP23017 risponde a 0x20 |
| `T:BLE:OK\|FAIL` | Solo ESP32-C3: stack BLE avviato |
| `T:BT:<alim>:<state>` | Solo Nano: alimentazione dell'HC-05 (D13) e pin STATE. Indicativo: in modalità dati l'HC-05 non risponde ai comandi AT |
| `T:PWR:<mV>:<usb>` | Tensione della batteria e USB di ricarica (ingresso del TP4056). Informativo: con la sola USB della scheda la batteria può mancare |

In modalità test gli eventi di encoder e pulsanti arrivano anche sulla USB, nello
stesso formato del Bluetooth (`E<i>:<delta>`, `B<i>:S|L`), così l'installer può
provare ogni manopola.
