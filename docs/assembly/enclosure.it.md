# Scocca stampata in 3D

![K-Loud nella scocca](../images/scocca/01_assemblato.png){ data-gallery="scocca" }

La scocca è disegnata attorno al [circuito stampato v0.3.0](pcb.md) (79,5 × 57,4 mm):
le posizioni di connettori, moduli e fori sono quelle del progetto KiCad, lette da
`docs/images/pcb/componenti.json`. È fatta di due pezzi:

- **Guscio**: piano superiore e pareti in un solo pezzo, con spigoli arrotondati e linea
  minimale. Da fuori si vedono solo le 4 manopole, le finestre dei display e, sul lato
  destro, USB-C di ricarica e pulsante di accensione.
- **Base**: piastra piatta, senza bordi, che entra a filo nel guscio. Porta la PCB e la
  batteria e si fissa al guscio con 4 viti dal basso.

| | |
|---|---|
| Ingombro | 185,7 × 67,4 × 37,5 mm (manopole escluse) |
| Canali | Passo 42 mm: manopola davanti, display dietro |
| Lato destro | USB-C del TP4056 e pulsante da 12 mm sopra di essa |
| Viteria | 4 inserti a caldo M3, 4 viti M3 × 12 a testa svasata piana |

## Modello 3D interattivo

<div class="kl-pcb3d kl-enc3d" data-model="../../../images/scocca/k-loud-scocca.glb"></div>

Trascina per ruotare, rotella per lo zoom, tasto destro (o due dita) per spostare la
vista. Passando sopra un pezzo ne compare il nome. **Esploso** solleva il guscio per
vedere la base popolata, **Guscio trasparente** mostra l'interno a scocca chiusa e
**Cavi** fa comparire in arancio gli ingombri di spine JST e fili, compreso il percorso
dei fili del pulsante. I file da stampare sono nella cartella
[`hardware/enclosure/stl`](https://github.com/AleksAttanasio/K-Loud/tree/develop/hardware/enclosure/stl).

## Come è verificata

Il modello è generato da uno script parametrico per FreeCAD,
[`hardware/enclosure/kloud_enclosure.py`](https://github.com/AleksAttanasio/K-Loud/tree/develop/hardware/enclosure).
Lo script ricostruisce la PCB con tutti i componenti e controlla che guscio, base,
PCB, moduli ed encoder non si compenetrino. Fra gli ingombri controllati ci sono
anche le spine JST con i cavi, il pulsante con il suo dado e il percorso dei suoi fili.
I controlli sono tre:

- **a scocca chiusa** nessun pezzo si compenetra con un altro;
- **giochi**: fra guscio (con encoder, display e pulsante) e ciò che sta sulla base
  restano almeno 1 mm (`CLEAR`), anche fra bordo della PCB e pareti, attorno alla
  USB-C nella sua apertura e fra la USB del Nano e la parete;
- **chiusura**: il guscio, con tutto quello che porta, scende dall'alto sulla base senza
  urtare niente lungo la corsa.

L'esito è in `check_report.json` (`interferenze`, `giochi_sotto_1mm`,
`urti_in_chiusura`: tutte e tre le liste devono essere vuote).

Due punti meritano una verifica a parte:

- **Arduino Nano.** La sua USB non ha un foro: resta chiusa dentro la scocca. La presa
  mini-USB sporge mezzo millimetro dal bordo della PCB, quindi dietro di essa la parete
  destra ha una nicchia profonda 0,8 mm (la parete resta spessa 1,4 mm). Così fra presa e
  guscio resta 1,3 mm (`gioco_guscio_arduino_nano_mm`).
- **Fili del pulsante.** Il pulsante sta sulla parete destra, il connettore SW0 dall'altra
  parte della PCB, verso il retro. I fili partono dal retro del pulsante e vanno verso il
  retro della scocca, sopra il Nano e sotto l'encoder 4. Poi girano a sinistra fra le
  cornici dei display e le spine JST e scendono su SW0. Lo script modella questo
  percorso come un fascio di 3,5 × 3,5 mm e controlla che non attraversi niente: sono
  circa 106 mm. Con il margine per le saldature e per aprire la scocca servono fili
  lunghi **almeno 14 cm** (`fili_pulsante_mm`).

## Come è fatta

![Vista esplosa](../images/scocca/03_esploso.png){ data-gallery="scocca" }

**La PCB** sta nella base ruotata di 180° rispetto alla serigrafia: il bordo con la
USB-C del TP4056 e la USB del Nano è contro la parete destra, i connettori JST verso il
retro. È tenuta in tre modi:

- due **agganci a scatto** sul bordo anteriore (lato TP4056/MT3608), con una mensola
  sotto e un dente sopra: si appoggia la PCB e si preme finché scatta;
- due **distanziali** sotto i fori H1 e H2;
- le due **colonnine del guscio**, che scendono fino ai fori H1 e H2: chiudendo la
  scocca, le viti attraversano base, distanziale e PCB e la serrano contro il guscio.

Altre due colonnine sul fianco sinistro completano la chiusura.

![Base con PCB e batteria](../images/scocca/05_base.png){ data-gallery="scocca" }

Nella base c'è anche il vano per la batteria (LiPo fino a 50 × 34 × 10 mm, es.
103450), con due asole per una fascetta in velcro. In arancio nel render è segnato
l'ingombro di spine e cavi JST.

