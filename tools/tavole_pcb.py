"""Genera le immagini della documentazione della PCB a partire dal progetto KiCad.

Uso (dalla radice del repository):

    python tools/tavole_pcb.py [--kicad-cli "C:/Program Files/KiCad/10.0/bin/kicad-cli.exe"]

Produce in docs/images/pcb/:
  - schema.svg                  schema elettrico, ritagliato sul disegno
  - render-top.jpg, render-3d.jpg  render 3D (kicad-cli pcb render)
  - k-loud.glb                  modello 3D per il visualizzatore interattivo
  - componenti.json             riferimenti, valori e ingombri (per il visualizzatore 3D)
  - panoramica.svg              tutti i gruppi di saldatura numerati
  - saldatura-1.svg … -8.svg    un passo alla volta
  - connettori.svg              collegamenti verso encoder, display, batteria, interruttore

Le tavole usano i colori del tema dell'app (desktop/src/KLoud.App/Themes/Dark.xaml) e non
contengono testi in lingua: titoli e spiegazioni stanno nella documentazione, così
le immagini restano valide anche nelle traduzioni.
"""

from __future__ import annotations

import argparse
import json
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

# Connettori fuori scheda: riferimento -> (modulo, pin a partire dal pin 1)
EXTERNAL = {
    "ENC0": ("KY-040 #1", "CLK DT SW + GND"),
    "ENC1": ("KY-040 #2", "CLK DT SW + GND"),
    "ENC2": ("KY-040 #3", "CLK DT SW + GND"),
    "ENC3": ("KY-040 #4", "CLK DT SW + GND"),
    "DIS0": ("OLED #1", "GND VCC SCL SDA"),
    "DIS1": ("OLED #2", "GND VCC SCL SDA"),
    "DIS2": ("OLED #3", "GND VCC SCL SDA"),
    "DIS3": ("OLED #4", "GND VCC SCL SDA"),
    "PW0": ("LiPo 1S", "+ −"),
    "SW0": ("SPDT", "1 2"),
}

# Moduli senza modello 3D in KiCad: il visualizzatore li disegna come modelli semplificati.
MODULES = ("A2", "U5", "PWM1", "PWM2", "BT1")


# ---------------------------------------------------------------------------
# Lettura della PCB
# ---------------------------------------------------------------------------

def parse_footprints(text: str) -> dict[str, dict]:
    """Riferimento -> {at, rot, value, pads: [(x, y, r, numero)], outline} in coordinate della scheda."""
    result = {}
    for block in re.split(r"\n\t\(footprint ", text)[1:]:
        ref = re.search(r'\(property "Reference" "([^"]*)"', block).group(1)
        value = re.search(r'\(property "Value" "([^"]*)"', block).group(1)
        fx, fy, *rot = map(float, re.search(r"\n\t\t\(at ([^)]*)\)", block).group(1).split())
        theta = math.radians(rot[0] if rot else 0.0)
        c, s = math.cos(theta), math.sin(theta)

        def tr(px, py):
            # KiCad: y verso il basso, rotazione positiva in senso antiorario a schermo.
            return fx + px * c + py * s, fy - px * s + py * c

        pads = []
        for pad in re.split(r"\n\t\t\(pad ", block)[1:]:
            num = re.match(r'"([^"]*)"', pad).group(1)
            px, py = map(float, re.search(r"\(at ([-\d.]+) ([-\d.]+)", pad).groups())
            w, h = map(float, re.search(r"\(size ([-\d.]+) ([-\d.]+)\)", pad).groups())
            pads.append((*tr(px, py), max(w, h) / 2, num))

        # Contorno del componente: courtyard se c'è, altrimenti serigrafia.
        outline = None
        for layer in ("F.CrtYd", "F.SilkS"):
            pts = []
            for m in re.finditer(r'\(fp_(?:line|rect|poly|arc)([\s\S]*?)\(layer "' + re.escape(layer) + r'"\)', block):
                pts += [tr(float(a), float(b))
                        for a, b in re.findall(r"\((?:start|end|mid|xy) ([-\d.]+) ([-\d.]+)\)", m.group(1))]
            if pts:
                xs, ys = [p[0] for p in pts], [p[1] for p in pts]
                outline = (min(xs), min(ys), max(xs), max(ys))
                break
        result[ref] = {"at": (fx, fy), "rot": rot[0] if rot else 0.0, "value": value,
                       "pads": pads, "outline": outline}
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


