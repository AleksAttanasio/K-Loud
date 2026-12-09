"""Genera le immagini della documentazione della PCB a partire dal progetto KiCad.

Uso (dalla radice del repository):

    python tools/tavole_pcb.py [--kicad-cli "C:/Program Files/KiCad/10.0/bin/kicad-cli.exe"]

Produce in docs/images/pcb/:
  - schema.svg                  schema elettrico (kicad-cli sch export svg)
  - render-top.jpg, render-3d.jpg  render 3D (kicad-cli pcb render)
  - panoramica.svg              tutti i gruppi di saldatura numerati
  - saldatura-1.svg … -8.svg    un passo alla volta
  - connettori.svg              collegamenti verso encoder, display, batteria, interruttore

Le tavole usano i colori del tema dell'app (desktop/src/KLoud.App/Themes/Dark.xaml).
"""

from __future__ import annotations

import argparse
import math
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PCB = ROOT / "hardware" / "pcb" / "K-Loud.kicad_pcb"
SCH = ROOT / "hardware" / "pcb" / "K-Loud.kicad_sch"
OUT = ROOT / "docs" / "images" / "pcb"

# Colori del tema dell'app
BG = "#111111"
CARD = "#1F1F1F"
BOARD = "#262626"
BORDER = "#3A3A3A"
COPPER = "#5A5A5A"
SILK = "#BDBDBD"
TEXT = "#FFFFFF"
TEXT2 = "#BDBDBD"
MUTED = "#7A7A7A"
ACCENT = "#FF6B00"
FONT = "Segoe UI Variable Text, Segoe UI, Arial, sans-serif"

STEPS = [
    ("MOSFET SMD", ["Q1", "Q3"],
     "AO3401A in SOT-23: sono i più piccoli e vanno saldati a scheda vuota"),
    ("Resistori e diodo", ["R1", "R2", "R3", "R4", "R5", "R6", "R7", "R8", "R9", "D1"],
     "Componenti bassi: R6 = 1k, R7 = 2,2k, R1/R3/R4 = 100k, altri 10k. D1: fascia verso K"),
    ("Condensatori ceramici", ["CC0", "CC1", "CC2", "CC3", "CC4", "CC5", "CC6"],
     "100 nF, non polarizzati"),
    ("Transistor BC547", ["Q2"],
     "Lato piatto come in serigrafia (C-B-E)"),
    ("Connettori JST", ["ENC0", "ENC1", "ENC2", "ENC3", "DIS0", "DIS1", "DIS2", "DIS3", "PW0", "SW0"],
     "Tienili premuti contro la scheda mentre saldi il primo pin"),
    ("Elettrolitici", ["EC0", "EC1"],
     "Polarizzati: il + nel foro marcato + in serigrafia"),
    ("Zoccoli dei moduli", ["A2", "BT1", "U5"],
     "Strip femmina per Arduino Nano, HC-05 e TCA9548A"),
    ("Caricatore e boost", ["PWM1", "PWM2"],
     "TP4056 e MT3608 (MT3608 già tarato a 5,0 V)"),
]

# Connettori fuori scheda: riferimento -> (etichetta, dettaglio)
EXTERNAL = {
    "ENC0": ("Encoder 1", "CLK DT SW + GND"),
    "ENC1": ("Encoder 2", "CLK DT SW + GND"),
    "ENC2": ("Encoder 3", "CLK DT SW + GND"),
    "ENC3": ("Encoder 4", "CLK DT SW + GND"),
    "DIS0": ("OLED 1", "GND VCC SCL SDA"),
    "DIS1": ("OLED 2", "GND VCC SCL SDA"),
    "DIS2": ("OLED 3", "GND VCC SCL SDA"),
    "DIS3": ("OLED 4", "GND VCC SCL SDA"),
    "PW0": ("Batteria LiPo", "+  −"),
    "SW0": ("Interruttore", "2 fili"),
}


# ---------------------------------------------------------------------------
# Lettura della PCB
# ---------------------------------------------------------------------------

