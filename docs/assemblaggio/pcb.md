# Circuito stampato (PCB)

Versione su circuito stampato della variante **Arduino Nano + HC-05**. Lo schema
elettrico è lo stesso del [montaggio cablato](nano.md), con tutti i condensatori
di disaccoppiamento consigliati già previsti. Il progetto KiCad è in
[`hardware/pcb/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/hardware/pcb)
(`K-Loud.kicad_pro`, salvato con KiCad 10).

| Caratteristica | Valore |
|---|---|
| Dimensioni | 95 × 64 mm, 2 strati |
| Fissaggio | 2 fori M3 (H1, H2) agli angoli opposti |
| Componenti | Tutti a foro passante, tranne i due MOSFET AO3401A (SOT-23) |
| Moduli | Arduino Nano, HC-05, TCA9548A, TP4056, MT3608 montati sulla scheda |
| Fuori scheda | 4 encoder, 4 OLED, batteria e interruttore, collegati con connettori JST |

## Produzione

Da KiCad: *File → Fabrication Outputs → Gerbers* (strati F.Cu, B.Cu, F/B.Mask,
F/B.SilkS, Edge.Cuts) e *Drill Files*; comprimi la cartella e caricala sul sito
del produttore. Spessore 1,6 mm, finitura HASL e rame da 1 oz vanno bene.

## Distinta componenti (BOM)

### Sulla scheda

| Rif. | Valore | Contenitore | Funzione |
|---|---|---|---|
| A2 | Arduino Nano (ATmega328P, 5 V) | 2 file da 15 pin | Microcontrollore. Montalo su strip femmina per poterlo sostituire |
| BT1 | HC-05 | Strip femmina 1×6 verticale | Bluetooth SPP. Ordine pin: EN, VCC, GND, TXD, RXD, STATE |
| U5 | TCA9548A (breakout) | 2 file da 12 pin | Multiplexer I2C per i 4 OLED (indirizzo 0x70, A0–A2 a GND sulla scheda) |
| PWM1 | TP4056 USB-C con protezione | Pad del modulo | Caricatore LiPo |
| PWM2 | MT3608 | Pad del modulo | Boost a 5,0 V |
| Q1 | AO3401A | SOT-23 | P-MOSFET di load sharing (batteria ↔ USB) |
| Q3 | AO3401A | SOT-23 | P-MOSFET che spegne l'HC-05 in deep sleep |
| Q2 | BC547 | TO-92 | NPN che pilota Q3 da D13 |
| D1 | 1N5817 | DO-41 | Schottky di load sharing (USB → sistema) |
| R1 | 100 kΩ | Assiale | Pull-down del gate di Q1 |
| R3, R4 | 100 kΩ | Assiale | Partitore misura batteria → A6 |
| R2, R5 | 10 kΩ | Assiale | Partitore rilevamento USB → A7 |
| R6 | 1 kΩ | Assiale | Partitore D9 → RXD dell'HC-05 (lato alto) |
| R7 | 2,2 kΩ | Assiale | Partitore D9 → RXD dell'HC-05 (lato basso) |
| R8 | 10 kΩ | Assiale | Base di Q2 |
| R9 | 10 kΩ | Assiale | Pull-up del gate di Q3 |
| CC0–CC3 | 100 nF | Ceramico, passo 2,5 mm | Disaccoppiamento del 5 V vicino a Nano, encoder e display |
| CC4 | 100 nF | Ceramico | Filtro su A6 (batteria) |
| CC5 | 100 nF | Ceramico | Filtro su A7 (USB) |
| CC6 | 100 nF | Ceramico | Disaccoppiamento sul VCC dell'HC-05 |
| EC0 | 1000 µF 10 V | Radiale Ø 8 mm, passo 3,5 mm | Riserva sul rail 5 V (picchi dell'HC-05) |
| EC1 | 47 µF 10 V | Radiale Ø 5 mm, passo 2 mm | Riserva vicino ai display |
| ENC0–ENC3 | JST XH 5 pin | B5B-XH-A verticale | Connettori degli encoder 1–4 |
| DIS0–DIS3 | JST XH 4 pin | B4B-XH-A verticale | Connettori degli OLED 1–4 |
| PW0 | JST PH 2 pin | Verticale | Batteria |
| SW0 | JST PH 2 pin | Verticale | Interruttore di accensione |

### Fuori scheda

| Q.tà | Componente | Note |
|---|---|---|
| 4 | Encoder **KY-040** (o EC11 su breakout) | Con pulsante integrato |
| 4 | OLED **0.91" 128×32 SSD1306 I2C** | Controlla l'ordine dei pin (vedi sotto) |
| 1 | LiPo 1S 3,7 V 1500–2500 mAh con protezione, JST-PH | |
| 1 | Interruttore a slitta o a levetta | Due fili verso SW0 |
| 4 + 4 + 2 | Cavetti con connettore JST XH 5 pin, XH 4 pin, PH 2 pin | Lato modulo: Dupont femmina o saldati |
| 4 | Manopole, viti M3, contenitore | |

## Piedinatura dei connettori

I connettori sono numerati come in serigrafia. `ENCn` e `DISn` partono da 0:
**ENC0 / DIS0 sono il canale 1** (CH1) dell'app.

| Connettore | Pin 1 | Pin 2 | Pin 3 | Pin 4 | Pin 5 |
|---|---|---|---|---|---|
| ENC0 (CH1) | CLK → D2 | DT → D3 | SW → D4 | + (5 V) | GND |
| ENC1 (CH2) | CLK → D5 | DT → D6 | SW → D7 | + (5 V) | GND |
| ENC2 (CH3) | CLK → D10 | DT → D11 | SW → D12 | + (5 V) | GND |
| ENC3 (CH4) | CLK → A0 | DT → A1 | SW → A2 | + (5 V) | GND |
| DIS0…DIS3 (CH1…CH4) | GND | VCC (5 V) | SCL (canale TCA 0…3) | SDA (canale TCA 0…3) | |
| PW0 | + batteria | − batteria | | | |
| SW0 | verso MT3608 VIN+ | nodo SYS (batteria/USB) | | | |

!!! warning "Ordine dei pin degli OLED"
    La scheda si aspetta **GND, VCC, SCL, SDA**, che è l'ordine più comune dei
    moduli 0.91". Alcuni moduli hanno **VCC e GND invertiti**: in quel caso
    incrocia i due fili nel cavetto, altrimenti il display si danneggia.

Il pinout dei KY-040 (CLK, DT, SW, +, GND) coincide con quello del connettore,
quindi il cavetto è diritto. Se un encoder conta al contrario usa *Inverti
direzione* nell'app invece di rifare il cavetto.

## Ordine di saldatura

Salda dal componente più basso al più alto, così la scheda resta appoggiata al
banco mentre lavori.

1. **Q1 e Q3 (AO3401A, SOT-23)**: stagna una piazzola, posiziona il MOSFET con le
   pinzette, salda il primo piedino e poi gli altri due. Controlla col
   multimetro che non ci siano ponti.
2. **Resistori R1–R9** e **diodo D1** (la fascia del catodo come in serigrafia).
   Attenzione ai valori: R6 = 1 kΩ, R7 = 2,2 kΩ, R1/R3/R4 = 100 kΩ, gli altri 10 kΩ.
3. **Condensatori ceramici CC0–CC6** (100 nF, non polarizzati).
4. **Q2 (BC547)**: lato piatto come nel disegno in serigrafia (piedinatura C-B-E).
5. **Connettori JST** ENC0–ENC3, DIS0–DIS3, PW0, SW0: tienili premuti contro la
   scheda mentre saldi il primo pin.
6. **Elettrolitici EC0 (1000 µF) ed EC1 (47 µF)**: polarizzati, la striscia (−)
   va verso il lato non marcato "+" della serigrafia.
7. **Strip femmina** per Nano, HC-05 e TCA9548A (oppure saldatura diretta dei moduli).
8. **TP4056 e MT3608**: saldali con pin a pettine o spezzoni di reoforo, dopo
   aver **tarato l'MT3608 a 5,0 V** (vedi [regole di sicurezza](index.md#regole-di-sicurezza-comuni)).

## Collaudo

Esegui i controlli **senza** Nano, HC-05 e TCA9548A sugli zoccoli e con i
connettori di encoder e display scollegati.

1. A scheda spenta: nessun corto fra 5 V e GND (misura sui pin + e GND di un connettore ENC).
2. Collega batteria e interruttore. Interruttore ON, senza USB: **5,0 V** fra + e
   GND di un connettore ENC.
3. Collega l'USB-C del TP4056: ancora 5,0 V, LED di carica acceso. Spegnendo
   l'interruttore la batteria continua a caricare.
4. Sullo zoccolo del Nano: pin A6 ≈ metà della tensione di batteria; pin A7 ≈ 2,5 V
   con USB e 0 V senza.
5. Spegni, inserisci il Nano (con il firmware già caricato, vedi
   [firmware](../tecnica/firmware.md#arduino-nano)), il TCA9548A e un display su DIS0:
   all'accensione deve comparire `K-Loud CH1 / Attesa BT...`.
6. Collega gli altri display, poi gli encoder.
7. Inserisci l'HC-05 già configurato (vedi [configurazione HC-05](nano.md#configurazione-hc-05)):
   il suo LED lampeggia velocemente in attesa di connessione. Sulla PCB il pin
   EN/KEY non è collegato: per configurarlo direttamente sulla scheda carica
   `hc05_setup.ino` sul Nano e tieni premuto il pulsantino dell'HC-05 mentre
   premi RESET.
8. Associa il dispositivo e avvia l'app (vedi [manuale dell'applicazione](../app.md#primo-collegamento)).

Per riprogrammare il Nano basta collegarlo al PC con il suo cavo USB, anche
montato: l'HC-05 è su D8/D9 e non interferisce con il caricamento.

Per consumi e risoluzione dei problemi valgono le tabelle della variante
cablata: [consumi stimati](nano.md#consumi-stimati) e
[risoluzione problemi](nano.md#risoluzione-problemi).
