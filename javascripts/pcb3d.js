/*
 * K-Loud: visualizzatore 3D interattivo della PCB.
 *
 * Carica il modello esportato da KiCad (images/pcb/k-loud.glb, generato da
 * tools/tavole_pcb.py) e aggiunge i moduli che in KiCad non hanno un modello 3D
 * (Arduino Nano, TCA9548A, TP4056, MT3608, HC-05) come modelli semplificati,
 * posizionati con i dati di images/pcb/componenti.json.
 *
 * Markup nella pagina:
 *   <div class="kl-pcb3d" data-model="…/k-loud.glb" data-components="…/componenti.json"></div>
 * Etichette: mkdocs.yml, extra.i18n.pcb3d.
 */
const THREE_URL = "https://cdn.jsdelivr.net/npm/three@0.170.0/";

const COLORS = {
  pcbModule: 0x1f5fae,
  pcbPurple: 0x3b2a7a,
  chip: 0x151515,
  metal: 0xc9ccd1,
  header: 0x1a1a1a,
  gold: 0xd4a017,
  accent: 0xff6b00,
  trimmer: 0x2a6fd6,
  radio: 0x2f8f5b,
};

function i18n() {
  const node = document.getElementById("kl-i18n");
  return node ? JSON.parse(node.textContent).pcb3d || {} : {};
}

function el(tag, cls, parent, text) {
  const e = document.createElement(tag);
  if (cls) e.className = cls;
  if (text) e.textContent = text;
  if (parent) parent.appendChild(e);
  return e;
}

async function loadThree() {
  // "+esm": jsDelivr riscrive gli import di "three" negli add-on, così tutti
  // usano la stessa istanza della libreria.
  const THREE = await import(THREE_URL + "+esm");
  const { OrbitControls } = await import(THREE_URL + "examples/jsm/controls/OrbitControls.js/+esm");
  const { GLTFLoader } = await import(THREE_URL + "examples/jsm/loaders/GLTFLoader.js/+esm");
  const { RoomEnvironment } = await import(THREE_URL + "examples/jsm/environments/RoomEnvironment.js/+esm");
  return { THREE, OrbitControls, GLTFLoader, RoomEnvironment };
}

/* ---------------------------------------------------------------------------
 * Moduli semplificati (unità: mm; x a destra, y in alto, z verso chi guarda,
 * con x/z = coordinate KiCad rispetto all'angolo della scheda).
 * ------------------------------------------------------------------------- */
