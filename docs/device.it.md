# Manuale del dispositivo

Questa pagina descrive come si usa K-Loud una volta montato e programmato. Il
comportamento è lo stesso per tutte le varianti; le poche differenze della
versione ESP32-C3 sono segnalate.

![K-Loud visto dall'alto: i quattro display e, sotto, le manopole da 1 a 4 da sinistra a destra](images/scocca/02_dall_alto.png){ data-gallery="device" }

## Comandi

| Elemento | Funzione |
|---|---|
| **Manopole 1–4** (da sinistra a destra) | Ruotando regolano il volume di ciò che è assegnato al canale nell'app |
| **Pressione breve** di una manopola | Mute / unmute del canale |
| **Pressione lunga** (≥ 0,6 s) | Azione scelta nell'app: Play/Pausa (default), traccia successiva, traccia precedente o nessuna |
| **Interruttore** | Accende e spegne il dispositivo. Da spento la batteria si ricarica comunque se l'USB è collegato |
| **USB-C del caricatore** | Ricarica la batteria e alimenta il dispositivo |

Il passo del volume per ogni scatto, l'accelerazione con la rotazione veloce e
l'inversione del verso si impostano per ciascuna manopola nell'app (vedi
[pagina Encoder](app.md#pagina-encoder)).

![La scocca di K-Loud: interruttore e USB-C del caricatore sono sul lato destro](images/scocca/01_assemblato.png){ data-gallery="device" }

## Display

Ogni canale ha il suo display OLED. I testi qui sotto sono quelli del firmware
in italiano; con il firmware in inglese (default, vedi [lingua dei display](technical/firmware.md#lingua-dei-display))
si leggono *Waiting for BT*, *inactive*, *Low battery / Plug in USB*.

**In attesa del PC** — all'accensione e quando il collegamento Bluetooth cade:

<div class="grid" markdown>

![Schermata di attesa: K-Loud, CH1, Attesa BT... e l'icona della batteria](images/display/it/waiting.svg){ data-gallery="display" }

![Schermata di attesa con l'USB collegato: l'icona della batteria mostra un +](images/display/it/waiting-usb.svg){ data-gallery="display" }

</div>

A destra in basso c'è l'icona della batteria, riempita in proporzione alla
carica; con l'USB collegato mostra un **+** (in carica).

**Collegato** — in alto il nome dell'applicazione (o il nome personalizzato
scelto nell'app, al massimo 16 caratteri), a destra il volume; sotto una barra:

| Display | Indicazione | Significato |
|---|---|---|
| ![Spotify 65%](images/display/it/volume.svg){ .kl-oled } | `65%` e barra piena fino al livello | Volume attuale |
| ![Discord MUTE](images/display/it/mute.svg){ .kl-oled } | `MUTE` e barra tratteggiata | Canale silenziato: la barra mostra il livello che tornerà con l'unmute |
| ![Spotify non attivo](images/display/it/inactive.svg){ .kl-oled } | `--` e scritta *non attivo* | Il target non è disponibile (es. applicazione assegnata ma non in esecuzione) |
| ![Nome non ancora ricevuto](images/display/it/no-name.svg){ .kl-oled } | `---` al posto del nome | Il PC non ha ancora inviato il nome del canale |

**Batteria scarica** — sotto 3,4 V senza USB compare per 3 secondi
`Batteria scarica / Collega l'USB`, poi il dispositivo va in deep sleep.

![Batteria scarica / Collega l'USB](images/display/it/low-battery.svg){ .kl-oled data-gallery="display" }

## Collegamento al PC

Il dispositivo non ha impostazioni proprie da toccare: è l'app per Windows a
decidere cosa controlla ogni manopola, e i tempi del risparmio energetico e la
luminosità vengono inviati dall'app e memorizzati nel dispositivo (EEPROM o NVS),
quindi restano anche senza PC.

- **Nano / PCB (HC-05)**: il dispositivo va associato una volta in Windows con il
  PIN (default `1234`), poi l'app lo trova da sola sulla porta COM.
- **ESP32-C3 (Bluetooth LE)**: nessuna associazione, l'app lo trova da sola.

I dettagli sono nel [manuale dell'applicazione](app.md#primo-collegamento).
Quando il collegamento si stabilisce i display passano dalla schermata di attesa
a nomi e volumi dei canali.

## Risparmio energetico

Senza input dalle manopole il dispositivo riduce i consumi in quattro stadi. I
tempi sono configurabili nell'app (*Impostazioni → Display e risparmio
energetico*); `0` disattiva il singolo stadio.

| Stato | Quando (default) | Cosa succede |
|---|---|---|
| **Attivo** | Ultimo input meno di 15 s fa | Display alla luminosità impostata |
| **Attenuato** | Nessun input per 15 s | Display al minimo della luminosità |
| **Display spenti** | Nessun input per 60 s | Display spenti, Bluetooth ancora collegato |
| **Deep sleep** | Nessun input per 10 min **e** nessun PC collegato | Bluetooth spento, consumo minimo |

- Con i display spenti, il **primo** scatto o la prima pressione li riaccende
  soltanto, **senza** cambiare il volume.
- Se il volume cambia dal PC (es. dal mixer di Windows) i display si riaccendono
  per mostrarlo.
- Con l'USB collegato i timeout sono disattivati, salvo l'opzione *risparmio
  anche con USB* nell'app.
- **Risveglio dal deep sleep**:
    - Nano / PCB: ruota o premi una manopola;
    - ESP32-C3: **ruota** una manopola (la pressione non lo risveglia).

  Il dispositivo riparte, l'app si ricollega da sola entro qualche secondo e
  rinvia nomi e volumi. Lo scatto che risveglia non cambia il volume.

## Batteria e ricarica

- Ricarica dall'USB-C del modulo caricatore (TP4056), anche a dispositivo spento.
  Il LED del caricatore è rosso in carica e diventa blu/verde a carica completa.
- Con l'USB collegato il dispositivo è alimentato dall'USB e la batteria si
  carica in parallelo: lo puoi usare normalmente.
- L'app mostra tensione e percentuale nel tooltip dell'icona nella tray; il
  dispositivo le invia ogni 30 secondi.
- Per lunghi periodi di inutilizzo spegni con l'interruttore: anche in deep
  sleep il boost e i moduli assorbono qualche mA.

Autonomia indicativa con una batteria da 2000 mAh:

| Stato | Nano / PCB | ESP32-C3 |
|---|---|---|
| In uso, display accesi | ~20–28 h | ~17–28 h |
| Display spenti, collegato | ~36–55 h | ~40–65 h |
| Deep sleep | ~10–25 giorni (fino a 3–8 settimane senza i LED del Nano) | ~2–10 settimane |

I valori dettagliati sono nelle pagine di assemblaggio:
[Nano](assembly/nano.md#consumi-stimati), [ESP32-C3](assembly/esp32c3.md#consumi-stimati).

## Problemi comuni

| Sintomo | Cosa fare |
|---|---|
| I display restano su `Attesa BT...` | Avvia l'app sul PC e verifica il trasporto scelto in *Impostazioni* (porta COM per Nano/PCB, Bluetooth LE per ESP32-C3) |
| Il dispositivo non risponde alle manopole | Potrebbe essere in deep sleep: ruota una manopola. Se resta spento controlla interruttore e batteria |
| Una manopola regola il volume al contrario | Attiva *Inverti direzione* per quel canale nell'app |
| Il volume cambia troppo o troppo poco a ogni scatto | Regola *Sensibilità* e *Accelerazione* nell'app |
| `non attivo` su un canale | L'app assegnata non è in esecuzione o non ha ancora prodotto audio |
| `Batteria scarica` appena acceso | Ricarica con l'USB-C. Se succede con batteria carica, vedi la risoluzione problemi della variante |
| Display che si spengono e riaccendono girando le manopole (solo a batteria) | Problema di alimentazione: vedi [risoluzione problemi](assembly/nano.md#risoluzione-problemi) |

Per i problemi hardware vedi anche la risoluzione problemi della
[variante Nano](assembly/nano.md#risoluzione-problemi) e della
[variante ESP32-C3](assembly/esp32c3.md#risoluzione-problemi).