**I display** si incastrano da dentro e non si vedono: sotto ogni finestra c'è una
cornice con 5 linguette a scatto. L'OLED entra con il vetro verso l'alto, i pin a
sinistra; il vetro si infila in una tasca del piano e le linguette scattano sotto il
circuito del display. Dalla finestra, svasata a 45°, si vede solo l'area attiva.

![Interno del guscio](../images/scocca/04_guscio_interno.png){ data-gallery="scocca" }

**Gli encoder** sono le schedine da circa 27 × 21 mm con i due fori sul lato lungo
(tipo KY-040). Si fissano con il dado M7 della boccola, con i pin verso il retro; il
dado resta nascosto sotto la manopola.

**Il pulsante di accensione** è un pulsante da pannello da 12 mm (flangia Ø 14 mm, dado
esagonale da 16 mm, filetto lungo 10 mm). Il foro da 12,2 mm è sopra la USB-C, all'altezza
giusta perché il dado possa girare con 1 mm di gioco sopra il TP4056 e sotto il piano.
L'apertura della USB-C è 1 mm più larga del connettore su ogni lato, con un ribasso
esterno per il corpo della spina.

## Cosa serve oltre alla PCB

| Q.tà | Articolo | Note |
|---|---|---|
| 1 | Pulsante da pannello **12 mm a ritenuta** (autobloccante) con fili lunghi almeno 14 cm | Sostituisce l'interruttore: SW0 vuole un contatto che resta chiuso. Uno a impulso non va bene |
| 4 | Inserti filettati a caldo M3, Ø esterno ~4 mm, lunghi 4–5,7 mm | Nelle 4 colonnine del guscio (foro Ø 4,0 mm, profondo 7 mm) |
| 4 | Viti M3 × 12 a testa svasata piana (ISO 10642) | Dalla base |
| 4 | Piedini adesivi in gomma Ø 10 mm | Nelle sedi sotto la base |
| 1 | Fascetta in velcro 16 mm | Batteria |
| 4 | Manopole per albero Ø 6 mm, Ø ≤ 16 mm, con vano per il dado | Oppure quelle del modello |
| — | Pettine maschio con distanziale da 2,5 mm | Per montare TP4056 e MT3608 alla quota prevista |

## Accorgimenti di montaggio

La scocca è il più bassa possibile, quindi alcuni dettagli contano:

1. **TP4056 e MT3608 su pettine con distanziale da 2,5 mm**, paralleli alla PCB. Il foro
   della USB-C è calcolato per questa quota: se saldi i moduli più bassi o più alti,
   cambia `MOD_GAP` nello script e rigenera.
2. **Encoder senza pettine a 90°**: taglia i pin a filo del lato componenti (o dissalda
   il pettine) e salda i fili del cavetto JST sul lato inferiore. Con il pettine e i
   Dupont l'encoder urterebbe la cornice del display.
