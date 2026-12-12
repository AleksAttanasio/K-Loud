# ESP32-C3 SuperMini (Bluetooth LE)

K-Loud variant based on the **ESP32-C3 SuperMini** board (e.g. DUBEUYEW
"ESP32-C3 Mini") with **built-in Bluetooth Low Energy** instead of the HC-05.
The Arduino Nano version stays documented in [Arduino Nano + HC-05](nano.md).

> **Desktop app:** the C3 only has Bluetooth LE, without the SPP serial
> profile, and Windows doesn't create a COM port. In the app choose the
> **Bluetooth LE** transport in *Settings*: it connects by itself to the service
> described in the [protocol](../technical/protocol.md#ble-transport-esp32-c3),
> without pairing (see the [app manual](../app.md#esp32-c3-variant-bluetooth-le)).

## Overview

```mermaid
flowchart LR
    USB[USB-C 5V] --> TP[TP4056 + DW01<br/>charger]
    TP <--> BAT[(LiPo 1S<br/>3.7 V)]
    TP -- OUT+ --> LS[Load sharing<br/>P-MOSFET + Schottky]
    USB -- 5V --> LS
    LS --> SW[Switch] --> BOOST[MT3608<br/>5.0 V boost]
    BOOST -- 1N5817 --> C3[ESP32-C3 SuperMini<br/>5V pin → 3.3 V LDO]
    C3 -- 3.3 V --> MUX[TCA9548A]
    C3 -- 3.3 V --> MCP[MCP23017]
    C3 -- 3.3 V --> ENC[4x KY-040]
    C3 -- I2C GPIO21/GPIO9 --> MUX
    C3 -- I2C --> MCP
    MUX -- channels 0..3 --> OLED[4x OLED 0.91''<br/>SSD1306 128x32]
    ENC -- CLK/DT --> C3
    ENC -- SW --> MCP
    C3 -. BLE .-> PC[Windows PC<br/>K-Loud app]
```

**Differences from the Nano**
- **Built-in Bluetooth**: no HC-05, no divider on RX and no MOSFET switch.
- **Everything at 3.3 V**: the C3 **does not tolerate 5 V** on its GPIOs.
  Encoders, OLEDs, TCA9548A and MCP23017 are powered from the board's **3V3**
  pin, not from 5 V.
- **MCP23017**: the SuperMini has only 13 GPIOs, 16 would be needed. The 4
  encoder buttons and USB detection move to an I2C expander on the same bus as
  the displays.
- **Second Schottky after the boost**: on the SuperMini the 5V pin is connected
  directly to the USB-C VBUS, with no diode. The 1N5817 prevents the boost and
  the PC's USB port from powering each other when you connect the board to
  program it.
- **Boost kept**: the board's regulator (3.3 V LDO, max ~500 mA) needs a few
  hundred mV of headroom; from the boost it gets ~4.7 V for the whole LiPo
  discharge.

## Bill of materials (BOM)

| Qty | Component | Notes |
|---|---|---|
| 1 | **ESP32-C3 SuperMini** (e.g. DUBEUYEW ESP32-C3 Mini) | **ESP32-C3FN4** chip (with built-in flash): clones marked only "ESP32-C3" don't work |
| 4 | **KY-040** rotary encoder (or EC11 + knobs) | With built-in button; with "bare" EC11s see the note on encoders |
| 4 | **0.91" 128x32 SSD1306 I2C** OLED | 3.3 V supply |
| 1 | **TCA9548A** I2C multiplexer (breakout) | |
| 1 | **MCP23017** I2C expander (breakout, e.g. CJMCU-2317) | Address 0x20 |
| 1 | **1S 3.7 V LiPo** battery 1500–2500 mAh with protection, JST-PH connector | Or an 18650 + holder |
| 1 | **TP4056 USB-C charger module with protection** (6 pads: IN+, IN−, B+, B−, OUT+, OUT−) | Default charge current 1 A: with batteries < 1000 mAh replace R_PROG |
| 1 | **MT3608** boost module | To be set to 5.0 V |
| 1 | **AO3401** logic-level P-MOSFET (SOT-23, on an adapter) | Load sharing |
| 2 | **1N5817** Schottky diode (or SS34) | Load sharing + boost output |
| 1 | SPDT slide switch | |
| 3 | 100 kΩ resistors | Battery divider (2), load sharing gate pull-down (1) |
| 1 | 10 kΩ resistor | USB divider, high side |
| 1 | 15 kΩ resistor | USB divider, low side |
| 2 | 100 nF ceramic capacitors | Filter on GPIO4, MCP23017 decoupling |
| 1 | 220 µF 10 V electrolytic | Reserve on the 5 V rail, next to the C3: absorbs the BLE radio's peaks. Polarized: stripe (−) to GND |
| — | Perfboard, Dupont wires, JST connectors, screws, 4 knobs, case (e.g. 3D printed) | |

## ESP32-C3 SuperMini pinout

Top view with the USB-C at the top. **Check your board's silkscreen**: some
manufacturers change the pin order, and in the diagrams pins are referred to by
name.

| Left side | Right side |
|---|---|
| 5V | GPIO5 |
| GND | GPIO6 |
| 3V3 | GPIO7 |
| GPIO4 | GPIO8 (blue LED, active low) |
| GPIO3 | GPIO9 (BOOT button) |
| GPIO2 | GPIO10 |
| GPIO1 | GPIO20 |
| GPIO0 | GPIO21 |

| GPIO | Use in K-Loud | Why here |
|---|---|---|
| 0, 1, 3, 5 | CLK (A) of encoders 1–4 | Only GPIOs 0–5 can wake the C3 from deep sleep |
| 6, 7, 10, 20 | DT (B) of encoders 1–4 | They aren't strapping pins, so an encoder resting low doesn't block boot |
| 4 | Battery measurement (ADC1_CH4) | ADC1 (GPIO 0–4) must be used: the C3's ADC2 isn't reliable |
| 21 | SDA | At boot the ROM writes the boot log to it: harmless on I2C, a short on an encoder |
| 9 | SCL | Strapping pin (BOOT): the bus pull-up keeps it high at power-on |
| 2, 8 | Free | Strapping pins (and LED on GPIO8): to be left free or high at boot |

## Wiring table

!!! info "Diagram legend"
    | Colour / symbol | Meaning |
    |---|---|
    | **Red** wire | 5V |
    | **Magenta** wire | 3.3 V |
    | **Black** wire | GND |
    | **Yellow** wire | Encoder CLK (A) · I2C bus SCL |
    | **Blue** wire | Encoder DT (B) · I2C bus SDA |
    | **Green** wire | Encoder SW (button) |
    | **Dot** | Connection between two wires |
    | **Jumper** (small arc) | Two wires crossing without touching |
    | **Yellow** label on a pin | Pin used in the diagram |

### Encoders (KY-040) and buttons

![Connecting the 4 KY-040 encoders to the C3 and the MCP23017](../images/esp32c3/wiring-encoders.svg)

| Encoder | CLK (A) | DT (B) | SW | + | GND |
|---|---|---|---|---|---|
| 1 | GPIO0 | GPIO6 | MCP23017 GPA0 | **3V3** | GND |
| 2 | GPIO1 | GPIO7 | MCP23017 GPA1 | **3V3** | GND |
| 3 | GPIO3 | GPIO10 | MCP23017 GPA2 | **3V3** | GND |
| 4 | GPIO5 | GPIO20 | MCP23017 GPA3 | **3V3** | GND |

!!! danger "Encoders at 3.3 V: the C3 doesn't tolerate 5 V"
    The KY-040's "+" goes to **3.3 V**: the module's 10 kΩ pull-ups bring CLK
    and DT to the "+" voltage, and at 5 V they would damage the C3.

The buttons go through the MCP23017 (GPA0–GPA3), on the same I2C bus as the
displays (see [I2C](#i2c-tca9548a-mcp23017-and-oleds)); GPA4 is used for USB
detection (see [Power supply](#power-supply)).

The firmware enables the internal pull-ups, but in deep sleep the C3's are not
guaranteed. With "bare" EC11 encoders add a **10 kΩ between each CLK and 3V3**,
otherwise turning a knob might not wake the device. The buttons use the
MCP23017's internal pull-ups and need nothing else. If an encoder counts
backwards swap CLK and DT, or use *Invert direction* in the app.

### I2C: TCA9548A, MCP23017 and OLEDs

![Connecting the TCA9548A, the MCP23017 and the 4 OLEDs](../images/esp32c3/wiring-i2c.svg)

| TCA9548A | Connection |
|---|---|
| VIN | **3V3** |
| GND | GND |
| SDA | GPIO21 |
| SCL | GPIO9 |
| A0, A1, A2 | GND (address 0x70) |
| RST | leave unconnected (pull-up on the module) |
| SD0 / SC0 … SD3 / SC3 | OLED 1…4: SDA / SCL |

| MCP23017 | Connection |
|---|---|
| VDD | **3V3**, with 100 nF to VSS next to the chip |
| VSS | GND |
| SDA / SCL | GPIO21 / GPIO9 (same bus as the TCA9548A, **not** behind the multiplexer) |
| RST | **3V3**: mandatory, without a pull-up the chip stays in reset |
| A0, A1, A2 | GND (address 0x20) |
| GPA0–GPA3 | SW of encoders 1–4 |
| GPA4 | USB divider (see Power supply) |
| GPA5–GPA7, GPB0–GPB7 | Free |

Each OLED: VCC → **3V3**, GND → GND. The main bus pull-ups are those of the
TCA9548A breakout (to VIN, so at 3.3 V); those of the downstream channels are
on the OLED modules.

### Power supply

![Power chain with the second Schottky to the C3](../images/esp32c3/wiring-power.svg)

!!! danger "Set the MT3608 before connecting the C3"
    Adjust the boost to **5.0 V** with the multimeter before connecting it. The
    second 1N5817 (D2) is essential: the SuperMini has no diode between USB-C
    and the 5V pin, and without D2 the boost and the PC's USB port would power
    each other. The 220 µF electrolytic goes next to the C3, stripe (−) to GND.

![Measurement dividers on GPIO4 (battery) and GPA4 (USB)](../images/esp32c3/wiring-sense.svg)

!!! info "Expected values on the dividers"
    - **GPIO4** ≈ half the battery voltage (4.2 V → 2.1 V); the 100 nF
      stabilizes the ADC reading.
    - **GPA4** ≈ 3.0 V with USB connected (high level), 0 V without. The
      firmware disables GPA4's internal pull-up.

The part up to the boost is the same as the Nano version (see [Arduino Nano](nano.md#power-supply)
for how load sharing works).

| From | To | Notes |
|---|---|---|
| Battery + / − | TP4056 B+ / B− | |
| TP4056 IN+ | 1N5817 Schottky anode (D1) | 5 V USB |
| D1 cathode | **SYS** node | |
| TP4056 OUT+ | Load sharing P-MOSFET **drain** (AO3401) | Protected battery |
| P-MOSFET **source** | **SYS** node | |
| P-MOSFET **gate** | TP4056 IN+ and 100 kΩ to GND | The 100 kΩ goes to the common GND (OUT−), not to IN− |
| SYS node | Switch → MT3608 VIN+ | |
| MT3608 VOUT+ | Anode of the second 1N5817 (D2) | Set to 5.0 V |
| D2 cathode | **C3 5V pin** | ~4.7 V at the input of the board's regulator |
| 220 µF electrolytic | + to the C3's 5V pin, − (stripe) to GND | Next to the board |
| TP4056 OUT− / MT3608 GND / C3 GND | Common GND | |
| TP4056 OUT+ → 100 kΩ → **GPIO4** → 100 kΩ → GND | Battery measurement | + 100 nF between GPIO4 and GND |
| TP4056 IN+ → 10 kΩ → **GPA4** → 15 kΩ → GND | USB/charging detection | 3.0 V with USB: high level for the MCP23017 |

**Never connect the C3's 5V or 3V3 pin directly to the battery or to the SYS
node, bypassing the boost.** When you then connect the board's USB-C to the PC,
the PC's 5 V would end up on the SYS node and, through the load sharing MOSFET,
straight into the battery, without the TP4056's charge control. With the boost
in between this doesn't happen: its output diode blocks reverse current, and D2
prevents the boost from powering the PC's USB port.

## Step-by-step assembly

1. **Set the MT3608** before connecting it: power it from the battery (or 3.7 V
   from a bench supply), measure the output with the multimeter and turn the
   trimmer until it reads **5.0 V**. Out of the box it can output 20 V or more.
2. **Upload the firmware** to the C3 over USB-C, before wiring it (see [firmware](../technical/firmware.md#esp32-c3)).
3. Build the power section on the perfboard and check, without the C3:
   - without USB and switch ON: 5.0 V at the boost output, ~4.7 V after D2;
   - with USB: same values, TP4056 charge LED on;
   - voltage at the GPIO4 point ≈ half the battery voltage; at the GPA4 point ≈ 3.0 V with USB and 0 V without.
4. Connect the C3 and measure **3.3 V** on the 3V3 pin.
5. Connect the TCA9548A, the MCP23017 and one OLED at a time: at power-on each
   display shows `K-Loud CHn / Waiting for BT` with the battery icon.
6. Connect the encoders, checking that "+" goes to **3V3**.
7. In the desktop app choose the **Bluetooth LE** transport and save: the displays switch from the waiting screen to the channel names.

To reprogram the C3 with the device assembled, set the switch to OFF: the board
is powered only by the USB-C, and D2 prevents the PC's 5 V from flowing back to
the boost.

## Estimated consumption

Indicative values to be checked with a multimeter on the battery (they include
the boost efficiency, ~85%, and the board's linear regulator):

| State | Battery current | Runtime with 2000 mAh |
|---|---|---|
| Active, BLE connected, displays on | 70–120 mA | ~17–28 h |
| Displays off, BLE connected | 30–50 mA | ~40–65 h |
| Deep sleep (BLE off) | 1–5 mA | ~2–10 weeks |

In deep sleep the C3 draws a few µA: the residual current comes from the
no-load boost, the board's power LED (if present), the regulator and the
dividers. For long periods without use, use the switch.

## Troubleshooting

| Symptom | Likely cause |
|---|---|
| The C3 doesn't start or stays in download mode | GPIO9 (SCL) held low at power-on: I2C bus shorted or a module holding SCL down |
| Black displays | TCA9548A not at 0x70 (A0–A2 not to GND), SDA/SCL swapped, OLEDs badly powered |
| Buttons have no effect | MCP23017 with RST not connected to 3V3, address other than 0x20, VDD missing |
| Encoder skips or counts double | CLK/DT swapped, or encoder with 2 detents per cycle: increase the sensitivity in the app |
| Doesn't wake up when turning an encoder | EC11 encoder without an external pull-up on CLK (see above) |
| "Low battery" with a charged battery | Divider on GPIO4 missing or with values other than 100k/100k |
| No charging icon with USB connected | 10k/15k divider on GPA4 missing or swapped |
| Restarts when transmitting or with the displays on | Undersized boost, D2 missing or no electrolytic on the 5 V |
