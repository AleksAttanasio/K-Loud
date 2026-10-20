# Firmware

Sketch Arduino in `firmware/K-Loud/` per **Arduino Nano (ATmega328P, 5 V, 16 MHz)**.
Per la variante ESP32-C3 vedi [firmware-esp32c3.md](firmware-esp32c3.md).

## Librerie

Da installare dal Library Manager dell'Arduino IDE (o con `arduino-cli lib install`):

| Libreria | Uso |
|---|---|
| **U8g2** (olikraus) | Driver OLED SSD1306 in page mode |
| **AltSoftSerial** (Paul Stoffregen) | Seriale verso l'HC-05 su D8/D9 |

`Wire`, `EEPROM` e le librerie AVR sono incluse nel core `arduino:avr`.

## Compilazione e caricamento

### Arduino IDE
1. Apri `firmware/K-Loud/K-Loud.ino`.
2. Scheda: **Arduino Nano**; Processore: **ATmega328P** (oppure **ATmega328P (Old Bootloader)** per molti cloni con CH340).
3. Carica tramite USB. L'HC-05 è su D8/D9, quindi non serve scollegarlo durante l'upload.

### arduino-cli
```bash
arduino-cli core install arduino:avr
```
```bash
arduino-cli lib install U8g2 AltSoftSerial
```
```bash
arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
```
```bash
arduino-cli upload --fqbn arduino:avr:nano -p COM4 firmware/K-Loud
```

Sostituisci `COM4` con la porta della scheda: `arduino-cli board list` la mostra come *Serial Port (USB)* (nei cloni compare come *USB-SERIAL CH340*). Le porte *Standard Serial over Bluetooth link* non vanno bene. Se l'upload fallisce con `not in sync` / `programmer is not responding`, la scheda usa il bootloader vecchio: riprova con `--fqbn arduino:avr:nano:cpu=atmega328old`.

Occupazione di riferimento: ~20,7 KB di flash (67%) e ~1,3 KB di RAM statica (63%).

## Struttura

| File | Ruolo |
|---|---|
| `config.h` | Pin, tempi, soglie batteria, default energy saver |
| `encoders.*` | Decodifica in quadratura con pin-change interrupt (tabella di stati anti-rimbalzo), pulsanti con pressione breve/lunga |
| `displays.*` | 4 OLED tramite TCA9548A con un solo buffer U8g2 condiviso (128 B) |
| `protocol.*` | Parser delle righe ricevute e invio eventi (vedi [protocol.md](protocol.md)) |
| `settings.*` | Impostazioni energy saver in EEPROM |
| `power.*` | Misura batteria/USB, sleep, alimentazione HC-05 |
| `K-Loud.ino` | Macchina a stati e loop principale |

## Energy saver

| Stato | Quando | Consumo indicativo |
|---|---|---|
| **Attivo** | input negli ultimi `dim` secondi | ~45–70 mA (HC-05 connesso + 4 OLED) |
| **Attenuato** | nessun input per `dim` s (default 15) | contrasto OLED al minimo |
| **Display spenti** | nessun input per `off` s (default 60) | OLED in power-save (~10 µA l'uno) |
| **Deep sleep** | nessun input per `sleep` min (default 10) **e** PC non collegato | HC-05 spento, MCU in power-down |

- Il primo input con i display spenti li riaccende soltanto, senza cambiare il volume.
- Un cambio di volume fatto dal PC riaccende i display per mostrarlo.
- Il risveglio dal deep sleep avviene ruotando o premendo un encoder; l'app desktop si riconnette da sola.
- Con l'USB collegato i timeout sono disattivati, salvo `EnergySaverOnUsb` attivo nell'app.
- Nel loop la CPU entra in `SLEEP_MODE_IDLE` tra un evento e l'altro; ADC acceso solo durante le misure; SPI e Timer2 spenti.
- Batteria sotto 3,4 V senza USB: messaggio "Batteria scarica" e deep sleep.

In deep sleep il consumo residuo è dominato dall'hardware della scheda Nano
(LED di alimentazione, chip USB CH340) e dal boost MT3608: vedi i consigli in
[hardware.md](hardware.md). Per lunghi periodi di inutilizzo usa l'interruttore.

## Configurazione dell'HC-05

L'HC-05 va configurato una volta sola a 38400 baud: la procedura con i comandi AT è in [hardware.md](hardware.md#configurazione-hc-05).
