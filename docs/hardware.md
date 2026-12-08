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
| 1 | Elettrolitico 1000 µF 10 V | Sostituisce il 220 µF come unica riserva sul rail 5 V (vedi [variante con condensatori di disaccoppiamento](#variante-con-condensatori-di-disaccoppiamento-consigliata)) |
| 1 | Elettrolitico 47 µF 10 V + ceramico 100 nF | In parallelo sul VCC dell'OLED 1 (display 0) (vedi [variante con condensatori di disaccoppiamento](#variante-con-condensatori-di-disaccoppiamento-consigliata)) |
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
| 2 | Elettrolitico **1000 µF 10 V** (al posto del 220 µF) | Fra 5 V e GND accanto al source dell'AO3401, striscia (−) a GND |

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

## Breadboard e millefori

Due disposizioni pronte, con le stesse posizioni e lo stesso circuito completo
(batteria e alimentazione comprese): il prototipo su breadboard e la versione
definitiva saldata. Le connessioni di entrambi i disegni sono state verificate in
automatico contro lo schema elettrico (40 reti). Righe a–j e colonne
1–63 come sono stampate su una breadboard da 830 fori.

### Prototipo su breadboard

![Disposizione su breadboard da 830 fori](images/layout-breadboard.svg)

Monta tutto ma **collega la LiPo per ultima**. Prima prova con batteria
scollegata e interruttore su OFF: il circuito è alimentato dall'USB del Nano e
puoi controllare display, encoder e Bluetooth senza rischi. Poi tara l'MT3608 a
5,0 V da solo, collegalo, e solo alla fine collega la batteria. I contatti di una
breadboard non sono affidabili: con la LiPo collegata non lasciare il prototipo
in carica incustodito.

| Componente | Posizione |
|---|---|
| Arduino Nano | Colonne 3–17, pin in riga **d** (D12 … TX1) e riga **h** (D13 … VIN), USB a sinistra |
| HC-05 | Riga **a**, colonne 37–42 (STATE, RXD, TXD, GND, VCC, EN), modulo verso l'esterno |
| R1 1 kΩ | e33 – e38 |
| R2 2,2 kΩ | d38 – d43 |
| Q1 BC547 | c47 (C), c48 (B), c49 (E), lato piatto verso la riga e |
| Q2 AO3401 su adattatore | c51 (S), c52 (D), c53 (G), adattatore montato in verticale |
| R3 10 kΩ | a53 – binario + superiore |
| R4 10 kΩ | e48 – f48, a cavallo del canale centrale |
| C3 220 µF | Colonna 45: + sul binario + superiore, − (striscia) sul binario − |
| R5 100 kΩ | g54 – g58 |
| R6 100 kΩ | j54 – binario − inferiore |
| C1 100 nF | h54 – h55 |
| R7 10 kΩ | h56 – h60 |
| R8 10 kΩ | j56 – binario − inferiore |
| C2 100 nF | i55 – i56 |

| Ponticello | Da → a |
|---|---|
| 5V del Nano | j14 → binario + inferiore |
| GND del Nano | j16 → binario − inferiore |
| Binari superiori | binario + inf. col. 62 → binario + sup.; binario − inf. col. 63 → binario − sup. |
| Colonna 43 = GND | a43 → binario − superiore; GND dell'HC-05: c40 → c43 |
| D9 → partitore RXD | c33 → c6 |
| TXD → D8 | b39 → b7 |
| STATE → A3 | c37 → i9 |
| Gate dell'AO3401 | d47 → d53 |
| Source AO3401 al 5V | a51 → binario + superiore |
| 5V commutato all'HC-05 | b52 → b41 |
| Emettitore a GND | a49 → binario − superiore |
| D13 → base | j48 → i3 |
| Colonna 55 = GND | j55 → binario − inferiore |
| A6 / A7 | f54 → i12 · f56 → i13 |

Moduli esterni con cavetti Dupont maschio-femmina:

| Modulo | Collegamenti |
|---|---|
| Encoder 1 | CLK a13 · DT a12 · SW a11 · + binario + sup. col. 25 · GND binario − sup. col. 26 |
| Encoder 2 | CLK a10 · DT a9 · SW a8 · + col. 22 · GND col. 23 |
| Encoder 3 | CLK a5 · DT a4 · SW a3 · + col. 19 · GND col. 20 |
| Encoder 4 | CLK j6 · DT j7 · SW j8 · + binario + inf. col. 2 · GND binario − inf. col. 1 |
| TCA9548A | SDA j10 · SCL j11 · VIN binario + inf. col. 20 · GND, A0, A1, A2 binario − inf. col. 22, 24, 26, 28 |
| OLED 1–4 | SDA/SCL ai pin SDn/SCn del TCA9548A (femmina-femmina); VCC binario + inf. col. 35, 43, 52, 60; GND binario − inf. col. 34, 42, 51, 59 |

Alimentazione e batteria:

| Componente / ponticello | Posizione |
|---|---|
| Q3 AO3401 (load sharing) | c59 (S), c60 (D), c61 (G), adattatore montato in verticale |
| D1 1N5817 | Coricato fra a61 (anodo) e a59 (catodo, fascia verso a59) |
| R9 100 kΩ (pull-down del gate) | e61 – e57 |
| Colonna 57 superiore = GND | a57 → binario − superiore |
| IN+ verso il partitore USB | b61 → f60 |
| OUT+ verso il partitore batteria | b60 → f58 |

| Modulo | Collegamenti |
|---|---|
| TP4056 | IN+ → d61 · OUT+ → d60 · OUT− → binario − sup. col. 56 · B+/B− → batteria · IN− libero |
| Interruttore | C → d59 · ON → MT3608 VIN+ · OFF libero |
| MT3608 | VIN− → binario − sup. col. 59 · VOUT+ → binario + sup. col. 61 · VOUT− → binario − sup. col. 60 |

Il 5V del circuito arriva dall'MT3608 sui binari e alimenta il Nano dal pin 5V
(ponticello j14). Su molte breadboard i binari sono interrotti a metà: in quel
caso ponticella le due metà di ogni binario. Gli adattatori SOT-23 degli AO3401
hanno i pin nell'ordine S-D-G: se il tuo ha un ordine diverso, sposta i collegamenti
di conseguenza.

#### Variante con condensatori di disaccoppiamento (consigliata)

In trasmissione l'HC-05 assorbe picchi di corrente brevi ma intensi. Sulla
breadboard il 5 V che arriva agli OLED cala per un istante e i display si
spengono e si riaccendono da soli (il Nano non si riavvia: tornano subito nomi e
volumi), tipicamente mentre giri le manopole, perché ogni scatto viene
trasmesso al PC. La correzione è una riserva più grande sul rail 5 V (un solo
elettrolitico da 1000 µF al posto del 220 µF) e un disaccoppiamento locale sul
primo display.

![Breadboard con i condensatori di disaccoppiamento evidenziati](images/layout-breadboard-decoupling.svg)

| Componente | Posizione |
|---|---|
| C4 100 nF ceramico (104) | e40 – e41: colonna 40 = GND, colonna 41 = VCC dell'HC-05 |
| C3 1000 µF 10 V (al posto del 220 µF) | Colonna 45: + sul binario + superiore, − (striscia) sul binario − |
| C5 100 nF ceramico (104) | Colonna 31, fra binario − e binario + inferiori (OLED 1 / display 0) |
| C6 47 µF 10 V | Colonna 33: − (striscia) sul binario − inferiore, + sul binario + inferiore, in parallelo a C5 |

C5 e C6 vanno solo sull'OLED 1 (display 0, canale SD0): gli altri display non
hanno condensatori propri.

C3 va sui binari, cioè **prima** dell'AO3401: se lo metti sul 5 V commutato, a
ogni accensione dell'HC-05 (avvio e risveglio dal deep sleep) la corrente di
carica del condensatore fa calare il rail e resetta il Nano.

### Versione definitiva su millefori

![Disposizione su millefori a piste tipo breadboard, con batteria](images/layout-millefori.svg)

Consiglio una **millefori a piste tipo breadboard** da 830 fori (es. ElectroCookie,
Adafruit Perma-Proto): ha le stesse strisce da 5 fori e gli stessi binari, quindi
il prototipo si trasferisce 1:1 e ogni posizione delle tabelle sopra resta valida.
Rispetto a una millefori a piazzole singole si risparmiano decine di fili da
saldare, che sono la fonte d'errore più comune. Se usi comunque una millefori
classica, riproduci le strisce unendo ogni gruppo di 5 piazzole con un filo stagnato.

Differenze rispetto al prototipo:
- **Nano e HC-05 su pettini femmina**, per poterli togliere; encoder e TCA9548A
  su pettini maschi saldati negli stessi fori dei cavetti.
- Tutto il resto, alimentazione compresa, ha le posizioni delle tabelle sopra.

**Prima di collegare la batteria**
1. Tara l'MT3608 a 5,0 V da solo, prima di saldarlo alla scheda.
2. Controlla la polarità del connettore JST della batteria: non è standard fra
   produttori, il filo rosso deve arrivare a B+ del TP4056.
3. Prima accensione **senza Nano e senza HC-05** nei pettini: misura 5,0 V fra i
   binari con interruttore ON (a batteria) e con l'USB del TP4056 collegato.
4. Isola TP4056 e MT3608 (termorestringente o nastro Kapton) e fissali in modo
   che non tocchino la scheda: il retro dei moduli ha piazzole scoperte.
5. Le prime ricariche falle sotto controllo: a 1 A il TP4056 scalda.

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
| I display si spengono per un istante girando le manopole e tornano da soli con nomi e volumi (solo con il Bluetooth attivo) | Picchi di corrente dell'HC-05 che fanno calare il VCC degli OLED: sostituisci il 220 µF con un 1000 µF e metti 47 µF + 100 nF sull'OLED 1 (vedi [condensatori di disaccoppiamento](#variante-con-condensatori-di-disaccoppiamento-consigliata)) |
