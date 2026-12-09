# Manuale di assemblaggio

K-Loud si può costruire in tre modi. Scegli la variante, procurati i componenti
della sua distinta e segui la guida passo per passo.

| | [PCB](pcb.md) | [Nano cablato](nano.md) | [ESP32-C3](esp32c3.md) |
|---|---|---|---|
| Microcontrollore | Arduino Nano | Arduino Nano | ESP32-C3 SuperMini |
| Bluetooth | HC-05 (SPP, porta COM) | HC-05 (SPP, porta COM) | BLE integrato |
| Associazione in Windows | Sì, PIN | Sì, PIN | No |
| Supporto | Circuito stampato 95 × 64 mm | Breadboard o millefori | Millefori |
| Encoder e display | Su cavetti con connettori JST XH | Cavetti Dupont / saldati | Cavetti Dupont / saldati |
| Difficoltà | Bassa: solo saldatura THT + 2 SOT-23 | Media | Media-alta (tutto a 3,3 V, expander I2C) |
| Firmware | `firmware/K-Loud` | `firmware/K-Loud` | `firmware/K-Loud-ESP32C3` |

!!! tip "Quale scegliere"
    Se puoi far produrre il circuito stampato, la **PCB** è la strada più semplice
    e affidabile: tutti i condensatori di disaccoppiamento sono già previsti e i
    moduli si montano su zoccoli. La variante **ESP32-C3** è indicata se vuoi il
    Bluetooth LE (nessuna porta COM, nessun PIN) e consumi più bassi in deep sleep.

## Attrezzatura

- Saldatore a punta fine (e, per la PCB, pinzette per i MOSFET SOT-23), stagno, flussante
- Multimetro (indispensabile per la taratura del boost e i controlli)
- Cavo USB per programmare la scheda (Mini-USB o USB-C a seconda del Nano; USB-C per la C3)
- Alimentatore da banco 3,7–4,2 V (facoltativo, comodo per tarare il boost)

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

1. Carica il firmware: [Arduino Nano](../tecnica/firmware.md#arduino-nano) oppure
   [ESP32-C3](../tecnica/firmware.md#esp32-c3).
2. All'accensione ogni display mostra `K-Loud CHn` e `Attesa BT...` con l'icona della batteria.
3. Collega il dispositivo al PC con l'[applicazione](../app.md#primo-collegamento).
