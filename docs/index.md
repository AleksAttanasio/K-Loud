# K-Loud

**K-Loud** è un mixer di volume Bluetooth a 4 canali per Windows. Ogni canale ha
un encoder rotativo e un display OLED 0.91" che mostra il nome dell'applicazione
controllata e una barra con il volume corrente. Un'app per Windows (icona nella
tray, avvio automatico) decide cosa controlla ogni manopola: volume generale,
applicazione attiva in primo piano, una o più applicazioni specifiche, microfono
o suoni di sistema.

![K-Loud nella scocca stampata in 3D](images/scocca/01_assemblato.png){ data-gallery="home" }

- Funziona a batteria (LiPo 1S) e mentre è in carica via USB-C
- Energy saver: attenuazione e spegnimento dei display, deep sleep con risveglio dagli encoder
- Pressione breve = mute, pressione lunga = play/pausa o cambio traccia (configurabile)
- Sensibilità per encoder con accelerazione, configurazione salvata e applicata dal pannello Impostazioni

## Varianti hardware

| Variante | Microcontrollore | Bluetooth | Montaggio |
|---|---|---|---|
| **PCB** | Arduino Nano | HC-05 (classico, porta COM) | [Circuito stampato](assemblaggio/pcb.md) con connettori JST per encoder e display |
| **Nano cablato** | Arduino Nano | HC-05 (classico, porta COM) | [Breadboard o millefori](assemblaggio/nano.md) |
| **ESP32-C3** | ESP32-C3 SuperMini | Bluetooth LE integrato | [Millefori](assemblaggio/esp32c3.md), con expander MCP23017 |

Le tre varianti usano gli stessi messaggi e la stessa app desktop; cambia solo il
trasporto Bluetooth, da scegliere nelle impostazioni dell'app.

<div class="grid" markdown>

![Render 3D della PCB v0.3.0](images/pcb/render-3d.jpg){ data-gallery="home" }

![Vista esplosa della scocca con PCB e batteria](images/scocca/03_esploso.png){ data-gallery="home" }

</div>

## L'applicazione

L'app per Windows assegna le applicazioni alle manopole con un trascinamento e
mostra in anteprima cosa comparirà sui display. Tutti i dettagli nel
[manuale dell'applicazione](app.md).

![Pagina Encoder dell'app K-Loud](images/app/encoder.png){ data-gallery="home" }

## Manuali

<div class="grid cards" markdown>

- :material-screwdriver: **[Manuale di assemblaggio](assemblaggio/index.md)**

    Componenti, saldatura, cablaggio e collaudo di ciascuna variante.

- :material-knob: **[Manuale del dispositivo](dispositivo.md)**

    Manopole, display, batteria, risparmio energetico.

- :material-microsoft-windows: **[Manuale dell'applicazione](app.md)**

    Installazione, collegamento Bluetooth, assegnazione delle app agli encoder.

- :material-chip: **[Documentazione tecnica del firmware](tecnica/firmware.md)**

    Compilazione, struttura del codice, macchina a stati, [protocollo](tecnica/protocollo.md).

- :material-code-braces: **[Documentazione tecnica dell'applicazione](tecnica/app.md)**

    Build, architettura, trasporti, configurazione, test.

</div>

## Avvio rapido (variante Nano / PCB)

1. Monta il dispositivo seguendo il [manuale di assemblaggio](assemblaggio/index.md) e configura l'HC-05.
2. Carica `firmware/K-Loud/K-Loud.ino` sul Nano (vedi [firmware](tecnica/firmware.md#arduino-nano)).
3. Associa "K-Loud" in Windows (*Impostazioni → Bluetooth*), PIN `1234`.
4. Avvia l'app `K-Loud.exe` (vedi [compilazione](tecnica/app.md#compilazione)).
5. Nella pagina **Encoder** scegli cosa controlla ogni manopola, poi **Salva**.

Per la variante ESP32-C3 non serve associare il dispositivo: basta scegliere il
trasporto **Bluetooth LE** nell'app (vedi [primo collegamento](app.md#variante-esp32-c3-bluetooth-le)).

## Autori

- **Aleks Attanasio** — [@AleksAttanasio](https://github.com/AleksAttanasio)

Sorgenti, firmware e progetto KiCad: [github.com/AleksAttanasio/K-Loud](https://github.com/AleksAttanasio/K-Loud).
