# Documentazione tecnica del firmware

Il firmware esiste in due sketch Arduino con la stessa struttura e gli stessi
messaggi del [protocollo](protocol.md):

| Sketch | Scheda | Bluetooth | Versione |
|---|---|---|---|
| [`firmware/K-Loud/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/firmware/K-Loud) | Arduino Nano (ATmega328P, 5 V, 16 MHz): varianti cablata e PCB | HC-05 su AltSoftSerial, 38400 baud | `1.1.0` |
| [`firmware/K-Loud-ESP32C3/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/firmware/K-Loud-ESP32C3) | ESP32-C3 SuperMini | BLE integrato, Nordic UART | `1.1.0-c3` |
| [`firmware/tools/hc05_setup/`](https://github.com/AleksAttanasio/K-Loud/tree/develop/firmware/tools/hc05_setup) | Arduino Nano | — | Configurazione AT dell'HC-05 |

La versione è in `FW_VERSION` (`config.h`) e viene inviata al PC nel messaggio `HELLO`.

## Installer del firmware

Il modo più semplice per mettere il firmware sul device, senza strumenti
Arduino: l'**installer del firmware** nella [release](https://github.com/AleksAttanasio/K-Loud/releases/latest)
(`K-Loud-Firmware-X.Y.Z-win-x64.exe`, `K-Loud-Firmware-X.Y.Z-osx-*.dmg`, oppure
incluso negli installer combinati, vedi [installazione](../app.md#installazione)).
Contiene i due firmware già compilati in inglese e in italiano e:

1. chiede la scheda (Arduino Nano o ESP32-C3) e la lingua dei display;
2. chiede di **scollegare** il device, poi di **collegarlo**: trova da solo la
   nuova porta seriale confrontando l'elenco delle porte prima e dopo (le porte
   Bluetooth vengono ignorate). Se non compare nessuna porta suggerisce cosa
   controllare e permette di scegliere la porta a mano;
3. scrive il firmware: sul Nano tramite il bootloader (protocollo STK500, a
   115200 baud per Optiboot e 57600 per il vecchio bootloader di molti cloni
   CH340), con verifica pagina per pagina; sull'ESP32-C3 con
   [esptool](https://github.com/espressif/esptool) incluso (immagine unica a 0x0);
4. **prova i componenti** con l'[autotest su USB](protocol.md#autotest-su-usb):
   firmware e lingua, multiplexer, i 4 display, MCP23017 e BLE (ESP32-C3),
   alimentazione dell'HC-05 e batteria (Nano), poi chiede di guardare i display
   e di girare e premere ogni manopola. Si può saltare tutto il test o i singoli
   controlli, ripeterlo, oppure **ignorare gli errori e concludere**.

**Interrompi** è disponibile in ogni passo (con conferma): se si interrompe
durante la scrittura la scheda resta senza un firmware funzionante finché non si
rilancia l'installer; il bootloader non viene mai toccato. Codici di uscita:
0 completato, 1 errore, 2 interrotto.

## Architettura comune

Entrambi gli sketch sono divisi negli stessi moduli:

| File | Ruolo |
|---|---|
| `config.h` | Pin, tempi, soglie batteria, default dell'energy saver, lingua dei display |
| `ui_strings.h` | Testi mostrati sui display, in inglese o in italiano |
| `encoders.*` | Decodifica in quadratura con interrupt (tabella di stati anti-rimbalzo), pulsanti con pressione breve/lunga |
| `displays.*` | 4 OLED SSD1306 128×32 tramite TCA9548A con un solo oggetto U8g2 condiviso |
| `protocol.*` | Parser delle righe ricevute, invio degli eventi, rilevamento del collegamento |
| `settings.*` | Impostazioni dell'energy saver in memoria non volatile |
| `power.*` | Misura di batteria e USB, sleep |
| `selftest.*` | [Autotest su USB](protocol.md#autotest-su-usb) per l'installer del firmware |
| `*.ino` | Macchina a stati e loop principale |
| `expander.*` | Solo ESP32-C3: driver minimo del MCP23017 |

### Loop principale

A ogni giro il loop:

1. legge le righe dal PC (`Protocol::poll`) e aggiorna lo stato del collegamento
   (nessun messaggio per 12 s = PC scollegato, display su `Waiting for BT` / `Attesa BT...`);
2. se c'è attività sugli encoder risveglia i display; se erano spenti scarta gli
   scatti e la pressione in corso, così il primo input non cambia il volume;
3. invia gli eventi dei pulsanti (`B<i>:S` / `B<i>:L`, pressione lunga ≥ 600 ms,
   debounce 25 ms) e, ogni 20 ms, gli scatti aggregati per canale (`E<i>:<delta>`);
4. ogni 2 s misura batteria e USB; ogni 30 s, o quando cambia l'USB, invia
   `P:<mV>:<usb>:<pct>`;
5. aggiorna i display (massimo ~30 fps, solo i canali cambiati);
6. gestisce i timeout dell'energy saver.

### Macchina a stati dell'energy saver

```mermaid
stateDiagram-v2
    [*] --> Attivo
    Attivo --> Attenuato: nessun input per dim s
    Attenuato --> DisplaySpenti: nessun input per off s
    DisplaySpenti --> DeepSleep: nessun input per sleep min, senza PC
    Attenuato --> Attivo: input o volume cambiato dal PC
    DisplaySpenti --> Attivo: input (scartato) o volume dal PC
    DeepSleep --> Attivo: encoder (Nano anche pulsante)
```

| Stato | Default | Effetto |
|---|---|---|
| Attivo | — | Contrasto impostato (default 200) |
| Attenuato | `dim` = 15 s | Contrasto `DIM_CONTRAST` (0) |
| Display spenti | `off` = 60 s | OLED in power-save |
| Deep sleep | `sleep` = 10 min, solo senza PC | Bluetooth spento, MCU in sleep profondo |

- Con l'USB collegato i timeout sono disattivati, salvo `usbSaver` = 1.
- `0` disattiva il singolo timeout.
- Batteria sotto `BAT_CRITICAL_MV` (3400 mV) senza USB: messaggio
  `Low battery / Plug in USB` (`Batteria scarica / Collega l'USB` in italiano) per 3 s, poi deep sleep. Letture sotto
  2500 mV sono considerate non valide (batteria assente) e ignorate.
- I valori arrivano dal PC con il comando `C` e vengono salvati in memoria non
  volatile, quindi valgono anche senza PC.

### Display

Il TCA9548A (0x70) seleziona uno dei canali 0–3, su ciascuno c'è un OLED a 0x3C.
Un solo oggetto U8g2 viene riusato per tutti e 4 i display, selezionando il
canale del multiplexer prima di ogni disegno.

| Schermata | Contenuto |
|---|---|
| Attesa | `K-Loud`, `CHn`, `Attesa BT...`, icona batteria (con `+` se USB) |
| Canale | Nome (troncato per non coprire il volume), `NN%` / `MUTE` / `--`, barra piena, tratteggiata (mute) o `non attivo` |
| Messaggio | Due righe centrate, es. `Batteria scarica` |

## Lingua dei display

I testi del firmware sono in **inglese** per default. La lingua si sceglie al
momento della compilazione con `KLOUD_LANG` in `config.h` (uguale nei due
sketch); i testi stanno in `ui_strings.h`:

| Testo | `KLOUD_LANG_EN` (default) | `KLOUD_LANG_IT` |
|---|---|---|
| In attesa del PC | `Waiting for BT` | `Attesa BT...` |
| Target non disponibile | `inactive` | `non attivo` |
| Batteria scarica | `Low battery` / `Plug in USB` | `Batteria scarica` / `Collega l'USB` |
| Mute | `MUTE` | `MUTE` |

=== "Arduino IDE"

    In `config.h` cambia la riga

    ```cpp
    #define KLOUD_LANG KLOUD_LANG_EN
    ```

    in `#define KLOUD_LANG KLOUD_LANG_IT`, poi compila e carica come al solito.

=== "arduino-cli"

    Senza modificare i sorgenti, aggiungi la definizione alla compilazione
    (`2` = `KLOUD_LANG_IT`):

    ```bash
    arduino-cli compile --fqbn arduino:avr:nano \
      --build-property "compiler.cpp.extra_flags=-DKLOUD_LANG=2" firmware/K-Loud
    arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc \
      --build-property "compiler.cpp.extra_flags=-DKLOUD_LANG=2" firmware/K-Loud-ESP32C3
    ```

    Poi carica con `arduino-cli upload` come indicato sotto.

La lingua dell'app si sceglie invece dentro l'app (vedi [Lingua](../app.md#lingua))
ed è indipendente da quella del firmware: i nomi generici che l'app invia ai
display (*Microfono*, *Sistema*…) seguono la lingua dell'app.

## Arduino Nano

### Librerie

Da installare dal Library Manager dell'Arduino IDE (o con `arduino-cli lib install`):

| Libreria | Uso |
|---|---|
| **U8g2** (olikraus) | Driver OLED SSD1306 in page mode |
| **AltSoftSerial** (Paul Stoffregen) | Seriale verso l'HC-05 su D8/D9 |

`Wire`, `EEPROM` e le librerie AVR sono incluse nel core `arduino:avr`.

### Compilazione e caricamento

=== "Arduino IDE"

    1. Apri `firmware/K-Loud/K-Loud.ino`.
    2. Scheda: **Arduino Nano**; Processore: **ATmega328P** (oppure **ATmega328P (Old Bootloader)** per molti cloni con CH340).
    3. Carica tramite USB. L'HC-05 è su D8/D9, quindi non serve scollegarlo durante l'upload.

=== "arduino-cli"

    ```bash
    arduino-cli core install arduino:avr
    arduino-cli lib install U8g2 AltSoftSerial
    arduino-cli compile --fqbn arduino:avr:nano firmware/K-Loud
    arduino-cli upload --fqbn arduino:avr:nano -p COM4 firmware/K-Loud
    ```

    Sostituisci `COM4` con la porta della scheda: `arduino-cli board list` la
    mostra come *Serial Port (USB)* (nei cloni compare come *USB-SERIAL CH340*).
    Le porte *Standard Serial over Bluetooth link* non vanno bene. Se l'upload
    fallisce con `not in sync` / `programmer is not responding`, la scheda usa il
    bootloader vecchio: riprova con `--fqbn arduino:avr:nano:cpu=atmega328old`.

Occupazione di riferimento: ~20,7 KB di flash (67%) e ~1,3 KB di RAM statica (63%).

### Pin

| Funzione | Pin |
|---|---|
| Encoder 1 CLK / DT / SW | D2 / D3 / D4 |
| Encoder 2 CLK / DT / SW | D5 / D6 / D7 |
| Encoder 3 CLK / DT / SW | D10 / D11 / D12 |
| Encoder 4 CLK / DT / SW | A0 / A1 / A2 |
| HC-05 TXD → / → RXD | D8 (RX di AltSoftSerial) / D9 (TX, con partitore) |
| HC-05 STATE | A3 (HIGH quando connesso: fronte di salita → `HELLO`) |
| Alimentazione HC-05 | D13 (HIGH = acceso, via NPN + P-MOSFET) |
| I2C SDA / SCL | A4 / A5, **100 kHz** (più tollerante ai disturbi dell'HC-05) |
| Misura batteria | A6, partitore 100k/100k |
| Rilevamento USB | A7, partitore 10k/10k (USB presente sopra 4000 mV) |

Le ISR degli encoder leggono direttamente i registri `PIND`/`PINB`/`PINC` tramite
pin-change interrupt: se cambi i pin in `config.h` aggiorna anche le ISR in `encoders.cpp`.

### Particolarità

- Nel loop la CPU entra in `SLEEP_MODE_IDLE` fra un evento e l'altro; ADC acceso
  solo durante le misure; SPI e Timer2 spenti.
- Il buffer U8g2 è in *page mode* (128 B) per stare nei 2 KB di RAM.
- Deep sleep: HC-05 spento da D13, MCU in `SLEEP_MODE_PWR_DOWN` con BOD
  disattivato; il risveglio avviene dai pin-change interrupt di encoder **e**
  pulsanti e l'esecuzione riprende dal loop (nessun reset).
- Impostazioni in EEPROM con numero magico `0x4B4C` ("KL") e versione;
  `EEPROM.put` scrive solo i byte cambiati.
- In deep sleep il consumo residuo è dominato dalla scheda Nano (LED di
  alimentazione, chip USB CH340) e dal boost MT3608: vedi i
  [consumi stimati](../assembly/nano.md#consumi-stimati).

### Configurazione dell'HC-05

L'HC-05 va configurato una volta sola (nome `K-Loud`, PIN, 38400 baud) con i
comandi AT: la procedura e lo sketch `firmware/tools/hc05_setup` sono descritti
in [configurazione HC-05](../assembly/nano.md#configurazione-hc-05).

## ESP32-C3

### Core e librerie

| Componente | Uso |
|---|---|
| Core **esp32** di Espressif, versione **3.x** | Board manager URL: `https://espressif.github.io/arduino-esp32/package_esp32_index.json` |
| **U8g2** (olikraus) | Driver OLED SSD1306 con framebuffer completo (512 B) |

`Wire`, `Preferences` (NVS) e la libreria `BLE` sono incluse nel core.

### Compilazione e caricamento

=== "Arduino IDE"

    1. Apri `firmware/K-Loud-ESP32C3/K-Loud-ESP32C3.ino`.
    2. Scheda: **ESP32C3 Dev Module** (oppure **Nologo ESP32C3 Super Mini**, se presente).
    3. **USB CDC On Boot: Enabled** (la SuperMini non ha un chip USB-seriale: si programma dalla USB nativa).
    4. Carica. Se la porta non compare: tieni premuto **BOOT**, premi e rilascia **RESET**, poi rilascia BOOT.

=== "arduino-cli"

    ```bash
    arduino-cli core install esp32:esp32 --additional-urls https://espressif.github.io/arduino-esp32/package_esp32_index.json
    arduino-cli lib install U8g2
    arduino-cli compile --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc firmware/K-Loud-ESP32C3
    arduino-cli upload --fqbn esp32:esp32:esp32c3:CDCOnBoot=cdc -p COM5 firmware/K-Loud-ESP32C3
    ```

### Pin

| Funzione | Pin |
|---|---|
| Encoder 1–4 CLK | GPIO 0, 1, 3, 5 (gli unici, con 2 e 4, abilitati al risveglio dal deep sleep) |
| Encoder 1–4 DT | GPIO 6, 7, 10, 20 |
| Pulsanti encoder 1–4 | MCP23017 (0x20) GPA0–GPA3 |
| Rilevamento USB | MCP23017 GPA4, partitore 10k/15k |
| I2C SDA / SCL | GPIO21 / GPIO9, 400 kHz |
| Misura batteria | GPIO4 (ADC1_CH4), partitore 100k/100k, ADC calibrato |

Le ragioni delle scelte dei pin sono spiegate nell'[assemblaggio ESP32-C3](../assembly/esp32c3.md#piedinatura-della-esp32-c3-supermini).

### Particolarità

- **BLE**: servizio Nordic UART con nome `K-Loud`; le notifiche sono spezzate in
  blocchi da 20 byte (`BLE_CHUNK`) per funzionare con l'MTU di default. Dettagli
  nel [protocollo](protocol.md#trasporto-ble-esp32-c3).
- I pulsanti sono letti dal MCP23017 ogni 5 ms (`BUTTON_POLL_MS`); gli encoder
  usano interrupt GPIO con la stessa tabella di stati del Nano.
- Le ISR degli encoder sono in IRAM e usano solo dati in RAM (`DRAM_ATTR`),
  perché possono scattare mentre la flash è occupata dal salvataggio delle impostazioni.
- CPU a 80 MHz nello stato attivo.
- Impostazioni nella NVS tramite `Preferences`.
- Deep sleep: BLE spento, risveglio **solo ruotando un encoder** (i pulsanti
  passano dal MCP23017). Al risveglio la C3 riparte da `setup()`: impostazioni e
  stato vengono ricaricati, il PC si ricollega e rinvia nomi e volumi dopo
  l'`HELLO`. Lo scatto che ha risvegliato il device non cambia il volume.
