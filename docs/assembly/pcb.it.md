# Circuito stampato (PCB)

Versione su circuito stampato della variante **Arduino Nano + HC-05**. Lo schema
elettrico è lo stesso del [montaggio cablato](nano.md), con tutti i condensatori
di disaccoppiamento consigliati già previsti. Il progetto KiCad è in
[`hardware/pcb/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/hardware/pcb)
(`K-Loud.kicad_pro`, salvato con KiCad 10). Questa pagina descrive la
revisione **v0.3.0** (la sigla è stampata sul retro, accanto al logo).

!!! note "Differenze dalle revisioni precedenti"
    **v0.3.0** (79,5 × 57,4 mm): la scheda è più piccola di circa il 28 %.
    In alto ci sono TP4056, MT3608 e lo zoccolo dell'HC-05 sul bordo destro; al
    centro il Nano (USB sul bordo sinistro) e il TCA9548A; in basso, in una sola
    fila, i connettori di encoder, batteria, display e interruttore. Resistori,
    condensatori ceramici, D1, Q1 e Q2 stanno **sotto il Nano e il TCA9548A**,
    che sono su zoccoli alti 8,5 mm. L'HC-05 si corica sopra l'MT3608. I nomi
    dei pin dei connettori, il logo e la versione sono stampati sul retro.

    **v0.2.1** (99 × 64 mm): il TCA9548A è accostato all'MT3608 e i quattro
    connettori dei display DIS0–DIS3 sono in colonna lungo il lato corto
    destro, dall'alto (DIS0) al basso (DIS3), con il pin 1 in alto. Il foro H1
    è sopra il TCA9548A. Rispetto alla v0.2.0 la scheda è più stretta di 6 mm.

    **v0.2.0** (105 × 64 mm): i resistori R1–R9 sono spostati, così l'HC-05
    montato parallelo alla scheda resta sopra i soli componenti bassi e non
    schiaccia i cavi dei display. Accanto allo zoccolo dell'HC-05 sono stampati
    i nomi dei pin.

    Lo schema elettrico è lo stesso in tutte le revisioni. Le precedenti restano
    disponibili con i tag `v0.1.0`, `v0.2.0` e `v0.2.1` del repository.

| Caratteristica | Valore |
|---|---|
| Dimensioni | 79,5 × 57,4 mm, 2 strati |
| Fissaggio | 2 fori M3 negli angoli in basso: H2 a sinistra, H1 a destra |
| Componenti | Tutti a foro passante, tranne i due MOSFET AO3401A (SOT-23) |
| Moduli | Arduino Nano, HC-05, TCA9548A, TP4056, MT3608 montati sulla scheda |
| Fuori scheda | 4 encoder, 4 OLED, batteria e interruttore, collegati con connettori JST |

!!! tip "Ingrandire le immagini"
    Clicca su qualsiasi immagine per aprirla a schermo intero. Zoom con la
    rotella, con il pinch o con i tasti **+** / **−**; doppio click per
    ingrandire un punto, trascina per spostarti, **0** per adattare alla
    finestra, frecce per passare all'immagine successiva.

## Vista della scheda

### Modello 3D interattivo

<div class="kl-pcb3d" data-model="../../../images/pcb/k-loud.glb" data-components="../../../images/pcb/componenti.json"></div>

Trascina per ruotare, rotella per lo zoom, tasto destro (o due dita) per
spostare la vista. Passando sopra un componente compaiono il riferimento e il
valore. Il modello viene dal progetto KiCad; Arduino Nano, HC-05, TCA9548A,
TP4056 e MT3608 non hanno un modello 3D in KiCad e sono disegnati in modo
semplificato (il pulsante *Moduli* li nasconde, per vedere le piazzole sotto).

### Immagini

=== "Render 3D"

    ![Render 3D della PCB K-Loud](../images/pcb/render-3d.jpg){ data-gallery="pcb" }

=== "Dall'alto"

    ![PCB vista dall'alto con serigrafia](../images/pcb/render-top.jpg){ data-gallery="pcb" }

=== "Schema elettrico"

    ![Schema elettrico della variante Nano + HC-05](../images/pcb/schema.svg){ data-gallery="pcb" }

Le immagini sono generate dal progetto KiCad con `python tools/tavole_pcb.py`:
rilancialo dopo ogni modifica alla scheda.

## Produzione

Da KiCad: *File → Fabrication Outputs → Gerbers* (strati F.Cu, B.Cu, F/B.Mask,
F/B.SilkS, Edge.Cuts) e *Drill Files*; comprimi la cartella e caricala sul sito
del produttore. Spessore 1,6 mm, finitura HASL e rame da 1 oz vanno bene.

## Distinta componenti (BOM)

### Sulla scheda

| Rif. | Valore | Contenitore | Funzione |
|---|---|---|---|
| A2 | Arduino Nano (ATmega328P, 5 V) | 2 file da 15 pin | Microcontrollore. Montalo su strip femmina per poterlo sostituire |
| BT1 | HC-05 | Strip femmina 1×6 verticale | Bluetooth SPP. Ordine pin: EN, VCC, GND, TXD, RXD, STATE (stampato in serigrafia). Il modulo resta parallelo alla scheda |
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
| 4 | Manopole, viti M3, contenitore | Scocca da stampare in 3D: vedi [Scocca stampata in 3D](enclosure.md) |

## Piedinatura dei connettori

I connettori sono numerati come in serigrafia. `ENCn` e `DISn` partono da 0:
**ENC0 / DIS0 sono il canale 1** (CH1) dell'app. Il pin 1 di ogni connettore è
la piazzola quadrata, in alto. I nomi dei pin (CLK, DT, SW, +, GND per gli
encoder; GND, VCC, SCL, SDA per i display; + e − per la batteria) sono stampati
sul **retro** della scheda, accanto alle piazzole: sul davanti i connettori sono
troppo vicini per contenerli.

![Connettori della PCB verso encoder, display, batteria e interruttore](../images/pcb/connettori.svg){ data-gallery="pcb" }

Nel disegno ogni riquadro indica il modulo collegato, il connettore e l'ordine
dei pin a partire dal pin 1 (`1 →`). Encoder e display usano connettori
**JST XH** (passo 2,5 mm), batteria e interruttore **JST PH** (passo 2 mm).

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

La regola è saldare **dal componente più basso al più alto**: così, girando la
scheda per saldare dal lato rame, ogni componente resta premuto contro il banco
dal proprio peso. I moduli vanno per ultimi, perché coprono le piazzole di
altri componenti.

![Ordine di saldatura: i numeri indicano il passo di ciascun componente](../images/pcb/panoramica.svg){ data-gallery="saldatura" }

!!! info "Come leggere le tavole"
    - Nella panoramica ogni componente porta il **numero del passo** in cui si
      salda; a destra lo stesso numero con l'elenco dei riferimenti.
    - Nelle tavole dei singoli passi il numero in alto a destra è il passo;
      in **arancio** i componenti da saldare in quel passo, **tratteggiati** quelli
      già saldati nei passi precedenti.

### Consigli prima di iniziare

- **Controlla la scheda nuda**: con il multimetro in continuità verifica che 5 V
  e GND non siano in corto (pin + e GND di un connettore ENC).
- **Temperatura**: 330–350 °C per stagno senza piombo, 300–320 °C per Sn63/Pb37.
  Per le piazzole collegate ai piani di massa (GND) alza di 20–30 °C o insisti
  qualche secondo in più.
- **Flussante** sulle piazzole SMD e sui pin dei moduli: le saldature vengono
  lucide e senza ponti.
- **Un pin alla volta, poi verifica**: per connettori e strip salda un solo pin,
  controlla che il componente sia dritto e appoggiato, poi salda gli altri.
- **Taglia i reofori** di resistori, diodo e condensatori subito dopo ogni passo,
  a 1 mm dalla saldatura: i reofori lunghi intralciano i passi successivi.
- Tieni a portata di mano la [distinta](#sulla-scheda): in serigrafia ci sono
  solo i riferimenti (per i componenti sotto i moduli, piccoli e al centro del
  corpo), i valori sono nella distinta.
- **Componenti sotto i moduli**: R1–R9, CC0–CC5, D1, Q1 e Q2 restano sotto il
  Nano e il TCA9548A. Saldali tutti, e controllali, **prima** degli zoccoli del
  passo 7: dopo non si raggiungono più. Devono restare bassi (sotto 7 mm),
  perché il modulo sullo zoccolo sta a 8,5 mm dalla scheda.

### 1 · MOSFET SMD (Q1, Q3)

![Passo 1: MOSFET Q1 e Q3](../images/pcb/saldatura-1.svg){ data-gallery="saldatura" }

Sono gli unici componenti SMD e si saldano molto meglio a scheda vuota.
Stagna **una** piazzola, appoggia l'AO3401A con le pinzette, scalda la piazzola
stagnata finché il piedino affonda, poi salda gli altri due. Rispetta
l'orientamento: un piedino da un lato, due dall'altro, come il disegno in
serigrafia. Verifica con il multimetro che fra i tre piedini non ci siano ponti.

### 2 · Resistori e diodo (R1–R9, D1)

![Passo 2: resistori e diodo](../images/pcb/saldatura-2.svg){ data-gallery="saldatura" }

| Valore | Codice colori (4 bande) | Riferimenti |
|---|---|---|
| 100 kΩ | marrone, nero, giallo | R1, R3, R4 |
| 10 kΩ | marrone, nero, arancio | R2, R5, R8, R9 |
| 2,2 kΩ | rosso, rosso, rosso | R7 |
| 1 kΩ | marrone, nero, rosso | R6 |

Piega i reofori a filo del corpo, inseriscili e allargali leggermente dal lato
rame perché non escano mentre giri la scheda: tutti stanno sotto i moduli e
devono restare aderenti alla scheda. **D1 (1N5817) è polarizzato**: la fascia
grigia va verso la piazzola quadrata (catodo), dal lato della riga disegnata in
serigrafia.

### 3 · Condensatori ceramici (CC0–CC6)

![Passo 3: condensatori ceramici](../images/pcb/saldatura-3.svg){ data-gallery="saldatura" }

Tutti da 100 nF (sigla **104**), senza polarità. CC4 e CC5 filtrano le misure di
batteria e USB, CC6 disaccoppia l'HC-05, gli altri il rail 5 V.

### 4 · Transistor BC547 (Q2)

![Passo 4: transistor Q2](../images/pcb/saldatura-4.svg){ data-gallery="saldatura" }

Il lato piatto va orientato come il semicerchio in serigrafia (piedinatura
C-B-E). Q2 sta sotto il TCA9548A: lascia al massimo 1–2 mm fra corpo e scheda,
così resta sotto i 7 mm di altezza, e salda velocemente: il TO-92 non ama il
calore prolungato.

### 5 · Connettori JST (ENC, DIS, PW0, SW0)

![Passo 5: connettori JST](../images/pcb/saldatura-5.svg){ data-gallery="saldatura" }

Orienta il connettore con la chiave come in serigrafia, salda un pin, verifica che
sia appoggiato e dritto, poi gli altri. I nomi dei pin sono sul retro: puoi
controllarli mentre saldi dal lato rame. Fai lo stesso controllo sulla polarità
del connettore della batteria **PW0** rispetto al cavo della tua LiPo (vedi
[regole di sicurezza](index.md#regole-di-sicurezza-comuni)).

### 6 · Elettrolitici (EC0, EC1)

![Passo 6: condensatori elettrolitici](../images/pcb/saldatura-6.svg){ data-gallery="saldatura" }

**Polarizzati**: il reoforo lungo (+) va nel foro marcato **+** in serigrafia,
quindi la striscia (−) stampata sul condensatore resta dal lato opposto. Un elettrolitico al
contrario si scalda e può aprirsi. EC0 è il 1000 µF, EC1 il 47 µF.

### 7 · Zoccoli dei moduli (A2, BT1, U5)

![Passo 7: strip femmina per Nano, HC-05 e TCA9548A](../images/pcb/saldatura-7.svg){ data-gallery="saldatura" }

Usa strip femmina per Arduino Nano (2 × 15), HC-05 (1 × 6) e TCA9548A (2 × 12),
così potrai sostituire i moduli. Trucco per allinearle: infila le strip sui pin
del modulo, appoggia il tutto sulla scheda e salda i due pin agli estremi di ogni
fila; poi togli il modulo e completa le saldature.

L'HC-05 ha i pin perpendicolari alla sua schedina: infilato nella strip resta
**parallelo alla PCB**, con i componenti rivolti verso l'alto, e si allunga verso
sinistra sopra l'MT3608, Q3 e CC6. A circa 11 mm d'altezza passa sopra il
trimmer dell'MT3608, che resta raggiungibile togliendo l'HC-05 dallo zoccolo. Controlla l'orientamento con le scritte EN, VCC, GND, TXD,
RXD e STATE stampate accanto allo zoccolo: devono corrispondere a quelle
dell'HC-05.

### 8 · Caricatore e boost (PWM1, PWM2)

![Passo 8: TP4056 e MT3608](../images/pcb/saldatura-8.svg){ data-gallery="saldatura" }

**Tara l'MT3608 a 5,0 V prima di saldarlo** (vedi
[regole di sicurezza](index.md#regole-di-sicurezza-comuni)). I due moduli si
saldano con spezzoni di reoforo o pin a pettine passanti nelle piazzole: tienili
paralleli alla scheda, rispettando le diciture IN/OUT/B± e VIN/VOUT della
serigrafia. Il connettore USB-C del TP4056 deve sporgere verso il bordo.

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
   [firmware](../technical/firmware.md#arduino-nano)), il TCA9548A e un display su DIS0:
   all'accensione deve comparire `K-Loud CH1 / Attesa BT...` (`Waiting for BT` con il firmware in inglese).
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
