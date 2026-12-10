# Come funziona il circuito

Questa pagina spiega che cosa fa ogni parte di K-Loud, in due livelli: un
racconto semplice, pensato per chi non ha mai visto uno schema elettrico, e
riquadri **Dettagli tecnici** (da aprire con un click) per chi vuole i numeri.
Gli schemi interattivi si usano con il mouse o con il dito.

La descrizione segue la variante **Arduino Nano + HC-05**, la stessa della
[PCB](assemblaggio/pcb.md); le differenze della variante ESP32-C3 sono
[in fondo](#e-la-variante-esp32-c3).

## Il quadro d'insieme

In parole semplici, K-Loud è fatto di cinque gruppi:

- le **manopole** (encoder), che si girano e si premono;
- un **piccolo computer** (Arduino Nano) che le ascolta e decide cosa fare;
- una **radio Bluetooth** (HC-05) che parla con il PC;
- quattro **schermini** (OLED) con il nome e il volume di ogni canale;
- l'**alimentazione**: batteria, caricatore e un circuito che porta tutto a 5 V.

Il dispositivo non regola il volume da solo: dice al PC «la manopola 2 ha fatto
tre scatti», l'app sul PC cambia il volume e rimanda il valore da mostrare sullo
schermo.

**Clicca su un blocco** per sapere cosa fa.

<div class="kl-sim kl-blocks" data-sim="blocks" markdown>
<svg class="kl-blocks__svg" viewBox="0 0 800 360" role="img">
<defs><marker id="kl-arr" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="currentColor"/></marker></defs>
<g class="kl-wire"><path d="M170,70 H238" marker-end="url(#kl-arr)"/><text x="204" y="62">D2…A2</text></g>
<g class="kl-wire"><path d="M410,55 H478" marker-end="url(#kl-arr)"/><text x="444" y="47">I2C</text></g>
<g class="kl-wire"><path d="M550,80 V108" marker-end="url(#kl-arr)"/></g>
<g class="kl-wire"><path d="M410,130 H445 V215 H478" marker-end="url(#kl-arr)" marker-start="url(#kl-arr)"/><text x="452" y="175">UART</text></g>
<g class="kl-wire kl-wire--radio"><path d="M620,215 H648" marker-end="url(#kl-arr)" marker-start="url(#kl-arr)"/></g>
<g class="kl-wire kl-wire--power"><path d="M130,315 H158" marker-end="url(#kl-arr)"/><path d="M215,290 V252" marker-end="url(#kl-arr)" marker-start="url(#kl-arr)"/><path d="M270,315 H298" marker-end="url(#kl-arr)"/><path d="M400,315 H428" marker-end="url(#kl-arr)"/><path d="M510,315 H538" marker-end="url(#kl-arr)"/><path d="M595,290 V268 H380 V162" marker-end="url(#kl-arr)"/><text x="600" y="282">5 V</text></g>
<g class="kl-blk" data-k="enc" tabindex="0"><rect x="20" y="40" width="150" height="60" rx="10"/><text x="95" y="68">KY-040 ×4</text><text class="kl-sub" x="95" y="87">encoder</text></g>
<g class="kl-blk" data-k="nano" tabindex="0"><rect x="240" y="30" width="170" height="130" rx="10"/><text x="325" y="88">Arduino Nano</text><text class="kl-sub" x="325" y="107">ATmega328P</text></g>
<g class="kl-blk" data-k="tca" tabindex="0"><rect x="480" y="30" width="140" height="50" rx="10"/><text x="550" y="53">TCA9548A</text><text class="kl-sub" x="550" y="70">I2C mux</text></g>
<g class="kl-blk" data-k="oled" tabindex="0"><rect x="480" y="110" width="140" height="50" rx="10"/><text x="550" y="133">OLED ×4</text><text class="kl-sub" x="550" y="150">SSD1306</text></g>
<g class="kl-blk" data-k="bt" tabindex="0"><rect x="480" y="190" width="140" height="50" rx="10"/><text x="550" y="213">HC-05</text><text class="kl-sub" x="550" y="230">Bluetooth SPP</text></g>
<g class="kl-blk" data-k="pc" tabindex="0"><rect x="650" y="190" width="130" height="50" rx="10"/><text x="715" y="213">PC</text><text class="kl-sub" x="715" y="230">K-Loud app</text></g>
<g class="kl-blk" data-k="bat" tabindex="0"><rect x="160" y="200" width="110" height="50" rx="10"/><text x="215" y="223">LiPo 1S</text><text class="kl-sub" x="215" y="240">3,0–4,2 V</text></g>
<g class="kl-blk" data-k="usb" tabindex="0"><rect x="20" y="290" width="110" height="50" rx="10"/><text x="75" y="320">USB-C</text></g>
<g class="kl-blk" data-k="chg" tabindex="0"><rect x="160" y="290" width="110" height="50" rx="10"/><text x="215" y="313">TP4056</text><text class="kl-sub" x="215" y="330">charger</text></g>
<g class="kl-blk" data-k="ls" tabindex="0"><rect x="300" y="290" width="100" height="50" rx="10"/><text x="350" y="313">Q1 · D1</text><text class="kl-sub" x="350" y="330">load sharing</text></g>
<g class="kl-blk" data-k="sw" tabindex="0"><rect x="430" y="290" width="80" height="50" rx="10"/><text x="470" y="320">SW0</text></g>
<g class="kl-blk" data-k="boost" tabindex="0"><rect x="540" y="290" width="110" height="50" rx="10"/><text x="595" y="313">MT3608</text><text class="kl-sub" x="595" y="330">boost</text></g>
</svg>

<div class="kl-blocks__info" data-k="" markdown>
Seleziona un blocco dello schema.
</div>

<div class="kl-blocks__info" data-k="enc" hidden markdown>
**Manopole (encoder KY-040).** Girandole producono una serie di impulsi: uno
per ogni scatto che senti con le dita. Hanno anche un pulsante, che si attiva
premendo la manopola. → [Le manopole](#le-manopole)
</div>

<div class="kl-blocks__info" data-k="nano" hidden markdown>
**Arduino Nano.** Il cervello del dispositivo: conta gli scatti delle manopole,
disegna gli schermi, misura la batteria e scambia messaggi di testo con il PC.
Quando nessuno lo usa spegne gli schermi e poi si addormenta per risparmiare
batteria. → [Risparmio energetico](#risparmio-energetico)
</div>

<div class="kl-blocks__info" data-k="tca" hidden markdown>
**Multiplexer I2C (TCA9548A).** I quattro schermi sono identici e rispondono
allo stesso «nome» (indirizzo): il multiplexer è un deviatore che collega il
Nano a uno schermo alla volta. → [Gli schermi](#gli-schermi-e-il-multiplexer)
</div>

<div class="kl-blocks__info" data-k="oled" hidden markdown>
**Schermi OLED 128×32.** Mostrano nome dell'applicazione, volume e batteria di
ogni canale. Ogni pixel si illumina da solo: lo sfondo nero non consuma.
</div>

<div class="kl-blocks__info" data-k="bt" hidden markdown>
**Bluetooth (HC-05).** Una «porta seriale senza fili»: quello che il Nano
scrive su un filo arriva al PC come se fosse un cavo. Il Nano può spegnerlo del
tutto quando va in sleep. → [Il Bluetooth](#il-bluetooth)
</div>

<div class="kl-blocks__info" data-k="pc" hidden markdown>
**PC con l'app K-Loud.** Riceve gli scatti, cambia il volume della sorgente
assegnata a ogni manopola e rimanda nome e volume da mostrare. Vedi il
[manuale dell'applicazione](app.md) e il [protocollo](tecnica/protocollo.md).
</div>

<div class="kl-blocks__info" data-k="bat" hidden markdown>
**Batteria LiPo 1S.** Una cella al litio: 4,2 V da carica, circa 3,7 V a metà,
da non scaricare sotto 3,0 V. Deve avere il circuito di protezione.
</div>

<div class="kl-blocks__info" data-k="usb" hidden markdown>
**USB-C.** Serve solo per caricare e alimentare: i dati viaggiano via Bluetooth.
</div>

<div class="kl-blocks__info" data-k="chg" hidden markdown>
**Caricatore (TP4056).** Carica la batteria quando c'è l'USB e la protegge da
scariche eccessive e cortocircuiti.
</div>

<div class="kl-blocks__info" data-k="ls" hidden markdown>
**Load sharing (Q1, D1).** Uno «scambio» automatico: con l'USB il dispositivo
prende energia dall'USB e la batteria si carica in pace; senza USB passa alla
batteria. → [L'alimentazione](#lalimentazione)
</div>

<div class="kl-blocks__info" data-k="sw" hidden markdown>
**Interruttore.** Spegne il dispositivo, ma non la ricarica: la batteria si
carica anche a interruttore spento.
</div>

<div class="kl-blocks__info" data-k="boost" hidden markdown>
**Boost (MT3608).** La batteria dà da 3,0 a 4,2 V, ma Nano e schermi vogliono
5 V: il boost alza la tensione e la tiene ferma a 5,0 V.
</div>
</div>

## L'alimentazione

Il dispositivo deve funzionare sia a batteria sia collegato all'USB, e la
batteria deve caricarsi in entrambi i casi, anche a interruttore spento. Ci
pensano tre pezzi: il **caricatore** TP4056, lo **scambio automatico** fra USB e
batteria (load sharing) e il **boost** MT3608 che porta tutto a 5 V.

**Prova**: collega e scollega l'USB, accendi e spegni, sposta la tensione della
batteria. In arancio il percorso dell'energia.

<div class="kl-sim kl-power" data-sim="power" markdown>
<div class="kl-sim__controls">
<label><input type="checkbox" data-in="usb"> USB collegato</label>
<label><input type="checkbox" data-in="sw" checked> Interruttore acceso</label>
<label class="kl-sim__range">Batteria <input type="range" data-in="vbat" min="3.0" max="4.2" step="0.01" value="3.85"> <output data-out="vbat"></output></label>
</div>
<svg class="kl-power__svg" viewBox="0 0 760 240" role="img">
<g class="kl-path" data-path="usb"><path d="M110,50 H300"/><path d="M370,50 H420 V120"/></g>
<g class="kl-path" data-path="chg"><path d="M130,50 V120 H150"/><path d="M205,140 V180"/></g>
<g class="kl-path" data-path="bat"><path d="M260,200 H300"/><path d="M370,200 H420 V130"/></g>
<g class="kl-path" data-path="sys"><path d="M420,125 H460"/></g>
<g class="kl-path" data-path="boost"><path d="M530,125 H570"/><path d="M660,125 H690"/></g>
<circle cx="420" cy="125" r="5" class="kl-node"/>
<text x="398" y="118" class="kl-lbl">SYS</text>
<g class="kl-part" data-part="usb"><rect x="20" y="30" width="90" height="40" rx="8"/><text x="65" y="55">USB-C</text></g>
<g class="kl-part" data-part="chg"><rect x="150" y="100" width="110" height="40" rx="8"/><text x="205" y="125">TP4056</text></g>
<g class="kl-part" data-part="bat"><rect x="150" y="180" width="110" height="40" rx="8"/><text x="205" y="205">LiPo</text></g>
<g class="kl-part" data-part="d1"><rect x="300" y="30" width="70" height="40" rx="8"/><text x="335" y="55">D1</text></g>
<g class="kl-part" data-part="q1"><rect x="300" y="180" width="70" height="40" rx="8"/><text x="335" y="205">Q1</text></g>
<g class="kl-part" data-part="sw"><rect x="460" y="105" width="70" height="40" rx="8"/><text x="495" y="130">SW0</text></g>
<g class="kl-part" data-part="boost"><rect x="570" y="105" width="90" height="40" rx="8"/><text x="615" y="130">MT3608</text></g>
<g class="kl-part" data-part="load"><rect x="690" y="105" width="60" height="40" rx="8"/><text x="720" y="130">5 V</text></g>
</svg>
<div class="kl-sim__readout">
<div><span>Il sistema è alimentato da</span><b data-out="source" data-v-usb="USB (attraverso D1)" data-v-bat="batteria (attraverso Q1)" data-v-none="niente: spento"></b></div>
<div><span>Batteria</span><b data-out="charge" data-v-charging="in carica" data-v-full="carica completa" data-v-discharging="si scarica" data-v-idle="a riposo"></b></div>
<div><span>Q1 (P-MOSFET)</span><b data-out="q1" data-v-on="conduce" data-v-off="aperto"></b></div>
<div><span>D1 (Schottky)</span><b data-out="d1" data-v-on="conduce" data-v-off="bloccato"></b></div>
<div><span>Uscita del boost</span><b data-out="rail"></b></div>
<div><span>Pin A6 (batteria ÷ 2)</span><b data-out="a6"></b></div>
<div><span>Pin A7 (USB ÷ 2)</span><b data-out="a7"></b></div>
<div><span>Carica stimata</span><b data-out="pct"></b></div>
<div><span>Messaggio al PC</span><code data-out="msg"></code></div>
<div><span>Il dispositivo</span><b data-out="state" data-v-off="è spento" data-v-ok="funziona normalmente" data-v-low="mostra «Batteria scarica» e va in deep sleep"></b></div>
</div>
</div>

Cosa succede, in breve:

- **Con l'USB**: la corrente dell'USB passa dal diodo D1 e alimenta il
  dispositivo; Q1 si apre e separa la batteria, che il TP4056 carica da sola.
  Così il caricatore «vede» solo la batteria e capisce correttamente quando è
  piena.
- **Senza USB**: Q1 si chiude e collega la batteria al dispositivo; D1 impedisce
  che la corrente torni indietro verso l'USB.
- **Interruttore spento**: il boost non riceve nulla e tutto si spegne, ma il
  caricatore resta collegato a USB e batteria.
- **Batteria quasi scarica** (sotto 3,4 V): il Nano mostra *Batteria scarica* e
  si addormenta per non danneggiarla.

![Catena di alimentazione: TP4056, load sharing, interruttore, MT3608](images/wiring-power.svg){ data-gallery="circuito" }

??? info "Dettagli tecnici: load sharing"
    - **Q1** (AO3401A, P-MOSFET) ha il drain su OUT+ del TP4056 (batteria
      protetta) e il source sul nodo SYS. Il gate è collegato a IN+ (5 V USB)
      e tirato a GND da **R1** (100 kΩ). Senza USB: V<sub>GS</sub> ≈ −V<sub>bat</sub>,
      Q1 conduce con R<sub>DS(on)</sub> di qualche decina di mΩ. Con USB:
      V<sub>GS</sub> ≈ +0,3 V (gate a 5 V, source a SYS ≈ 4,7 V), Q1 è interdetto. Il diodo di body di Q1 è
      orientato in modo da non riportare la tensione USB sulla batteria.
    - **D1** (1N5817, Schottky) porta l'USB su SYS con circa 0,3 V di caduta:
      con USB, SYS ≈ 4,7 V.
    - **MT3608**: boost tarato a 5,0 V con il trimmer; il 5 V va al pin **5V**
      del Nano (non a VIN, che passerebbe dal regolatore interno). EC0
      (1000 µF) assorbe i picchi di corrente dell'HC-05 durante la trasmissione.
    - **Ricarica**: TP4056 in CC/CV fino a 4,2 V; la corrente è fissata dalla
      resistenza R<sub>PROG</sub> del modulo (tipicamente 1 A).

??? info "Dettagli tecnici: misure di batteria e USB"
    ![Partitori di misura su A6 (batteria) e A7 (USB)](images/wiring-sense.svg){ data-gallery="circuito" }

    - **A6**: partitore R3/R4 100 kΩ/100 kΩ da OUT+ → V<sub>A6</sub> = V<sub>bat</sub> / 2.
      L'alta impedenza limita la corrente persa a ≈ 20 µA; CC4 (100 nF) fornisce
      la carica al campionamento dell'ADC.
    - **A7**: partitore R2/R5 10 kΩ/10 kΩ da IN+ → 2,5 V con USB; il firmware
      considera l'USB presente sopra 4,0 V (misurati a monte del partitore).
    - Il firmware misura prima V<sub>CC</sub> rispetto al riferimento interno
      da 1,1 V, così le letture restano corrette anche se il boost non dà
      esattamente 5,00 V. Fa la media di 4 letture ogni 2 s.
    - La percentuale viene da una curva di scarica tipica di una LiPo
      (3,3 V = 0 %, 3,7 V = 30 %, 3,8 V = 48 %, 4,0 V = 78 %, 4,2 V = 100 %),
      con interpolazione lineare. Il messaggio `P:<mV>:<usb>:<pct>` parte ogni
      30 s e a ogni cambio dello stato USB.

## Le manopole

Un encoder non sa «dove si trova»: sa solo che è stato girato di uno scatto, e
in che verso. Dentro ha due contatti, **CLK** e **DT**, che si chiudono uno dopo
l'altro mentre la manopola gira. L'ordine dice il verso: in un senso cambia
prima DT, nell'altro prima CLK. Se una manopola conta al contrario, l'app ha
l'opzione *Inverti direzione*.

**Prova**: trascina la manopola in cerchio (o usa i pulsanti), premila
brevemente o tienila premuta. Sotto vedi i segnali e i messaggi che passano fra
dispositivo e PC.

<div class="kl-sim kl-enc" data-sim="encoder" data-step="2" markdown>
<div class="kl-sim__controls">
<span class="kl-enc__ch" role="group"><button type="button" data-ch="1" aria-pressed="true">CH1</button><button type="button" data-ch="2">CH2</button><button type="button" data-ch="3">CH3</button><button type="button" data-ch="4">CH4</button></span>
<button type="button" data-turn="-1" aria-label="Uno scatto in senso antiorario">⟲ −1</button>
<button type="button" data-turn="1" aria-label="Uno scatto in senso orario">⟳ +1</button>
</div>
<div class="kl-enc__body">
<svg class="kl-enc__knob" viewBox="0 0 200 200" role="img">
<circle cx="100" cy="100" r="92" class="kl-enc__ring"/>
<g class="kl-enc__rot"><circle cx="100" cy="100" r="74" class="kl-enc__cap"/><rect x="96" y="32" width="8" height="26" rx="4" class="kl-enc__mark"/></g>
<circle cx="100" cy="100" r="26" class="kl-enc__btn"/>
</svg>
<div class="kl-enc__side">
<svg class="kl-enc__wave" viewBox="0 0 480 130" preserveAspectRatio="none" role="img">
<text x="4" y="35">CLK</text><text x="4" y="95">DT</text>
<path class="kl-enc__a" d=""/><path class="kl-enc__b" d=""/>
</svg>
<div class="kl-enc__vols"></div>
</div>
</div>
<pre class="kl-sim__log" data-out="log"></pre>
</div>

- Il dispositivo manda al PC solo **quanti scatti** ha fatto ogni manopola
  (`E1:2` = manopola 1, due scatti in senso orario; `E1:-1` = uno in senso
  antiorario). Se giri velocemente, gli scatti di 20 ms vengono raccolti in un
  unico messaggio.
- Il PC decide di quanto cambiare il volume (nella simulazione: 2 % per scatto,
  il valore predefinito dell'app, senza accelerazione) e rimanda il nuovo
  valore (`V1:44:0`), che compare sullo schermo.
- La pressione genera `B1:S` (breve) o `B1:L` (lunga, almeno 0,6 s); cosa
  succede dipende da come l'hai configurata nell'app.

![Cablaggio degli encoder](images/wiring-encoders.svg){ data-gallery="circuito" }

??? info "Dettagli tecnici: lettura degli encoder"
    - CLK, DT e SW di ogni encoder sono sullo stesso port dell'ATmega328P
      (encoder 1–2 su PORTD, 3 su PORTB, 4 su PORTC), letti con gli interrupt
      **pin change** (PCINT0/1/2): nessuno scatto si perde, nemmeno mentre il
      Nano aggiorna i display.
    - La ISR decodifica la quadratura con una macchina a stati *full-step*
      (B. Buxton): uno scatto conta solo quando CLK e DT completano un ciclo
      valido, così i rimbalzi dei contatti vengono scartati.
    - I pulsanti hanno un debounce software di 25 ms; la pressione lunga scatta a
      600 ms.
    - I pull-up da 10 kΩ sono già sul modulo KY-040; l'encoder è alimentato a 5 V.
    - Gli interrupt pin change risvegliano anche il Nano dal deep sleep.

## Gli schermi e il multiplexer

I quattro schermi comunicano con il Nano su due soli fili, **SDA** (dati) e
**SCL** (clock), il bus I2C. Su questo bus ogni dispositivo ha un indirizzo,
come un numero civico; i quattro OLED però sono identici e hanno tutti lo
stesso indirizzo, **0x3C**. Il TCA9548A risolve il problema: è un deviatore a
otto uscite, e il Nano gli dice quale schermo collegare prima di parlare.

**Prova**: clicca su uno schermo per vedere la sequenza di comandi.

<div class="kl-sim kl-mux" data-sim="mux" markdown>
<svg class="kl-mux__svg" viewBox="0 0 640 220" role="img">
<g class="kl-part is-on"><rect x="20" y="80" width="110" height="60" rx="8"/><text x="75" y="115">Nano</text></g>
<g class="kl-part kl-mux__tca is-on"><rect x="220" y="60" width="120" height="100" rx="8"/><text x="280" y="105">TCA9548A</text><text class="kl-sub" x="280" y="125">0x70</text></g>
<path class="kl-path is-on" d="M130,110 H220"/>
<text x="175" y="102" class="kl-lbl">SDA · SCL</text>
<g class="kl-mux__ch" data-ch="0"><path class="kl-path" d="M340,80 H400 V30 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="12" width="160" height="38" rx="6"/><text x="540" y="36">OLED 0x3C · CH0</text></g></g>
<g class="kl-mux__ch" data-ch="1"><path class="kl-path" d="M340,100 H410 V82 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="64" width="160" height="38" rx="6"/><text x="540" y="88">OLED 0x3C · CH1</text></g></g>
<g class="kl-mux__ch" data-ch="2"><path class="kl-path" d="M340,120 H410 V134 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="116" width="160" height="38" rx="6"/><text x="540" y="140">OLED 0x3C · CH2</text></g></g>
<g class="kl-mux__ch" data-ch="3"><path class="kl-path" d="M340,140 H400 V186 H460"/><g class="kl-mux__oled" tabindex="0"><rect x="460" y="168" width="160" height="38" rx="6"/><text x="540" y="192">OLED 0x3C · CH3</text></g></g>
</svg>
<pre class="kl-sim__log" data-out="log"></pre>
</div>

Per ogni schermo il Nano fa due passi: scrive al TCA9548A (indirizzo `0x70`) un
byte con un solo bit a 1, quello del canale da aprire, poi manda il disegno
all'indirizzo `0x3C`, che a quel punto raggiunge solo lo schermo scelto. ENC0 e
DIS0 corrispondono al **CH1** dell'app.

![Cablaggio I2C: TCA9548A e display](images/wiring-i2c.svg){ data-gallery="circuito" }

??? info "Dettagli tecnici: bus I2C"
    - SDA = A4, SCL = A5, clock a **100 kHz**: a 400 kHz i disturbi dell'HC-05
      sui cavi dei display spegnevano gli OLED per un istante durante le
      trasmissioni.
    - A0–A2 del TCA9548A sono a GND (indirizzo 0x70); i canali 0–3 vanno ai
      connettori DIS0–DIS3, i canali 4–7 restano liberi.
    - Gli OLED SSD1306 128×32 sono gestiti con la libreria U8g2 in modalità a
      pagine (buffer piccolo, compatibile con i 2 KB di RAM del Nano); il
      firmware ridisegna al massimo a ~30 fps.
    - CC0–CC3 (100 nF) e EC1 (47 µF) stabilizzano il 5 V vicino ai connettori.

## Il Bluetooth

L'HC-05 si comporta come un cavo seriale invisibile: i messaggi di testo che il
Nano scrive arrivano al PC, che li vede come una porta COM, e viceversa. Due
dettagli rendono il circuito un po' più ricco di un semplice collegamento:

- l'HC-05 lavora a **3,3 V** sui segnali, mentre il Nano a 5 V: sul filo dal Nano
  all'HC-05 c'è un **partitore** di due resistenze che abbassa la tensione;
- il Nano può **spegnere completamente** l'HC-05 durante il deep sleep, con due
  transistor usati come interruttore.

![Collegamento dell'HC-05](images/wiring-hc05.svg){ data-gallery="circuito" }

??? info "Dettagli tecnici: HC-05"
    - Seriale a 38400 baud su **AltSoftSerial** (RX = D8, TX = D9), lasciando
      libera la seriale hardware per l'USB del Nano: puoi programmarlo con
      l'HC-05 montato.
    - Partitore su RXD: **R6** 1 kΩ e **R7** 2,2 kΩ → 5 V × 2,2 / 3,2 ≈ 3,4 V.
      Il TXD dell'HC-05 (3,3 V) è letto direttamente dal Nano: 3,3 V è già un
      livello alto valido.
    - Interruttore di alimentazione: **D13** → R8 10 kΩ → base di **Q2**
      (BC547). Q2 tira a GND il gate di **Q3** (AO3401A, P-MOSFET), che conduce
      e porta il 5 V all'HC-05. Con D13 basso, **R9** (10 kΩ) tiene il gate a
      5 V e Q3 resta spento: in deep sleep l'HC-05 non consuma nulla.
    - Il pin **STATE** dell'HC-05, letto su A3, è alto quando un PC è connesso.
    - CC6 (100 nF) sul VCC dell'HC-05 ed EC0 sul rail coprono i picchi di
      corrente della radio.

## Risparmio energetico

A batteria il dispositivo si «addormenta» per gradi quando non lo tocchi
(tempi predefiniti, modificabili dall'app):

| Dopo | Cosa succede | Consumo |
|---|---|---|
| 15 s | Gli schermi si attenuano | Quasi invariato |
| 60 s | Gli schermi si spengono | Ridotto |
| 10 min, senza PC collegato | **Deep sleep**: Nano in sleep, HC-05 spento, ADC spento | Minimo |

Basta girare o premere una manopola per svegliarlo: il primo gesto serve solo a
risvegliarlo e non cambia il volume. Con l'USB collegato i tempi non si
applicano, a meno di attivare l'opzione nell'app. I consumi misurati sono nella
tabella [consumi stimati](assemblaggio/nano.md#consumi-stimati).

## E la variante ESP32-C3?

L'idea è la stessa, con alcune differenze (vedi [ESP32-C3](assemblaggio/esp32c3.md)):

- il **Bluetooth Low Energy è integrato** nel microcontrollore: niente HC-05,
  partitore e transistor di spegnimento;
- tutto lavora a **3,3 V**: encoder, display e multiplexer si alimentano dal pin
  3V3 della scheda;
- la scheda ha pochi pin, quindi i **pulsanti** delle manopole e il rilevamento
  dell'USB passano da un expander I2C **MCP23017**, sullo stesso bus degli
  schermi;
- la batteria è misurata su **GPIO4**.