def parse_footprints(text: str) -> dict[str, dict]:
    """Riferimento -> {at, pads: [(x, y, r)]} in coordinate assolute della scheda."""
    result = {}
    for block in re.split(r"\n\t\(footprint ", text)[1:]:
        ref = re.search(r'\(property "Reference" "([^"]*)"', block).group(1)
        fx, fy, *rot = map(float, re.search(r"\n\t\t\(at ([^)]*)\)", block).group(1).split())
        theta = math.radians(rot[0] if rot else 0.0)
        c, s = math.cos(theta), math.sin(theta)
        pads = []
        for pad in re.split(r"\n\t\t\(pad ", block)[1:]:
            px, py = map(float, re.search(r"\(at ([-\d.]+) ([-\d.]+)", pad).groups())
            w, h = map(float, re.search(r"\(size ([-\d.]+) ([-\d.]+)\)", pad).groups())
            # KiCad: y verso il basso, rotazione positiva in senso antiorario a schermo.
            x = fx + px * c + py * s
            y = fy - px * s + py * c
            pads.append((x, y, max(w, h) / 2))
        result[ref] = {"at": (fx, fy), "pads": pads}
    return result


def board_bbox(text: str) -> tuple[float, float, float, float]:
    xs, ys = [], []
    for m in re.finditer(r"\(gr_(?:line|rect|arc)[\s\S]*?\(layer \"Edge.Cuts\"\)", text):
        for a, b in re.findall(r"\((?:start|end|mid) ([\d.\-]+) ([\d.\-]+)\)", m.group(0)):
            xs.append(float(a))
            ys.append(float(b))
    return min(xs), min(ys), max(xs), max(ys)


def fp_box(fp: dict, margin: float = 0.9) -> tuple[float, float, float, float]:
    xs = [p[0] for p in fp["pads"]]
    ys = [p[1] for p in fp["pads"]]
    r = max(p[2] for p in fp["pads"])
    return (min(xs) - r - margin, min(ys) - r - margin, max(xs) + r + margin, max(ys) + r + margin)


# ---------------------------------------------------------------------------
# Esportazioni KiCad
# ---------------------------------------------------------------------------

def run(cli: str, *args: str) -> None:
    subprocess.run([cli, *args], check=True, stdout=subprocess.DEVNULL)


def layer_svg(cli: str, tmp: Path, layer: str, color: str, hole: str) -> str:
    """Esporta uno strato e restituisce il contenuto ricolorato, senza l'involucro <svg>."""
    out = tmp / f"{layer}.svg"
    run(cli, "pcb", "export", "svg", "--mode-single", "-l", layer, "--page-size-mode", "2",
        "--exclude-drawing-sheet", "--black-and-white", "--drill-shape-opt", "2",
        "-o", str(out), str(PCB))
    svg = out.read_text(encoding="utf-8")
    body = svg[svg.index("<g"):svg.rindex("</svg>")]
    return body.replace("#000000", color).replace("#FFFFFF", hole)


# ---------------------------------------------------------------------------
# Disegno
# ---------------------------------------------------------------------------

class Board:
    def __init__(self, cli: str, tmp: Path):
        text = PCB.read_text(encoding="utf-8")
        self.fps = parse_footprints(text)
        x0, y0, x1, y1 = board_bbox(text)
        self.ox, self.oy = x0, y0
        self.w, self.h = x1 - x0, y1 - y0
        self.copper = layer_svg(cli, tmp, "F.Cu", COPPER, BOARD)
        self.silk = layer_svg(cli, tmp, "F.SilkS", SILK, SILK)
        self.edge = layer_svg(cli, tmp, "Edge.Cuts", BORDER, BORDER)

    def box(self, ref: str) -> tuple[float, float, float, float]:
        a, b, c, d = fp_box(self.fps[ref])
        return a - self.ox, b - self.oy, c - self.ox, d - self.oy

    def base(self) -> str:
        return (f'<rect x="0" y="0" width="{self.w:.3f}" height="{self.h:.3f}" rx="1.2" '
                f'fill="{BOARD}" stroke="{BORDER}" stroke-width="0.3"/>'
                f'<g opacity="0.85">{self.copper}</g>'
                f'<g opacity="0.55">{self.silk}</g>'
                f'<g>{self.edge}</g>')


def rect(box, fill, stroke, width=0.35, dash=None, opacity=1.0, fill_opacity=1.0) -> str:
    x0, y0, x1, y1 = box
    d = f' stroke-dasharray="{dash}"' if dash else ""
    return (f'<rect x="{x0:.2f}" y="{y0:.2f}" width="{x1 - x0:.2f}" height="{y1 - y0:.2f}" rx="0.8" '
            f'fill="{fill}" fill-opacity="{fill_opacity}" stroke="{stroke}" stroke-width="{width}"{d} '
            f'opacity="{opacity}"/>')


