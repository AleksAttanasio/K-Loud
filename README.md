# K-Loud

Mixer di volume Bluetooth a 4 canali basato su **Arduino Nano**.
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
| [`firmware/tools/hc05_setup/`](firmware/tools/hc05_setup) | Sketch per configurare l'HC-05 via comandi AT |
| [`desktop/`](desktop) | App Windows (C# / WPF, .NET 10) |
| [`docs/`](docs) | Documentazione |

## Documentazione

1. [Hardware e cablaggio](docs/hardware.md): BOM, collegamenti, alimentazione, montaggio
2. [Firmware](docs/firmware.md): librerie, compilazione, energy saver
3. [App desktop](docs/desktop.md): build, associazione Bluetooth, uso
4. [Protocollo seriale](docs/protocol.md)

## Quick start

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
