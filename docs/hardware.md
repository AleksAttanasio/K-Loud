# Hardware e cablaggio

Questa guida descrive la variante con **Arduino Nano + HC-05**. Per la variante
con **ESP32-C3 SuperMini** e Bluetooth LE integrato vedi [hardware-esp32c3.md](hardware-esp32c3.md).

## Panoramica

```mermaid
flowchart LR
    USB[USB-C 5V] --> TP[TP4056 + DW01<br/>caricatore]
    TP <--> BAT[(LiPo 1S<br/>3,7 V)]
    TP -- OUT+ --> LS[Load sharing<br/>P-MOSFET + Schottky]
    USB -- 5V --> LS
    LS --> SW[Interruttore] --> BOOST[MT3608<br/>boost 5,0 V]
    BOOST -- 5V --> NANO[Arduino Nano]
    BOOST -- 5V --> MUX[TCA9548A]
    BOOST -- 5V --> ENC[4x KY-040]
    BOOST -- 5V via MOSFET D13 --> BT[HC-05]
    NANO -- I2C A4/A5 --> MUX
    MUX -- canali 0..3 --> OLED[4x OLED 0.91''<br/>SSD1306 128x32]
    NANO -- D8/D9 --> BT
    BT -. Bluetooth SPP .-> PC[PC Windows<br/>app K-Loud]
```

**Perché queste scelte**
- **TCA9548A**: i 4 OLED hanno tutti lo stesso indirizzo I2C (0x3C); il multiplexer li mette su 4 bus separati.
- **HC-05**: Bluetooth classico SPP, su Windows diventa una porta COM, senza driver.
- **Load sharing**: con l'USB collegato il circuito è alimentato dall'USB mentre la batteria si carica; staccando l'USB passa alla batteria senza interruzioni.
- **Boost a 5 V**: il Nano a 16 MHz, l'HC-05 e gli OLED lavorano stabilmente a 5 V per tutta la scarica della LiPo (4,2 → 3,3 V).

## Distinta componenti (BOM)

