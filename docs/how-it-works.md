# How the circuit works

This page explains what each part of K-Loud does, on two levels: a simple
story, meant for people who have never seen a schematic, and **Technical
details** boxes (open them with a click) for those who want the numbers. The
interactive diagrams work with the mouse or a finger.

The description follows the **Arduino Nano + HC-05** variant, the same as the
[PCB](assembly/pcb.md); the differences of the ESP32-C3 variant are
[at the end](#what-about-the-esp32-c3-variant).

## The big picture

In simple words, K-Loud is made of five groups:

- the **knobs** (encoders), which you turn and press;
- a **small computer** (Arduino Nano) that listens to them and decides what to do;
- a **Bluetooth radio** (HC-05) that talks to the computer;
- four **small screens** (OLED) with the name and volume of each channel;
- the **power supply**: battery, charger and a circuit that brings everything to 5 V.

The device doesn't change the volume by itself: it tells the computer "knob 2
moved three detents", the app on the computer changes the volume and sends back
the value to show on the screen.

**Click a block** to find out what it does.

<div class="kl-sim kl-blocks" data-sim="blocks" markdown>
<svg class="kl-blocks__svg" viewBox="0 0 800 360" role="img">
<defs><marker id="kl-arr" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="currentColor"/></marker></defs>
<g class="kl-wire"><path d="M170,70 H238" marker-end="url(#kl-arr)"/><text x="204" y="62">D2…A2</text></g>
<g class="kl-wire"><path d="M410,55 H478" marker-end="url(#kl-arr)"/><text x="444" y="47">I2C</text></g>
<g class="kl-wire"><path d="M550,80 V108" marker-end="url(#kl-arr)"/></g>
<g class="kl-wire"><path d="M410,130 H445 V215 H478" marker-end="url(#kl-arr)" marker-start="url(#kl-arr)"/><text x="452" y="175">UART</text></g>
<g class="kl-wire kl-wire--radio"><path d="M620,215 H648" marker-end="url(#kl-arr)" marker-start="url(#kl-arr)"/></g>
<g class="kl-wire kl-wire--power"><path d="M130,315 H158" marker-end="url(#kl-arr)"/><path d="M215,290 V252" marker-end="url(#kl-arr)" marker-start="url(#kl-arr)"/><path d="M270,315 H298" marker-end="url(#kl-arr)"/><path d="M400,315 H428" marker-end="url(#kl-arr)"/><path d="M510,315 H538" marker-end="url(#kl-arr)"/><path d="M595,290 V268 H380 V162" marker-end="url(#kl-arr)"/><text x="600" y="282">5 V</text></g>
<g class="kl-blk" data-k="enc" tabindex="0"><rect x="20" y="40" width="150" height="60" rx="10"/><text x="95" y="68">KY-040 ×4</text><text class="kl-sub" x="95" y="87">encoder</text></g>
<g class="kl-blk" data-k="nano" tabindex="0"><rect x="240" y="30" width="170" height="130" rx="10"/><text x="325" y="88">Arduino Nano</text><text class="kl-sub" x="325" y="107">ATmega328P</text></g>
<g class="kl-blk" data-k="tca" tabindex="0"><rect x="480" y="30" width="140" height="50" rx="10"/><text x="550" y="53">TCA9548A</text><text class="kl-sub" x="550" y="70">I2C mux</text></g>
<g class="kl-blk" data-k="oled" tabindex="0"><rect x="480" y="110" width="140" height="50" rx="10"/><text x="550" y="133">OLED ×4</text><text class="kl-sub" x="550" y="150">SSD1306</text></g>
<g class="kl-blk" data-k="bt" tabindex="0"><rect x="480" y="190" width="140" height="50" rx="10"/><text x="550" y="213">HC-05</text><text class="kl-sub" x="550" y="230">Bluetooth SPP</text></g>
<g class="kl-blk" data-k="pc" tabindex="0"><rect x="650" y="190" width="130" height="50" rx="10"/><text x="715" y="213">PC</text><text class="kl-sub" x="715" y="230">K-Loud app</text></g>
<g class="kl-blk" data-k="bat" tabindex="0"><rect x="160" y="200" width="110" height="50" rx="10"/><text x="215" y="223">LiPo 1S</text><text class="kl-sub" x="215" y="240">3.0–4.2 V</text></g>
<g class="kl-blk" data-k="usb" tabindex="0"><rect x="20" y="290" width="110" height="50" rx="10"/><text x="75" y="320">USB-C</text></g>
<g class="kl-blk" data-k="chg" tabindex="0"><rect x="160" y="290" width="110" height="50" rx="10"/><text x="215" y="313">TP4056</text><text class="kl-sub" x="215" y="330">charger</text></g>
<g class="kl-blk" data-k="ls" tabindex="0"><rect x="300" y="290" width="100" height="50" rx="10"/><text x="350" y="313">Q1 · D1</text><text class="kl-sub" x="350" y="330">load sharing</text></g>
<g class="kl-blk" data-k="sw" tabindex="0"><rect x="430" y="290" width="80" height="50" rx="10"/><text x="470" y="320">SW0</text></g>
<g class="kl-blk" data-k="boost" tabindex="0"><rect x="540" y="290" width="110" height="50" rx="10"/><text x="595" y="313">MT3608</text><text class="kl-sub" x="595" y="330">boost</text></g>
</svg>

<div class="kl-blocks__info" data-k="" markdown>
Select a block in the diagram.
</div>

<div class="kl-blocks__info" data-k="enc" hidden markdown>
**Knobs (KY-040 encoders).** Turning them produces a series of pulses: one for
each detent you feel with your fingers. They also have a button, which works by
pressing the knob. → [The knobs](#the-knobs)
</div>

<div class="kl-blocks__info" data-k="nano" hidden markdown>
**Arduino Nano.** The brain of the device: it counts the knob detents, draws the
screens, measures the battery and exchanges text messages with the computer.
When nobody uses it, it turns the screens off and then falls asleep to save
battery. → [Power saving](#power-saving)
</div>

<div class="kl-blocks__info" data-k="tca" hidden markdown>
**I2C multiplexer (TCA9548A).** The four screens are identical and answer to the
same "name" (address): the multiplexer is a switch that connects the Nano to one
screen at a time. → [The screens](#the-screens-and-the-multiplexer)
</div>

<div class="kl-blocks__info" data-k="oled" hidden markdown>
**128×32 OLED screens.** They show the application name, volume and battery of
each channel. Each pixel lights up by itself: the black background draws no power.
</div>

<div class="kl-blocks__info" data-k="bt" hidden markdown>
**Bluetooth (HC-05).** A "wireless serial port": what the Nano writes on a wire
reaches the computer as if it were a cable. The Nano can turn it off completely
when it goes to sleep. → [Bluetooth](#bluetooth)
</div>

<div class="kl-blocks__info" data-k="pc" hidden markdown>
**Computer with the K-Loud app.** It receives the detents, changes the volume of
the source assigned to each knob and sends back the name and volume to show.
See the [app manual](app.md) and the [protocol](technical/protocol.md).
</div>

<div class="kl-blocks__info" data-k="bat" hidden markdown>
**1S LiPo battery.** A lithium cell: 4.2 V when charged, about 3.7 V halfway,
not to be discharged below 3.0 V. It must have a protection circuit.
</div>

<div class="kl-blocks__info" data-k="usb" hidden markdown>
**USB-C.** Only for charging and power: the data travels over Bluetooth.
</div>

<div class="kl-blocks__info" data-k="chg" hidden markdown>
**Charger (TP4056).** Charges the battery when USB is present and protects it
from over-discharge and short circuits.
</div>

<div class="kl-blocks__info" data-k="ls" hidden markdown>
**Load sharing (Q1, D1).** An automatic "switch-over": with USB the device takes
its power from USB and the battery charges in peace; without USB it switches to
the battery. → [The power supply](#the-power-supply)
</div>

<div class="kl-blocks__info" data-k="sw" hidden markdown>
**Switch.** Turns the device off, but not the charging: the battery charges even
with the switch off.
</div>

<div class="kl-blocks__info" data-k="boost" hidden markdown>
**Boost (MT3608).** The battery gives 3.0 to 4.2 V, but the Nano and the screens
want 5 V: the boost raises the voltage and holds it steady at 5.0 V.
</div>
</div>

## The power supply

The device must work both on battery and connected to USB, and the battery must
charge in both cases, even with the switch off. Three parts take care of it: the
TP4056 **charger**, the **automatic switch-over** between USB and battery (load
sharing) and the MT3608 **boost** that brings everything to 5 V.

**Try it**: plug and unplug USB, turn the switch on and off, move the battery
voltage. The energy path is shown in orange.

<div class="kl-sim kl-power" data-sim="power" markdown>
<div class="kl-sim__controls">
<label><input type="checkbox" data-in="usb"> USB connected</label>
<label><input type="checkbox" data-in="sw" checked> Switch on</label>
<label class="kl-sim__range">Battery <input type="range" data-in="vbat" min="3.0" max="4.2" step="0.01" value="3.85"> <output data-out="vbat"></output></label>
</div>
<svg class="kl-power__svg" viewBox="0 0 760 240" role="img">
<g class="kl-path" data-path="usb"><path d="M110,50 H300"/><path d="M370,50 H420 V120"/></g>
<g class="kl-path" data-path="chg"><path d="M130,50 V120 H150"/><path d="M205,140 V180"/></g>
<g class="kl-path" data-path="bat"><path d="M260,200 H300"/><path d="M370,200 H420 V130"/></g>
<g class="kl-path" data-path="sys"><path d="M420,125 H460"/></g>
<g class="kl-path" data-path="boost"><path d="M530,125 H570"/><path d="M660,125 H690"/></g>
<circle cx="420" cy="125" r="5" class="kl-node"/>
<text x="398" y="118" class="kl-lbl">SYS</text>
<g class="kl-part" data-part="usb"><rect x="20" y="30" width="90" height="40" rx="8"/><text x="65" y="55">USB-C</text></g>
<g class="kl-part" data-part="chg"><rect x="150" y="100" width="110" height="40" rx="8"/><text x="205" y="125">TP4056</text></g>
<g class="kl-part" data-part="bat"><rect x="150" y="180" width="110" height="40" rx="8"/><text x="205" y="205">LiPo</text></g>
<g class="kl-part" data-part="d1"><rect x="300" y="30" width="70" height="40" rx="8"/><text x="335" y="55">D1</text></g>
<g class="kl-part" data-part="q1"><rect x="300" y="180" width="70" height="40" rx="8"/><text x="335" y="205">Q1</text></g>
<g class="kl-part" data-part="sw"><rect x="460" y="105" width="70" height="40" rx="8"/><text x="495" y="130">SW0</text></g>
<g class="kl-part" data-part="boost"><rect x="570" y="105" width="90" height="40" rx="8"/><text x="615" y="130">MT3608</text></g>
<g class="kl-part" data-part="load"><rect x="690" y="105" width="60" height="40" rx="8"/><text x="720" y="130">5 V</text></g>
</svg>
<div class="kl-sim__readout">
<div><span>The system is powered by</span><b data-out="source" data-v-usb="USB (through D1)" data-v-bat="battery (through Q1)" data-v-none="nothing: off"></b></div>
<div><span>Battery</span><b data-out="charge" data-v-charging="charging" data-v-full="fully charged" data-v-discharging="discharging" data-v-idle="idle"></b></div>
<div><span>Q1 (P-MOSFET)</span><b data-out="q1" data-v-on="conducting" data-v-off="open"></b></div>
<div><span>D1 (Schottky)</span><b data-out="d1" data-v-on="conducting" data-v-off="blocking"></b></div>
<div><span>Boost output</span><b data-out="rail"></b></div>
<div><span>Pin A6 (battery ÷ 2)</span><b data-out="a6"></b></div>
<div><span>Pin A7 (USB ÷ 2)</span><b data-out="a7"></b></div>
<div><span>Estimated charge</span><b data-out="pct"></b></div>
<div><span>Message to the computer</span><code data-out="msg"></code></div>
<div><span>The device</span><b data-out="state" data-v-off="is off" data-v-ok="works normally" data-v-low="shows “Low battery” and goes into deep sleep"></b></div>
</div>
</div>

What happens, in short:

- **With USB**: the USB current flows through diode D1 and powers the device;
  Q1 opens and disconnects the battery, which the TP4056 charges on its own.
  This way the charger "sees" only the battery and correctly understands when
  it is full.
- **Without USB**: Q1 closes and connects the battery to the device; D1 stops
  the current from flowing back towards USB.
- **Switch off**: the boost gets nothing and everything turns off, but the
  charger stays connected to USB and battery.
- **Battery almost empty** (below 3.4 V): the Nano shows *Low battery* and
  falls asleep so as not to damage it.

![Power chain: TP4056, load sharing, switch, MT3608](images/wiring-power.svg){ data-gallery="circuito" }

??? info "Technical details: load sharing"
    - **Q1** (AO3401A, P-MOSFET) has its drain on the TP4056's OUT+ (protected
      battery) and its source on the SYS node. The gate is connected to IN+
      (5 V USB) and pulled to GND by **R1** (100 kΩ). Without USB:
      V<sub>GS</sub> ≈ −V<sub>bat</sub>, Q1 conducts with an R<sub>DS(on)</sub>
      of a few tens of mΩ. With USB: V<sub>GS</sub> ≈ +0.3 V (gate at 5 V,
      source at SYS ≈ 4.7 V), Q1 is off. Q1's body diode is oriented so that it
      doesn't bring the USB voltage back onto the battery.
    - **D1** (1N5817, Schottky) brings USB onto SYS with about 0.3 V of drop:
      with USB, SYS ≈ 4.7 V.
    - **MT3608**: boost set to 5.0 V with its trimmer; the 5 V goes to the Nano's
      **5V** pin (not to VIN, which would go through the internal regulator).
      EC0 (1000 µF) absorbs the HC-05's current peaks while transmitting.
    - **Charging**: TP4056 in CC/CV up to 4.2 V; the current is set by the
      module's R<sub>PROG</sub> resistor (typically 1 A).

??? info "Technical details: battery and USB measurement"
    ![Measurement dividers on A6 (battery) and A7 (USB)](images/wiring-sense.svg){ data-gallery="circuito" }

    - **A6**: R3/R4 100 kΩ/100 kΩ divider from OUT+ → V<sub>A6</sub> = V<sub>bat</sub> / 2.
      The high impedance limits the wasted current to ≈ 20 µA; CC4 (100 nF)
      provides the charge for the ADC sampling.
    - **A7**: R2/R5 10 kΩ/10 kΩ divider from IN+ → 2.5 V with USB; the firmware
      considers USB present above 4.0 V (measured before the divider).
    - The firmware first measures V<sub>CC</sub> against the internal 1.1 V
      reference, so readings stay correct even if the boost doesn't give
      exactly 5.00 V. It averages 4 readings every 2 s.
    - The percentage comes from a typical LiPo discharge curve
      (3.3 V = 0 %, 3.7 V = 30 %, 3.8 V = 48 %, 4.0 V = 78 %, 4.2 V = 100 %),
      with linear interpolation. The `P:<mV>:<usb>:<pct>` message is sent every
      30 s and on every change of the USB state.

## The knobs

An encoder doesn't know "where it is": it only knows it was turned by one
detent, and in which direction. Inside it has two contacts, **CLK** and **DT**,
which close one after the other as the knob turns. The order gives the
direction: one way DT changes first, the other way CLK. If a knob counts
backwards, the app has the *Invert direction* option.

**Try it**: drag the knob in a circle (or use the buttons), press it briefly or
hold it down. Below you can see the signals and the messages exchanged between
device and computer.

<div class="kl-sim kl-enc" data-sim="encoder" data-step="2" markdown>
<div class="kl-sim__controls">
<span class="kl-enc__ch" role="group"><button type="button" data-ch="1" aria-pressed="true">CH1</button><button type="button" data-ch="2">CH2</button><button type="button" data-ch="3">CH3</button><button type="button" data-ch="4">CH4</button></span>
<button type="button" data-turn="-1" aria-label="One detent counter-clockwise">⟲ −1</button>
<button type="button" data-turn="1" aria-label="One detent clockwise">⟳ +1</button>
</div>
<div class="kl-enc__body">
<svg class="kl-enc__knob" viewBox="0 0 200 200" role="img">
<circle cx="100" cy="100" r="92" class="kl-enc__ring"/>
<g class="kl-enc__rot"><circle cx="100" cy="100" r="74" class="kl-enc__cap"/><rect x="96" y="32" width="8" height="26" rx="4" class="kl-enc__mark"/></g>
<circle cx="100" cy="100" r="26" class="kl-enc__btn"/>
</svg>
<div class="kl-enc__side">
<svg class="kl-enc__wave" viewBox="0 0 480 130" preserveAspectRatio="none" role="img">
<text x="4" y="35">CLK</text><text x="4" y="95">DT</text>
<path class="kl-enc__a" d=""/><path class="kl-enc__b" d=""/>
</svg>
<div class="kl-enc__vols"></div>
</div>
</div>
<pre class="kl-sim__log" data-out="log"></pre>
</div>

- The device sends the computer only **how many detents** each knob moved
  (`E1:2` = knob 1, two detents clockwise; `E1:-1` = one counter-clockwise). If
  you turn fast, the detents of 20 ms are collected into a single message.
- The computer decides how much to change the volume (in the simulation: 2 %
  per detent, the app's default, without acceleration) and sends back the new
  value (`V1:44:0`), which appears on the screen.
- Pressing generates `B1:S` (short) or `B1:L` (long, at least 0.6 s); what
  happens depends on how you configured it in the app.

![Encoder wiring](images/wiring-encoders.svg){ data-gallery="circuito" }

??? info "Technical details: reading the encoders"
    - CLK, DT and SW of each encoder are on the same port of the ATmega328P
      (encoders 1–2 on PORTD, 3 on PORTB, 4 on PORTC), read with **pin change**
      interrupts (PCINT0/1/2): no detent is lost, not even while the Nano updates
      the displays.
    - The ISR decodes the quadrature with a *full-step* state machine
      (B. Buxton): a detent counts only when CLK and DT complete a valid cycle,
      so contact bounces are discarded.
    - The buttons have a 25 ms software debounce; the long press fires at 600 ms.
    - The 10 kΩ pull-ups are already on the KY-040 module; the encoder runs at 5 V.
    - The pin change interrupts also wake the Nano up from deep sleep.

## The screens and the multiplexer

The four screens talk to the Nano over just two wires, **SDA** (data) and
**SCL** (clock), the I2C bus. On this bus each device has an address, like a
house number; but the four OLEDs are identical and all have the same address,
**0x3C**. The TCA9548A solves the problem: it is an eight-way switch, and the
Nano tells it which screen to connect before talking.

**Try it**: click a screen to see the sequence of commands.

<div class="kl-sim kl-mux" data-sim="mux" markdown>
<svg class="kl-mux__svg" viewBox="0 0 640 220" role="img">
<g class="kl-part is-on"><rect x="20" y="80" width="110" height="60" rx="8"/><text x="75" y="115">Nano</text></g>
<g class="kl-part kl-mux__tca is-on"><rect x="220" y="60" width="120" height="100" rx="8"/><text x="280" y="105">TCA9548A</text><text class="kl-sub" x="280" y="125">0x70</text></g>
<path class="kl-path is-on" d="M130,110 H220"/>
<text x="175" y="102" class="kl-lbl">SDA · SCL</text>
<g class="kl-mux__ch" data-ch="0"><path class="kl-path" d="M340,80 H400 V30 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="12" width="160" height="38" rx="6"/><text x="540" y="36">OLED 0x3C · CH0</text></g></g>
<g class="kl-mux__ch" data-ch="1"><path class="kl-path" d="M340,100 H410 V82 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="64" width="160" height="38" rx="6"/><text x="540" y="88">OLED 0x3C · CH1</text></g></g>
<g class="kl-mux__ch" data-ch="2"><path class="kl-path" d="M340,120 H410 V134 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="116" width="160" height="38" rx="6"/><text x="540" y="140">OLED 0x3C · CH2</text></g></g>
<g class="kl-mux__ch" data-ch="3"><path class="kl-path" d="M340,140 H400 V186 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="168" width="160" height="38" rx="6"/><text x="540" y="192">OLED 0x3C · CH3</text></g></g>
</svg>
<pre class="kl-sim__log" data-out="log"></pre>
</div>

For each screen the Nano takes two steps: it writes to the TCA9548A (address
`0x70`) a byte with a single bit set, the one of the channel to open, then it
sends the drawing to address `0x3C`, which at that point reaches only the chosen
screen. ENC0 and DIS0 correspond to **CH1** in the app.

![I2C wiring: TCA9548A and displays](images/wiring-i2c.svg){ data-gallery="circuito" }

??? info "Technical details: I2C bus"
    - SDA = A4, SCL = A5, clock at **100 kHz**: at 400 kHz the HC-05's noise on
      the display cables turned the OLEDs off for an instant during
      transmissions.
    - A0–A2 of the TCA9548A are at GND (address 0x70); channels 0–3 go to the
      DIS0–DIS3 connectors, channels 4–7 stay free.
    - The SSD1306 128×32 OLEDs are driven with the U8g2 library in page mode
      (small buffer, compatible with the Nano's 2 KB of RAM); the firmware
      redraws at most at ~30 fps.
    - CC0–CC3 (100 nF) and EC1 (47 µF) stabilize the 5 V near the connectors.

## Bluetooth

The HC-05 behaves like an invisible serial cable: the text messages the Nano
writes reach the computer, which sees them as a COM port, and vice versa. Two
details make the circuit a bit richer than a plain connection:

- the HC-05 works at **3.3 V** on its signals, while the Nano works at 5 V: on
  the wire from the Nano to the HC-05 there is a **divider** of two resistors
  that lowers the voltage;
- the Nano can **turn the HC-05 off completely** during deep sleep, with two
  transistors used as a switch.

![HC-05 connection](images/wiring-hc05.svg){ data-gallery="circuito" }

??? info "Technical details: HC-05"
    - Serial at 38400 baud on **AltSoftSerial** (RX = D8, TX = D9), leaving the
      hardware serial free for the Nano's USB: you can program it with the
      HC-05 mounted.
    - Divider on RXD: **R6** 1 kΩ and **R7** 2.2 kΩ → 5 V × 2.2 / 3.2 ≈ 3.4 V.
      The HC-05's TXD (3.3 V) is read directly by the Nano: 3.3 V is already a
      valid high level.
    - Power switch: **D13** → R8 10 kΩ → base of **Q2** (BC547). Q2 pulls the
      gate of **Q3** (AO3401A, P-MOSFET) to GND, which conducts and brings 5 V
      to the HC-05. With D13 low, **R9** (10 kΩ) holds the gate at 5 V and Q3
      stays off: in deep sleep the HC-05 draws nothing.
    - The HC-05's **STATE** pin, read on A3, is high when a computer is connected.
    - CC6 (100 nF) on the HC-05's VCC and EC0 on the rail cover the radio's
      current peaks.

## Power saving

On battery the device "falls asleep" in stages when you don't touch it
(default times, adjustable from the app):

| After | What happens | Consumption |
|---|---|---|
| 15 s | The screens dim | Almost unchanged |
| 60 s | The screens turn off | Reduced |
| 10 min, with no computer connected | **Deep sleep**: Nano asleep, HC-05 off, ADC off | Minimum |

Just turn or press a knob to wake it up: the first gesture only wakes it and
doesn't change the volume. With USB connected the timeouts don't apply, unless
you turn on the option in the app. The measured consumption is in the
[estimated consumption](assembly/nano.md#estimated-consumption) table.

## What about the ESP32-C3 variant?

The idea is the same, with a few differences (see [ESP32-C3](assembly/esp32c3.md)):

- **Bluetooth Low Energy is built into** the microcontroller: no HC-05, divider
  or power-off transistors;
- everything works at **3.3 V**: encoders, displays and multiplexer are powered
  from the board's 3V3 pin;
- the board has few pins, so the knob **buttons** and USB detection go through
  an I2C **MCP23017** expander, on the same bus as the screens;
- the battery is measured on **GPIO4**.
