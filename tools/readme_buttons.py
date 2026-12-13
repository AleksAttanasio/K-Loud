"""Genera i pulsanti SVG del README (download e sezioni della documentazione) in
docs/assets/buttons/<lingua>/ (il README è solo in inglese: per ora c'è solo 'en'): tema scuro con l'arancione dell'app (docs/stylesheets/k-loud.css).
Uso: python tools/readme_buttons.py   (nessuna dipendenza)

Le icone sono disegnate qui (griglia 24x24, tratto 2). I testi stanno nel dizionario TEXTS:
per cambiarli si modifica qui e si rilancia lo script.
"""
from pathlib import Path
from xml.sax.saxutils import escape

OUT = Path(__file__).resolve().parent.parent / "docs" / "assets" / "buttons"

FONT = "'Segoe UI Variable Text','Segoe UI',-apple-system,BlinkMacSystemFont,'Helvetica Neue',Arial,sans-serif"
ACCENT, ACCENT_2 = "#ff8126", "#ff6b00"
CARD, CARD_2, BORDER = "#262626", "#1a1a1a", "#3a3a3a"
TEXT, TEXT_2 = "#ffffff", "#bdbdbd"

# Icone 24x24: elementi SVG con il colore in {c}.
ICONS = {
    "download": '<path d="M12 3v12M7 10l5 5 5-5M4 19h16" fill="none" stroke="{c}" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/>',
    "windows": '<g fill="{c}"><rect x="3" y="3" width="8.4" height="8.4" rx="1"/><rect x="12.6" y="3" width="8.4" height="8.4" rx="1"/>'
               '<rect x="3" y="12.6" width="8.4" height="8.4" rx="1"/><rect x="12.6" y="12.6" width="8.4" height="8.4" rx="1"/></g>',
    "apple": '<g fill="{c}"><path d="M12 7.6c-1.6-1.1-4.3-1.1-5.8.6C4.5 10 4.4 13.3 5.7 16.3c1 2.3 2.6 4.7 4.4 4.7 1 0 1.2-.6 1.9-.6s.9.6 1.9.6c1.8 0 3.4-2.4 4.4-4.7.5-1.2.8-2.4.8-3.5-1.7-.7-2.7-2.2-2.7-3.9 0-1.2.5-2.3 1.4-3-1.6-1.4-4.2-1.4-5.8-.3z"/>'
             '<path d="M12.2 6.6c-.1-2.2 1.4-4 3.4-4.4.1 2.2-1.4 4-3.4 4.4z"/></g>',
    "portable": '<g fill="none" stroke="{c}" stroke-width="2" stroke-linejoin="round"><path d="M6 2.5h8l4.5 4.5v14.5H6z"/><path d="M14 2.5V7h4.5"/></g>'
                '<path d="M12.2 10.5v6.5M9.5 14.3l2.7 2.7 2.7-2.7" fill="none" stroke="{c}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>',
    "assembly": '<path d="M14.6 6.4a4.2 4.2 0 0 0-5.3 5.3l-6 6a1.9 1.9 0 0 0 2.7 2.7l6-6a4.2 4.2 0 0 0 5.3-5.3l-2.7 2.7-2.4-.6-.6-2.4z" fill="none" stroke="{c}" stroke-width="2" stroke-linejoin="round"/>',
    "device": '<g stroke="{c}" stroke-width="2" stroke-linecap="round" opacity=".45"><path d="M5 3v18M10 3v18M15 3v18M20 3v18"/></g>'
              '<g fill="{c}"><rect x="2.8" y="13" width="4.4" height="3.6" rx="1"/><rect x="7.8" y="5.5" width="4.4" height="3.6" rx="1"/>'
              '<rect x="12.8" y="10" width="4.4" height="3.6" rx="1"/><rect x="17.8" y="3.5" width="4.4" height="3.6" rx="1"/></g>',
    "circuit": '<g fill="none" stroke="{c}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M2.5 12h4l1.5-3.5 3 7 3-7 3 7 1.5-3.5h3"/></g>'
               '<g fill="{c}"><circle cx="2.8" cy="12" r="1.6"/><circle cx="21.2" cy="12" r="1.6"/></g>',
    "app": '<g fill="none" stroke="{c}" stroke-width="2" stroke-linejoin="round"><rect x="2.5" y="4" width="19" height="16" rx="2.5"/><path d="M2.5 8.5h19"/></g>'
           '<g fill="{c}"><rect x="5.5" y="11.5" width="2.4" height="6" rx="1"/><rect x="10.8" y="13.5" width="2.4" height="4" rx="1"/><rect x="16.1" y="11" width="2.4" height="6.5" rx="1"/></g>',
    "chip": '<g fill="none" stroke="{c}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="6" y="6" width="12" height="12" rx="2"/>'
            '<path d="M9.5 2.5V6M14.5 2.5V6M9.5 18v3.5M14.5 18v3.5M2.5 9.5H6M2.5 14.5H6M18 9.5h3.5M18 14.5h3.5"/></g>'
            '<rect x="9.5" y="9.5" width="5" height="5" rx="1" fill="{c}"/>',
    "protocol": '<g fill="none" stroke="{c}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3 8h16M15 4l4 4-4 4"/><path d="M21 16H5M9 12l-4 4 4 4"/></g>',
    "layers": '<g fill="none" stroke="{c}" stroke-width="2" stroke-linejoin="round"><path d="M12 3l9.5 5-9.5 5-9.5-5z"/><path d="M2.5 12.5l9.5 5 9.5-5" opacity=".7"/><path d="M2.5 16.5l9.5 5 9.5-5" opacity=".45"/></g>',
    "book": '<g fill="none" stroke="{c}" stroke-width="2" stroke-linejoin="round"><path d="M12 6.5C10 4.8 6.8 4.3 3 4.8v14c3.8-.5 7 0 9 1.7 2-1.7 5.2-2.2 9-1.7v-14c-3.8-.5-7 0-9 1.7z"/><path d="M12 6.5v14"/></g>',
}

