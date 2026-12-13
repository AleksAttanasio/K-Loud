/*
 * K-Loud: visualizzatore 3D interattivo della scocca stampata.
 *
 * Carica images/scocca/k-loud-scocca.glb (generato da hardware/enclosure/export_web.py).
 * Il file ha due nodi: "top" (guscio con encoder, display, pulsante, manopole) e "bot"
 * (base, PCB, moduli, batteria). Unità: mm, Y verso l'alto, il fronte della scocca
 * guarda verso +Z e il lato destro (USB-C e pulsante) verso +X.
 *
 * Markup nella pagina:
 *   <div class="kl-pcb3d kl-enc3d" data-model="…/k-loud-scocca.glb"></div>
 * Stili: quelli del visualizzatore della PCB (.kl-pcb3d*). Etichette: mkdocs.yml,
 * extra.i18n.enc3d.
 */
// IIFE: pcb3d.js, caricato nella stessa pagina, dichiara le stesse costanti globali.
(() => {
const THREE_URL = "https://cdn.jsdelivr.net/npm/three@0.170.0/";
const LIFT = 60; // mm di sollevamento del guscio nella vista esplosa

function i18n() {
  const node = document.getElementById("kl-i18n");
  return node ? JSON.parse(node.textContent).enc3d || {} : {};
}

function el(tag, cls, parent, text) {
  const e = document.createElement(tag);
  if (cls) e.className = cls;
  if (text) e.textContent = text;
  if (parent) parent.appendChild(e);
  return e;
}

async function loadThree() {
  const THREE = await import(THREE_URL + "+esm");
  const { OrbitControls } = await import(THREE_URL + "examples/jsm/controls/OrbitControls.js/+esm");
  const { GLTFLoader } = await import(THREE_URL + "examples/jsm/loaders/GLTFLoader.js/+esm");
  const { DRACOLoader } = await import(THREE_URL + "examples/jsm/loaders/DRACOLoader.js/+esm");
  const { RoomEnvironment } = await import(THREE_URL + "examples/jsm/environments/RoomEnvironment.js/+esm");
  return { THREE, OrbitControls, GLTFLoader, DRACOLoader, RoomEnvironment };
}

const isPrinted = (name) => name === "Guscio" || name === "Base";
const isKeepout = (name) => /fili|ingombro/i.test(name);

/* Nome leggibile di un pezzo: "KY040_3_fili" -> etichetta di "KY040_fili" + " 3". */
function partLabel(name, parts) {
  if (parts[name]) return parts[name];
  const m = name.match(/^(.*?)_(\d)(_.*)?$/);
  const key = m ? m[1] + (m[3] || "") : name;
  const label = parts[key] || key.replace(/_/g, " ");
  return m ? `${label} ${m[2]}` : label;
}

async function mount(container) {
  const t = i18n();
  container.innerHTML = "";
  const view = el("div", "kl-pcb3d__view", container);
  const bar = el("div", "kl-pcb3d__bar", container);
  const tip = el("div", "kl-pcb3d__tip", container);
  const status = el("div", "kl-pcb3d__status", view, t.loading || "…");
  tip.hidden = true;

  const { THREE, OrbitControls, GLTFLoader, DRACOLoader, RoomEnvironment } = await loadThree();

  const renderer = new THREE.WebGLRenderer({ antialias: true });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  view.appendChild(renderer.domElement);

  const scene = new THREE.Scene();
  scene.background = new THREE.Color(0x111111);
  const pmrem = new THREE.PMREMGenerator(renderer);
  scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
  const sun = new THREE.DirectionalLight(0xffffff, 1.4);
  sun.position.set(150, 260, 200);
  scene.add(sun, new THREE.HemisphereLight(0xffffff, 0x333333, 0.9));

  const draco = new DRACOLoader().setDecoderPath(THREE_URL + "examples/jsm/libs/draco/gltf/");
  const gltf = await new GLTFLoader().setDRACOLoader(draco).loadAsync(container.dataset.model);
  const model = gltf.scene;
  scene.add(model);
  const top = model.getObjectByName("top");
  const meshes = [];
  model.traverse((o) => { if (o.isMesh) meshes.push(o); });

  // Gli ingombri sono volumi trasparenti: non devono nascondere ciò che sta dietro.
  const shell = model.getObjectByName("Guscio");
  meshes.forEach((m) => {
    if (isKeepout(m.name)) {
      m.material.transparent = true;
      m.material.depthWrite = false;
      m.renderOrder = 2;
      m.visible = false;
    }
  });
  status.remove();

  const box = new THREE.Box3().setFromObject(model);
  const size = box.getSize(new THREE.Vector3());
  const center = box.getCenter(new THREE.Vector3());
  const r = size.length() / 2;

  const camera = new THREE.PerspectiveCamera(35, 1, 1, 5000);
  const controls = new OrbitControls(camera, renderer.domElement);
  controls.enableDamping = true;
  controls.minDistance = 40;
  controls.maxDistance = 900;

  // Altezza del guscio (0 = chiuso, LIFT = esploso), animata.
  let lift = 0, liftTarget = 0;
  const target = () => center.clone().add(new THREE.Vector3(0, lift / 2, 0));
  const views = {
    iso: [1.1, 1.2, 2.1],
    top: [0, 3.2, 0.001],
    right: [2.1, 0.3, 0.2],
    bottom: [0.25, -2.6, 0.9],
  };
  function setView(name) {
    const [x, y, z] = views[name];
    const c = target();
    camera.position.set(c.x + x * r, c.y + y * r, c.z + z * r);
    controls.target.copy(c);
    controls.update();
  }
  setView("iso");

  // Evidenziazione e tooltip
  let highlighted = null;
  function highlight(mesh) {
    if (highlighted === mesh) return;
    if (highlighted) highlighted.material.emissive?.copy(highlighted.userData.klEmissive);
    highlighted = mesh;
    if (!mesh || !mesh.material.emissive) return;
    if (!mesh.userData.klOwn) { mesh.material = mesh.material.clone(); mesh.userData.klOwn = true; }
    mesh.userData.klEmissive = mesh.material.emissive.clone();
    mesh.material.emissive.setHex(0x803500);
  }
  const ray = new THREE.Raycaster();
  const ndc = new THREE.Vector2();
  const visibleDeep = (o) => { while (o) { if (!o.visible) return false; o = o.parent; } return true; };
  function pick(ev) {
    const rect = renderer.domElement.getBoundingClientRect();
    ndc.set(((ev.clientX - rect.left) / rect.width) * 2 - 1, -((ev.clientY - rect.top) / rect.height) * 2 + 1);
    ray.setFromCamera(ndc, camera);
    const pickable = meshes.filter((m) => visibleDeep(m) && !(m === shell && shellGhost));
    return ray.intersectObjects(pickable, false)[0]?.object || null;
  }
  renderer.domElement.addEventListener("pointermove", (ev) => {
    if (ev.buttons) return;
    const mesh = pick(ev);
    highlight(mesh);
    if (mesh) {
      tip.hidden = false;
      tip.textContent = partLabel(mesh.name, t.parts || {});
      const rect = container.getBoundingClientRect();
      tip.style.left = ev.clientX - rect.left + 14 + "px";
      tip.style.top = ev.clientY - rect.top + 14 + "px";
    } else tip.hidden = true;
  });
  renderer.domElement.addEventListener("pointerleave", () => { highlight(null); tip.hidden = true; });

  // Barra dei comandi
  function btn(label, onClick, pressed) {
    const b = el("button", "kl-pcb3d__btn", bar, label);
    b.type = "button";
    if (pressed !== undefined) b.setAttribute("aria-pressed", String(pressed));
    b.addEventListener("click", () => {
      if (pressed !== undefined) b.setAttribute("aria-pressed", String(b.getAttribute("aria-pressed") !== "true"));
      onClick(b.getAttribute("aria-pressed") === "true");
    });
    return b;
  }
  btn(t.iso || "3D", () => setView("iso"));
  btn(t.top || "Top", () => setView("top"));
  btn(t.right || "Right side", () => setView("right"));
  btn(t.bottom || "Bottom", () => setView("bottom"));
  el("span", "kl-pcb3d__sep", bar);
  btn(t.exploded || "Exploded", (on) => { liftTarget = on ? LIFT : 0; }, false);
  let shellGhost = false;
  btn(t.ghost || "See-through shell", (on) => {
    shellGhost = on;
    shell.material.transparent = on;
    shell.material.opacity = on ? 0.18 : 1;
    shell.material.depthWrite = !on;
    shell.material.needsUpdate = true;
  }, false);
  btn(t.components || "Components", (on) => {
    meshes.forEach((m) => { if (!isPrinted(m.name) && !isKeepout(m.name)) m.visible = on; });
  }, true);
  btn(t.keepouts || "Cables", (on) => {
    meshes.forEach((m) => { if (isKeepout(m.name)) m.visible = on; });
  }, false);
  el("span", "kl-pcb3d__sep", bar);
  btn(t.fullscreen || "⛶", () => {
    if (document.fullscreenElement) document.exitFullscreen();
    else container.requestFullscreen?.();
  });

  function resize() {
    const w = view.clientWidth, h = view.clientHeight;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
  }
  new ResizeObserver(resize).observe(view);
  resize();

  let running = true;
  new IntersectionObserver(([e]) => { running = e.isIntersecting; if (running) loop(); }).observe(container);
  function loop() {
    if (!running) return;
    requestAnimationFrame(loop);
    if (Math.abs(liftTarget - lift) > 0.05) {
      const step = (liftTarget - lift) * 0.15;
      lift += step;
      top.position.y = lift;
      // la camera segue il centro della scocca
      camera.position.y += step / 2;
      controls.target.y += step / 2;
    }
    controls.update();
    renderer.render(scene, camera);
  }
  loop();
}

function init() {
  const t = i18n();
  document.querySelectorAll(".kl-enc3d:not([data-ready])").forEach((c) => {
    c.dataset.ready = "1";
    // Il modello è leggero (< 1 MB): si carica da solo quando il riquadro si avvicina.
    const placeholder = el("div", "kl-pcb3d__view", c);
    el("div", "kl-pcb3d__status", placeholder, t.loading || "…");
    const io = new IntersectionObserver(([e]) => {
      if (!e.isIntersecting) return;
      io.disconnect();
      mount(c).catch((err) => {
        c.textContent = (t.error || "Error") + ": " + err.message;
        console.error(err);
      });
    }, { rootMargin: "300px" });
    io.observe(c);
  });
}

if (window.document$?.subscribe) window.document$.subscribe(init);
else init();
})();