3. **Albero degli encoder** accorciato a circa 7 mm sopra la boccola.
4. **OLED**: accorcia i pin a circa 2 mm e salda i fili, senza Dupont.
5. **EC0** (1000 µF) alto al massimo 16 mm.

## Stampa

| Pezzo | Orientamento | Note |
|---|---|---|
| Guscio | Piano superiore sul letto (lo STL è già capovolto) | Senza supporti. Con un piano PEI testurizzato la superficie viene opaca come nel render |
| Base | Così com'è | Senza supporti |

PETG o PLA opaco; strati da 0,2 mm, 3 perimetri (le linguette lavorano meglio piene),
riempimento 15–20 %. Prima del guscio intero conviene stampare una prova di una cornice
OLED: in FreeCAD taglia il guscio attorno a un display con *Part → Booleane →
Intersezione*.

## Assemblaggio

1. Inserisci a caldo gli inserti M3 nelle 4 colonnine del guscio.
2. Monta il pulsante: dado da dentro, serrato con una chiave da 16 mm.
3. Fissa i 4 KY-040 con dado e rondella, poi spingi i 4 OLED nelle cornici finché le
   linguette scattano.
4. Sulla base: batteria nel vano con il velcro, poi la PCB. Appoggiala sui distanziali e
   premi il bordo anteriore negli agganci.
5. Collega i cavetti JST di encoder, display, batteria (PW0) e pulsante (SW0). Per
   lavorare comodo appoggia il guscio capovolto dietro la base, come un libro aperto.
   Fai passare i fili del pulsante come nel modello 3D (pulsante **Cavi**): dal
   pulsante verso il retro sopra il Nano, poi a sinistra fra le cornici dei display e
   le spine JST, fino a SW0.
6. Fai il [collaudo](pcb.md#collaudo) prima di chiudere.
7. Chiudi: la base entra a filo nel guscio. Avvita le 4 viti M3 × 12 dal basso, poi
   attacca i piedini.

La USB del Nano non è raggiungibile da fuori: per riprogrammarlo svita le 4 viti, solleva
il guscio e collega il cavo al Nano. La ricarica resta sulla USB-C del lato destro.

## File e rigenerazione

| File | Contenuto |
|---|---|
| `kloud_enclosure.py` | Script FreeCAD: modello, export, controllo interferenze |
| `K-Loud_scocca.FCStd` | Documento FreeCAD: pezzi da stampare + PCB e componenti di riferimento |
| `K-Loud_guscio.step`, `K-Loud_base.step` | Per modificarli in altri CAD |
| `stl/` | STL già orientati per la stampa |
| `check_report.json` | Dimensioni, posizione dei fori sul lato destro, gioco del Nano, fili del pulsante, interferenze, giochi minimi |
| `render_blender.py` | Render di questa pagina (Blender) |
| `export_web.py` | Modello 3D di questa pagina (`docs/images/scocca/k-loud-scocca.glb`, Blender) |

Dopo una modifica alla PCB (quindi a `componenti.json`) o ai parametri, rigenera dalla
cartella `hardware/enclosure`:

```bash
/Applications/FreeCAD.app/Contents/Resources/bin/freecadcmd -c "exec(open('kloud_enclosure.py').read())"
```

e controlla che in `check_report.json` le liste `interferenze`, `giochi_sotto_1mm` e
`urti_in_chiusura` siano vuote. Su Windows `freecadcmd.exe` è nella cartella `bin` di
FreeCAD. Per aggiornare render e modello 3D, esporta anche le mesh e passale a Blender:

```bash
KLOUD_RENDER_DIR=/tmp/kloud freecadcmd -c "exec(open('kloud_enclosure.py').read())"
blender -b -P render_blender.py -- /tmp/kloud ../../docs/images/scocca
blender -b -P export_web.py -- /tmp/kloud ../../docs/images/scocca/k-loud-scocca.glb
```
 I parametri più probabili da adattare sono in cima allo
script: `MOD_GAP`, `EC0_H`, `CLEAR` (gioco minimo), le misure di encoder (`KY_L`,
`KY_W`), pulsante (`BTN_*`), batteria (`BAT`) e display (`OLED_*`). Con
`NANO_USB_PORT = True` torna il foro per la USB del Nano.
