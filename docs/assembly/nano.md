# Arduino Nano + HC-05 (hand-wired)

This guide describes the **Arduino Nano + HC-05** variant built on a breadboard
or perfboard. For the same variant on a printed circuit board see [PCB](pcb.md);
for the variant with the **ESP32-C3 SuperMini** and built-in Bluetooth LE see
[ESP32-C3](esp32c3.md).

## Overview

```mermaid
flowchart LR
    USB[USB-C 5V] --> TP[TP4056 + DW01<br/>charger]
    TP <--> BAT[(LiPo 1S<br/>3.7 V)]
    TP -- OUT+ --> LS[Load sharing<br/>P-MOSFET + Schottky]
    USB -- 5V --> LS
    LS --> SW[Switch] --> BOOST[MT3608<br/>5.0 V boost]
    BOOST -- 5V --> NANO[Arduino Nano]
    BOOST -- 5V --> MUX[TCA9548A]
    BOOST -- 5V --> ENC[4x KY-040]
    BOOST -- 5V via MOSFET D13 --> BT[HC-05]
    NANO -- I2C A4/A5 --> MUX
    MUX -- channels 0..3 --> OLED[4x OLED 0.91''<br/>SSD1306 128x32]
    NANO -- D8/D9 --> BT
    BT -. Bluetooth SPP .-> PC[Windows PC<br/>K-Loud app]
```

**Why these choices**
- **TCA9548A**: the 4 OLEDs all have the same I2C address (0x3C); the multiplexer puts them on 4 separate buses.
- **HC-05**: classic Bluetooth SPP; on Windows it becomes a COM port, no drivers needed.
- **Load sharing**: with USB connected the circuit runs from USB while the battery charges; unplugging USB switches to the battery without interruption.
- **5 V boost**: the 16 MHz Nano, the HC-05 and the OLEDs work reliably at 5 V for the whole LiPo discharge (4.2 → 3.3 V).

## Bill of materials (BOM)