# name: (icona, stile, titolo, sottotitolo) per lingua. stile: hero | os | doc
TEXTS = {
    "en": {
        "download": ("download", "hero", "Download K-Loud", "Picks the right version for your computer"),
        "windows": ("windows", "os", "Windows", "Installer · Windows 10 and 11"),
        "windows-portable": ("portable", "os", "Windows portable", "One .exe, nothing to install"),
        "macos-arm": ("apple", "os", "macOS · Apple Silicon", "M1, M2, M3, M4 and newer"),
        "macos-intel": ("apple", "os", "macOS · Intel", "Macs with an Intel processor"),
        "docs": ("book", "doc", "Documentation", "Everything, from start to finish"),
        "assembly": ("assembly", "doc", "Assembly", "Parts, soldering, enclosure"),
        "device": ("device", "doc", "Device", "Knobs, displays, battery"),
        "how-it-works": ("circuit", "doc", "How it works", "The circuit, block by block"),
        "app": ("app", "doc", "App", "Install, connect, set up"),
        "firmware": ("chip", "doc", "Firmware", "Install, build and test"),
        "protocol": ("protocol", "doc", "Protocol", "Messages over Bluetooth"),
        "app-architecture": ("layers", "doc", "App internals", "Code structure and builds"),
    },
}

# Dimensioni per stile: altezza, corpo del titolo, del sottotitolo, larghezza minima.
STYLES = {
    "hero": dict(h=76, title=22, sub=13.5, min_w=420),
    "os": dict(h=64, title=17, sub=12.5, min_w=0),
    "doc": dict(h=64, title=16, sub=12.5, min_w=0),
}


def text_width(s: str, size: float, bold: bool) -> float:
    """Stima larga della larghezza (i font di sistema variano): meglio abbondare."""
    narrow, wide = "il.,:'·|!1fjtrI ", "mwMWQ@OGDH"
    k = 0.0
    for ch in s:
        k += 0.32 if ch in narrow else 0.88 if ch in wide else 0.6 if ch.isupper() else 0.56
    return k * size * (1.06 if bold else 1.0)


