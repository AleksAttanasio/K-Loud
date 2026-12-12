# Printed circuit board (PCB)

Printed circuit board version of the **Arduino Nano + HC-05** variant. The
schematic is the same as the [hand-wired build](nano.md), with all the
recommended decoupling capacitors already included. The KiCad project is in
[`hardware/pcb/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/hardware/pcb)
(`K-Loud.kicad_pro`, saved with KiCad 10). This page describes revision
**v0.3.0** (the label is printed on the back, next to the logo).

!!! note "Differences from earlier revisions"
    **v0.3.0** (79.5 × 57.4 mm): the board is about 28 % smaller. At the top
    are the TP4056, the MT3608 and the HC-05 socket on the right edge; in the
    middle the Nano (USB on the left edge) and the TCA9548A; at the bottom, in a
    single row, the encoder, battery, display and switch connectors. Resistors,
    ceramic capacitors, D1, Q1 and Q2 sit **under the Nano and the TCA9548A**,
    which are on 8.5 mm tall sockets. The HC-05 lies over the MT3608. The
    connector pin names, the logo and the version are printed on the back.

    **v0.2.1** (99 × 64 mm): the TCA9548A sits next to the MT3608 and the four
    display connectors DIS0–DIS3 are in a column along the short right side,
    from top (DIS0) to bottom (DIS3), with pin 1 at the top. Hole H1 is above the
    TCA9548A. Compared to v0.2.0 the board is 6 mm narrower.

    **v0.2.0** (105 × 64 mm): resistors R1–R9 are moved, so the HC-05 mounted
    parallel to the board sits only over low components and doesn't squash the
    display cables. The pin names are printed next to the HC-05 socket.

    The schematic is the same in all revisions. The earlier ones remain
    available with the repository tags `v0.1.0`, `v0.2.0` and `v0.2.1`.

| Feature | Value |
|---|---|
| Size | 79.5 × 57.4 mm, 2 layers |
| Mounting | 2 M3 holes in the bottom corners: H2 on the left, H1 on the right |
| Components | All through-hole, except the two AO3401A MOSFETs (SOT-23) |
| Modules | Arduino Nano, HC-05, TCA9548A, TP4056, MT3608 mounted on the board |
| Off board | 4 encoders, 4 OLEDs, battery and switch, connected with JST connectors |

!!! tip "Zooming the images"
    Click any image to open it full screen. Zoom with the wheel, with a pinch or
    with the **+** / **−** keys; double-click to zoom on a point, drag to move,
    **0** to fit the window, arrows to go to the next image.

## Board view

### Interactive 3D model

<div class="kl-pcb3d" data-model="../../images/pcb/k-loud.glb" data-components="../../images/pcb/componenti.json"></div>

Drag to rotate, wheel to zoom, right button (or two fingers) to pan. Hovering
over a component shows its reference and value. The model comes from the KiCad
project; Arduino Nano, HC-05, TCA9548A, TP4056 and MT3608 have no 3D model in
KiCad and are drawn in a simplified way (the *Modules* button hides them, to see
the pads underneath).

### Images

=== "3D render"

    ![3D render of the K-Loud PCB](../images/pcb/render-3d.jpg){ data-gallery="pcb" }

=== "Top"

    ![PCB seen from the top with silkscreen](../images/pcb/render-top.jpg){ data-gallery="pcb" }

=== "Schematic"

    ![Schematic of the Nano + HC-05 variant](../images/pcb/schema.svg){ data-gallery="pcb" }

The images are generated from the KiCad project with `python tools/tavole_pcb.py`:
run it again after every change to the board.

## Manufacturing

From KiCad: *File → Fabrication Outputs → Gerbers* (layers F.Cu, B.Cu,
F/B.Mask, F/B.SilkS, Edge.Cuts) and *Drill Files*; zip the folder and upload it
to the manufacturer's website. 1.6 mm thickness, HASL finish and 1 oz copper are
fine.

## Bill of materials (BOM)

### On the board

| Ref. | Value | Package | Function |
|---|---|---|---|
| A2 | Arduino Nano (ATmega328P, 5 V) | 2 rows of 15 pins | Microcontroller. Mount it on female headers so it can be replaced |
| BT1 | HC-05 | 1×6 vertical female header | Bluetooth SPP. Pin order: EN, VCC, GND, TXD, RXD, STATE (printed on the silkscreen). The module stays parallel to the board |
| U5 | TCA9548A (breakout) | 2 rows of 12 pins | I2C multiplexer for the 4 OLEDs (address 0x70, A0–A2 to GND on the board) |
| PWM1 | TP4056 USB-C with protection | Module pads | LiPo charger |
| PWM2 | MT3608 | Module pads | 5.0 V boost |
| Q1 | AO3401A | SOT-23 | Load sharing P-MOSFET (battery ↔ USB) |
| Q3 | AO3401A | SOT-23 | P-MOSFET that turns the HC-05 off in deep sleep |
| Q2 | BC547 | TO-92 | NPN driving Q3 from D13 |
| D1 | 1N5817 | DO-41 | Load sharing Schottky (USB → system) |
| R1 | 100 kΩ | Axial | Q1 gate pull-down |
| R3, R4 | 100 kΩ | Axial | Battery measurement divider → A6 |
| R2, R5 | 10 kΩ | Axial | USB detection divider → A7 |
| R6 | 1 kΩ | Axial | D9 → HC-05 RXD divider (high side) |
| R7 | 2.2 kΩ | Axial | D9 → HC-05 RXD divider (low side) |
| R8 | 10 kΩ | Axial | Q2 base |
| R9 | 10 kΩ | Axial | Q3 gate pull-up |
| CC0–CC3 | 100 nF | Ceramic, 2.5 mm pitch | 5 V decoupling near Nano, encoders and displays |
| CC4 | 100 nF | Ceramic | Filter on A6 (battery) |
| CC5 | 100 nF | Ceramic | Filter on A7 (USB) |
| CC6 | 100 nF | Ceramic | Decoupling on the HC-05's VCC |
| EC0 | 1000 µF 10 V | Radial Ø 8 mm, 3.5 mm pitch | Reserve on the 5 V rail (HC-05 peaks) |
| EC1 | 47 µF 10 V | Radial Ø 5 mm, 2 mm pitch | Reserve near the displays |
| ENC0–ENC3 | JST XH 5 pin | B5B-XH-A vertical | Encoder 1–4 connectors |
| DIS0–DIS3 | JST XH 4 pin | B4B-XH-A vertical | OLED 1–4 connectors |
| PW0 | JST PH 2 pin | Vertical | Battery |
| SW0 | JST PH 2 pin | Vertical | Power switch |

### Off the board

| Qty | Component | Notes |
|---|---|---|
| 4 | **KY-040** encoder (or EC11 on a breakout) | With built-in button |
| 4 | **0.91" 128×32 SSD1306 I2C** OLED | Check the pin order (see below) |
| 1 | 1S 3.7 V 1500–2500 mAh LiPo with protection, JST-PH | |
| 1 | Slide or toggle switch | Two wires to SW0 |
| 4 + 4 + 2 | Cables with JST XH 5 pin, XH 4 pin, PH 2 pin connector | Module side: female Dupont or soldered |
| 4 | Knobs, M3 screws, case | 3D-printable enclosure: see [3D-printed enclosure](enclosure.md) |

## Connector pinout

The connectors are numbered as on the silkscreen. `ENCn` and `DISn` start at 0:
**ENC0 / DIS0 are channel 1** (CH1) in the app. Pin 1 of each connector is the
square pad, at the top. The pin names (CLK, DT, SW, +, GND for the encoders;
GND, VCC, SCL, SDA for the displays; + and − for the battery) are printed on the
**back** of the board, next to the pads: on the front the connectors are too
close together to fit them.

![PCB connectors to encoders, displays, battery and switch](../images/pcb/connettori.svg){ data-gallery="pcb" }

In the drawing each box shows the connected module, the connector and the pin
order starting from pin 1 (`1 →`). Encoders and displays use **JST XH**
connectors (2.5 mm pitch), battery and switch **JST PH** (2 mm pitch).

| Connector | Pin 1 | Pin 2 | Pin 3 | Pin 4 | Pin 5 |
|---|---|---|---|---|---|
| ENC0 (CH1) | CLK → D2 | DT → D3 | SW → D4 | + (5 V) | GND |
| ENC1 (CH2) | CLK → D5 | DT → D6 | SW → D7 | + (5 V) | GND |
| ENC2 (CH3) | CLK → D10 | DT → D11 | SW → D12 | + (5 V) | GND |
| ENC3 (CH4) | CLK → A0 | DT → A1 | SW → A2 | + (5 V) | GND |
| DIS0…DIS3 (CH1…CH4) | GND | VCC (5 V) | SCL (TCA channel 0…3) | SDA (TCA channel 0…3) | |
| PW0 | battery + | battery − | | | |
| SW0 | to MT3608 VIN+ | SYS node (battery/USB) | | | |

!!! warning "OLED pin order"
    The board expects **GND, VCC, SCL, SDA**, the most common order on 0.91"
    modules. Some modules have **VCC and GND swapped**: in that case cross the
    two wires in the cable, otherwise the display gets damaged.

The KY-040 pinout (CLK, DT, SW, +, GND) matches the connector's, so the cable is
straight. If an encoder counts backwards use *Invert direction* in the app
instead of redoing the cable.

## Soldering order

The rule is to solder **from the lowest component to the tallest**: this way,
when you flip the board to solder from the copper side, each component stays
pressed against the bench by its own weight. The modules come last, because
they cover the pads of other components.

![Soldering order: the numbers show the step of each component](../images/pcb/panoramica.svg){ data-gallery="saldatura" }

!!! info "How to read the drawings"
    - In the overview each component carries the **number of the step** in which
      it is soldered; on the right the same number with the list of references.
    - In the drawings of the single steps the number at the top right is the
      step; in **orange** the components to solder in that step, **dashed** those
      already soldered in the previous steps.

### Tips before you start

- **Check the bare board**: with the multimeter in continuity mode make sure
  5 V and GND are not shorted (+ and GND pins of an ENC connector).
- **Temperature**: 330–350 °C for lead-free solder, 300–320 °C for Sn63/Pb37.
  For pads connected to the ground planes (GND) raise it by 20–30 °C or hold a
  few seconds longer.
- **Flux** on the SMD pads and on the module pins: the joints come out shiny
  and without bridges.
- **One pin at a time, then check**: for connectors and headers solder a single
  pin, check that the component is straight and seated, then solder the others.
- **Trim the leads** of resistors, diode and capacitors right after each step,
  1 mm from the joint: long leads get in the way of the next steps.
- Keep the [BOM](#on-the-board) at hand: the silkscreen only has the references
  (for the components under the modules, small and in the middle of the body),
  the values are in the BOM.
- **Components under the modules**: R1–R9, CC0–CC5, D1, Q1 and Q2 sit under the
  Nano and the TCA9548A. Solder them all, and check them, **before** the sockets
  of step 7: afterwards they can't be reached. They must stay low (under 7 mm),
  because the module on its socket sits 8.5 mm above the board.

### 1 · SMD MOSFETs (Q1, Q3)

![Step 1: MOSFETs Q1 and Q3](../images/pcb/saldatura-1.svg){ data-gallery="saldatura" }

They are the only SMD components and are much easier to solder on an empty
board. Tin **one** pad, place the AO3401A with the tweezers, heat the tinned pad
until the lead sinks in, then solder the other two. Mind the orientation: one
lead on one side, two on the other, as drawn on the silkscreen. Check with the
multimeter that there are no bridges between the three leads.

### 2 · Resistors and diode (R1–R9, D1)

![Step 2: resistors and diode](../images/pcb/saldatura-2.svg){ data-gallery="saldatura" }

| Value | Colour code (4 bands) | References |
|---|---|---|
| 100 kΩ | brown, black, yellow | R1, R3, R4 |
| 10 kΩ | brown, black, orange | R2, R5, R8, R9 |
| 2.2 kΩ | red, red, red | R7 |
| 1 kΩ | brown, black, red | R6 |

Bend the leads flush with the body, insert them and spread them slightly on the
copper side so they don't fall out when you flip the board: they all sit under
the modules and must stay flat against the board. **D1 (1N5817) is
polarized**: the grey band goes towards the square pad (cathode), on the side of
the line drawn on the silkscreen.

### 3 · Ceramic capacitors (CC0–CC6)

![Step 3: ceramic capacitors](../images/pcb/saldatura-3.svg){ data-gallery="saldatura" }

All 100 nF (marked **104**), no polarity. CC4 and CC5 filter the battery and USB
measurements, CC6 decouples the HC-05, the others the 5 V rail.

### 4 · BC547 transistor (Q2)

![Step 4: transistor Q2](../images/pcb/saldatura-4.svg){ data-gallery="saldatura" }

The flat side goes as the semicircle on the silkscreen (C-B-E pinout). Q2 sits
under the TCA9548A: leave at most 1–2 mm between body and board, so it stays
under 7 mm in height, and solder quickly: the TO-92 doesn't like prolonged heat.

### 5 · JST connectors (ENC, DIS, PW0, SW0)

![Step 5: JST connectors](../images/pcb/saldatura-5.svg){ data-gallery="saldatura" }

Orient the connector with its key as on the silkscreen, solder one pin, check
that it is seated and straight, then the others. The pin names are on the back:
you can check them while soldering from the copper side. Do the same polarity
check on the **PW0** battery connector against the cable of your LiPo (see the
[safety rules](index.md#common-safety-rules)).

### 6 · Electrolytics (EC0, EC1)

![Step 6: electrolytic capacitors](../images/pcb/saldatura-6.svg){ data-gallery="saldatura" }

**Polarized**: the long lead (+) goes into the hole marked **+** on the
silkscreen, so the (−) stripe printed on the capacitor is on the opposite side.
An electrolytic fitted backwards heats up and can burst. EC0 is the 1000 µF,
EC1 the 47 µF.

### 7 · Module sockets (A2, BT1, U5)

![Step 7: female headers for Nano, HC-05 and TCA9548A](../images/pcb/saldatura-7.svg){ data-gallery="saldatura" }

Use female headers for the Arduino Nano (2 × 15), the HC-05 (1 × 6) and the
TCA9548A (2 × 12), so you can replace the modules. A trick to line them up: slip
the headers onto the module's pins, place everything on the board and solder the
two end pins of each row; then remove the module and finish the joints.

The HC-05 has its pins perpendicular to its little board: plugged into the
header it stays **parallel to the PCB**, components facing up, and extends to
the left over the MT3608, Q3 and CC6. At about 11 mm in height it passes over
the MT3608's trimmer, which you can still reach by removing the HC-05 from its
socket. Check the orientation with the EN, VCC, GND, TXD, RXD and STATE labels
printed next to the socket: they must match those on the HC-05.

### 8 · Charger and boost (PWM1, PWM2)

![Step 8: TP4056 and MT3608](../images/pcb/saldatura-8.svg){ data-gallery="saldatura" }

**Set the MT3608 to 5.0 V before soldering it** (see the
[safety rules](index.md#common-safety-rules)). The two modules are soldered with
lead offcuts or header pins through the pads: keep them parallel to the board,
following the IN/OUT/B± and VIN/VOUT labels on the silkscreen. The TP4056's
USB-C connector must stick out towards the edge.

## Testing

Run the checks **without** Nano, HC-05 and TCA9548A in their sockets and with
the encoder and display connectors unplugged.

1. Board off: no short between 5 V and GND (measure on the + and GND pins of an ENC connector).
2. Connect battery and switch. Switch ON, no USB: **5.0 V** between + and GND of
   an ENC connector.
3. Plug in the TP4056's USB-C: still 5.0 V, charge LED on. With the switch off
   the battery keeps charging.
4. On the Nano socket: pin A6 ≈ half the battery voltage; pin A7 ≈ 2.5 V with
   USB and 0 V without.
5. Turn off, insert the Nano (with the firmware already uploaded, see
   [firmware](../technical/firmware.md#arduino-nano)), the TCA9548A and one
   display on DIS0: at power-on `K-Loud CH1 / Waiting for BT` must appear.
6. Connect the other displays, then the encoders.
7. Insert the already configured HC-05 (see [HC-05 configuration](nano.md#hc-05-configuration)):
   its LED blinks fast while waiting for a connection. On the PCB the EN/KEY pin
   is not connected: to configure it directly on the board upload
   `hc05_setup.ino` to the Nano and hold the HC-05's little button while
   pressing RESET.
8. Pair the device and start the app (see the [app manual](../app.md#first-connection)).

To reprogram the Nano just connect it to the computer with its USB cable, even
when mounted: the HC-05 is on D8/D9 and doesn't interfere with the upload.

For consumption and troubleshooting the tables of the hand-wired variant apply:
[estimated consumption](nano.md#estimated-consumption) and
[troubleshooting](nano.md#troubleshooting).
