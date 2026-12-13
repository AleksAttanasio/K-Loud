/*
 * K-Loud: visualizzatore delle immagini della documentazione.
 *
 * Click su un'immagine -> vista a schermo intero con zoom continuo (rotella, pinch,
 * doppio click, tasti + / - / 0), trascinamento e galleria (frecce).
 * Lo zoom cambia le dimensioni reali dell'immagine invece di usare una trasformazione
 * CSS: gli SVG vengono ridisegnati a ogni livello e restano nitidi.
 * Nessun testo nel codice: etichette e didascalie vengono dalla pagina (alt, aria-label).
 */
(() => {
  "use strict";

  const MAX_PIXELS = 16384;   // lato massimo dell'immagine ingrandita
  const STEP = 1.25;          // fattore per scatto di rotella / pulsante
  const SELECTOR = ".md-content .md-typeset img";
  const SKIP = "[data-no-zoom], .twemoji, .emojione, .gemoji, .md-logo img";

  let overlay, stage, img, caption, counter, items = [], index = 0;
  let scale = 1, minScale = 0.1, fitScale = 1, x = 0, y = 0, natW = 1, natH = 1;
  const pointers = new Map();
  let pinchDist = 0, dragStart = null;

  function el(tag, cls, parent) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (parent) parent.appendChild(e);
    return e;
  }

  function button(cls, icon, labelKey, onClick) {
    const b = el("button", "kl-zoom__btn " + cls, toolbar);
    b.type = "button";
    b.innerHTML = icon;
    b.dataset.labelKey = labelKey;
    b.addEventListener("click", (e) => { e.stopPropagation(); onClick(); });
    return b;
  }

  const ICONS = {
    plus: '<svg viewBox="0 0 24 24"><path d="M12 5v14M5 12h14"/></svg>',
    minus: '<svg viewBox="0 0 24 24"><path d="M5 12h14"/></svg>',
    fit: '<svg viewBox="0 0 24 24"><path d="M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5"/></svg>',
    one: '<svg viewBox="0 0 24 24"><path d="M9 7l3-2v14"/></svg>',
    close: '<svg viewBox="0 0 24 24"><path d="M6 6l12 12M18 6L6 18"/></svg>',
    prev: '<svg viewBox="0 0 24 24"><path d="M15 5l-7 7 7 7"/></svg>',
    next: '<svg viewBox="0 0 24 24"><path d="M9 5l7 7-7 7"/></svg>',
  };

  let toolbar, prevBtn, nextBtn, levelEl;

  function build() {
    overlay = el("div", "kl-zoom", document.body);
    overlay.setAttribute("role", "dialog");
    overlay.setAttribute("aria-modal", "true");
    overlay.hidden = true;
    stage = el("div", "kl-zoom__stage", overlay);
    img = el("img", "kl-zoom__img", stage);
    img.draggable = false;
    toolbar = el("div", "kl-zoom__toolbar", overlay);
    button("", ICONS.minus, "out", () => zoomAt(1 / STEP));
    levelEl = el("span", "kl-zoom__level", toolbar);
    button("", ICONS.plus, "in", () => zoomAt(STEP));
    button("", ICONS.fit, "fit", fit);
    button("", ICONS.one, "actual", () => setScale(1));
    button("kl-zoom__close", ICONS.close, "close", close);
    prevBtn = el("button", "kl-zoom__nav kl-zoom__nav--prev", overlay);
    prevBtn.innerHTML = ICONS.prev;
    prevBtn.addEventListener("click", (e) => { e.stopPropagation(); show(index - 1); });
    nextBtn = el("button", "kl-zoom__nav kl-zoom__nav--next", overlay);
    nextBtn.innerHTML = ICONS.next;
    nextBtn.addEventListener("click", (e) => { e.stopPropagation(); show(index + 1); });
    const foot = el("div", "kl-zoom__foot", overlay);
    caption = el("div", "kl-zoom__caption", foot);
    counter = el("div", "kl-zoom__counter", foot);

    stage.addEventListener("wheel", onWheel, { passive: false });
    stage.addEventListener("pointerdown", onDown);
    stage.addEventListener("pointermove", onMove);
    stage.addEventListener("pointerup", onUp);
    stage.addEventListener("pointercancel", onUp);
    stage.addEventListener("dblclick", (e) => {
      const r = stage.getBoundingClientRect();
      zoomAt(scale < fitScale * 1.5 ? 2.5 : fitScale / scale, e.clientX - r.left, e.clientY - r.top);
    });
    document.addEventListener("keydown", onKey);
    window.addEventListener("resize", () => { if (!overlay.hidden) { computeFit(); clamp(); apply(); } });
  }

  function computeFit() {
    const w = stage.clientWidth, h = stage.clientHeight;
    fitScale = Math.min(w / natW, h / natH) * 0.94;
    minScale = fitScale * 0.5;
  }

  function maxScale() {
    return Math.max(fitScale * 2, MAX_PIXELS / Math.max(natW, natH));
  }

  function apply() {
    img.style.width = natW * scale + "px";
    img.style.height = natH * scale + "px";
    img.style.transform = `translate(${x}px, ${y}px)`;
    levelEl.textContent = Math.round(scale * 100) + "%";
  }

  function clamp() {
    const w = stage.clientWidth, h = stage.clientHeight;
    const iw = natW * scale, ih = natH * scale;
    x = iw <= w ? (w - iw) / 2 : Math.min(0, Math.max(w - iw, x));
    y = ih <= h ? (h - ih) / 2 : Math.min(0, Math.max(h - ih, y));
  }

  function setScale(s, cx, cy) {
    const w = stage.clientWidth, h = stage.clientHeight;
    cx = cx ?? w / 2; cy = cy ?? h / 2;
    const ns = Math.min(maxScale(), Math.max(minScale, s));
    x = cx - ((cx - x) * ns) / scale;
    y = cy - ((cy - y) * ns) / scale;
    scale = ns;
    clamp();
    apply();
  }

  function zoomAt(f, cx, cy) { setScale(scale * f, cx, cy); }

  function fit() { computeFit(); scale = fitScale; clamp(); apply(); }

  function onWheel(e) {
    e.preventDefault();
    const r = stage.getBoundingClientRect();
    const f = Math.pow(STEP, -Math.sign(e.deltaY) * Math.min(3, Math.abs(e.deltaY) / 100 || 1));
    zoomAt(f, e.clientX - r.left, e.clientY - r.top);
  }

  function onDown(e) {
    stage.setPointerCapture(e.pointerId);
    pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
    if (pointers.size === 1) dragStart = { px: e.clientX, py: e.clientY, x, y, moved: false };
    if (pointers.size === 2) {
      const [a, b] = [...pointers.values()];
      pinchDist = Math.hypot(a.x - b.x, a.y - b.y);
    }
    stage.classList.add("is-dragging");
  }

  function onMove(e) {
    if (!pointers.has(e.pointerId)) return;
    pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
    if (pointers.size === 2) {
      const [a, b] = [...pointers.values()];
      const d = Math.hypot(a.x - b.x, a.y - b.y);
      const r = stage.getBoundingClientRect();
      if (pinchDist) zoomAt(d / pinchDist, (a.x + b.x) / 2 - r.left, (a.y + b.y) / 2 - r.top);
      pinchDist = d;
      return;
    }
    if (dragStart) {
      const dx = e.clientX - dragStart.px, dy = e.clientY - dragStart.py;
      if (Math.abs(dx) + Math.abs(dy) > 3) dragStart.moved = true;
      x = dragStart.x + dx; y = dragStart.y + dy;
      clamp(); apply();
    }
  }

  function onUp(e) {
    pointers.delete(e.pointerId);
    if (pointers.size < 2) pinchDist = 0;
    if (pointers.size === 0) {
      // Click sullo sfondo (non sull'immagine, senza trascinare) chiude.
      if (dragStart && !dragStart.moved && e.target === stage) close();
      dragStart = null;
      stage.classList.remove("is-dragging");
    } else if (pointers.size === 1) {
      const p = [...pointers.values()][0];
      dragStart = { px: p.x, py: p.y, x, y, moved: true };
    }
  }

  function onKey(e) {
    if (overlay.hidden) return;
    const k = e.key;
    if (k === "Escape") close();
    else if (k === "+" || k === "=") zoomAt(STEP);
    else if (k === "-" || k === "_") zoomAt(1 / STEP);
    else if (k === "0") fit();
    else if (k === "1") setScale(1);
    else if (k === "ArrowLeft") show(index - 1);
    else if (k === "ArrowRight") show(index + 1);
    else return;
    e.preventDefault();
  }

  function sizeOf(source) {
    // Dimensioni "naturali": per gli SVG senza width/height usa quelle mostrate.
    const w = source.naturalWidth || source.width || 1200;
    const h = source.naturalHeight || source.height || 800;
    return [w, h];
  }

  function show(i) {
    if (!items.length) return;
    index = (i + items.length) % items.length;
    const source = items[index];
    caption.textContent = source.alt || "";
    counter.textContent = items.length > 1 ? `${index + 1} / ${items.length}` : "";
    prevBtn.hidden = nextBtn.hidden = items.length < 2;
    img.alt = source.alt || "";
    img.style.visibility = "hidden";
    const done = () => {
      [natW, natH] = sizeOf(img);
      if (natW < 1 || natH < 1) [natW, natH] = sizeOf(source);
      img.style.visibility = "";
      fit();
    };
    img.onload = done;
    img.src = source.currentSrc || source.src;
    if (img.complete && img.naturalWidth) done();
  }

  function open(source) {
    const group = source.dataset.gallery;
    const all = [...document.querySelectorAll(SELECTOR)].filter((i) => !i.closest(SKIP) && !i.matches(SKIP));
    items = group ? all.filter((i) => i.dataset.gallery === group) : all;
    overlay.hidden = false;
    document.documentElement.classList.add("kl-zoom-open");
    show(items.indexOf(source));
  }

  function close() {
    overlay.hidden = true;
    document.documentElement.classList.remove("kl-zoom-open");
    img.removeAttribute("src");
  }

  function applyLabels() {
    // Etichette dei pulsanti da mkdocs.yml (extra.i18n), così restano traducibili.
    const node = document.getElementById("kl-i18n");
    const labels = node ? JSON.parse(node.textContent).zoom || {} : {};
    overlay.querySelectorAll("[data-label-key]").forEach((b) => {
      const t = labels[b.dataset.labelKey];
      if (t) { b.title = t; b.setAttribute("aria-label", t); }
    });
    if (labels.prev) prevBtn.setAttribute("aria-label", labels.prev);
    if (labels.next) nextBtn.setAttribute("aria-label", labels.next);
  }

  function attach() {
    document.querySelectorAll(SELECTOR).forEach((i) => {
      if (i.dataset.klZoom || i.matches(SKIP) || i.closest(SKIP)) return;
      i.dataset.klZoom = "1";
      i.classList.add("kl-zoomable");
      i.tabIndex = 0;
      i.addEventListener("click", () => open(i));
      i.addEventListener("keydown", (e) => { if (e.key === "Enter") open(i); });
    });
  }

  function init() {
    if (!overlay) { build(); applyLabels(); }
    attach();
  }

  if (window.document$ && typeof window.document$.subscribe === "function") {
    window.document$.subscribe(init);
  } else if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
