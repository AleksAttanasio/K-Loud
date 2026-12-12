# Assembly manual

K-Loud can be built in three ways. Choose the variant, get the parts on its
bill of materials and follow the step-by-step guide.

| | [PCB](pcb.md) | [Hand-wired Nano](nano.md) | [ESP32-C3](esp32c3.md) |
|---|---|---|---|
| Microcontroller | Arduino Nano | Arduino Nano | ESP32-C3 SuperMini |
| Bluetooth | HC-05 (SPP, COM port) | HC-05 (SPP, COM port) | Built-in BLE |
| Pairing in Windows | Yes, PIN | Yes, PIN | No |
| Support | Printed circuit board 79.5 × 57.4 mm | Breadboard or perfboard | Perfboard |
| Encoders and displays | On cables with JST XH connectors | Dupont / soldered wires | Dupont / soldered wires |
| Difficulty | Low: THT soldering only + 2 SOT-23 | Medium | Medium-high (everything at 3.3 V, I2C expander) |
| Firmware | `firmware/K-Loud` | `firmware/K-Loud` | `firmware/K-Loud-ESP32C3` |

!!! tip "Which one to choose"
    If you can have the printed circuit board made, the **PCB** is the simplest
    and most reliable way: all the decoupling capacitors are already there and
    the modules go into sockets. The **ESP32-C3** variant is the one for you if
    you want Bluetooth LE (no COM port, no PIN) and lower deep sleep consumption.

For the PCB there is also a [3D-printable enclosure](enclosure.md), with
snap-in displays and power on the right side.

## Tools

- Fine-tip soldering iron (and, for the PCB, tweezers for the SOT-23 MOSFETs), solder, flux
- Multimeter (essential for setting the boost and for the checks)
- USB cable to program the board (Mini-USB or USB-C depending on the Nano; USB-C for the C3)
- 3.7–4.2 V bench power supply (optional, handy for setting the boost)

## Assembly flow

```mermaid
flowchart LR
    A[Set the MT3608<br/>to 5.0 V] --> B[Upload the firmware<br/>to the microcontroller]
    B --> C[Solder or wire<br/>the power supply]
    C --> D{Measurements ok?<br/>5.0 V, dividers}
    D -- no --> C
    D -- yes --> E[Microcontroller<br/>+ 1 display]
    E --> F[Other displays<br/>and encoders]
    F --> G[Bluetooth and<br/>connection to the app]
```

Every guide follows this order: a power supply mistake is found with the
multimeter before it can damage the more delicate modules.

## Soldering technique

- **From lowest to tallest**: first SMD parts and resistors, then capacitors and
  transistors, then connectors and electrolytics, sockets and modules last.
- **Clean, tinned tip**, 330–350 °C for lead-free solder (300–320 °C for
  Sn63/Pb37); a few more seconds on pads connected to GND.
- **Heat pad and lead together**, then bring the solder to the joint, not to the
  tip: a good joint is shiny and cone-shaped.
- **One pin, check, then the rest**: for connectors, headers and modules solder
  a single pin, check that the part is straight and seated, then finish.
- **Polarized parts**: diodes (band = cathode), electrolytics (stripe = −),
  transistors (flat side), SOT-23 MOSFETs and connectors: check twice before
  soldering, desoldering them is the hard part.
- **Solder bridges**: remove them with desoldering braid and a little flux.

!!! tip "Images"
    All wiring diagrams and drawings open full screen with a click and can be
    zoomed in to read the details.

## Common safety rules

!!! danger "Set the MT3608 before connecting it"
    Out of the box the boost module can output 20 V or more. Power it on its own
    (battery or 3.7 V from a bench supply), measure the output and turn the
    trimmer (counter-clockwise to lower it) until it reads **5.0 V** before
    connecting it to the rest of the circuit.

!!! warning "Battery polarity"
    LiPo JST-PH connectors have no standard polarity: check with the multimeter
    that the battery's **+** matches the board's **+** before plugging it in. A
    reversal destroys the TP4056.

- Use LiPo batteries **with protection** (or protected 18650s). The TP4056
  charges at 1 A by default: with batteries below 1000 mAh replace the R_PROG
  resistor.
- Never bypass the boost by connecting the battery directly to the board's 5 V
  or 3V3: when you plug in the microcontroller's USB, the computer would charge
  the battery without charge control.
- Connect the I2C modules and the OLEDs one at a time during the first test:
  this way a mistake stays limited to a single module.

## After assembly

1. Upload the firmware: [Arduino Nano](../technical/firmware.md#arduino-nano) or
   [ESP32-C3](../technical/firmware.md#esp32-c3). The displays are in English;
   for Italian see [display language](../technical/firmware.md#display-language).
2. At power-on each display shows `K-Loud CHn` and `Waiting for BT` with the battery icon.
3. Connect the device to the computer with the [app](../app.md#first-connection).
