# ESP32-C3 SuperMini (Bluetooth LE)

Variante di K-Loud basata sulla scheda **ESP32-C3 SuperMini** (es. DUBEUYEW
"ESP32-C3 Mini") con il **Bluetooth Low Energy integrato** al posto dell'HC-05.
La versione con Arduino Nano resta documentata in [Arduino Nano + HC-05](nano.md).

> **App desktop:** la C3 ha solo Bluetooth LE, senza il profilo seriale SPP, e
> Windows non crea una porta COM. Nell'app scegli il trasporto **Bluetooth LE**
> in *Impostazioni*: si collega da sola al servizio descritto in
> [protocollo](../technical/protocol.md#trasporto-ble-esp32-c3), senza associazione
> (vedi [manuale dell'applicazione](../app.md#variante-esp32-c3-bluetooth-le)).

## Panoramica

```mermaid
flowchart LR
    USB[USB-C 5V] --> TP[TP4056 + DW01<br/>caricatore]
    TP <--> BAT[(LiPo 1S<br/>3,7 V)]
    TP -- OUT+ --> LS[Load sharing<br/>P-MOSFET + Schottky]
    USB -- 5V --> LS
    LS --> SW[Interruttore] --> BOOST[MT3608<br/>boost 5,0 V]
    BOOST -- 1N5817 --> C3[ESP32-C3 SuperMini<br/>pin 5V → LDO 3,3 V]
    C3 -- 3,3 V --> MUX[TCA9548A]
    C3 -- 3,3 V --> MCP[MCP23017]
    C3 -- 3,3 V --> ENC[4x KY-040]
    C3 -- I2C GPIO21/GPIO9 --> MUX
    C3 -- I2C --> MCP
    MUX -- canali 0..3 --> OLED[4x OLED 0.91''<br/>SSD1306 128x32]
    ENC -- CLK/DT --> C3
    ENC -- SW --> MCP
    C3 -. BLE .-> PC[PC Windows<br/>app K-Loud]
```

**Differenze rispetto al Nano**
- **Bluetooth integrato**: niente HC-05, partitore sulla RX e interruttore a MOSFET.
- **Tutto a 3,3 V**: la C3 **non tollera 5 V** sui GPIO. Encoder, OLED, TCA9548A e
  MCP23017 si alimentano dal pin **3V3** della scheda, non dal 5 V.
- **MCP23017**: la SuperMini ha solo 13 GPIO, ne servirebbero 16. I 4 pulsanti
  degli encoder e il rilevamento USB passano a un expander I2C sullo stesso bus
  dei display.
- **Secondo Schottky dopo il boost**: sulla SuperMini il pin 5V è collegato
  direttamente al VBUS dell'USB-C, senza diodo. Il 1N5817 impedisce che boost e
  porta USB del PC si alimentino a vicenda quando colleghi la scheda per programmarla.
- **Boost mantenuto**: il regolatore della scheda (LDO 3,3 V, max ~500 mA) ha
  bisogno di qualche centinaio di mV di margine; dal boost riceve ~4,7 V per tutta
  la scarica della LiPo.

## Distinta componenti (BOM)

| Q.tà | Componente | Note |
|---|---|---|
| 1 | **ESP32-C3 SuperMini** (es. DUBEUYEW ESP32-C3 Mini) | Chip **ESP32-C3FN4** (con flash integrata): i cloni marcati solo "ESP32-C3" non funzionano |
| 4 | Encoder rotativo **KY-040** (o EC11 + manopole) | Con pulsante integrato; con EC11 "nudi" vedi la nota sugli encoder |
| 4 | OLED **0.91" 128x32 SSD1306 I2C** | Alimentazione 3,3 V |
| 1 | Multiplexer I2C **TCA9548A** (breakout) | |
| 1 | Expander I2C **MCP23017** (breakout, es. CJMCU-2317) | Indirizzo 0x20 |
| 1 | Batteria **LiPo 1S 3,7 V** 1500–2500 mAh con protezione, connettore JST-PH | Oppure 18650 + portabatteria |
| 1 | Modulo caricatore **TP4056 USB-C con protezione** (6 pad: IN+, IN−, B+, B−, OUT+, OUT−) | Corrente di carica di default 1 A: con batterie < 1000 mAh sostituisci R_PROG |
| 1 | Modulo boost **MT3608** | Da tarare a 5,0 V |
| 1 | P-MOSFET logic level **AO3401** (SOT-23, su adattatore) | Load sharing |
| 2 | Diodo Schottky **1N5817** (o SS34) | Load sharing + uscita del boost |
| 1 | Interruttore a slitta SPDT | |
| 3 | Resistori 100 kΩ | Partitore batteria (2), pull-down gate load sharing (1) |
| 1 | Resistore 10 kΩ | Partitore USB, lato alto |
| 1 | Resistore 15 kΩ | Partitore USB, lato basso |
| 2 | Condensatori ceramici 100 nF | Filtro su GPIO4, disaccoppiamento del MCP23017 |
| 1 | Elettrolitico 220 µF 10 V | Riserva sul rail 5 V, vicino alla C3: assorbe i picchi della radio BLE. Polarizzato: striscia (−) a GND |
| — | Millefori, cavetti Dupont, connettori JST, viti, 4 manopole, contenitore (es. stampato 3D) | |

## Piedinatura della ESP32-C3 SuperMini

Vista dall'alto con l'USB-C in alto. **Controlla la serigrafia della tua scheda**:
alcuni produttori cambiano l'ordine dei pin, e negli schemi i pin sono indicati
per nome.

| Lato sinistro | Lato destro |
|---|---|
| 5V | GPIO5 |
| GND | GPIO6 |
| 3V3 | GPIO7 |
| GPIO4 | GPIO8 (LED blu, attivo basso) |
| GPIO3 | GPIO9 (pulsante BOOT) |
| GPIO2 | GPIO10 |
| GPIO1 | GPIO20 |
| GPIO0 | GPIO21 |

| GPIO | Uso in K-Loud | Perché qui |
|---|---|---|
| 0, 1, 3, 5 | CLK (A) degli encoder 1–4 | Solo i GPIO 0–5 possono risvegliare la C3 dal deep sleep |
| 6, 7, 10, 20 | DT (B) degli encoder 1–4 | Non sono pin di strapping, quindi un encoder fermo a livello basso non blocca l'avvio |
| 4 | Misura batteria (ADC1_CH4) | Va usato l'ADC1 (GPIO 0–4): l'ADC2 della C3 non è affidabile |
| 21 | SDA | All'avvio la ROM ci scrive il log di boot: sull'I2C è innocuo, su un encoder sarebbe un cortocircuito |
| 9 | SCL | Pin di strapping (BOOT): il pull-up del bus lo tiene alto all'accensione |
| 2, 8 | Liberi | Pin di strapping (e LED su GPIO8): da lasciare liberi o alti all'avvio |

## Tabella dei collegamenti

!!! info "Legenda degli schemi"
    | Colore / simbolo | Significato |
    |---|---|
    | Filo **rosso** | 5V |
    | Filo **magenta** | 3,3 V |
    | Filo **nero** | GND |
    | Filo **giallo** | CLK (A) degli encoder · SCL del bus I2C |
    | Filo **blu** | DT (B) degli encoder · SDA del bus I2C |
    | Filo **verde** | SW (pulsante) degli encoder |
    | **Pallino** | Collegamento fra due fili |
    | **Ponticello** (archetto) | Due fili che si incrociano senza toccarsi |
    | Etichetta **gialla** su un pin | Pin usato nello schema |

### Encoder (KY-040) e pulsanti

![Collegamento dei 4 encoder KY-040 alla C3 e al MCP23017](../images/esp32c3/wiring-encoders.svg)

| Encoder | CLK (A) | DT (B) | SW | + | GND |
|---|---|---|---|---|---|
| 1 | GPIO0 | GPIO6 | MCP23017 GPA0 | **3V3** | GND |
| 2 | GPIO1 | GPIO7 | MCP23017 GPA1 | **3V3** | GND |
| 3 | GPIO3 | GPIO10 | MCP23017 GPA2 | **3V3** | GND |
| 4 | GPIO5 | GPIO20 | MCP23017 GPA3 | **3V3** | GND |

!!! danger "Encoder a 3,3 V: la C3 non tollera 5 V"
    Il "+" dei KY-040 va a **3,3 V**: i pull-up da 10 kΩ del modulo portano CLK e
    DT alla tensione di "+", e a 5 V danneggerebbero la C3.

I pulsanti passano dal MCP23017 (GPA0–GPA3), sullo stesso bus I2C dei display
(vedi [I2C](#i2c-tca9548a-mcp23017-e-oled)); GPA4 serve al rilevamento USB (vedi
[Alimentazione](#alimentazione)).

Il firmware attiva i pull-up interni, ma in deep sleep quelli della C3 non sono
garantiti. Con encoder EC11 "nudi" aggiungi quindi un **10 kΩ fra ogni CLK e 3V3**,
altrimenti la rotazione potrebbe non risvegliare il device. I pulsanti usano i
pull-up interni del MCP23017 e non richiedono altro. Se un encoder conta al
contrario scambia CLK e DT, oppure usa *Inverti direzione* nell'app.

### I2C: TCA9548A, MCP23017 e OLED

![Collegamento di TCA9548A, MCP23017 e dei 4 OLED](../images/esp32c3/wiring-i2c.svg)

| TCA9548A | Collegamento |
|---|---|
| VIN | **3V3** |
| GND | GND |
| SDA | GPIO21 |
| SCL | GPIO9 |
| A0, A1, A2 | GND (indirizzo 0x70) |
| RST | lasciare libero (pull-up sul modulo) |
| SD0 / SC0 … SD3 / SC3 | OLED 1…4: SDA / SCL |

| MCP23017 | Collegamento |
|---|---|
| VDD | **3V3**, con 100 nF verso VSS vicino al chip |
| VSS | GND |
| SDA / SCL | GPIO21 / GPIO9 (stesso bus del TCA9548A, **non** dietro il multiplexer) |
| RST | **3V3**: è obbligatorio, senza pull-up il chip resta in reset |
| A0, A1, A2 | GND (indirizzo 0x20) |
| GPA0–GPA3 | SW degli encoder 1–4 |
| GPA4 | Partitore USB (vedi Alimentazione) |
| GPA5–GPA7, GPB0–GPB7 | Liberi |

Ogni OLED: VCC → **3V3**, GND → GND. I pull-up del bus principale sono quelli
del breakout TCA9548A (verso VIN, quindi a 3,3 V); quelli dei canali secondari
sono sui moduli OLED.

### Alimentazione

![Catena di alimentazione con secondo Schottky verso la C3](../images/esp32c3/wiring-power.svg)

!!! danger "Tara l'MT3608 prima di collegare la C3"
    Regola il boost a **5,0 V** con il multimetro prima di collegarlo. Il secondo
    1N5817 (D2) è indispensabile: la SuperMini non ha un diodo fra USB-C e pin
    5V, e senza D2 boost e porta USB del PC si alimenterebbero a vicenda.
    L'elettrolitico da 220 µF va vicino alla C3, con la striscia (−) a GND.

![Partitori di misura su GPIO4 (batteria) e GPA4 (USB)](../images/esp32c3/wiring-sense.svg)

!!! info "Valori attesi sui partitori"
    - **GPIO4** ≈ metà della tensione di batteria (4,2 V → 2,1 V); il 100 nF
      stabilizza la lettura dell'ADC.
    - **GPA4** ≈ 3,0 V con USB collegato (livello alto), 0 V senza. Il firmware
      disattiva il pull-up interno di GPA4.

La parte fino al boost è identica alla versione Nano (vedi [Arduino Nano](nano.md#alimentazione)
per il funzionamento del load sharing).

| Da | A | Note |
|---|---|---|
| Batteria + / − | TP4056 B+ / B− | |
| TP4056 IN+ | Anodo Schottky 1N5817 (D1) | 5 V USB |
| Catodo D1 | Nodo **SYS** | |
| TP4056 OUT+ | **Drain** P-MOSFET load sharing (AO3401) | Batteria protetta |
| **Source** P-MOSFET | Nodo **SYS** | |
| **Gate** P-MOSFET | TP4056 IN+ e 100 kΩ verso GND | Il 100 kΩ va al GND comune (OUT−), non a IN− |
| Nodo SYS | Interruttore → MT3608 VIN+ | |
| MT3608 VOUT+ | Anodo del secondo 1N5817 (D2) | Tarato a 5,0 V |
| Catodo D2 | **Pin 5V della C3** | ~4,7 V all'ingresso del regolatore della scheda |
| Elettrolitico 220 µF | + al pin 5V della C3, − (striscia) a GND | Vicino alla scheda |
| TP4056 OUT− / MT3608 GND / GND della C3 | GND comune | |
| TP4056 OUT+ → 100 kΩ → **GPIO4** → 100 kΩ → GND | Misura batteria | + 100 nF fra GPIO4 e GND |
| TP4056 IN+ → 10 kΩ → **GPA4** → 15 kΩ → GND | Rileva USB/ricarica | 3,0 V con USB: livello alto per il MCP23017 |

**Non collegare mai il pin 5V o il 3V3 della C3 direttamente alla batteria o al
nodo SYS, saltando il boost.** Collegando poi l'USB-C della scheda al PC, i 5 V
del PC finirebbero sul nodo SYS e, attraverso il MOSFET di load sharing,
direttamente nella batteria, senza il controllo di carica del TP4056. Con il
boost in mezzo questo non succede: il suo diodo d'uscita blocca la corrente
all'indietro, e D2 impedisce che il boost alimenti la porta USB del PC.

## Montaggio passo per passo

1. **Tara l'MT3608** prima di collegarlo: alimentalo dalla batteria (o 3,7 V da
   alimentatore), misura l'uscita col multimetro e gira il trimmer fino a **5,0 V**.
   Di fabbrica può uscire anche a 20 V e più.
2. **Carica il firmware** sulla C3 via USB-C, prima di cablarla (vedi [firmware](../technical/firmware.md#esp32-c3)).
3. Monta la sezione di alimentazione su millefori e verifica, senza la C3:
   - senza USB e interruttore ON: 5,0 V all'uscita del boost, ~4,7 V dopo D2;
   - con USB: stessi valori, LED di carica del TP4056 acceso;
   - tensione sul punto GPIO4 ≈ metà della tensione di batteria; sul punto GPA4 ≈ 3,0 V con USB e 0 V senza.
4. Collega la C3 e misura **3,3 V** sul pin 3V3.
5. Collega TCA9548A, MCP23017 e un OLED alla volta: all'accensione ogni display
   mostra `K-Loud CHn / Attesa BT...` (`Waiting for BT` con il firmware in inglese) con l'icona della batteria.
6. Collega gli encoder, controllando che il "+" vada a **3V3**.
7. Nell'app desktop scegli il trasporto **Bluetooth LE** e salva: i display passano dalla schermata di attesa ai nomi dei canali.

Per riprogrammare la C3 con il device montato, porta l'interruttore su OFF: la
scheda viene alimentata solo dall'USB-C, e D2 impedisce che i 5 V del PC tornino
verso il boost.

## Consumi stimati

Valori indicativi da verificare con un multimetro sulla batteria (includono
l'efficienza del boost, ~85%, e il regolatore lineare della scheda):

| Stato | Corrente dalla batteria | Autonomia con 2000 mAh |
|---|---|---|
| Attivo, BLE connesso, display accesi | 70–120 mA | ~17–28 h |
| Display spenti, BLE connesso | 30–50 mA | ~40–65 h |
| Deep sleep (BLE spento) | 1–5 mA | ~2–10 settimane |

In deep sleep la C3 assorbe pochi µA: il consumo residuo viene dal boost a vuoto,
dal LED di alimentazione della scheda (se presente), dal regolatore e dai
partitori. Per lunghi periodi di inutilizzo usa l'interruttore.

## Risoluzione problemi

| Sintomo | Causa probabile |
|---|---|
| La C3 non parte o resta in modalità download | GPIO9 (SCL) tenuto basso all'accensione: bus I2C in corto o un modulo che blocca SCL |
| Display neri | TCA9548A non a 0x70 (A0–A2 non a GND), SDA/SCL invertiti, OLED alimentati male |
| Pulsanti senza effetto | MCP23017 con RST non collegato a 3V3, indirizzo diverso da 0x20, VDD mancante |
| Encoder salta o conta doppio | Scambio CLK/DT, oppure encoder con 2 scatti per ciclo: aumenta la sensibilità nell'app |
| Non si risveglia ruotando un encoder | Encoder EC11 senza pull-up esterno su CLK (vedi sopra) |
| "Batteria scarica" con batteria carica | Partitore su GPIO4 assente o con valori diversi da 100k/100k |
| Icona di carica assente con USB collegato | Partitore 10k/15k su GPA4 mancante o invertito |
| Si riavvia quando trasmette o con i display accesi | Boost sottodimensionato, D2 mancante o senza elettrolitico sul 5 V |