def widths() -> dict:
    """Larghezza comune per stile, uguale in tutte le lingue: i pulsanti di una riga si allineano."""
    out = {}
    for style, st in STYLES.items():
        need = st["min_w"]
        for lang in TEXTS.values():
            for icon, s, title, sub in lang.values():
                if s == style:
                    need = max(need, 72 + max(text_width(title, st["title"], True), text_width(sub, st["sub"], False)) + 26)
        out[style] = int(need + 0.5)
    return out


def svg(icon: str, style: str, title: str, sub: str, w: int) -> str:
    st = STYLES[style]
    h = st["h"]
    hero = style == "hero"
    tile = h - 24
    ty = 12
    if hero:
        bg = '<rect x="1" y="1" width="{w2}" height="{h2}" rx="14" fill="url(#bg)"/>'
        defs = (f'<linearGradient id="bg" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="{ACCENT}"/>'
                f'<stop offset="1" stop-color="{ACCENT_2}"/></linearGradient>')
        tile_fill, icon_col, t_col, s_col = "rgba(0,0,0,.18)", "#ffffff", "#ffffff", "rgba(255,255,255,.88)"
        stroke = ""
        arrow = ('<path d="M{ax} {ay}l6 6-6 6" fill="none" stroke="#ffffff" stroke-width="2.4" stroke-linecap="round" '
                 'stroke-linejoin="round" opacity=".9"/>')
    else:
        bg = '<rect x="1" y="1" width="{w2}" height="{h2}" rx="12" fill="url(#bg)"/>'
        defs = (f'<linearGradient id="bg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{CARD}"/>'
                f'<stop offset="1" stop-color="{CARD_2}"/></linearGradient>')
        tile_fill = "rgba(255,107,0,.15)"
        icon_col, t_col, s_col = ACCENT_2, TEXT, TEXT_2
        stroke = f'<rect x="1" y="1" width="{w - 2}" height="{h - 2}" rx="12" fill="none" stroke="{BORDER}"/>'
        arrow = ('<path d="M{ax} {ay}l5 5-5 5" fill="none" stroke="#7a7a7a" stroke-width="2" stroke-linecap="round" '
                 'stroke-linejoin="round"/>')
    scale = tile * 0.55 / 24
    off = 12 + (tile - 24 * scale) / 2
    gap = st["title"] * 0.28
    total = st["title"] + gap + st["sub"]
    top = (h - total) / 2
    title_y = top + st["title"] * 0.8
    sub_y = top + st["title"] + gap + st["sub"] * 0.8
    tx = 12 + tile + 16
    arrow_size = 12 if hero else 10
    label = f"{title}: {sub}"
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" aria-label="{escape(label)}">'
        f"<title>{escape(label)}</title><defs>{defs}</defs>"
        + bg.format(w2=w - 2, h2=h - 2)
        + stroke
        + f'<rect x="12" y="{ty}" width="{tile}" height="{tile}" rx="{10 if hero else 9}" fill="{tile_fill}"/>'
        + f'<g transform="translate({off:.2f} {ty - 12 + off:.2f}) scale({scale:.3f})">{ICONS[icon].format(c=icon_col)}</g>'
        + f'<g font-family="{FONT}">'
        + f'<text x="{tx}" y="{title_y:.1f}" font-size="{st["title"]}" font-weight="700" fill="{t_col}">{escape(title)}</text>'
        + f'<text x="{tx}" y="{sub_y:.1f}" font-size="{st["sub"]}" fill="{s_col}">{escape(sub)}</text></g>'
        + arrow.format(ax=w - 18 - arrow_size / 2, ay=h / 2 - arrow_size / 2)
        + "</svg>\n"
    )


if __name__ == "__main__":
    w = widths()
    for lang, items in TEXTS.items():
        folder = OUT / lang
        folder.mkdir(parents=True, exist_ok=True)
        for name, (icon, style, title, sub) in items.items():
            (folder / f"{name}.svg").write_text(svg(icon, style, title, sub, w[style]), encoding="utf-8")
    print(f"Creati i pulsanti in {OUT} (larghezze: {w})")
