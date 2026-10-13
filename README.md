# K-Loud

Mixer di volume Bluetooth a 4 canali basato su **Arduino Nano**.
Ogni canale ha un encoder rotativo e un display OLED 0.91" che mostra il nome
dell'applicazione controllata e una barra con il volume corrente.
Un'app per Windows (tray icon, avvio automatico) decide cosa controlla ogni encoder:
volume master, applicazione attiva in primo piano, una o più applicazioni specifiche
oppure il microfono.

## Struttura del repository

| Cartella | Contenuto |
|---|---|
| `firmware/K-Loud/` | Sketch Arduino per il Nano |
| `desktop/` | App Windows (C# / WPF, .NET 10) |
| `docs/` | Hardware, cablaggio, protocollo, guide |

## Branching

- `main`: release stabili
- `develop`: integrazione; ogni `feature/*` parte da qui e qui viene mergiata
- Commit secondo [Conventional Commits](https://www.conventionalcommits.org/) (`feat`, `fix`, `docs`, `chore`, `test`, `refactor`)