def badge(x, y, n, r=2.0) -> str:
    return (f'<circle cx="{x:.2f}" cy="{y:.2f}" r="{r}" fill="{ACCENT}"/>'
            f'<text x="{x:.2f}" y="{y + r * 0.42:.2f}" font-size="{r * 1.2:.2f}" font-weight="700" '
            f'text-anchor="middle" fill="#111111" font-family="{FONT}">{n}</text>')


def label(x, y, txt, size=1.6, color=TEXT, anchor="start", weight=600) -> str:
    return (f'<text x="{x:.2f}" y="{y:.2f}" font-size="{size}" font-weight="{weight}" '
            f'text-anchor="{anchor}" fill="{color}" font-family="{FONT}">{txt}</text>')


def frame(board: Board, title: str, subtitle: str, inner: str, extra_h=0.0, extra_w=0.0,
          head=13.0) -> str:
    pad = 5.0
    W = board.w + 2 * pad + extra_w
    H = board.h + head + pad + extra_h
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W:.2f} {H:.2f}" '
            f'width="{W * 10:.0f}" height="{H * 10:.0f}">'
            f'<rect width="100%" height="100%" rx="2" fill="{CARD}"/>'
            f'{label(pad, 6.5, title, 3.2)}'
            f'{label(pad, 10.3, subtitle, 1.9, TEXT2, weight=400)}'
            f'<g transform="translate({pad},{head})">{inner}</g></svg>')


def step_svg(board: Board, n: int) -> str:
    title, refs, hint = STEPS[n - 1]
    parts = [board.base()]
    for i, (_, done_refs, _) in enumerate(STEPS[: n - 1]):
        for r in done_refs:
            parts.append(rect(board.box(r), "#FFFFFF", MUTED, 0.25, opacity=0.10))
            parts.append(rect(board.box(r), "none", MUTED, 0.25, "0.8 0.6"))
    for r in refs:
        b = board.box(r)
        parts.append(rect(b, ACCENT, ACCENT, 0.0, opacity=0.22))
        parts.append(rect(b, "none", ACCENT, 0.45))
        parts.append(label(b[0] + 0.3, b[1] - 0.5, r, 1.5, ACCENT, weight=700))
    # Legenda in basso
    y = board.h + 4.5
    leg = (rect((0, y - 1.6, 2.4, y + 0.4), ACCENT, ACCENT, 0, opacity=0.5)
           + label(3.2, y, "da saldare in questo passo", 1.6, TEXT2, weight=400)
           + rect((32, y - 1.6, 34.4, y + 0.4), "none", MUTED, 0.25, "0.8 0.6")
           + label(35.2, y, "già saldati", 1.6, TEXT2, weight=400))
    parts.append(leg)
    return frame(board, f"Passo {n} di {len(STEPS)} · {title}", hint, "".join(parts), extra_h=6)


def overview_svg(board: Board) -> str:
    parts = [board.base()]
    for n, (_, refs, _) in enumerate(STEPS, 1):
        for r in refs:
            b = board.box(r)
            parts.append(rect(b, ACCENT, ACCENT, 0, opacity=0.12))
            parts.append(rect(b, "none", ACCENT, 0.3))
            parts.append(badge(b[0] + 0.2, b[1] + 0.2, n, 1.5))
    # Legenda a destra
    x = board.w + 4
    for n, (title, refs, _) in enumerate(STEPS, 1):
        y = 3 + (n - 1) * 7.6
        parts.append(badge(x + 2, y + 1, n, 2.0))
        parts.append(label(x + 5, y + 0.6, title, 1.9))
        names = ", ".join(refs)
        if len(names) > 34:
            cut = names.rfind(", ", 0, 34)
            parts.append(label(x + 5, y + 3.0, names[:cut + 1], 1.45, MUTED, weight=400))
            parts.append(label(x + 5, y + 4.8, names[cut + 2:], 1.45, MUTED, weight=400))
        else:
            parts.append(label(x + 5, y + 3.0, names, 1.45, MUTED, weight=400))
    return frame(board, "Ordine di saldatura",
                 "Dal componente più basso al più alto: la scheda resta appoggiata al banco",
                 "".join(parts), extra_w=38)