function buildModules(THREE, data) {
  const group = new THREE.Group();
  group.name = "kl-modules";
  const mat = (color, extra = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.6, metalness: 0.05, ...extra });
  const M = {
    pcb: mat(COLORS.pcbModule),
    purple: mat(COLORS.pcbPurple),
    chip: mat(COLORS.chip, { roughness: 0.4 }),
    metal: mat(COLORS.metal, { metalness: 0.9, roughness: 0.3 }),
    header: mat(COLORS.header, { roughness: 0.8 }),
    gold: mat(COLORS.gold, { metalness: 0.9, roughness: 0.25 }),
    trimmer: mat(COLORS.trimmer),
    radio: mat(COLORS.radio),
  };
  const top = data.board[2];

  function box(w, h, d, material, x, y, z, parent, rotY = 0) {
    const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), material);
    m.position.set(x, y + h / 2, z);
    m.rotation.y = rotY;
    parent.add(m);
    return m;
  }

  // Asse lungo e centro di una fila di piazzole
  function padsInfo(pads) {
    const pts = Object.values(pads);
    const xs = pts.map((p) => p[0]), zs = pts.map((p) => p[1]);
    const minX = Math.min(...xs), maxX = Math.max(...xs), minZ = Math.min(...zs), maxZ = Math.max(...zs);
    return { minX, maxX, minZ, maxZ, cx: (minX + maxX) / 2, cz: (minZ + maxZ) / 2, alongX: maxX - minX >= maxZ - minZ };
  }

  function socketRows(info, rowsAcross, height, parent) {
    // Strip femmina sotto i moduli: una per ogni fila di piazzole.
    const len = (info.alongX ? info.maxX - info.minX : info.maxZ - info.minZ) + 2.54;
    const rows = rowsAcross.length ? rowsAcross : [info.alongX ? info.cz : info.cx];
    for (const r of rows) {
      if (info.alongX) box(len, height, 2.54, M.header, info.cx, top, r, parent);
      else box(2.54, height, len, M.header, r, top, info.cz, parent);
    }
  }

  function rowsOf(pads, alongX) {
    const key = (p) => Math.round((alongX ? p[1] : p[0]) * 2) / 2;
    return [...new Set(Object.values(pads).map(key))];
  }

  const comps = data.components;
  for (const [ref, c] of Object.entries(comps)) {
    if (!c.module) continue;
    const g = new THREE.Group();
    g.name = ref;
    g.userData.ref = ref;
    const info = padsInfo(c.pads);
    const rows = rowsOf(c.pads, info.alongX);

    if (ref === "A2") {
      // Arduino Nano su strip femmina (8,5 mm)
      const sock = 8.5;
      socketRows(info, rows, sock, g);
      const long = 43.2, short = 18.0, y = top + sock;
      const w = info.alongX ? long : short, d = info.alongX ? short : long;
      box(w, 1.6, d, M.pcb, info.cx, y, info.cz, g);
      box(7, 1.0, 7, M.chip, info.cx, y + 1.6, info.cz, g, Math.PI / 4);
      // Mini-USB dal lato del pin 16 (D13)
      const p16 = c.pads["16"], p1 = c.pads["1"];
      const sx = Math.sign(p16[0] - p1[0]), sz = Math.sign(p16[1] - p1[1]);
      const ux = info.alongX ? info.cx + sx * (long / 2 - 3) : info.cx;
      const uz = info.alongX ? info.cz : info.cz + sz * (long / 2 - 3);
      box(info.alongX ? 9 : 7.6, 4, info.alongX ? 7.6 : 9, M.metal, ux, y + 1.6, uz, g);
      for (let i = -1; i <= 1; i++) box(1.6, 0.8, 1.6, M.chip, info.cx + (info.alongX ? i * 4 : 5), y + 1.6, info.cz + (info.alongX ? 5 : i * 4), g);
    } else if (ref === "U5") {
      // TCA9548A su strip femmina
      const sock = 8.5, y = top + sock;
      socketRows(info, rows, sock, g);
      const [x0, z0, x1, z1] = c.box;
      box(x1 - x0, 1.6, z1 - z0, M.purple, (x0 + x1) / 2, y, (z0 + z1) / 2, g);
      box(4.5, 1.0, 7.8, M.chip, (x0 + x1) / 2, y + 1.6, (z0 + z1) / 2, g);
    } else if (ref === "BT1") {
      // HC-05 parallelo alla scheda: i pin del modulo sono dritti, perpendicolari
      // alla sua schedina, e scendono nella strip 1x6 (già nel modello KiCad).
      // La fila di pin sta su un bordo corto; il modulo si allunga verso l'interno
      // della scheda (dalla v0.3.0 sopra l'MT3608, che resta più basso).
      const sock = 8.5, y = top + sock;
      const pins = Object.values(c.pads);
      const all = Object.values(comps).map((o) => o.box);
      const bcx = (Math.min(...all.map((b) => b[0])) + Math.max(...all.map((b) => b[2]))) / 2;
      const bcz = (Math.min(...all.map((b) => b[1])) + Math.max(...all.map((b) => b[3]))) / 2;
      // Direzione verso il centro della scheda, perpendicolare alla fila di pin.
      const dir = info.alongX ? Math.sign(bcz - info.cz) || 1 : Math.sign(bcx - info.cx) || 1;
      const L = 37, W = 15.2, row = info.alongX ? info.cz : info.cx;
      const mid = (offset) => row + dir * offset;           // coordinata lungo il modulo
      const at = (offset, w, d, h, mat, yy) => info.alongX
        ? box(d, h, w, mat, info.cx, yy, mid(offset), g)
        : box(w, h, d, mat, mid(offset), yy, info.cz, g);
      // Pettine maschio dritto: plastica nera sotto la schedina, pin che
      // escono sopra la schedina con la saldatura.
      at(0, 2.5, W - 1.2, 2.5, M.header, y);
      for (const p of pins) box(0.64, 1.0, 0.64, M.gold, p[0], y + 2.5 + 1.6, p[1], g);
      // Scheda base (blu): la fila di pin è a 1,3 mm dal bordo
      at(L / 2 - 1.3, L, W, 1.6, M.pcb, y + 2.5);
      const yt = y + 2.5 + 1.6;
      // Modulo radio sulla parte lontana dai pin, con il chip sopra
      at(23, 24, 13, 0.9, M.radio, yt);
      at(L - 17, 7, 7, 1.0, M.chip, yt + 0.9);
      at(L - 6, 3, 2.5, 0.8, M.metal, yt + 0.9);              // quarzo
      // Pulsante e regolatore vicino ai pin, come sul modulo reale
      at(3.5, 3.5, 3.5, 1.4, M.metal, yt);
      at(7.5, 3, 4, 1.2, M.chip, yt);
    } else if (ref === "PWM1" || ref === "PWM2") {
      // Moduli saldati con spezzoni di reoforo, 2 mm sopra la scheda
      const [x0, z0, x1, z1] = c.box;
      const y = top + 2, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0;
      box(w - 1, 1.6, d - 1, M.pcb, cx, y, cz, g);
      for (const p of Object.values(c.pads)) box(1.2, 2, 1.2, M.gold, p[0], top, p[1], g);
      if (ref === "PWM1") {
        // USB-C dal lato degli ingressi (pad 1-2: IN+ / IN-)
        const pin = c.pads["1"], pinB = c.pads["2"];
        const ex = (pin[0] + pinB[0]) / 2 < cx ? x0 + 3 : x1 - 3;
        box(7.4, 3.2, 9, M.metal, ex, y + 1.6, cz, g);
        box(5, 1.2, 4, M.chip, cx, y + 1.6, cz, g);
      } else {
        box(5.5, 3.2, 5.5, M.chip, cx - w * 0.15, y + 1.6, cz, g);            // induttore
        box(6.5, 4.5, 4.5, M.trimmer, cx + w * 0.25, y + 1.6, cz - d * 0.2, g); // trimmer
        const screw = new THREE.Mesh(new THREE.CylinderGeometry(1, 1, 0.6, 16), M.gold);
        screw.position.set(cx + w * 0.25 - 2, y + 1.6 + 4.8, cz - d * 0.2);
        g.add(screw);
        box(2.5, 1, 3, M.chip, cx + w * 0.05, y + 1.6, cz + d * 0.2, g);
      }
    }
    group.add(g);
  }
  return group;
}

