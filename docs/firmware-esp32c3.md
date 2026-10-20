# Firmware: versione ESP32-C3

Sketch Arduino in `firmware/K-Loud-ESP32C3/` per **ESP32-C3 SuperMini**
(cablaggio in [hardware-esp32c3.md](hardware-esp32c3.md)). La versione per
Arduino Nano è in [firmware.md](firmware.md).

## Core e librerie

| Componente | Uso |
|---|---|
| Core **esp32** di Espressif, versione **3.x** | Board manager URL: `https://espressif.github.io/arduino-esp32/package_esp32_index.json` |
| **U8g2** (olikraus) | Driver OLED SSD1306 con framebuffer completo |

`Wire`, `Preferences` (NVS) e la libreria `BLE` sono incluse nel core.

## Compilazione e caricamento

### Arduino IDE
1. Apri `firmware/K-Loud-ESP32C3/K-Loud-ESP32C3.ino`.
2. Scheda: **ESP32C3 Dev Module** (oppure **Nologo ESP32C3 Super Mini**, se presente).
3. **USB CDC On Boot: Enabled** (la SuperMini non ha un chip USB-seriale: si programma dalla USB nativa).
4. Carica. Se la porta non compare: tieni premuto **BOOT**, premi e rilascia **RESET**, poi rilascia BOOT.

### arduino-cli
```bash
arduino-cli core install esp32:esp32 --additional-urls https://espressif.github.io/arduino-esp32/package_esp32_index.json
```
```bash
arduino-cli lib install U8g2
```
```bash
arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
```
```bash
arduino-cli upload --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc -p /dev/cu.usbmodem101 firmware/K-Loud-ESP32C3
```

## Struttura

| File | Ruolo |
|---|---|
| `config.h` | Pin, UUID BLE, tempi, soglie batteria, default energy saver |
| `encoders.*` | Quadratura con interrupt GPIO (stessa tabella di stati anti-rimbalzo del Nano), pulsanti letti dal MCP23017 |
| `expander.*` | Driver minimo del MCP23017 (porta A in ingresso) |
| `displays.*` | 4 OLED tramite TCA9548A con un solo framebuffer U8g2 da 512 B |
| `protocol.*` | Servizio BLE Nordic UART, parser delle righe ricevute, invio eventi |
| `settings.*` | Impostazioni energy saver nella NVS (`Preferences`) |
| `power.*` | Misura batteria (ADC calibrato) e USB, deep sleep |
| `K-Loud-ESP32C3.ino` | Macchina a stati e loop principale |

Protocollo e messaggi sono gli stessi della versione Nano, cambia solo il
trasporto: vedi [protocol.md](protocol.md#trasporto-ble-esp32-c3).

## Energy saver

| Stato | Quando | Note |
|---|---|---|
| **Attivo** | input negli ultimi `dim` secondi | CPU a 80 MHz, BLE in advertising o connesso |
| **Attenuato** | nessun input per `dim` s (default 15) | contrasto OLED al minimo |
| **Display spenti** | nessun input per `off` s (default 60) | OLED in power-save |
| **Deep sleep** | nessun input per `sleep` min (default 10) **e** nessun PC connesso | BLE spento, C3 in deep sleep |

Differenze rispetto al Nano:
- Il risveglio dal deep sleep avviene **ruotando un encoder** (i pin CLK sono sui
  GPIO 0–5, gli unici abilitati al risveglio). I pulsanti passano dal MCP23017 e
  non risvegliano il device.
- Al risveglio la C3 riparte da `setup()`: impostazioni e stato vengono ricaricati,
  il PC si ricollega e rinvia nomi e volumi dopo l'`HELLO`. Lo scatto che ha
  risvegliato il device non cambia il volume.
- Batteria sotto 3,4 V senza USB: messaggio "Batteria scarica" e deep sleep, come sul Nano.

Le ISR degli encoder sono in IRAM e usano solo dati in RAM (`DRAM_ATTR`), perché
possono scattare mentre la flash è occupata dal salvataggio delle impostazioni.
