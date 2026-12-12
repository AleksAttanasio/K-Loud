/*
 * K-Loud: schemi interattivi della pagina "How it works" / "Come funziona il circuito".
 *
 * Nessun testo nel codice: etichette e stati stanno nella pagina, negli attributi
 * data-v-<stato> degli elementi data-out (es. data-v-on="conduce"), così si
 * traducono con il resto della documentazione.
 */
(() => {
  "use strict";

  const lang = () => document.documentElement.lang || "en";
  const fmt = (v, digits = 2) =>
    new Intl.NumberFormat(lang(), { minimumFractionDigits: digits, maximumFractionDigits: digits }).format(v);

  // Scrive un valore numerico o uno stato (testo da data-v-<stato>).
  function out(root, key, value, isState = false) {
    root.querySelectorAll(`[data-out="${key}"]`).forEach((el) => {
      if (isState) {
        const k = "v" + value.charAt(0).toUpperCase() + value.slice(1);
        el.textContent = el.dataset[k] ?? value;
        el.dataset.state = value;
      } else el.textContent = value;
    });
  }

  function logger(root) {
    const pre = root.querySelector('[data-out="log"]');
    const lines = [];
    return (line) => {
      lines.push(line);
      while (lines.length > 8) lines.shift();
      pre.textContent = lines.join("\n");
    };
  }

  /* ---------------------------------------------------------------- blocchi */
  function blocks(root) {
    const infos = root.querySelectorAll(".kl-blocks__info");
    const select = (k) => {
      root.querySelectorAll(".kl-blk").forEach((b) => b.classList.toggle("is-active", b.dataset.k === k));
      infos.forEach((i) => (i.hidden = i.dataset.k !== k));
    };
    root.querySelectorAll(".kl-blk").forEach((b) => {
      b.addEventListener("click", () => select(b.dataset.k));
      b.addEventListener("keydown", (e) => {
        if (e.key === "Enter" || e.key === " ") { e.preventDefault(); select(b.dataset.k); }
      });
    });
  }

  /* ----------------------------------------------------------- alimentazione */
  // Curva di scarica del firmware (firmware/K-Loud/power.cpp)
  const CURVE_MV = [3300, 3400, 3500, 3600, 3700, 3800, 3900, 4000, 4100, 4200];
  const CURVE_PCT = [0, 2, 6, 15, 30, 48, 64, 78, 90, 100];
  const BAT_CRITICAL_MV = 3400;

  function percent(mv) {
    if (mv <= CURVE_MV[0]) return 0;
    for (let i = 1; i < CURVE_MV.length; i++) {
      if (mv <= CURVE_MV[i]) {
        const t = (mv - CURVE_MV[i - 1]) / (CURVE_MV[i] - CURVE_MV[i - 1]);
        return Math.round(CURVE_PCT[i - 1] + t * (CURVE_PCT[i] - CURVE_PCT[i - 1]));
      }
    }
    return 100;
  }

  function power(root) {
    const $ = (k) => root.querySelector(`[data-in="${k}"]`);
    const update = () => {
      const usb = $("usb").checked, sw = $("sw").checked, vbat = parseFloat($("vbat").value);
      const mv = Math.round(vbat * 1000);
      const low = !usb && mv < BAT_CRITICAL_MV;
      const on = sw;
      const source = !on ? "none" : usb ? "usb" : "bat";
      const charge = usb ? (vbat >= 4.18 ? "full" : "charging") : on && !low ? "discharging" : "idle";

      root.querySelectorAll(".kl-path[data-path]").forEach((p) => {
        const k = p.dataset.path;
        const active =
          (k === "usb" && usb && on) ||
          (k === "chg" && usb && charge === "charging") ||
          (k === "bat" && !usb && on) ||
          ((k === "sys" || k === "boost") && on);
        p.classList.toggle("is-on", active);
      });
      const parts = { usb, chg: usb, bat: true, d1: usb, q1: !usb, sw: on, boost: on, load: on && !low };
      root.querySelectorAll(".kl-part[data-part]").forEach((p) => p.classList.toggle("is-on", !!parts[p.dataset.part]));

      out(root, "vbat", fmt(vbat) + " V");
      out(root, "source", source, true);
      out(root, "charge", charge, true);
      out(root, "q1", usb ? "off" : "on", true);
      out(root, "d1", usb ? "on" : "off", true);
      out(root, "rail", on ? fmt(5) + " V" : "0 V");
      out(root, "a6", on ? fmt(vbat / 2) + " V" : "—");
      out(root, "a7", on ? fmt(usb ? 2.5 : 0) + " V" : "—");
      const pct = percent(mv);
      out(root, "pct", pct + " %");
      out(root, "msg", on && !low ? `P:${mv}:${usb ? 1 : 0}:${pct}` : "—");
      out(root, "state", !on ? "off" : low ? "low" : "ok", true);
    };
    root.querySelectorAll("[data-in]").forEach((i) => i.addEventListener("input", update));
    update();
  }

  /* ----------------------------------------------------------------- encoder */
  // Sequenza (CLK, DT) di uno scatto, come la macchina a stati del firmware
  // (encoders.cpp): uno scatto "positivo" inizia con DT che scende.
  const CW = [[1, 1], [1, 0], [0, 0], [0, 1], [1, 1]];
  const CCW = [[1, 1], [0, 1], [0, 0], [1, 0], [1, 1]];
  const HISTORY = 10;   // scatti mostrati nel grafico
  const AGGREGATE_MS = 20;
  const LONG_MS = 600;

  function encoder(root) {
    const log = logger(root);
    const step = parseFloat(root.dataset.step || "2");
    const rot = root.querySelector(".kl-enc__rot");
    const knob = root.querySelector(".kl-enc__knob");
    const btn = root.querySelector(".kl-enc__btn");
    const pathA = root.querySelector(".kl-enc__a");
    const pathB = root.querySelector(".kl-enc__b");
    const volsBox = root.querySelector(".kl-enc__vols");
    const vols = [40, 80, 60, 25];
    let ch = 1, angle = 0, pending = 0, timer = 0;
    const history = [];

    const bars = vols.map((v, i) => {
      const row = document.createElement("div");
      row.className = "kl-enc__vol";
      row.innerHTML = `<span>CH${i + 1}</span><div class="kl-enc__bar"><i></i></div><b></b>`;
      volsBox.appendChild(row);
      return row;
    });
    const drawVols = () => bars.forEach((row, i) => {
      row.classList.toggle("is-active", i + 1 === ch);
      row.querySelector("i").style.width = vols[i] + "%";
      row.querySelector("b").textContent = vols[i] + " %";
    });

    function drawWave() {
      const seq = [];
      history.forEach((dir) => (dir > 0 ? CW : CCW).slice(0, 4).forEach((s) => seq.push(s)));
      while (seq.length < HISTORY * 4) seq.unshift([1, 1]);
      seq.push([1, 1]);
      const x0 = 44, w = (480 - x0 - 6) / (seq.length - 1);
      const trace = (idx, yHigh, yLow) => {
        let d = "";
        seq.forEach((s, i) => {
          const y = s[idx] ? yHigh : yLow, x = x0 + i * w;
          d += i === 0 ? `M${x},${y}` : ` H${x} V${y}`;
        });
        return d;
      };
      pathA.setAttribute("d", trace(0, 18, 48));
      pathB.setAttribute("d", trace(1, 78, 108));
    }

    function flush() {
      timer = 0;
      if (!pending) return;
      const d = pending;
      pending = 0;
      log(`DEV → E${ch}:${d}`);
      vols[ch - 1] = Math.max(0, Math.min(100, Math.round(vols[ch - 1] + d * step)));
      log(`PC  → V${ch}:${vols[ch - 1]}:0`);
      drawVols();
    }

    function turn(dir) {
      angle += dir * 18;
      rot.setAttribute("transform", `rotate(${angle} 100 100)`);
      history.push(dir);
      while (history.length > HISTORY) history.shift();
      drawWave();
      pending += dir;
      if (!timer) timer = setTimeout(flush, AGGREGATE_MS);
    }

    root.querySelectorAll("[data-turn]").forEach((b) =>
      b.addEventListener("click", () => turn(parseInt(b.dataset.turn, 10))));
    root.querySelectorAll("[data-ch]").forEach((b) =>
      b.addEventListener("click", () => {
        flush();
        ch = parseInt(b.dataset.ch, 10);
        root.querySelectorAll("[data-ch]").forEach((o) => o.setAttribute("aria-pressed", String(o === b)));
        drawVols();
      }));

    // Trascinamento circolare: uno scatto ogni 18° (20 scatti per giro)
    let last = null;
    const angleOf = (e) => {
      const r = knob.getBoundingClientRect();
      return (Math.atan2(e.clientY - (r.top + r.height / 2), e.clientX - (r.left + r.width / 2)) * 180) / Math.PI;
    };
    knob.addEventListener("pointerdown", (e) => {
      if (e.target === btn) return;
      knob.setPointerCapture(e.pointerId);
      last = angleOf(e);
    });
    knob.addEventListener("pointermove", (e) => {
      if (last === null) return;
      let a = angleOf(e), d = a - last;
      if (d > 180) d -= 360;
      if (d < -180) d += 360;
      while (Math.abs(d) >= 18) {
        const dir = Math.sign(d);
        turn(dir);
        d -= dir * 18;
        last += dir * 18;
      }
    });
    const end = () => (last = null);
    knob.addEventListener("pointerup", end);
    knob.addEventListener("pointercancel", end);

    // Pulsante: breve o lungo
    let pressedAt = 0, longTimer = 0, longSent = false;
    btn.addEventListener("pointerdown", (e) => {
      e.stopPropagation();
      btn.setPointerCapture(e.pointerId);
      btn.classList.add("is-pressed");
      pressedAt = performance.now();
      longSent = false;
      longTimer = setTimeout(() => { longSent = true; log(`DEV → B${ch}:L`); }, LONG_MS);
    });
    const release = () => {
      if (!pressedAt) return;
      clearTimeout(longTimer);
      btn.classList.remove("is-pressed");
      if (!longSent) log(`DEV → B${ch}:S`);
      pressedAt = 0;
    };
    btn.addEventListener("pointerup", release);
    btn.addEventListener("pointercancel", release);

    drawVols();
    drawWave();
  }

  /* --------------------------------------------------------------------- mux */
  function mux(root) {
    const log = logger(root);
    root.querySelectorAll(".kl-mux__ch").forEach((g) => {
      const pick = () => {
        const ch = parseInt(g.dataset.ch, 10);
        root.querySelectorAll(".kl-mux__ch").forEach((o) => {
          const on = o === g;
          o.classList.toggle("is-on", on);
          o.querySelector(".kl-path").classList.toggle("is-on", on);
        });
        const bits = (1 << ch).toString(2).padStart(8, "0");
        log(`0x70 ← 0b${bits}   (CH${ch})`);
        log(`0x3C ← …           (OLED CH${ch})`);
      };
      const oled = g.querySelector(".kl-mux__oled");
      oled.addEventListener("click", pick);
      oled.addEventListener("keydown", (e) => {
        if (e.key === "Enter" || e.key === " ") { e.preventDefault(); pick(); }
      });
    });
  }

  const SIMS = { blocks, power, encoder, mux };

  function init() {
    document.querySelectorAll(".kl-sim[data-sim]:not([data-ready])").forEach((root) => {
      root.dataset.ready = "1";
      SIMS[root.dataset.sim]?.(root);
    });
  }

  if (window.document$?.subscribe) window.document$.subscribe(init);
  else init();
})();