/* ------------------------------------------------------------------------- */

async function mount(container) {
  const t = i18n();
  container.innerHTML = "";
  const view = el("div", "kl-pcb3d__view", container);
  const bar = el("div", "kl-pcb3d__bar", container);
  const tip = el("div", "kl-pcb3d__tip", container);
  const status = el("div", "kl-pcb3d__status", view, t.loading || "…");
  tip.hidden = true;

  const { THREE, OrbitControls, GLTFLoader, RoomEnvironment } = await loadThree();
  const data = await (await fetch(container.dataset.components)).json();

  const renderer = new THREE.WebGLRenderer({ antialias: true });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  view.appendChild(renderer.domElement);

  const scene = new THREE.Scene();
  scene.background = new THREE.Color(0x111111);
  const pmrem = new THREE.PMREMGenerator(renderer);
  scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
  const sun = new THREE.DirectionalLight(0xffffff, 1.6);
  sun.position.set(40, 120, 60);
  scene.add(sun, new THREE.HemisphereLight(0xffffff, 0x222222, 0.6));

  const [bw, bh] = data.board;
  const center = new THREE.Vector3(bw / 2, 0, bh / 2);
  const camera = new THREE.PerspectiveCamera(35, 1, 1, 5000);
  const controls = new OrbitControls(camera, renderer.domElement);
  controls.enableDamping = true;
  controls.target.copy(center);
  controls.minDistance = 20;
  controls.maxDistance = 600;

  const views = {
    iso: () => camera.position.set(center.x - 40, 85, center.z + 105),
    top: () => camera.position.set(center.x, 150, center.z + 0.01),
    front: () => camera.position.set(center.x, 30, center.z + 135),
  };
  function setView(name) { views[name](); controls.target.copy(center); controls.update(); }
  setView("iso");

  // Modello KiCad (metri -> mm)
  const gltf = await new GLTFLoader().loadAsync(container.dataset.model);
  const kicad = gltf.scene;
  kicad.scale.setScalar(1000);
  // Il solder mask di KiCad è semitrasparente: con la trasparenza la scheda
  // risulta slavata, quindi lo rendiamo opaco nel verde classico.
  kicad.traverse((o) => {
    const m = o.material;
    if (o.isMesh && m.transparent && m.color.g > m.color.r) {
      m.transparent = false;
      m.opacity = 1;
      m.depthWrite = true;
      m.color.setRGB(0.02, 0.12, 0.05);
      m.roughness = 0.45;
    }
  });
  scene.add(kicad);
  const modules = buildModules(THREE, data);
  scene.add(modules);
  status.remove();

  // Componenti selezionabili: nodi con il nome di un riferimento
  const refs = new Set(Object.keys(data.components));
  const pickable = [];
  kicad.traverse((o) => { if (o.isMesh) pickable.push(o); });
  modules.traverse((o) => { if (o.isMesh) pickable.push(o); });
  const refOf = (o) => { while (o) { if (refs.has(o.name)) return o.name; o = o.parent; } return null; };
  const kicadParts = [];
  kicad.traverse((o) => { if (refs.has(o.name)) kicadParts.push(o); });

  // Evidenziazione
  let highlighted = null;
  const saved = new Map();
  function highlight(ref) {
    if (highlighted === ref) return;
    for (const [m, e] of saved) { m.material.emissive?.setHex(e); }
    saved.clear();
    highlighted = ref;
    if (!ref) return;
    const roots = [kicad.getObjectByName(ref), modules.getObjectByName(ref)].filter(Boolean);
    roots.forEach((root) => root.traverse((m) => {
      if (m.isMesh && m.material.emissive) {
        if (!m.userData.klOwnMaterial) { m.material = m.material.clone(); m.userData.klOwnMaterial = true; }
        saved.set(m, m.material.emissive.getHex());
        m.material.emissive.setHex(0x803500);
      }
    }));
  }

  const ray = new THREE.Raycaster();
  const ndc = new THREE.Vector2();
  function pick(ev) {
    const r = renderer.domElement.getBoundingClientRect();
    ndc.set(((ev.clientX - r.left) / r.width) * 2 - 1, -((ev.clientY - r.top) / r.height) * 2 + 1);
    ray.setFromCamera(ndc, camera);
    const hit = ray.intersectObjects(pickable.filter((m) => m.visible && isVisible(m)), false)[0];
    return hit ? refOf(hit.object) : null;
  }
  function isVisible(o) { while (o) { if (!o.visible) return false; o = o.parent; } return true; }

  renderer.domElement.addEventListener("pointermove", (ev) => {
    const ref = pick(ev);
    highlight(ref);
    if (ref) {
      const c = data.components[ref];
      tip.hidden = false;
      tip.textContent = `${ref} · ${c.value}`;
      const r = container.getBoundingClientRect();
      tip.style.left = ev.clientX - r.left + 14 + "px";
      tip.style.top = ev.clientY - r.top + 14 + "px";
    } else tip.hidden = true;
  });
  renderer.domElement.addEventListener("pointerleave", () => { highlight(null); tip.hidden = true; });

  // Barra dei comandi
  function btn(label, onClick, toggle) {
    const b = el("button", "kl-pcb3d__btn", bar, label);
    b.type = "button";
    if (toggle) b.setAttribute("aria-pressed", "true");
    b.addEventListener("click", () => {
      if (toggle) b.setAttribute("aria-pressed", String(b.getAttribute("aria-pressed") !== "true"));
      onClick(b);
    });
    return b;
  }
  btn(t.iso || "3D", () => setView("iso"));
  btn(t.top || "Top", () => setView("top"));
  btn(t.front || "Front", () => setView("front"));
  el("span", "kl-pcb3d__sep", bar);
  btn(t.components || "Components", (b) => {
    const on = b.getAttribute("aria-pressed") === "true";
    kicadParts.forEach((o) => (o.visible = on));
  }, true);
  btn(t.modules || "Modules", (b) => { modules.visible = b.getAttribute("aria-pressed") === "true"; }, true);
  el("span", "kl-pcb3d__sep", bar);
  btn(t.fullscreen || "⛶", () => {
    if (document.fullscreenElement) document.exitFullscreen();
    else container.requestFullscreen?.();
  });
  if (t.hint) el("span", "kl-pcb3d__hint", bar, t.hint);

  function resize() {
    const w = view.clientWidth, h = view.clientHeight;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
  }
  new ResizeObserver(resize).observe(view);
  resize();

  let running = true;
  const io = new IntersectionObserver(([e]) => { running = e.isIntersecting; if (running) loop(); });
  io.observe(container);
  function loop() {
    if (!running) return;
    requestAnimationFrame(loop);
    controls.update();
    renderer.render(scene, camera);
  }
  loop();
}

function init() {
  const t = i18n();
  // .kl-enc3d usa gli stessi stili ma è gestito da enclosure3d.js
  document.querySelectorAll(".kl-pcb3d:not(.kl-enc3d):not([data-ready])").forEach((c) => {
    c.dataset.ready = "1";
    // Il modello pesa alcuni MB: si carica solo su richiesta.
    const start = el("button", "kl-pcb3d__start", c);
    start.type = "button";
    el("span", "kl-pcb3d__start-icon", start, "◆");
    el("span", "", start, t.load || "3D");
    start.addEventListener("click", () => mount(c).catch((err) => {
      c.textContent = (t.error || "Error") + ": " + err.message;
      console.error(err);
    }));
  });
}

if (window.document$?.subscribe) window.document$.subscribe(init);
else init();
