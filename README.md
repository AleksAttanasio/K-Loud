# K-Loud

Mixer di volume Bluetooth a 4 canali, in due varianti hardware: **Arduino Nano**
(con modulo Bluetooth HC-05) oppure **ESP32-C3 SuperMini** (Bluetooth LE integrato).
Ogni canale ha un encoder rotativo e un display OLED 0.91" che mostra il nome
dell'applicazione controllata e una barra con il volume corrente.
Un'app per Windows (icona nella tray, avvio automatico) decide cosa controlla
ogni encoder: volume generale, applicazione attiva in primo piano, una o più
applicazioni specifiche, microfono o suoni di sistema.

- Funziona a batteria (LiPo 1S) e mentre è in carica via USB-C
- Energy saver: attenuazione e spegnimento dei display, deep sleep con risveglio dagli encoder
- Pressione breve = mute, pressione lunga = play/pausa o cambio traccia (configurabile)
- Sensibilità per encoder con accelerazione, configurazione salvata e applicata dal pannello Impostazioni

## Struttura del repository

| Cartella | Contenuto |
|---|---|
| [`firmware/K-Loud/`](firmware/K-Loud) | Firmware per Arduino Nano |
| [`firmware/K-Loud-ESP32C3/`](firmware/K-Loud-ESP32C3) | Firmware per ESP32-C3 SuperMini (BLE) |
| [`firmware/tools/hc05_setup/`](firmware/tools/hc05_setup) | Sketch per configurare l'HC-05 via comandi AT |
| [`desktop/`](desktop) | App Windows (C# / WPF, .NET 10) |
| [`docs/`](docs) | Documentazione |

## Documentazione

1. Hardware e cablaggio: BOM, collegamenti, alimentazione, montaggio
   - [Arduino Nano + HC-05](docs/hardware.md)
   - [ESP32-C3 SuperMini](docs/hardware-esp32c3.md)
2. Firmware: librerie, compilazione, energy saver
   - [Arduino Nano](docs/firmware.md)
   - [ESP32-C3 SuperMini](docs/firmware-esp32c3.md)
3. [App desktop](docs/desktop.md): build, associazione Bluetooth, uso
4. [Protocollo](docs/protocol.md): messaggi, seriale e trasporto BLE

## Quick start

Passi per la variante Nano. Per la variante ESP32-C3 (Bluetooth LE, senza
associazione né porta COM) vedi [docs/hardware-esp32c3.md](docs/hardware-esp32c3.md)
e, per l'app, [docs/desktop.md](docs/desktop.md#variante-esp32-c3-bluetooth-le).

1. Costruisci il circuito seguendo [docs/hardware.md](docs/hardware.md) e configura l'HC-05.
2. Installa le librerie **U8g2** e **AltSoftSerial** e carica `firmware/K-Loud/K-Loud.ino` sul Nano.
3. Associa "K-Loud" in Windows (Impostazioni → Bluetooth), PIN `1234`.
4. Compila e avvia l'app:
   ```bash
   dotnet run --project desktop/src/KLoud.App
   ```
5. Nella scheda **Encoder** scegli cosa controlla ogni manopola, poi **Salva configurazione**.

## Branching

- `main`: release stabili
- `develop`: integrazione; ogni `feature/*` parte da qui e qui viene mergiata
- Commit secondo [Conventional Commits](https://www.conventionalcommits.org/) (`feat`, `fix`, `docs`, `chore`, `test`, `refactor`)
