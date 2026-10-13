# Protocollo seriale K-Loud

Il device (Arduino Nano + HC-05) e l'app desktop comunicano tramite il profilo
Bluetooth SPP: su Windows l'HC-05 appare come porta COM.

- Baud rate HC-05 ↔ Nano: **38400 8N1**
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
| `C:<dim>:<off>:<sleep>:<contrast>:<usbSaver>` | `C:15:60:10:200:0` | Configurazione energy saver: secondi prima dell'attenuazione, secondi prima dello spegnimento display, minuti prima del deep sleep, contrasto 1..255, `usbSaver` = 1 per applicare i timeout anche con USB collegato. `0` disabilita il singolo timeout. Salvata in EEPROM. |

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
