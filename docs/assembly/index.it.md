# Manuale di assemblaggio

K-Loud si può costruire in tre modi. Scegli la variante, procurati i componenti
della sua distinta e segui la guida passo per passo.

| | [PCB](pcb.md) | [Nano cablato](nano.md) | [ESP32-C3](esp32c3.md) |
|---|---|---|---|
| Microcontrollore | Arduino Nano | Arduino Nano | ESP32-C3 SuperMini |
| Bluetooth | HC-05 (SPP, porta COM) | HC-05 (SPP, porta COM) | BLE integrato |
| Associazione in Windows | Sì, PIN | Sì, PIN | No |
| Supporto | Circuito stampato 79,5 × 57,4 mm | Breadboard o millefori | Millefori |
| Encoder e display | Su cavetti con connettori JST XH | Cavetti Dupont / saldati | Cavetti Dupont / saldati |
| Difficoltà | Bassa: solo saldatura THT + 2 SOT-23 | Media | Media-alta (tutto a 3,3 V, expander I2C) |
| Firmware | `firmware/K-Loud` | `firmware/K-Loud` | `firmware/K-Loud-ESP32C3` |

!!! tip "Quale scegliere"
    Se puoi far produrre il circuito stampato, la **PCB** è la strada più semplice
    e affidabile: tutti i condensatori di disaccoppiamento sono già previsti e i
    moduli si montano su zoccoli. La variante **ESP32-C3** è indicata se vuoi il
    Bluetooth LE (nessuna porta COM, nessun PIN) e consumi più bassi in deep sleep.

Per la PCB c'è anche una [scocca da stampare in 3D](enclosure.md), con display a
incastro e alimentazione sul lato destro.

## Attrezzatura

- Saldatore a punta fine (e, per la PCB, pinzette per i MOSFET SOT-23), stagno, flussante
- Multimetro (indispensabile per la taratura del boost e i controlli)
- Cavo USB per programmare la scheda (Mini-USB o USB-C a seconda del Nano; USB-C per la C3)
- Alimentatore da banco 3,7–4,2 V (facoltativo, comodo per tarare il boost)

## Flusso di montaggio

```mermaid
flowchart LR
    A[Tara MT3608<br/>a 5,0 V] --> B[Carica il firmware<br/>sul microcontrollore]
    B --> C[Salda o cabla<br/>l'alimentazione]
    C --> D{Misure ok?<br/>5,0 V, partitori}
    D -- no --> C
    D -- sì --> E[Microcontrollore<br/>+ 1 display]
    E --> F[Altri display<br/>ed encoder]
    F --> G[Bluetooth e<br/>collegamento all'app]
```

Ogni guida segue questo ordine: un errore di alimentazione viene trovato con il
multimetro prima che possa danneggiare i moduli più delicati.

## Tecnica di saldatura

- **Dal più basso al più alto**: prima SMD e resistori, poi condensatori e
  transistor, poi connettori ed elettrolitici, per ultimi zoccoli e moduli.
- **Punta pulita e stagnata**, temperatura 330–350 °C per stagno senza piombo
  (300–320 °C per Sn63/Pb37); qualche secondo in più sulle piazzole collegate a GND.
- **Scalda piazzola e reoforo insieme**, poi porta lo stagno sul giunto, non
  sulla punta: la saldatura buona è lucida e a forma di cono.
- **Un pin, verifica, poi il resto**: per connettori, strip e moduli salda un
  solo pin, controlla che il pezzo sia dritto e appoggiato, poi completa.
- **Componenti polarizzati**: diodi (fascia = catodo), elettrolitici (striscia = −),
  transistor (lato piatto), MOSFET SOT-23 e connettori: controlla due volte prima
  di saldare, dissaldarli è la parte difficile.
- **Ponti di stagno**: rimuovili con la treccia dissaldante e un po' di flussante.

!!! tip "Immagini"
    Tutti gli schemi di cablaggio e le tavole si aprono a schermo intero con un
    click e si possono ingrandire per leggere i dettagli.

## Regole di sicurezza comuni

!!! danger "Tara l'MT3608 prima di collegarlo"
    Di fabbrica il modulo boost può uscire anche a 20 V e più. Alimentalo da solo
    (batteria o 3,7 V da alimentatore), misura l'uscita e gira il trimmer
    (antiorario per abbassare) fino a **5,0 V** prima di collegarlo al resto del circuito.

!!! warning "Polarità della batteria"
    I connettori JST-PH delle LiPo non hanno una polarità standard: controlla con il
    multimetro che il **+** della batteria corrisponda al **+** della scheda prima
    di inserirla. Un'inversione distrugge il TP4056.

- Usa batterie LiPo **con protezione** (o 18650 protette). Il TP4056 carica di
  default a 1 A: con batterie sotto 1000 mAh sostituisci la resistenza R_PROG.
- Non saltare mai il boost collegando la batteria direttamente al 5 V o al 3V3
  della scheda: collegando l'USB del microcontrollore, il PC caricherebbe la
  batteria senza controllo di carica.
- Collega i moduli I2C e gli OLED uno alla volta durante il primo collaudo:
  un errore resta così limitato a un solo modulo.

## Dopo l'assemblaggio

1. Carica il firmware: [Arduino Nano](../technical/firmware.md#arduino-nano) oppure
   [ESP32-C3](../technical/firmware.md#esp32-c3). Per avere i display in
   italiano scegli la [lingua dei display](../technical/firmware.md#lingua-dei-display)
   prima di caricarlo (il default è l'inglese).
2. All'accensione ogni display mostra `K-Loud CHn` e `Attesa BT...` (`Waiting for BT` in inglese) con l'icona della batteria.
3. Collega il dispositivo al PC con l'[applicazione](../app.md#primo-collegamento).