def frame(board: Board, inner: str, extra_h=0.0, extra_w=0.0, top=0.0) -> str:
    pad = 5.0
    W = board.w + 2 * pad + extra_w
    H = board.h + 2 * pad + extra_h + top
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W:.2f} {H:.2f}" '
            f'width="{W * 20:.0f}" height="{H * 20:.0f}">'
            f'<rect width="100%" height="100%" rx="2" fill="{CARD}"/>'
            f'<g transform="translate({pad},{pad + top})">{inner}</g></svg>')


def step_svg(board: Board, n: int) -> str:
    _, refs, _ = STEPS[n - 1]
    parts = [board.base()]
    for _, done_refs, _ in STEPS[: n - 1]:
        for r in done_refs:
            parts.append(rect(board.box(r), "#FFFFFF", MUTED, 0.25, opacity=0.10))
            parts.append(rect(board.box(r), "none", MUTED, 0.25, "0.8 0.6"))
    for r in refs:
        b = board.box(r)
        parts.append(rect(b, ACCENT, ACCENT, 0.0, opacity=0.22))
        parts.append(rect(b, "none", ACCENT, 0.45))
        parts.append(label(b[0] + 0.3, b[1] - 0.5, r, 1.5, ACCENT, weight=700))
    parts.append(badge(board.w - 3, -2.2, n, 2.4))
    return frame(board, "".join(parts), top=2.5)


def overview_svg(board: Board) -> str:
    parts = [board.base()]
    for n, (_, refs, _) in enumerate(STEPS, 1):
        for r in refs:
            b = board.box(r)
            parts.append(rect(b, ACCENT, ACCENT, 0, opacity=0.12))
            parts.append(rect(b, "none", ACCENT, 0.3))
            parts.append(badge(b[0] + 0.2, b[1] + 0.2, n, 1.5))
    # Legenda a destra: numero del passo e riferimenti
    x = board.w + 4
    for n, (_, refs, _) in enumerate(STEPS, 1):
        y = 2 + (n - 1) * 7.6
        parts.append(badge(x + 2, y + 1.6, n, 2.0))
        names = ", ".join(refs)
        if len(names) > 30:
            cut = names.rfind(", ", 0, 30)
            parts.append(label(x + 5, y + 1.2, names[:cut + 1], 1.6, TEXT2, weight=400))
            parts.append(label(x + 5, y + 3.3, names[cut + 2:], 1.6, TEXT2, weight=400))
        else:
            parts.append(label(x + 5, y + 2.2, names, 1.6, TEXT2, weight=400))
    return frame(board, "".join(parts), extra_w=36)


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
        parts.append(rect((bx, by, bx + 13, by + 9), BG, BORDER, 0.3))
        parts.append(label(bx + 6.5, by + 2.8, name, 1.6, TEXT, "middle"))
        parts.append(label(bx + 6.5, by + 5.0, r, 1.4, ACCENT, "middle"))
        parts.append(label(bx + 6.5, by + 7.3, det, 1.2, MUTED, "middle", weight=400))
    for r in right:
        b = board.box(r)
        cy = (b[1] + b[3]) / 2
        by = 2 + right.index(r) * 9.6
        parts.append(rect(b, ACCENT, ACCENT, 0.45, fill_opacity=0.25))
        if r in ("PW0", "SW0"):
            # Batteria e interruttore: il filo passa sopra la scheda, non sui moduli.
            k = right.index(r)
            cx, top = (b[0] + b[2]) / 2, -1.0 - 1.2 * k
            d = f"M{cx:.2f},{b[1]:.2f} V{top:.2f} H{board.w + 3 - 1.2 * k:.2f} V{by + 3.5:.2f} H{right_x:.2f}"
        else:
            d = f"M{b[2]:.2f},{cy:.2f} H{board.w + 3:.2f} V{by + 3.5:.2f} H{right_x:.2f}"
        parts.append(f'<path d="{d}" fill="none" stroke="{ACCENT}" stroke-width="0.35"/>')
        name, det = EXTERNAL[r]
        parts.append(rect((right_x, by, right_x + 24, by + 7.5), BG, BORDER, 0.3))
        parts.append(label(right_x + 1.5, by + 3.0, f"{name}  ·  {r}", 1.7))
        parts.append(label(right_x + 1.5, by + 5.6, f"1 → {det}", 1.4, MUTED, weight=400))
    return frame(board, "".join(parts), extra_h=19, extra_w=32, top=3.0)