| Q.tà | Componente | Note |
|---|---|---|
| 1 | Arduino Nano (ATmega328P, 5 V) | Anche cloni con CH340 |
| 4 | Encoder rotativo **KY-040** (o EC11 + manopole) | Con pulsante integrato |
| 4 | OLED **0.91" 128x32 SSD1306 I2C** | Alimentazione 3,3–5 V |
| 1 | Multiplexer I2C **TCA9548A** (breakout) | |
| 1 | Modulo **HC-05** con breakout a 6 pin (EN, VCC, GND, TXD, RXD, STATE) | |
| 1 | Batteria **LiPo 1S 3,7 V** 1500–2500 mAh con protezione, connettore JST-PH | Oppure 18650 + portabatteria |
| 1 | Modulo caricatore **TP4056 USB-C con protezione** (6 pad: IN+, IN−, B+, B−, OUT+, OUT−) | Corrente di carica di default 1 A: con batterie < 1000 mAh sostituisci R_PROG |
| 1 | Modulo boost **MT3608** | Da tarare a 5,0 V |
| 2 | P-MOSFET logic level **AO3401** (SOT-23, su adattatore) | Uno per il load sharing, uno per spegnere l'HC-05 |
| 1 | NPN **BC547** / 2N2222 | Pilota il MOSFET dell'HC-05. Attenzione alla piedinatura: BC547 è C-B-E, il 2N2222/PN2222 in TO-92 è E-B-C (lato piatto verso di te) |
| 1 | Diodo Schottky **1N5817** (o SS34) | Load sharing |
| 1 | Interruttore a slitta SPDT | |
| 4 | Resistori 100 kΩ | Partitore batteria (2), pull-down gate load sharing (1), scorta |
| 4 | Resistori 10 kΩ | Partitore USB (2), pull-up gate HC-05 (1), base NPN (1) |
| 1 | Resistore 1 kΩ + 1 resistore 2,2 kΩ (o 2× 1 kΩ in serie) | Partitore 5 V → 3,3 V sulla RX dell'HC-05 |
| 3 | Condensatori ceramici 100 nF | Filtro su A6 e A7, disaccoppiamento sui pin dell'HC-05 |
| 1 | Elettrolitico 220 µF 10 V | Riserva sul rail 5 V: assorbe i picchi dell'HC-05 (in trasmissione e all'accensione via MOSFET) ed evita reset del Nano. Polarizzato: striscia (−) a GND |
| 1 | Elettrolitico 470 µF 10 V | Riserva accanto all'interruttore dell'HC-05 (vedi [condensatori di disaccoppiamento](#condensatori-di-disaccoppiamento-consigliati)) |
| — | Millefori, cavetti Dupont, connettori JST, viti, 4 manopole, contenitore (es. stampato 3D) | |

> **Alternativa più semplice per l'alimentazione**: un modulo tipo *Adafruit PowerBoost 1000C*
> integra caricatore, load sharing e boost a 5 V. In quel caso salta la sezione
> "Alimentazione" e collega la sua uscita 5 V all'interruttore e al pin 5V del Nano;
> il partitore USB (A7) va preso dal suo pin USB.

## Tabella dei collegamenti

Gli schemi seguenti mostrano i collegamenti modulo per modulo. Legenda comune:
filo **rosso** = 5V, **nero** = GND; un **pallino** indica un collegamento, un
**ponticello** (archetto) due fili che si incrociano senza toccarsi. Le etichette
sui pin del Nano evidenziate in giallo sono quelle usate nello schema.

### Encoder (KY-040)

![Collegamento dei 4 encoder KY-040 al Nano](images/wiring-encoders.svg)

| Encoder | CLK (A) | DT (B) | SW | + | GND |
|---|---|---|---|---|---|
| 1 | D2 | D3 | D4 | 5V | GND |
| 2 | D5 | D6 | D7 | 5V | GND |
| 3 | D10 | D11 | D12 | 5V | GND |
| 4 | A0 | A1 | A2 | 5V | GND |

Il firmware attiva comunque i pull-up interni, quindi funzionano anche encoder
"nudi" (EC11): comune a GND, A/B/SW ai pin indicati. Se un encoder conta al
contrario scambia CLK e DT, oppure usa *Inverti direzione* nell'app.

### I2C: TCA9548A e OLED

![Collegamento del TCA9548A e dei 4 OLED](images/wiring-i2c.svg)

| TCA9548A | Collegamento |
|---|---|
| VIN | 5V |
| GND | GND |
| SDA | A4 |
| SCL | A5 |
| A0, A1, A2 | GND (indirizzo 0x70) |
| RST | lasciare libero (pull-up sul modulo) |
| SD0 / SC0 | OLED 1: SDA / SCL |
| SD1 / SC1 | OLED 2: SDA / SCL |
| SD2 / SC2 | OLED 3: SDA / SCL |
| SD3 / SC3 | OLED 4: SDA / SCL |

Ogni OLED: VCC → 5V, GND → GND. I pull-up dei canali secondari sono quelli già
presenti sui moduli OLED.

### Bluetooth HC-05

![Collegamento dell'HC-05 con partitore su RXD e interruttore D13](images/wiring-hc05.svg)

| HC-05 | Collegamento |
|---|---|
| VCC | 5V **commutato** (drain dell'AO3401, vedi sotto) |
| GND | GND |
| TXD | D8 (diretto) |
| RXD | D9 tramite partitore: D9 → 1 kΩ → RXD → 2,2 kΩ → GND |
| STATE | A3 |
| EN/KEY | non collegato (serve solo per la configurazione AT) |

**Interruttore di alimentazione dell'HC-05** (permette il deep sleep):

```
 5V ────────┬──────────── S  AO3401 (P-MOSFET)
            │                 D ───────────── VCC HC-05
          10 kΩ               G
            │                 │
            └─────────────────┤
                              │
                         C  BC547 (NPN)
 D13 ── 10 kΩ ────────── B
                         E ── GND
```

D13 HIGH → NPN in conduzione → gate a GND → HC-05 acceso.
Se preferisci saltare questo stadio collega VCC dell'HC-05 direttamente al 5 V:
il firmware funziona uguale, ma in deep sleep l'HC-05 resta acceso (consumo maggiore).

> Il LED "L" del Nano è collegato a D13 e resta acceso quando l'HC-05 è alimentato
> (~2 mA). Per risparmiare puoi rimuoverlo o tagliarne la pista.

#### Condensatori di disaccoppiamento (consigliati)

In trasmissione l'HC-05 assorbe picchi di corrente brevi ma intensi. A batteria
il boost non riesce a seguirli e il 5 V cala per un istante: il Nano si riavvia
e i display si spengono e riaccendono, tipicamente mentre giri le manopole
(ogni scatto viene trasmesso al PC). Con l'USB collegato il problema non si presenta.

![HC-05 con i condensatori di disaccoppiamento evidenziati](images/wiring-hc05-decoupling.svg)

| # | Componente | Dove |
|---|---|---|
| 1 | Ceramico **100 nF** (104) | Fra VCC e GND dell'HC-05, saldato direttamente sui pin, terminali più corti possibile |
| 2 | Elettrolitico **470 µF 10 V** | Fra 5 V e GND accanto al source dell'AO3401, striscia (−) a GND |

L'elettrolitico va **prima** del MOSFET: se lo metti sul 5 V commutato, a ogni
accensione dell'HC-05 (avvio e risveglio dal deep sleep) la corrente di carica
del condensatore fa calare il rail e resetta il Nano.

### Alimentazione

![Catena di alimentazione: TP4056, load sharing, interruttore, MT3608](images/wiring-power.svg)

![Partitori di misura su A6 (batteria) e A7 (USB)](images/wiring-sense.svg)

| Da | A | Note |
|---|---|---|
| Batteria + / − | TP4056 B+ / B− | |
| USB-C del TP4056 | — | Ingresso di ricarica e alimentazione |
| TP4056 IN+ | Anodo Schottky 1N5817 | 5 V USB |
| Catodo Schottky | Nodo **SYS** | |
| TP4056 OUT+ | **Drain** P-MOSFET load sharing (AO3401) | Batteria protetta |
| **Source** P-MOSFET | Nodo **SYS** | |
| **Gate** P-MOSFET | TP4056 IN+ e 100 kΩ verso GND | USB presente → MOSFET spento. Il 100 kΩ va al GND comune (OUT−), non a IN− |
| Nodo SYS | Interruttore → MT3608 VIN+ | |
| MT3608 VOUT+ | **Pin 5V del Nano** (non VIN!) e rail 5 V | Tarato a 5,0 V |
| TP4056 OUT− / MT3608 GND | GND comune | |
| Elettrolitico 220 µF | + al rail 5 V, − (striscia) a GND | Il più vicino possibile a HC-05 e OLED |
| TP4056 OUT+ → 100 kΩ → **A6** → 100 kΩ → GND | Misura batteria | + 100 nF fra A6 e GND |
| TP4056 IN+ → 10 kΩ → **A7** → 10 kΩ → GND | Rileva USB/ricarica | + 100 nF fra A7 e GND |

Funzionamento del load sharing: senza USB il gate è tirato a GND, il P-MOSFET
conduce e il sistema va a batteria. Con l'USB il gate sale a 5 V, il MOSFET si
spegne e il sistema è alimentato dall'USB attraverso lo Schottky, mentre il
TP4056 carica la batteria senza che il carico interferisca con la fine carica.

L'interruttore spegne il dispositivo ma la batteria continua a caricarsi se l'USB
è collegato.

## Montaggio passo per passo

1. **Tara l'MT3608** prima di collegarlo: alimentalo dalla batteria (o 3,7 V da
   alimentatore), misura l'uscita col multimetro e gira il trimmer fino a **5,0 V**.
   Gira in senso antiorario per abbassare: di fabbrica può uscire anche a 20 V+.
2. **Configura l'HC-05** (vedi sotto).
3. **Carica il firmware** sul Nano via USB (vedi [firmware.md](firmware.md)).
4. Monta la sezione di alimentazione su millefori e verifica, senza il Nano:
   - senza USB e interruttore ON: 5,0 V in uscita dal boost;
   - con USB: 5,0 V in uscita, LED di carica del TP4056 acceso;
   - tensione su A6 ≈ metà della tensione di batteria; su A7 ≈ 2,5 V con USB e 0 V senza.
5. Collega TCA9548A e un OLED alla volta: all'accensione ogni display mostra
   `K-Loud CHn / Attesa BT...` con l'icona della batteria.
6. Collega gli encoder e l'HC-05.
7. Associa il dispositivo al PC e avvia l'app (vedi [desktop.md](desktop.md)).

Durante l'upload via USB con la batteria montata, porta l'interruttore su OFF:
così il 5 V arriva solo dall'USB del Nano.

## Configurazione HC-05

Va fatta una sola volta. Lo sketch `firmware/tools/hc05_setup/hc05_setup.ino`
invia automaticamente i comandi:

| Comando | Effetto |
|---|---|
| `AT+ORGL` | Ripristino di fabbrica |
| `AT+NAME=K-Loud` | Nome visibile in Windows |
| `AT+PSWD=1234` | PIN di associazione (alcuni firmware vogliono `AT+PSWD="1234"`) |
| `AT+ROLE=0` | Modalità slave |
| `AT+UART=38400,0,0` | Velocità usata dal firmware |

Procedura:
1. Carica `hc05_setup.ino` sul Nano.
2. Collega EN/KEY dell'HC-05 a 3,3 V (o tieni premuto il suo pulsantino) e premi RESET sul Nano: il LED dell'HC-05 lampeggia lentamente (modalità AT).
3. Apri il Serial Monitor a **115200** baud, fine riga **NL & CR**: devi vedere `OK` dopo ogni comando.
4. Scollega EN/KEY e ricarica il firmware K-Loud.

## Consumi stimati

Valori indicativi da verificare con un multimetro sulla batteria (includono
l'efficienza del boost, ~85%):

| Stato | Corrente dalla batteria | Autonomia con 2000 mAh |
|---|---|---|
| Attivo, BT connesso, display accesi | 70–100 mA | ~20–28 h |
| Display spenti, BT connesso | 35–55 mA | ~36–55 h |
| Deep sleep (HC-05 spento) | 3–8 mA | ~10–25 giorni |
| Deep sleep, senza LED power del Nano e LED su D13 | 1–4 mA | ~3–8 settimane |

In deep sleep la corrente residua viene dalla scheda Nano (LED di
alimentazione, chip USB CH340), dal boost e dai partitori. Per ridurla:
rimuovi il LED "ON" del Nano, usa l'interruttore quando non usi il device per
giorni, scegli un boost a basso consumo a vuoto (es. TPS61023).

## Risoluzione problemi

| Sintomo | Causa probabile |
|---|---|
| Display neri | Indirizzo TCA9548A diverso da 0x70 (A0–A2 non a GND), SDA/SCL invertiti, OLED alimentato male |
| Solo un display funziona | OLED collegati tutti allo stesso canale del multiplexer |
| Encoder salta o conta doppio | Scambio CLK/DT, oppure encoder con 2 scatti per ciclo: aumenta la sensibilità nell'app |
| L'app non trova il device | HC-05 non a 38400 baud, porta COM "in entrata" invece di "in uscita", PIN errato |
| "Batteria scarica" con batteria carica | Partitore su A6 assente o con valori diversi da 100k/100k |
| Si riavvia girando gli encoder (display che si spengono e riaccendono da soli, solo a batteria) | Picchi di corrente dell'HC-05 in trasmissione: aggiungi i [condensatori di disaccoppiamento](#condensatori-di-disaccoppiamento-consigliati); verifica anche che il boost eroghi 5,0 V |
| Nessun display, TCA9548A non risponde a 0x70 | SDA/SCL del Nano su pin sbagliati del modulo (es. SCL e RST): A4 → SDA, A5 → SCL |
| Un display risponde a 0x3C ma resta nero | Modulo difettoso: scambialo con uno funzionante; se il problema lo segue, sostituiscilo |
| I display si spengono poco dopo il collegamento al PC | Energy saver (attenuazione a 15 s, spegnimento a 60 s): il primo scatto di una manopola li riaccende; tempi modificabili nell'app |
| Gli schermi non si attenuano mai | USB collegato al TP4056 (A7 alto): con l'USB l'energy saver è disattivato di default, attivalo nell'app se serve. Senza USB: partitore su A7 collegato al 5 V invece che a IN+ |