def connectors_svg(board: Board) -> str:
    parts = [board.base()]
    right_x = board.w + 6
    # Encoder: sotto la scheda; display, batteria, interruttore: a destra.
    below = sorted(["ENC0", "ENC1", "ENC2", "ENC3"], key=lambda r: board.box(r)[0])
    right = ["PW0", "SW0", "DIS0", "DIS1", "DIS2", "DIS3"]
    for i, r in enumerate(below):
        b = board.box(r)
        cx = (b[0] + b[2]) / 2
        bx, by = 2 + i * 15.5, board.h + 6
        parts.append(rect(b, ACCENT, ACCENT, 0.45, fill_opacity=0.25))
        parts.append(f'<path d="M{cx:.2f},{b[3]:.2f} V{board.h + 3:.2f} H{bx + 6.5:.2f} V{by:.2f}" '
                     f'fill="none" stroke="{ACCENT}" stroke-width="0.35"/>')
        name, det = EXTERNAL[r]
        parts.append(rect((bx, by, bx + 13, by + 6.5), BG, BORDER, 0.3))
        parts.append(label(bx + 6.5, by + 2.8, name, 1.7, TEXT, "middle"))
        parts.append(label(bx + 6.5, by + 5.1, r, 1.4, ACCENT, "middle"))
    for i, r in enumerate(right):
        b = board.box(r)
        cy = (b[1] + b[3]) / 2
        by = 2 + i * 9.6
        parts.append(rect(b, ACCENT, ACCENT, 0.45, fill_opacity=0.25))
        if r in ("PW0", "SW0"):
            # Batteria e interruttore: il filo passa sopra la scheda, non sui moduli.
            cx, top = (b[0] + b[2]) / 2, -1.0 - 1.2 * right.index(r)
            d = f"M{cx:.2f},{b[1]:.2f} V{top:.2f} H{board.w + 3 - 1.2 * right.index(r):.2f} V{by + 3.5:.2f} H{right_x:.2f}"
        else:
            d = f"M{b[2]:.2f},{cy:.2f} H{board.w + 3:.2f} V{by + 3.5:.2f} H{right_x:.2f}"
        parts.append(f'<path d="{d}" fill="none" stroke="{ACCENT}" stroke-width="0.35"/>')
        name, det = EXTERNAL[r]
        parts.append(rect((right_x, by, right_x + 24, by + 7.5), BG, BORDER, 0.3))
        parts.append(label(right_x + 1.5, by + 3.0, f"{name}  ·  {r}", 1.7))
        parts.append(label(right_x + 1.5, by + 5.6, f"pin 1→ {det}", 1.4, MUTED, weight=400))
    return frame(board, "Collegamenti fuori scheda",
                 "Connettori JST XH (encoder, OLED) e JST PH (batteria, interruttore); pin 1 = piazzola quadrata",
                 "".join(parts), extra_h=16, extra_w=32, head=16.0)


# ---------------------------------------------------------------------------

def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--kicad-cli", default=shutil.which("kicad-cli")
                    or "C:/Program Files/KiCad/10.0/bin/kicad-cli.exe")
    args = ap.parse_args()
    cli = args.kicad_cli
    OUT.mkdir(parents=True, exist_ok=True)

    with tempfile.TemporaryDirectory() as t:
        tmp = Path(t)
        board = Board(cli, tmp)

        run(cli, "sch", "export", "svg", "-e", "-o", str(tmp), str(SCH))
        shutil.copy(tmp / "K-Loud.svg", OUT / "schema.svg")

    run(cli, "pcb", "render", "--side", "top", "--quality", "high", "-w", "2000", "-h", "1350",
        "--background", "opaque", "-o", str(OUT / "render-top.jpg"), str(PCB))
    run(cli, "pcb", "render", "--rotate", "-40,0,25", "--perspective", "--quality", "high",
        "-w", "2000", "-h", "1350", "--background", "opaque", "-o", str(OUT / "render-3d.jpg"), str(PCB))

    (OUT / "panoramica.svg").write_text(overview_svg(board), encoding="utf-8")
    (OUT / "connettori.svg").write_text(connectors_svg(board), encoding="utf-8")
    for n in range(1, len(STEPS) + 1):
        (OUT / f"saldatura-{n}.svg").write_text(step_svg(board, n), encoding="utf-8")
    print(f"Immagini scritte in {OUT}")


if __name__ == "__main__":
    main()