def components_json(board: Board) -> str:
    """Riferimenti, valori e ingombri in mm, origine nell'angolo in alto a sinistra della scheda."""
    comps = {}
    for ref, fp in board.fps.items():
        if not fp["pads"]:
            continue
        o = fp["outline"] or fp_box(fp, 0.5)
        entry = {"value": fp["value"], "x": round(fp["at"][0] - board.ox, 3),
                 "y": round(fp["at"][1] - board.oy, 3), "rot": fp["rot"],
                 "box": [round(o[0] - board.ox, 3), round(o[1] - board.oy, 3),
                         round(o[2] - board.ox, 3), round(o[3] - board.oy, 3)]}
        if ref in MODULES:
            entry["module"] = True
            entry["pads"] = {p[3]: [round(p[0] - board.ox, 3), round(p[1] - board.oy, 3)]
                             for p in fp["pads"]}
        comps[ref] = entry
    return json.dumps({"board": [round(board.w, 3), round(board.h, 3), 1.6], "components": comps},
                      ensure_ascii=False, indent=1)


def schematic_svg(src: Path) -> str:
    """Ritaglia lo schema sul disegno (niente foglio A4 vuoto) e lo ingrandisce."""
    sch = SCH.read_text(encoding="utf-8")
    # Solo gli elementi di primo livello del foglio: le definizioni dei simboli
    # (lib_symbols) hanno coordinate locali.
    pts = []
    for item in re.split(r"\n\t\(", sch)[1:]:
        kind = re.match(r"[a-z_]+", item).group(0)
        if kind in ("wire", "bus", "junction", "no_connect", "label", "global_label",
                    "hierarchical_label", "text", "polyline", "rectangle"):
            pts += re.findall(r"\((?:at|xy|start|end) ([-\d.]+) ([-\d.]+)", item)
        elif kind == "symbol":
            pts += re.findall(r"^\t\t\(at ([-\d.]+) ([-\d.]+)", item, re.M)
    pts = [(float(a), float(b)) for a, b in pts]
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    m = 12.0
    x0, y0, x1, y1 = min(xs) - m, min(ys) - m, max(xs) + m, max(ys) + m
    svg = src.read_text(encoding="utf-8")
    svg = re.sub(r'width="[\d.]+mm" height="[\d.]+mm" viewBox="[^"]*"',
                 f'width="{(x1 - x0) * 12:.0f}" height="{(y1 - y0) * 12:.0f}" '
                 f'viewBox="{x0:.2f} {y0:.2f} {x1 - x0:.2f} {y1 - y0:.2f}"', svg, count=1)
    svg = re.sub(r"<title>[\s\S]*?</title>", "", svg, count=1)
    # Sfondo bianco esplicito: lo schema resta leggibile anche sul tema scuro.
    head_end = svg.index(">", svg.index("<svg")) + 1
    return (svg[:head_end] + f'<rect x="{x0:.2f}" y="{y0:.2f}" width="{x1 - x0:.2f}" '
            f'height="{y1 - y0:.2f}" fill="#FFFFFF"/>' + svg[head_end:])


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
        (OUT / "schema.svg").write_text(schematic_svg(tmp / "K-Loud.svg"), encoding="utf-8")

    run(cli, "pcb", "render", "--side", "top", "--quality", "high", "-w", "2000", "-h", "1350",
        "--background", "opaque", "-o", str(OUT / "render-top.jpg"), str(PCB))
    run(cli, "pcb", "render", "--rotate", "-40,0,25", "--perspective", "--quality", "high",
        "-w", "2000", "-h", "1350", "--background", "opaque", "-o", str(OUT / "render-3d.jpg"), str(PCB))

    # Modello 3D: origine nell'angolo della scheda, così componenti.json si allinea.
    run(cli, "pcb", "export", "glb", "-f", "--user-origin", f"{board.ox}x{board.oy}mm",
        "--include-pads", "--include-silkscreen", "--include-soldermask",
        "-o", str(OUT / "k-loud.glb"), str(PCB))
    (OUT / "componenti.json").write_text(components_json(board), encoding="utf-8")

    (OUT / "panoramica.svg").write_text(overview_svg(board), encoding="utf-8")
    (OUT / "connettori.svg").write_text(connectors_svg(board), encoding="utf-8")
    for n in range(1, len(STEPS) + 1):
        (OUT / f"saldatura-{n}.svg").write_text(step_svg(board, n), encoding="utf-8")
    print(f"Immagini scritte in {OUT}")


if __name__ == "__main__":
    main()
