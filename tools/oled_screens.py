#!/usr/bin/env python3
"""Genera le immagini SVG delle schermate OLED per la documentazione.

Le coordinate ricalcano drawChannel() in firmware/K-Loud/displays.cpp
(SSD1306 128x32, font u8g2 7x13B per il nome e 6x10 per il resto): se cambia
il layout del firmware va aggiornato anche qui.

    python3 tools/oled_screens.py

Scrive docs/images/display/en/*.svg e docs/images/display/it/*.svg.
"""

from pathlib import Path

W, H = 128, 32
PAD = 6          # bordo nero attorno all'area attiva
SCALE = 4        # dimensione di visualizzazione rispetto ai pixel reali
FG = "#dff1ff"   # colore dei pixel accesi (OLED bianco/azzurro)
BG = "#05070a"

# Testi del firmware (firmware/K-Loud/strings.h).
STRINGS = {
    "en": {"waiting": "Waiting for BT", "inactive": "inactive",
           "low1": "Low battery", "low2": "Plug in USB"},
    "it": {"waiting": "Attesa BT...", "inactive": "non attivo",
           "low1": "Batteria scarica", "low2": "Collega l'USB"},
}

BIG = 'font-family="DejaVu Sans Mono, Menlo, Consolas, monospace" font-weight="700" font-size="12"'
SMALL = 'font-family="DejaVu Sans Mono, Menlo, Consolas, monospace" font-size="10"'


def esc(s: str) -> str:
    return s.replace("&", "&amp;").replace("<", "&lt;").replace("'", "&#39;")


def text(x, y, s, font, anchor="start"):
    return f'<text x="{x}" y="{y}" {font} text-anchor="{anchor}">{esc(s)}</text>'


def rect(x, y, w, h, fill=True):
    if fill:
        return f'<rect x="{x}" y="{y}" width="{w}" height="{h}"/>'
    # drawFrame: contorno di 1 px all'interno del rettangolo.
    return (f'<rect x="{x + .5}" y="{y + .5}" width="{w - 1}" height="{h - 1}" '
            f'fill="none" stroke="{FG}" stroke-width="1"/>')


def battery(x, y, pct, usb):
    parts = [rect(x, y, 12, 7, False), rect(x + 12, y + 2, 2, 3)]
    fill = pct * 10 // 100
    if fill:
        parts.append(rect(x + 1, y + 1, fill, 5))
    if usb:
        # "+" disegnato in XOR: spento sopra il riempimento, acceso altrove.
        plus = {(x + 4 + i, y + 3) for i in range(5)} | {(x + 6, y + 1 + i) for i in range(5)}
        for px, py in sorted(plus):
            lit = not (x + 1 <= px < x + 1 + fill)
            parts.append(f'<rect x="{px}" y="{py}" width="1" height="1" fill="{FG if lit else BG}"/>')
    return "".join(parts)


def screen_waiting(s, ch=1, pct=60, usb=False):
    return [text(0, 12, "K-Loud", BIG), text(W, 10, f"CH{ch}", SMALL, "end"),
            text(0, 29, s["waiting"], SMALL), battery(112, 21, pct, usb)]


def screen_channel(s, name, volume=None, muted=False):
    if volume is None:
        pct = "--"
    elif muted:
        pct = "MUTE"
    else:
        pct = f"{volume}%"
    out = [text(W, 10, pct, SMALL, "end"), text(0, 12, name, BIG)]
    bar_y, bar_h = 18, 14
    out.append(rect(0, bar_y, W, bar_h, False))
    if volume is None:
        out.append(text(W / 2, bar_y + 11, s["inactive"], SMALL, "middle"))
        return out
    w = volume * 124 // 100
    if muted:
        out += [rect(x, bar_y + 2, 1, bar_h - 4) for x in range(2, 2 + w, 3)]
    elif w:
        out.append(rect(2, bar_y + 2, w, bar_h - 4))
    return out


def screen_message(s):
    return [text(W / 2, 13, s["low1"], BIG, "middle"),
            text(W / 2, 29, s["low2"], SMALL, "middle")]


def svg(content, label):
    vw, vh = W + 2 * PAD, H + 2 * PAD
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {vw} {vh}" '
        f'width="{vw * SCALE}" height="{vh * SCALE}" role="img" aria-label="{esc(label)}">\n'
        f'<rect width="{vw}" height="{vh}" rx="4" fill="{BG}"/>\n'
        f'<g transform="translate({PAD} {PAD})" fill="{FG}" shape-rendering="crispEdges">\n'
        + "\n".join(content)
        + "\n</g>\n</svg>\n"
    )


def main():
    root = Path(__file__).resolve().parent.parent / "docs" / "images" / "display"
    for lang, s in STRINGS.items():
        screens = {
            "waiting": (screen_waiting(s), s["waiting"]),
            "waiting-usb": (screen_waiting(s, ch=2, pct=40, usb=True), s["waiting"] + " (USB)"),
            "volume": (screen_channel(s, "Spotify", 65), "Spotify 65%"),
            "mute": (screen_channel(s, "Discord", 40, muted=True), "Discord MUTE"),
            "inactive": (screen_channel(s, "Spotify"), "Spotify -- " + s["inactive"]),
            "no-name": (screen_channel(s, "---", 50), "--- 50%"),
            "low-battery": (screen_message(s), f'{s["low1"]} / {s["low2"]}'),
        }
        out = root / lang
        out.mkdir(parents=True, exist_ok=True)
        for name, (content, label) in screens.items():
            (out / f"{name}.svg").write_text(svg(content, label), encoding="utf-8")
            print(out / f"{name}.svg")


if __name__ == "__main__":
    main()