| Qty | Component | Notes |
|---|---|---|
| 1 | Arduino Nano (ATmega328P, 5 V) | CH340 clones are fine too |
| 4 | **KY-040** rotary encoder (or EC11 + knobs) | With built-in button |
| 4 | **0.91" 128x32 SSD1306 I2C** OLED | 3.3–5 V supply |
| 1 | **TCA9548A** I2C multiplexer (breakout) | |
| 1 | **HC-05** module with 6-pin breakout (EN, VCC, GND, TXD, RXD, STATE) | |
| 1 | **1S 3.7 V LiPo** battery 1500–2500 mAh with protection, JST-PH connector | Or an 18650 + holder |
| 1 | **TP4056 USB-C charger module with protection** (6 pads: IN+, IN−, B+, B−, OUT+, OUT−) | Default charge current 1 A: with batteries < 1000 mAh replace R_PROG |
| 1 | **MT3608** boost module | To be set to 5.0 V |
| 2 | **AO3401** logic-level P-MOSFET (SOT-23, on an adapter) | One for load sharing, one to turn off the HC-05 |
| 1 | **BC547** / 2N2222 NPN | Drives the HC-05 MOSFET. Watch the pinout: BC547 is C-B-E, the 2N2222/PN2222 in TO-92 is E-B-C (flat side facing you) |
| 1 | **1N5817** Schottky diode (or SS34) | Load sharing |
| 1 | SPDT slide switch | |
| 4 | 100 kΩ resistors | Battery divider (2), load sharing gate pull-down (1), spare |
| 4 | 10 kΩ resistors | USB divider (2), HC-05 gate pull-up (1), NPN base (1) |
| 1 | 1 kΩ resistor + 1 2.2 kΩ resistor (or 2× 1 kΩ in series) | 5 V → 3.3 V divider on the HC-05's RX |
| 3 | 100 nF ceramic capacitors | Filter on A6 and A7, decoupling on the HC-05 pins |
| 1 | 220 µF 10 V electrolytic | Reserve on the 5 V rail: absorbs the HC-05's peaks (while transmitting and at power-on via the MOSFET) and avoids Nano resets. Polarized: stripe (−) to GND |
| 1 | 1000 µF 10 V electrolytic | Replaces the 220 µF as the only reserve on the 5 V rail (see [variant with decoupling capacitors](#variant-with-decoupling-capacitors-recommended)) |
| 1 | 47 µF 10 V electrolytic + 100 nF ceramic | In parallel on the VCC of OLED 1 (display 0) (see [variant with decoupling capacitors](#variant-with-decoupling-capacitors-recommended)) |
| — | Perfboard, Dupont wires, JST connectors, screws, 4 knobs, case (e.g. 3D printed) | |

> **Simpler alternative for the power supply**: a module like the *Adafruit
> PowerBoost 1000C* integrates charger, load sharing and 5 V boost. In that case
> skip the "Power supply" section and connect its 5 V output to the switch and
> to the Nano's 5V pin; the USB divider (A7) is taken from its USB pin.

## Wiring table

The following diagrams show the connections module by module.

!!! info "Diagram legend"
    | Colour / symbol | Meaning |
    |---|---|
    | **Red** wire | 5V |
    | **Black** wire | GND |
    | **Yellow** wire | Encoder CLK (A) · I2C bus SCL |
    | **Blue** wire | Encoder DT (B) · I2C bus SDA |
    | **Green** wire | Encoder SW (button) |
    | **Dot** | Connection between two wires |
    | **Jumper** (small arc) | Two wires crossing without touching |
    | **Yellow** label on a pin | Pin used in the diagram |

### Encoders (KY-040)

![Connecting the 4 KY-040 encoders to the Nano](../images/wiring-encoders.svg)

| Encoder | CLK (A) | DT (B) | SW | + | GND |
|---|---|---|---|---|---|
| 1 | D2 | D3 | D4 | 5V | GND |
| 2 | D5 | D6 | D7 | 5V | GND |
| 3 | D10 | D11 | D12 | 5V | GND |
| 4 | A0 | A1 | A2 | 5V | GND |

The firmware enables the internal pull-ups anyway, so "bare" encoders (EC11)
work too: common to GND, A/B/SW to the listed pins. If an encoder counts
backwards swap CLK and DT, or use *Invert direction* in the app.

### I2C: TCA9548A and OLEDs

![Connecting the TCA9548A and the 4 OLEDs](../images/wiring-i2c.svg)

| TCA9548A | Connection |
|---|---|
| VIN | 5V |
| GND | GND |
| SDA | A4 |
| SCL | A5 |
| A0, A1, A2 | GND (address 0x70) |
| RST | leave unconnected (pull-up on the module) |
| SD0 / SC0 | OLED 1: SDA / SCL |
| SD1 / SC1 | OLED 2: SDA / SCL |
| SD2 / SC2 | OLED 3: SDA / SCL |
| SD3 / SC3 | OLED 4: SDA / SCL |
| SD4 / SC4 … SD7 / SC7 | Free |

Each OLED: VCC → 5V, GND → GND. The pull-ups of the downstream channels are the
ones already on the OLED modules.

### HC-05 Bluetooth

![HC-05 connection with divider on RXD and D13 switch](../images/wiring-hc05.svg)

| HC-05 | Connection |
|---|---|
| VCC | **Switched** 5V (AO3401 drain, see below) |
| GND | GND |
| TXD | D8 (direct) |
| RXD | D9 through a divider: D9 → 1 kΩ → RXD → 2.2 kΩ → GND |
| STATE | A3 |
| EN/KEY | not connected (only needed for the AT configuration) |

**HC-05 power switch** (enables deep sleep):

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

!!! info "How the switch works"
    - **D13 HIGH** → the NPN conducts → gate to GND → HC-05 **on**.
    - **D13 LOW** → the 10 kΩ pull-up brings the gate to 5 V → HC-05 **off** (deep sleep).

!!! warning "Transistor pinout"
    BC547 with the flat side facing you: **C – B – E**. If you use a 2N2222/PN2222
    in TO-92 the order is reversed: **E – B – C**.

If you'd rather skip this stage connect the HC-05's VCC directly to 5 V: the
firmware works the same, but in deep sleep the HC-05 stays on (higher
consumption).

> The Nano's "L" LED is connected to D13 and stays on while the HC-05 is
> powered (~2 mA). To save power you can remove it or cut its trace.

#### Decoupling capacitors (recommended)

While transmitting the HC-05 draws short but intense current peaks. On battery
the boost can't keep up and the 5 V drops for an instant: the Nano restarts and
the displays turn off and on again, typically while you turn the knobs (every
detent is transmitted to the computer). With USB connected the problem doesn't
occur.

![HC-05 with the decoupling capacitors highlighted](../images/wiring-hc05-decoupling.svg)

| # | Component | Where |
|---|---|---|
| 1 | **100 nF** ceramic (104) | Between VCC and GND of the HC-05, soldered directly on the pins, leads as short as possible |
| 2 | **1000 µF 10 V** electrolytic (instead of the 220 µF) | Between 5 V and GND next to the AO3401's source, stripe (−) to GND |

The electrolytic goes **before** the MOSFET: if you put it on the switched 5 V,
every time the HC-05 turns on (startup and wake-up from deep sleep) the
capacitor's charging current pulls the rail down and resets the Nano.

### Power supply

![Power chain: TP4056, load sharing, switch, MT3608](../images/wiring-power.svg)

!!! danger "Set the MT3608 before connecting the Nano"
    Adjust the boost to **5.0 V** with the multimeter before connecting it to
    the rest of the circuit. The 5 V goes to the Nano's **5V pin**, not to VIN.

![Measurement dividers on A6 (battery) and A7 (USB)](../images/wiring-sense.svg)

!!! info "Expected values on the dividers"
    - **A6** ≈ half the battery voltage (4.2 V → 2.1 V).
    - **A7** ≈ 2.5 V with USB connected, 0 V without.
    - The 100 nF capacitors stabilize the ADC reading.

| From | To | Notes |
|---|---|---|
| Battery + / − | TP4056 B+ / B− | |
| TP4056 USB-C | — | Charging and power input |
| TP4056 IN+ | 1N5817 Schottky anode | 5 V USB |
| Schottky cathode | **SYS** node | |
| TP4056 OUT+ | Load sharing P-MOSFET **drain** (AO3401) | Protected battery |
| P-MOSFET **source** | **SYS** node | |
| P-MOSFET **gate** | TP4056 IN+ and 100 kΩ to GND | USB present → MOSFET off. The 100 kΩ goes to the common GND (OUT−), not to IN− |
| SYS node | Switch → MT3608 VIN+ | |
| MT3608 VOUT+ | **Nano 5V pin** (not VIN!) and 5 V rail | Set to 5.0 V |
| TP4056 OUT− / MT3608 GND | Common GND | |
| 220 µF electrolytic | + to the 5 V rail, − (stripe) to GND | As close as possible to HC-05 and OLEDs |
| TP4056 OUT+ → 100 kΩ → **A6** → 100 kΩ → GND | Battery measurement | + 100 nF between A6 and GND |
| TP4056 IN+ → 10 kΩ → **A7** → 10 kΩ → GND | USB/charging detection | + 100 nF between A7 and GND |

How load sharing works: without USB the gate is pulled to GND, the P-MOSFET
conducts and the system runs on battery. With USB the gate rises to 5 V, the
MOSFET turns off and the system is powered from USB through the Schottky, while
the TP4056 charges the battery without the load interfering with end-of-charge
detection.

The switch turns the device off but the battery keeps charging if USB is
connected.

## Step-by-step assembly

1. **Set the MT3608** before connecting it: power it from the battery (or 3.7 V
   from a bench supply), measure the output with the multimeter and turn the
   trimmer until it reads **5.0 V**. Turn counter-clockwise to lower it: out of
   the box it can output 20 V or more.
2. **Configure the HC-05** (see below).
3. **Upload the firmware** to the Nano over USB (see [firmware](../technical/firmware.md#arduino-nano)).
4. Build the power section on the perfboard and check, without the Nano:
   - without USB and switch ON: 5.0 V at the boost output;
   - with USB: 5.0 V at the output, TP4056 charge LED on;
   - voltage on A6 ≈ half the battery voltage; on A7 ≈ 2.5 V with USB and 0 V without.
5. Connect the TCA9548A and one OLED at a time: at power-on each display shows
   `K-Loud CHn / Waiting for BT` with the battery icon.
6. Connect the encoders and the HC-05.
7. Pair the device with the computer and start the app (see the [app manual](../app.md)).

When uploading over USB with the battery fitted, set the switch to OFF: this way
the 5 V comes only from the Nano's USB.

## Breadboard and perfboard

Two ready-made layouts, with the same positions and the same complete circuit
(battery and power supply included): the breadboard prototype and the final
soldered version. The connections of both drawings have been checked
automatically against the schematic (40 nets). Rows a–j and columns 1–63 as
printed on an 830-hole breadboard.

### Breadboard prototype

![Layout on an 830-hole breadboard](../images/layout-breadboard.svg)

On the breadboard rails **+** is marked in red and **−** in blue.

!!! warning "Connect the LiPo last"
    First test with the battery disconnected and the switch OFF: the circuit is
    powered by the Nano's USB and you can check displays, encoders and
    Bluetooth safely. Then set the MT3608 to 5.0 V on its own, connect it, and
    only at the end connect the battery. Breadboard contacts are not reliable:
    with the LiPo connected **don't leave the prototype charging unattended**.

| Component | Position |
|---|---|
| Arduino Nano | Columns 3–17, pins in row **d** (D12 … TX1) and row **h** (D13 … VIN), USB on the left |
| HC-05 | Row **a**, columns 37–42 (STATE, RXD, TXD, GND, VCC, EN), module facing outwards |
| R1 1 kΩ | e33 – e38 |
| R2 2.2 kΩ | d38 – d43 |
| Q1 BC547 | c47 (C), c48 (B), c49 (E), flat side towards row e |
| Q2 AO3401 on adapter | c51 (S), c52 (D), c53 (G), adapter mounted vertically |
| R3 10 kΩ | a53 – upper + rail |
| R4 10 kΩ | e48 – f48, across the central channel |
| C3 220 µF | Column 45: + on the upper + rail, − (stripe) on the − rail |
| R5 100 kΩ | g54 – g58 |
| R6 100 kΩ | j54 – lower − rail |
| C1 100 nF | h54 – h55 |
| R7 10 kΩ | h56 – h60 |
| R8 10 kΩ | j56 – lower − rail |
| C2 100 nF | i55 – i56 |

| Jumper | From → to |
|---|---|
| Nano 5V | j14 → lower + rail |
| Nano GND | j16 → lower − rail |
| Upper rails | lower + rail col. 62 → upper + rail; lower − rail col. 63 → upper − rail |
| Column 43 = GND | a43 → upper − rail; HC-05 GND: c40 → c43 |
| D9 → RXD divider | c33 → c6 |
| TXD → D8 | b39 → b7 |
| STATE → A3 | c37 → i9 |
| AO3401 gate | d47 → d53 |
| AO3401 source to 5V | a51 → upper + rail |
| Switched 5V to the HC-05 | b52 → b41 |
| Emitter to GND | a49 → upper − rail |
| D13 → base | j48 → i3 |
| Column 55 = GND | j55 → lower − rail |
| A6 / A7 | f54 → i12 · f56 → i13 |

External modules with male-female Dupont wires:

| Module | Connections |
|---|---|
| Encoder 1 | CLK a13 · DT a12 · SW a11 · + upper + rail col. 25 · GND upper − rail col. 26 |
| Encoder 2 | CLK a10 · DT a9 · SW a8 · + col. 22 · GND col. 23 |
| Encoder 3 | CLK a5 · DT a4 · SW a3 · + col. 19 · GND col. 20 |
| Encoder 4 | CLK j6 · DT j7 · SW j8 · + lower + rail col. 2 · GND lower − rail col. 1 |
| TCA9548A | SDA j10 · SCL j11 · VIN lower + rail col. 20 · GND, A0, A1, A2 lower − rail col. 22, 24, 26, 28 |
| OLED 1–4 | SDA/SCL to the TCA9548A's SDn/SCn pins (female-female); VCC lower + rail col. 35, 43, 52, 60; GND lower − rail col. 34, 42, 51, 59 |

Power supply and battery:

| Component / jumper | Position |
|---|---|
| Q3 AO3401 (load sharing) | c59 (S), c60 (D), c61 (G), adapter mounted vertically |
| D1 1N5817 | Lying between a61 (anode) and a59 (cathode, band towards a59) |
| R9 100 kΩ (gate pull-down) | e61 – e57 |
| Upper column 57 = GND | a57 → upper − rail |
| IN+ to the USB divider | b61 → f60 |
| OUT+ to the battery divider | b60 → f58 |

| Module | Connections |
|---|---|
| TP4056 | IN+ → d61 · OUT+ → d60 · OUT− → upper − rail col. 56 · B+/B− → battery · IN− free |
| Switch | C → d59 · ON → MT3608 VIN+ · OFF free |
| MT3608 | VIN− → upper − rail col. 59 · VOUT+ → upper + rail col. 61 · VOUT− → upper − rail col. 60 |

The circuit's 5V comes from the MT3608 on the rails and powers the Nano from
its 5V pin (jumper j14). On many breadboards the rails are split in the middle:
in that case bridge the two halves of each rail. The AO3401 SOT-23 adapters have
their pins in S-D-G order: if yours has a different order, move the connections
accordingly.

#### Variant with decoupling capacitors (recommended)

While transmitting the HC-05 draws short but intense current peaks. On the
breadboard the 5 V reaching the OLEDs drops for an instant and the displays
turn off and on again by themselves (the Nano doesn't restart: names and volumes
come back right away), typically while you turn the knobs, because every detent
is transmitted to the computer. The fix is a bigger reserve on the 5 V rail (a
single 1000 µF electrolytic instead of the 220 µF) and local decoupling on the
first display.

![Breadboard with the decoupling capacitors highlighted](../images/layout-breadboard-decoupling.svg)

| Component | Position |
|---|---|
| C4 100 nF ceramic (104) | e40 – e41: column 40 = GND, column 41 = HC-05 VCC |
| C3 1000 µF 10 V (instead of the 220 µF) | Column 45: + on the upper + rail, − (stripe) on the − rail |
| C5 100 nF ceramic (104) | Column 31, between the lower − and + rails (OLED 1 / display 0) |
| C6 47 µF 10 V | Column 33: − (stripe) on the lower − rail, + on the lower + rail, in parallel with C5 |

C5 and C6 go only on OLED 1 (display 0, channel SD0): the other displays have
no capacitors of their own.

C3 goes on the rails, that is **before** the AO3401: if you put it on the
switched 5 V, every time the HC-05 turns on (startup and wake-up from deep
sleep) the capacitor's charging current pulls the rail down and resets the Nano.

### Final version on perfboard

![Layout on a breadboard-style stripboard, with battery](../images/layout-millefori.svg)

I recommend an 830-hole **breadboard-style perfboard** (e.g. ElectroCookie,
Adafruit Perma-Proto): it has the same 5-hole strips and the same rails, so the
prototype transfers 1:1 and every position in the tables above stays valid.
Compared to a single-pad perfboard you save dozens of wires to solder, which are
the most common source of mistakes. If you use a classic perfboard anyway,
recreate the strips by joining each group of 5 pads with a tinned wire.

Differences from the prototype:
- **Nano and HC-05 on female headers**, so they can be removed; encoders and
  TCA9548A on male headers soldered in the same holes as the wires.
- Everything else, power supply included, has the positions of the tables above.

**Before connecting the battery**
1. Set the MT3608 to 5.0 V on its own, before soldering it to the board.
2. Check the polarity of the battery's JST connector: it isn't standard across
   manufacturers, the red wire must reach the TP4056's B+.
3. First power-on **without Nano and HC-05** in the headers: measure 5.0 V
   between the rails with the switch ON (on battery) and with the TP4056's USB
   connected.
4. Insulate the TP4056 and MT3608 (heat-shrink or Kapton tape) and fix them so
   they don't touch the board: the back of the modules has exposed pads.
5. Keep an eye on the first charges: at 1 A the TP4056 gets warm.

### 28×22 single-hole perfboard

A compact alternative on a classic single-pad perfboard of 28 columns × 22 rows
(about 71 × 56 mm), with everything on board: Nano, TCA9548A, HC-05, TP4056,
MT3608 and the decoupling capacitors. Encoders, OLEDs, switch and battery are
connected with connectors. Rows A–V from the top, columns 1–28 from the left,
seen from the component side.

![28×22 perfboard: component side and solder side](../images/layout-millefori-28x22.svg)

The drawing has two views:
- **TOP**, component side: position of the components and of the 29 insulated
  wires W1–W29 (red 5V, black GND, the other colours as in the other diagrams);
  solder traces are not shown;
- **BOTTOM ↔**, solder side seen mirrored: the tinned-wire traces to lay
  between the pads. The coloured circles are the ends of the W wires.

The connections have been checked automatically against the schematic
(40 nets, no shorts and no missing connections).

Assembly notes:
- **Nano and TCA9548A on female headers** (raised by about 8.5 mm): traces,
  wires and lying components (R1, R4, C6) pass under them. Mount these
  components before the headers.
- **HC-05 vertical** on its female header (column 19, rows D–I), with the
  module's component side facing the Nano: on the other side it touches the TCA.
- **TP4056 and MT3608**: their pads are not on a 2.54 mm pitch. Solder them with
  lead offcuts in the indicated holes and insulate the back of the modules
  (Kapton or heat-shrink).
- **TCA9548A HW-617**: the drawing uses pin rows 7 holes apart (17.8 mm). Check
  it on your module before soldering the headers.
- **W1 and W2** start from the same hole (A4): insert and solder the two wires
  together.
- **Capacitors**: the 1000 µF C3 replaces both the 220 µF and the 470 µF. C5
  (104) and C6 (47 µF) serve only OLED 1 (display 0): they sit in N23–N26, the
  point from which the 5 V goes down to row P and the OLED 1 connector.

| Component | Holes |
|---|---|
| Arduino Nano, female headers | row C (D12 in C2 … TX1 in C16) and row I (D13 in I2 … VIN in I16), USB to the left |
| TCA9548A HW-617, female headers | column 21 (VIN in B21 … SC1 in M21) and column 28 (SC7 in B28 … SD2 in M28) |
| MT3608 | VIN+ Q15 · VIN- U15 · VOUT+ Q28 · VOUT- U28 |
| TP4056 (USB-C to the left) | IN+ Q1 · OUT+ Q11 · B+ R11 · B- T11 · OUT- U11 |
| ENC 1 connector | SW A10 · DT A11 · CLK A12 · GND A13 · + A14 |
| ENC 2 connector | + A5 · GND A6 · SW A7 · DT A8 · CLK A9 |
| ENC 3 connector | GND B1 · SW B2 · DT B3 · CLK B4 · + B5 |
| ENC 4 connector | GND K3 · + K4 · CLK K5 · DT K6 · SW K7 |
| OLED 1 connector | SDA O13 · SCL O14 · VCC O15 · GND O16 |
| OLED 2 connector | GND O17 · VCC O18 · SCL O19 · SDA O20 |
| OLED 3 connector | SDA O21 · SCL O22 · VCC O23 · GND O24 |
| OLED 4 connector | GND O25 · VCC O26 · SCL O27 · SDA O28 |
| SWITCH connector | C P13 · ON Q13 |
| BATT connector | + R12 · - S12 |
| HC-05 connector | EN D19 · VCC E19 · GND F19 · TXD G19 · RXD H19 · STATE I19 |
| C1 100 nF | M9 – L9 |
| C2 100 nF | O4 – N4 |
| C3 1000 µF 10 V, Ø 8 mm (e.g. 8×20) | + M2 · − N2 (standing) |
| C4 100 nF | E18 – F18 |
| C5 100 nF (104) | + N26 · − N25 (OLED 1 / display 0) |
| C6 47 µF 10 V | + N23 · − N24 (lying, OLED 1 / display 0) |
| D1 1N5817 | anode M11 · cathode M12 (standing, band towards SYS) |
| Q1 BC547 | C M15 · B M16 · E M17 (flat side down) |
| Q2 AO3401 | S K15 · D K16 · G K17 (SOT-23 adapter) |
| Q3 AO3401 | G N10 · D N11 · S N12 (SOT-23 adapter) |
| R1 1 kΩ | D5 – H5 (lying) |
| R2 2.2 kΩ | J18 – M18 (lying) |
| R3 10 kΩ | L17 – L16 (standing) |
| R4 10 kΩ | J9 – J13 (lying) |
| R5 100 kΩ | L8 – K8 (standing) |
| R6 100 kΩ | K11 – L11 (standing) |
| R7 10 kΩ | O5 – N5 (standing) |
| R8 10 kΩ | L5 – L6 (standing) |
| R9 100 kΩ | N7 – M7 (standing) |

Insulated wires on the component side (red 5V, black GND):

| Wire | Net | From | To |
|---|---|---|---|
| W1 | 5V | A4 | J4 |
| W2 | 5V | A4 | D12 |
| W3 | GND | C1 | B6 |
| W4 | TXD | D10 | G18 |
| W5 | SDA | G12 | D20 |
| W6 | RXD | H18 | E10 |
| W7 | SCL | H12 | E20 |
| W8 | VBT | E17 | J16 |
| W9 | STATE | F11 | J19 |
| W10 | D13 | H2 | J8 |
| W11 | GND | H15 | L12 |
| W12 | 5V | H14 | J15 |
| W13 | GND | H17 | L18 |
| W14 | VUSB_S | J12 | N6 |
| W15 | SDA1 | J20 | N13 |
| W16 | BASE | N16 | J14 |
| W17 | SCL4 | J27 | N27 |
| W18 | VBAT_S | K9 | N9 |
| W19 | SCL1 | K20 | P14 |
| W20 | GBT | K18 | M14 |
| W21 | SDA4 | K27 | N28 |
| W22 | GND | L7 | M4 |
| W23 | GND | L10 | L7 |
| W24 | SDA2 | L22 | N20 |
| W25 | SCL3 | L27 | N22 |
| W26 | VUSB_S | M5 | O3 |
| W27 | VBAT | O11 | M8 |
| W28 | SDA3 | M27 | N21 |
| W29 | GND | N17 | U14 |

## HC-05 configuration

It needs to be done only once. The `firmware/tools/hc05_setup/hc05_setup.ino`
sketch sends the commands automatically:

| Command | Effect |
|---|---|
| `AT+ORGL` | Factory reset |
| `AT+NAME=K-Loud` | Name shown in Windows |
| `AT+PSWD=1234` | Pairing PIN (some firmwares want `AT+PSWD="1234"`) |
| `AT+ROLE=0` | Slave mode |
| `AT+UART=38400,0,0` | Baud rate used by the firmware |

Procedure:
1. Upload `hc05_setup.ino` to the Nano.
2. Connect the HC-05's EN/KEY to 3.3 V (or hold its little button) and press RESET on the Nano: the HC-05's LED blinks slowly (AT mode).
3. Open the Serial Monitor at **115200** baud, line ending **Both NL & CR**: you should see `OK` after each command, then `Done. You can now type more AT commands.`
4. Disconnect EN/KEY and upload the K-Loud firmware again.

## Estimated consumption

Indicative values to be checked with a multimeter on the battery (they include
the boost efficiency, ~85%):

| State | Battery current | Runtime with 2000 mAh |
|---|---|---|
| Active, BT connected, displays on | 70–100 mA | ~20–28 h |
| Displays off, BT connected | 35–55 mA | ~36–55 h |
| Deep sleep (HC-05 off) | 3–8 mA | ~10–25 days |
| Deep sleep, without the Nano's power LED and the D13 LED | 1–4 mA | ~3–8 weeks |

In deep sleep the residual current comes from the Nano board (power LED, CH340
USB chip), the boost and the dividers. To reduce it: remove the Nano's "ON"
LED, use the switch when you don't use the device for days, choose a boost with
low no-load consumption (e.g. TPS61023).

## Troubleshooting

| Symptom | Likely cause |
|---|---|
| Black displays | TCA9548A address other than 0x70 (A0–A2 not to GND), SDA/SCL swapped, OLED badly powered |
| Only one display works | OLEDs all connected to the same multiplexer channel |
| Encoder skips or counts double | CLK/DT swapped, or encoder with 2 detents per cycle: increase the sensitivity in the app |
| The app doesn't find the device | HC-05 not at 38400 baud, "incoming" COM port instead of "outgoing", wrong PIN |
| "Low battery" with a charged battery | Divider on A6 missing or with values other than 100k/100k |
| Restarts when turning the encoders (displays turning off and on by themselves, on battery only) | HC-05 current peaks while transmitting: add the [decoupling capacitors](#decoupling-capacitors-recommended); also check that the boost delivers 5.0 V |
| No display, TCA9548A doesn't answer at 0x70 | Nano SDA/SCL on the wrong module pins (e.g. SCL and RST): A4 → SDA, A5 → SCL |
| A display answers at 0x3C but stays black | Faulty module: swap it with a working one; if the problem follows it, replace it |
| The displays turn off shortly after connecting to the computer | Energy saver (dimming at 15 s, off at 60 s): the first detent of a knob turns them back on; times can be changed in the app |
| The screens never dim | USB connected to the TP4056 (A7 high): with USB the energy saver is disabled by default, turn it on in the app if needed. Without USB: divider on A7 connected to 5 V instead of IN+ |
| The displays turn off for an instant when turning the knobs and come back by themselves with names and volumes (only with Bluetooth active) | HC-05 current peaks pulling the OLEDs' VCC down: replace the 220 µF with a 1000 µF and put 47 µF + 100 nF on OLED 1 (see [decoupling capacitors](#variant-with-decoupling-capacitors-recommended)) |
