/*
 * K-Loud: pagina Download (docs/download.md).
 *
 * Legge l'ultima release dell'app dall'API di GitHub, collega i pulsanti ai file
 * giusti e riconosce il sistema operativo: se è sicuro (o se il link ha ?os=...)
 * fa partire il download da solo, altrimenti evidenzia la scelta più probabile.
 * Nessun testo nel codice: le frasi sono negli attributi data-txt-* della pagina.
 */
(() => {
  "use strict";

  // Nomi dei file della release (vedi .github/workflows/release-app.yml).
  const ASSETS = {
    "windows": /^K-Loud-[\d.]+-app-setup\.exe$/,
    "windows-portable": /^K-Loud-[\d.]+-win-x64\.exe$/,
    "macos-arm": /^K-Loud-[\d.]+-osx-arm64\.dmg$/,
    "macos-intel": /^K-Loud-[\d.]+-osx-x64\.dmg$/,
  };

  function fill(template, values) {
    return template.replace(/\{(\w+)\}/g, (_, k) => (k in values ? values[k] : ""));
  }

  function mb(bytes) {
    return (bytes / 1048576).toFixed(bytes < 10485760 ? 1 : 0) + " MB";
  }

  async function latestRelease(repo) {
    const r = await fetch(`https://api.github.com/repos/${repo}/releases/latest`, {
      headers: { Accept: "application/vnd.github+json" },
    });
    if (!r.ok) throw new Error(`GitHub API ${r.status}`);
    return r.json();
  }

  // Restituisce { os, sure }: os è una chiave di ASSETS (o null se non c'è una versione).
  async function detect() {
    const ua = navigator.userAgent || "";
    const platform = (navigator.userAgentData && navigator.userAgentData.platform) || navigator.platform || "";
    const mobile = /Android|iPhone|iPad|iPod/i.test(ua) || (navigator.userAgentData && navigator.userAgentData.mobile);
    // iPadOS si presenta come Mac: lo tradisce il touch.
    const ipad = /Mac/i.test(platform) && navigator.maxTouchPoints > 1;
    if (mobile || ipad) return { os: null, sure: true, mobile: true };
    if (/Win/i.test(platform) || /Windows/i.test(ua)) return { os: "windows", sure: true };
    if (!/Mac/i.test(platform) && !/Macintosh/i.test(ua)) return { os: null, sure: true };

    // Mac: Apple Silicon o Intel?
    try {
      if (navigator.userAgentData && navigator.userAgentData.getHighEntropyValues) {
        const { architecture } = await navigator.userAgentData.getHighEntropyValues(["architecture"]);
        if (architecture === "arm") return { os: "macos-arm", sure: true };
        if (architecture === "x86") return { os: "macos-intel", sure: true };
      }
    } catch (_) { /* non disponibile */ }
    try {
      const gl = document.createElement("canvas").getContext("webgl");
      const ext = gl && gl.getExtension("WEBGL_debug_renderer_info");
      const gpu = ext ? String(gl.getParameter(ext.UNMASKED_RENDERER_WEBGL)) : "";
      if (/Apple M\d/i.test(gpu)) return { os: "macos-arm", sure: true };
      if (/Intel|AMD|Radeon|NVIDIA/i.test(gpu)) return { os: "macos-intel", sure: true };
    } catch (_) { /* WebGL non disponibile */ }
    // Safari nasconde la GPU: quasi tutti i Mac recenti sono Apple Silicon, ma non lo diamo per certo.
    return { os: "macos-arm", sure: false };
  }

  async function init() {
    const root = document.querySelector(".kl-dl");
    if (!root || root.dataset.ready) return;
    root.dataset.ready = "1";
    const t = root.dataset;
    const status = root.querySelector(".kl-dl__status");
    const meta = root.querySelector(".kl-dl__meta");
    const options = {};
    root.querySelectorAll("[data-os]").forEach((a) => { options[a.dataset.os] = a; });
    const setStatus = (html) => { status.innerHTML = html; };

    const asked = new URLSearchParams(location.search).get("os");
    const [found, release] = await Promise.all([
      asked && ASSETS[asked] ? Promise.resolve({ os: asked, sure: true, asked: true }) : detect(),
      latestRelease(root.dataset.repo).catch(() => null),
    ]);

    let version = "";
    if (release) {
      version = release.tag_name.replace(/^app-v/, "");
      for (const [os, re] of Object.entries(ASSETS)) {
        const asset = (release.assets || []).find((a) => re.test(a.name));
        const a = options[os];
        if (!a) continue;
        if (asset) {
          a.href = asset.browser_download_url;
          a.querySelector(".kl-dl__size").textContent = mb(asset.size);
        } else {
          a.classList.add("is-missing");
        }
      }
      const date = new Date(release.published_at).toLocaleDateString(document.documentElement.lang || undefined,
        { year: "numeric", month: "long", day: "numeric" });
      meta.innerHTML = fill(t.txtMeta, { version, date, notes: release.html_url });
    } else {
      meta.innerHTML = t.txtOffline;
    }

    const target = found.os && options[found.os];
    if (target) target.classList.add("is-recommended");
    const name = target ? target.querySelector(".kl-dl__title").textContent : "";

    if (found.mobile) { setStatus(t.txtMobile); return; }
    if (!target) { setStatus(t.txtOther); return; }
    if (!found.sure) { setStatus(fill(t.txtGuess, { name })); return; }
    if (!release || target.classList.contains("is-missing")) { setStatus(fill(t.txtPick, { name })); return; }

    setStatus(fill(t.txtStarting, { name, version, url: target.href }));
    // Una volta per sessione e per file: tornando alla pagina non riparte.
    const key = "kl-dl:" + target.href;
    if (sessionStorage.getItem(key)) { setStatus(fill(t.txtDone, { name, version, url: target.href })); return; }
    sessionStorage.setItem(key, "1");
    setTimeout(() => { location.href = target.href; }, 900);
  }

  if (window.document$ && typeof window.document$.subscribe === "function") {
    window.document$.subscribe(init);
  } else if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
