"""K-Loud: scocca parametrica per FreeCAD, costruita attorno alla PCB v0.3.0.

La PCB (79,5 x 57,4 mm, hardware/pcb/K-Loud.kicad_pcb) e' ricostruita dalle posizioni
reali dei componenti in docs/images/pcb/componenti.json (esportate dal progetto KiCad).

Due pezzi da stampare:
  * Guscio - piano superiore + pareti, angoli arrotondati. Dentro: cornici a scatto per
             i 4 OLED (si vede solo l'area attiva), fori per i 4 encoder KY-040, due
             colonnine che scendono sui fori H1/H2 della PCB e due sul fianco sinistro.
             Lato destro: USB-C del TP4056 e pulsante di accensione da 12 mm. La USB del
             Nano resta chiusa dentro (nicchia nella parete, per il gioco minimo).
  * Base   - piastra piatta senza bordi che entra a filo nel guscio: distanziali sotto
             H1/H2, due agganci a scatto sul bordo anteriore della PCB, vano batteria.
             Quattro viti M3 x 12 dal basso: due passano per H1/H2 e serrano la PCB fra
             base e guscio.

Uso
  freecadcmd -c "exec(open('kloud_enclosure.py').read())"
  oppure da FreeCAD: Macro > Esegui macro.

Sistema di riferimento: origine nell'angolo anteriore-sinistro-inferiore,
X verso destra, Y verso il retro, Z verso l'alto. Misure in mm.
"""

import json
import math
import os

import FreeCAD as App
import Part
from FreeCAD import Vector as V

HERE = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.getcwd()
OUT = os.environ.get("KLOUD_OUT", HERE)
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
PCB_JSON = os.path.join(REPO, "docs", "images", "pcb", "componenti.json")

# ----------------------------------------------------------------------------
# Parametri
# ----------------------------------------------------------------------------
WALL = 2.2                      # pareti
TOP = 2.5                       # piano superiore
BASE_T = 2.5                    # base
CLR = 0.25                      # gioco base / guscio
R_CORNER = 5.0                  # spigoli verticali (piu' grandi allontanano la PCB dagli angoli)
R_TOP = 3.5                     # raccordo del bordo superiore

# PCB v0.3.0
pcb = json.load(open(PCB_JSON))
PCB_L, PCB_W, PCB_T = pcb["board"]
COMP = pcb["components"]
PCB_STANDOFF = 3.0              # spazio sotto la PCB per le saldature
MOD_GAP = 2.5                   # TP4056 e MT3608 su pettine con distanziale da 2,5 mm
SOCKET_H = 8.5                  # zoccoli femmina di Nano, TCA9548A e HC-05
HC05_Z = 11.0                   # quota della schedina dell'HC-05 coricato (dalla doc della PCB)
JST_KEEPOUT = 18.0              # JST XH verticale + spina + curva dei fili
PH_KEEPOUT = 15.0               # JST PH
EC0_H, EC1_H = 16.0, 11.0       # elettrolitici 1000 uF (8 x 16) e 47 uF (5 x 11)
USB_OVERHANG = 0.6              # la USB-C del TP4056 sporge dal bordo della PCB

# Canali (manopola davanti, display dietro)
PITCH = 42.0
KNOB_Y = 17.0
OLED_Y = 42.5
OLED_L, OLED_WD, OLED_PCB_T = 38.0, 12.0, 1.2
OLED_GLASS = (30.0, 11.5, 1.4)
OLED_GLASS_DX = 2.5             # vetro spostato dal lato opposto ai pin
OLED_ACTIVE = (22.4, 5.6)
FRAME_H, FRAME_T, FRAME_G = 6.0, 1.6, 0.2
KY_L, KY_W = 27.0, 21.0         # schedina encoder 27 x 21 con due fori sul lato lungo (lunga in Y, pin verso il retro)
KY_ENC_FROM_FRONT = 13.5        # encoder al centro della schedina
EC11_BODY_H = 6.5
SHAFT_ABOVE = 7.0               # albero accorciato a 7 mm sopra la boccola

# Pulsante di accensione da pannello 12 mm (foto: flangia 14, dado 16 esag., filetto 10)
BTN_HOLE = 12.2
BTN_FLANGE_D, BTN_FLANGE_H = 14.0, 2.0
BTN_CAP_D, BTN_CAP_H = 9.0, 2.5
BTN_NUT_AC, BTN_NUT_H = 18.5, 2.5     # dado: 16 mm sulle facce, 18,5 sugli spigoli
BTN_BODY_D, BTN_BODY_L = 12.0, 22.0   # ingombro dietro il pannello, fili compresi
NANO_USB_PORT = False                 # True: foro per riprogrammare il Nano a scocca chiusa
NANO_NICHE = 0.8                      # senza foro: nicchia nella parete dietro la mini-USB del Nano
WIRE = 3.5                            # fascio dei 2 fili del pulsante (sezione quadrata)
WIRE_SPARE = 30.0                     # fili: margine per saldature e per aprire la scocca

CLEAR = 1.0                           # gioco minimo dove c'e' rischio di sovrapposizione

FONTS = [
    "/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf",
    "C:/Windows/Fonts/ARLRDBD.TTF",
    "C:/Windows/Fonts/arialbd.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
]
FONT = next((f for f in FONTS if os.path.exists(f)), None)
if FONT is None:
    print("ATTENZIONE: nessun font trovato in FONTS, le scritte incise non verranno generate")

# ----------------------------------------------------------------------------
# Quote derivate
# ----------------------------------------------------------------------------
CH_X = [WALL + CLEAR + OLED_L / 2 + FRAME_G + FRAME_T + i * PITCH for i in range(4)]
# larghezza: il pulsante (dentro la parete destra) deve stare a destra dell'encoder 4
W = round(CH_X[3] + KY_W / 2 + CLEAR + BTN_BODY_L + WALL, 1)
# la PCB sta a CLEAR dalla parete destra: i suoi angoli devono stare fuori dai raccordi
PCB_YF = max(WALL + CLR + 0.15 + 1.5 + 0.4, R_CORNER)    # bordo anteriore della PCB
D = round(PCB_YF + PCB_W + R_CORNER, 1)
XR = W - WALL - CLEAR                           # bordo destro della PCB (ruotata di 180 gradi)
Z_BASE = BASE_T
PCB_Z = Z_BASE + PCB_STANDOFF                   # faccia inferiore PCB
PCB_TOPZ = PCB_Z + PCB_T
TP_TOP_Z = PCB_TOPZ + MOD_GAP + 1.2 + 3.26
BTN_Z = round(TP_TOP_Z + BTN_NUT_AC / 2 + CLEAR, 2)      # il dado ruota sopra il TP4056
H = math.ceil((BTN_Z + BTN_NUT_AC / 2 + CLEAR + TOP) * 2) / 2   # ... e sotto il piano
Z_TOP_IN = H - TOP


def px(x):
    """PCB ruotata di 180 gradi: la USB-C del TP4056 guarda a destra."""
    return XR - x


def py(y):
    return PCB_YF + y


# ----------------------------------------------------------------------------
# Helper geometrici
# ----------------------------------------------------------------------------


def box(x0, y0, z0, x1, y1, z1):
    return Part.makeBox(x1 - x0, y1 - y0, z1 - z0, V(x0, y0, z0))


def pbox(x0, y0, x1, y1, z0, z1):
    """Box dato in coordinate PCB (x, y della serigrafia) e quote assolute."""
    return box(px(x1), py(y0), z0, px(x0), py(y1), z1)


def rbox(x0, y0, z0, x1, y1, z1, r):
    b = box(x0, y0, z0, x1, y1, z1)
    if r <= 0:
        return b
    edges = [e for e in b.Edges
             if abs(e.Vertexes[0].Point.x - e.Vertexes[1].Point.x) < 1e-6
             and abs(e.Vertexes[0].Point.y - e.Vertexes[1].Point.y) < 1e-6]
    return b.makeFillet(r, edges)


def round_x_edges(b, r):
    """Raccorda gli spigoli paralleli a X (per tasche sulle pareti laterali)."""
    e = [ed for ed in b.Edges if abs(ed.Vertexes[0].Point.y - ed.Vertexes[1].Point.y) < 1e-6
         and abs(ed.Vertexes[0].Point.z - ed.Vertexes[1].Point.z) < 1e-6]
    return b.makeFillet(r, e)


def rrect_wire(cx, cy, z, w, d, r):
    r = min(r, w / 2 - 1e-3, d / 2 - 1e-3)
    x0, x1, y0, y1 = cx - w / 2, cx + w / 2, cy - d / 2, cy + d / 2
    s, c = math.sin(math.pi / 4), math.cos(math.pi / 4)
    segs = [
        Part.LineSegment(V(x0 + r, y0, z), V(x1 - r, y0, z)),
        Part.Arc(V(x1 - r, y0, z), V(x1 - r + r * s, y0 + r - r * c, z), V(x1, y0 + r, z)),
        Part.LineSegment(V(x1, y0 + r, z), V(x1, y1 - r, z)),
        Part.Arc(V(x1, y1 - r, z), V(x1 - r + r * c, y1 - r + r * s, z), V(x1 - r, y1, z)),
        Part.LineSegment(V(x1 - r, y1, z), V(x0 + r, y1, z)),
        Part.Arc(V(x0 + r, y1, z), V(x0 + r - r * s, y1 - r + r * c, z), V(x0, y1 - r, z)),
        Part.LineSegment(V(x0, y1 - r, z), V(x0, y0 + r, z)),
        Part.Arc(V(x0, y0 + r, z), V(x0 + r - r * c, y0 + r - r * s, z), V(x0 + r, y0, z)),
    ]
    return Part.Wire([sg.toShape() for sg in segs])


def cyl(x, y, z, r, h):
    return Part.makeCylinder(r, h, V(x, y, z))


def xcyl(x, y, z, r, length):
    """Cilindro con asse X, da x verso x+length."""
    return Part.makeCylinder(r, length, V(x, y, z), V(1, 0, 0))


def fuse_all(shapes):
    s = shapes[0]
    for t in shapes[1:]:
        s = s.fuse(t)
    return s.removeSplitter()


def text_solid(txt, size, x, y, z, depth, align="left"):
    if FONT is None:
        return None
    try:
        wires = Part.makeWireString(txt, FONT, size, 0)
    except Exception:
        return None
    faces = []
    for ch in wires:
        if ch:
            try:
                faces.append(Part.makeFace(ch, "Part::FaceMakerBullseye"))
            except Exception:
                pass
    if not faces:
        return None
    comp = Part.Compound(faces)
    bb = comp.BoundBox
    dx = {"left": -bb.XMin, "center": -(bb.XMin + bb.XMax) / 2, "right": -bb.XMax}[align]
    comp.translate(V(x + dx, y - (bb.YMin + bb.YMax) / 2, z))
    return comp.extrude(V(0, 0, depth))


def profile_y(pts_yz, x0, width):
    """Profilo nel piano YZ estruso lungo X."""
    pts = [V(x0, y, z) for y, z in pts_yz]
    pts.append(pts[0])
    return Part.Face(Part.makePolygon(pts)).extrude(V(width, 0, 0))


# ----------------------------------------------------------------------------
# Posizioni ricavate dalla PCB
# ----------------------------------------------------------------------------


def comp_xy(ref):
    c = COMP[ref]
    return c["x"], c["y"]


H1 = comp_xy("H1")
H2 = comp_xy("H2")
PCB_BOSSES = [(px(H1[0]), py(H1[1])), (px(H2[0]), py(H2[1]))]
LEFT_BOSSES = [(WALL + 4.0, 14.0), (WALL + 4.0, D - 14.0)]

TP_X0, TP_Y0, TP_X1, TP_Y1 = COMP["PWM1"]["box"]
USB_Y = py((TP_Y0 + TP_Y1) / 2)
USB_Z = PCB_TOPZ + MOD_GAP + 1.2 + 1.63           # centro della USB-C
BTN_Y = USB_Y

A2 = COMP["A2"]
NANO_PIN1 = (A2["x"], A2["y"])                    # rot -90: file di pin lungo X
NANO_ROWS = (A2["y"], A2["y"] + 15.24)
NANO_USB_Y = py(sum(NANO_ROWS) / 2)
NANO_PCB_Z = PCB_TOPZ + SOCKET_H
NANO_USB_Z = NANO_PCB_Z + 1.6 + 2.0

BAT = dict(x=24.0, y=14.0, l=50.0, w=34.0, t=10.0)  # LiPo 803450 / 103450

# ----------------------------------------------------------------------------
# Guscio
# ----------------------------------------------------------------------------


def make_shell():
    outer = rbox(0, 0, 0, W, D, H, R_CORNER)
    top_edges = [e for e in outer.Edges if all(abs(p.Point.z - H) < 1e-6 for p in e.Vertexes)]
    outer = outer.makeFillet(R_TOP, top_edges)
    bot_edges = [e for e in outer.Edges if all(abs(p.Point.z) < 1e-6 for p in e.Vertexes)]
    try:
        outer = outer.makeChamfer(0.5, bot_edges)
    except Exception:
        pass
    inner = rbox(WALL, WALL, -1, W - WALL, D - WALL, Z_TOP_IN, R_CORNER - WALL)
    shell = outer.cut(inner)
    adds, cuts = [], []

    # colonnine sui fori della PCB: scendono fino al piano della PCB e la serrano
    # dove un connettore JST e' a meno di CLEAR, la colonnina viene spianata
    jst_keep = fuse_all([pbox(*(lambda b: (b[0] + 0.5 - CLEAR, b[1] + 0.5 - CLEAR, b[2] - 0.5 + CLEAR, b[3] - 0.5 + CLEAR))(COMP[r]["box"]),
                              PCB_TOPZ - 1, Z_TOP_IN) for r in COMP if r[:3] in ("ENC", "DIS") or r in ("PW0", "SW0")])
    for bx, by in PCB_BOSSES:
        adds.append(cyl(bx, by, PCB_TOPZ, 3.5, Z_TOP_IN - PCB_TOPZ + 0.5).cut(jst_keep))
        cuts.append(cyl(bx, by, PCB_TOPZ - 1, 2.0, 7.0 + 1))
    # colonnine sul fianco sinistro, con nervatura verso la parete
    for bx, by in LEFT_BOSSES:
        adds.append(cyl(bx, by, PCB_TOPZ, 3.5, Z_TOP_IN - PCB_TOPZ + 0.5))
        adds.append(box(WALL - 0.5, by - 3.5, PCB_TOPZ, bx, by + 3.5, Z_TOP_IN + 0.5))
        cuts.append(cyl(bx, by, PCB_TOPZ - 1, 2.0, 7.0 + 1))

    # encoder e scala a puntini
    for cx in CH_X:
        cuts.append(cyl(cx, KNOB_Y, Z_TOP_IN - 1, 3.7, TOP + 2))
        cuts.append(cyl(cx, KNOB_Y, H - 0.4, 8.2, 1))
        for k in range(11):
            a = math.radians(225 - k * 27)
            r = 12.0
            cuts.append(Part.makeSphere(0.75 if k in (0, 10) else 0.5,
                                        V(cx + r * math.cos(a), KNOB_Y + r * math.sin(a), H)))

    # OLED: tasca del vetro, finestra svasata, cornice con linguette a scatto
    for cx in CH_X:
        gx = cx + OLED_GLASS_DX
        gl, gw, gt = OLED_GLASS
        cuts.append(box(gx - gl / 2 - 0.2, OLED_Y - gw / 2 - 0.2, Z_TOP_IN - 1,
                        gx + gl / 2 + 0.2, OLED_Y + gw / 2 + 0.2, Z_TOP_IN + gt + 0.1))
        aw, ad = OLED_ACTIVE
        skin = H - Z_TOP_IN - gt
        cuts.append(Part.makeLoft([rrect_wire(gx, OLED_Y, Z_TOP_IN + gt, aw + 1.0, ad + 1.0, 0.8),
                                   rrect_wire(gx, OLED_Y, H + 0.01, aw + 1.0 + 2 * skin, ad + 1.0 + 2 * skin, 1.4)], True))
        g, ft = FRAME_G, FRAME_T
        x0, x1 = cx - OLED_L / 2 - g, cx + OLED_L / 2 + g
        y0, y1 = OLED_Y - OLED_WD / 2 - g, OLED_Y + OLED_WD / 2 + g
        zf0 = Z_TOP_IN - FRAME_H
        ztop = Z_TOP_IN + 0.3
        adds += [
            box(x0, y0 - ft, zf0, x1 + ft, y0, ztop),
            box(x0, y1, zf0, x1 + ft, y1 + ft, ztop),
            box(x1, y0 - ft, zf0, x1 + ft, y1 + ft, ztop),
            box(x0 - ft, y0 - ft, zf0, x0, OLED_Y - 5.4, ztop),     # spallette lato pin
            box(x0 - ft, OLED_Y + 5.4, zf0, x0, y1 + ft, ztop),
        ]
        for hx, side in [(cx - 3.0, -1), (cx + 11.0, -1), (cx - 3.0, 1), (cx + 11.0, 1)]:
            w0, w1 = (y0 - ft, y0) if side < 0 else (y1, y1 + ft)
            cuts.append(box(hx - 3.1, w0 - 0.1, zf0 + 1.2, hx - 2.5, w1 + 0.1, Z_TOP_IN + 0.01))
            cuts.append(box(hx + 2.5, w0 - 0.1, zf0 + 1.2, hx + 3.1, w1 + 0.1, Z_TOP_IN + 0.01))
            cuts.append(box(hx - 3.1, w0 - 0.1, Z_TOP_IN - 0.6, hx + 3.1, w1 + 0.1, Z_TOP_IN + 0.5))
        cuts.append(box(x1 - 0.1, OLED_Y - 3.1, zf0 + 1.2, x1 + ft + 0.1, OLED_Y - 2.5, Z_TOP_IN + 0.01))
        cuts.append(box(x1 - 0.1, OLED_Y + 2.5, zf0 + 1.2, x1 + ft + 0.1, OLED_Y + 3.1, Z_TOP_IN + 0.01))
        cuts.append(box(x1 - 0.1, OLED_Y - 3.1, Z_TOP_IN - 0.6, x1 + ft + 0.1, OLED_Y + 3.1, Z_TOP_IN + 0.5))

    # lato destro: USB-C del TP4056 (a filo, con ribasso), pulsante, USB del Nano
    xw = W - WALL
    # aperture = connettore + CLEAR per lato; ribasso esterno per il corpo della spina
    cuts.append(round_x_edges(box(xw - 1, USB_Y - 4.47 - CLEAR, USB_Z - 1.63 - CLEAR, W + 1, USB_Y + 4.47 + CLEAR, USB_Z + 1.63 + CLEAR), 0.8))
    cuts.append(round_x_edges(box(W - 1.2, USB_Y - 7.0, USB_Z - 4.2, W + 1, USB_Y + 7.0, USB_Z + 4.2), 2.5))
    cuts.append(xcyl(xw - 1, BTN_Y, BTN_Z, BTN_HOLE / 2, WALL + 2))
    if NANO_USB_PORT:
        cuts.append(round_x_edges(box(xw - 1, NANO_USB_Y - 3.9 - CLEAR, NANO_USB_Z - 2.0 - CLEAR, W + 1, NANO_USB_Y + 3.9 + CLEAR, NANO_USB_Z + 2.0 + CLEAR), 0.8))
        cuts.append(round_x_edges(box(W - 1.2, NANO_USB_Y - 7.0, NANO_USB_Z - 4.5, W + 1, NANO_USB_Y + 7.0, NANO_USB_Z + 4.5), 2.5))
    else:
        # la mini-USB sporge 0,5 mm dalla PCB, che sta a CLEAR dalla parete: la nicchia
        # riporta il gioco sopra CLEAR. Nella stampa (guscio capovolto) e' un ponte corto.
        m = CLEAR + 0.3
        cuts.append(box(xw - 0.01, NANO_USB_Y - 3.9 - m, NANO_USB_Z - 2.0 - m,
                        xw + NANO_NICHE, NANO_USB_Y + 3.9 + m, NANO_USB_Z + 2.0 + m))

    # incisioni
    t = text_solid("K-Loud", 5.5, WALL + 8.0, D - 10.5, H - 0.5, 1.0)
    if t:
        cuts.append(t)
    for i, cx in enumerate(CH_X):
        t = text_solid(str(i + 1), 3.0, cx - 14.0, OLED_Y, H - 0.5, 1.0, "center")
        if t:
            cuts.append(t)

    shell = shell.fuse(fuse_all(adds)).cut(fuse_all(cuts))
    shell = shell.fuse(fuse_all([oled_lips(cx) for cx in CH_X]))
    return shell.removeSplitter()


def oled_lips(cx):
    """Denti delle linguette OLED: 0,7 mm sotto il PCB del display, con rampa d'invito."""
    zc = Z_TOP_IN - OLED_PCB_T
    lip, ramp = 0.7, 2.4
    g = FRAME_G

    def prof(p0, n, t, width):
        pts2 = [(0.0, zc), (lip, zc), (lip, zc - 0.3), (0.0, zc - ramp)]
        pts = [p0 + n * a + V(0, 0, b) - t * (width / 2) for a, b in pts2]
        pts.append(pts[0])
        return Part.Face(Part.makePolygon(pts)).extrude(t * width)

    y0 = OLED_Y - OLED_WD / 2 - g
    y1 = OLED_Y + OLED_WD / 2 + g
    lips = []
    for hx in (cx - 3.0, cx + 11.0):
        lips.append(prof(V(hx, y0, 0), V(0, 1, 0), V(1, 0, 0), 4.8))
        lips.append(prof(V(hx, y1, 0), V(0, -1, 0), V(1, 0, 0), 4.8))
    lips.append(prof(V(cx + OLED_L / 2 + g, OLED_Y, 0), V(-1, 0, 0), V(0, 1, 0), 4.8))
    return fuse_all(lips)


# ----------------------------------------------------------------------------
# Base
# ----------------------------------------------------------------------------


def make_base():
    r = R_CORNER - WALL - CLR
    base = rbox(WALL + CLR, WALL + CLR, 0, W - WALL - CLR, D - WALL - CLR, BASE_T, r)
    adds, cuts = [], []

    # distanziali: sotto H1/H2 portano la PCB, a sinistra arrivano alla stessa quota
    for bx, by in PCB_BOSSES:
        adds.append(cyl(bx, by, Z_BASE - 0.1, 3.5, PCB_STANDOFF + 0.1))
    for bx, by in LEFT_BOSSES:
        adds.append(cyl(bx, by, Z_BASE - 0.1, 3.5, PCB_TOPZ - Z_BASE + 0.1))
    for bx, by in PCB_BOSSES + LEFT_BOSSES:
        cuts.append(cyl(bx, by, -1, 1.7, H))
        cuts.append(Part.makeCone(3.1, 1.7, 1.4, V(bx, by, -0.01)))
        cuts.append(cyl(bx, by, -1, 3.1, 1.0 + 0.01))

    # agganci a scatto sul bordo anteriore (lato TP4056/MT3608): mensola sotto, dente sopra
    yf = PCB_YF
    zb, zt = PCB_Z, PCB_TOPZ
    for hx_pcb in (15.0, 50.0):
        x = px(hx_pcb) - 3.5
        prof = [(yf - 1.65, Z_BASE - 0.1), (yf - 0.15, Z_BASE - 0.1), (yf - 0.15, zb - 1.0),
                (yf + 0.8, zb - 1.0), (yf + 0.8, zb), (yf - 0.15, zb), (yf - 0.15, zt + 0.05),
                (yf + 0.8, zt + 0.05), (yf + 0.8, zt + 0.35), (yf - 0.15, zt + 1.9), (yf - 1.65, zt + 1.9)]
        adds.append(profile_y(prof, x, 7.0))

    # vano batteria con asole per la fascetta in velcro
    b, g = BAT, 0.5
    x0, y0, x1, y1 = b["x"], b["y"], b["x"] + b["l"], b["y"] + b["w"]
    for s in [box(x0 - g - 1.6, y0 - g - 1.6, Z_BASE - 0.1, x1 + g + 1.6, y0 - g, Z_BASE + 5),
              box(x0 - g - 1.6, y1 + g, Z_BASE - 0.1, x1 + g + 1.6, y1 + g + 1.6, Z_BASE + 5),
              box(x0 - g - 1.6, y0 - g - 1.6, Z_BASE - 0.1, x0 - g, y1 + g + 1.6, Z_BASE + 5),
              box(x1 + g, y0 - g - 1.6, Z_BASE - 0.1, x1 + g + 1.6, y1 + g + 1.6, Z_BASE + 5)]:
        adds.append(s)
    for sx in (x0 - 4.0, x1 + 3.0):
        cuts.append(box(sx - 1.2, (y0 + y1) / 2 - 9, -1, sx + 1.2, (y0 + y1) / 2 + 9, BASE_T + 1))

    # piedini adesivi 10 x 1
    for fx, fy in [(16, 12), (W - 16, 12), (16, D - 12), (W - 16, D - 12)]:
        cuts.append(cyl(fx, fy, -0.01, 5.2, 1.0))

    clip = rbox(WALL + CLR, WALL + CLR, -1, W - WALL - CLR, D - WALL - CLR, H, r)
    base = base.fuse(fuse_all(adds).common(clip)).cut(fuse_all(cuts))
    return base.removeSplitter()


def button_wires():
    """Percorso dei fili del pulsante fino a SW0 (fascio WIRE x WIRE).

    A: dal retro del pulsante verso il retro della scocca, fra Nano (sotto) ed encoder 4
    (sopra); B: verso sinistra dietro le cornici OLED e sopra le spine JST; C: giu' fino
    alla spina di SW0. Restituisce (solido, lunghezza dell'asse in mm).
    """
    hw = WIRE / 2
    sx0, sy0, sx1, sy1 = COMP["SW0"]["box"]
    sw_x = px((sx0 + sx1) / 2)
    yb1 = py(sy1) - 0.5                         # dietro: filo sopra la spina di SW0
    yb0 = yb1 - WIRE
    zb1 = Z_TOP_IN - FRAME_H - 0.4              # sotto le cornici degli OLED
    zb0 = zb1 - WIRE
    xa1 = W - WALL - BTN_BODY_L                 # retro del pulsante (fili compresi)
    xa0 = xa1 - WIRE
    plug_top = PCB_TOPZ + 6.0                   # spina JST PH
    a = box(xa0, BTN_Y - hw, BTN_Z - hw, xa1, yb1, BTN_Z + hw)
    corner = box(xa0, yb0, BTN_Z - hw, xa1, yb1, zb1)
    b = box(sw_x - hw, yb0, zb0, xa1, yb1, zb1)
    c = box(sw_x - hw, yb0, plug_top, sw_x + hw, yb1, zb1)
    length = ((yb1 - hw - BTN_Y) + abs((zb1 - hw) - BTN_Z)
              + (xa1 - hw - sw_x) + (zb1 - hw - plug_top))
    return fuse_all([a, corner, b, c]), length


# ----------------------------------------------------------------------------
# Componenti di riferimento
# ----------------------------------------------------------------------------


def make_refs():
    top, bot = {}, {}
    zt = Z_TOP_IN
    Zp = PCB_TOPZ

    # --- PCB v0.3.0 dalle posizioni KiCad ---
    board = pbox(0, 0, PCB_L, PCB_W, PCB_Z, PCB_TOPZ)
    for hx, hy in (H1, H2):
        board = board.cut(cyl(px(hx), py(hy), PCB_Z - 1, 1.6, 5))
    bot["PCB_v0_3_0"] = (board, (0.10, 0.32, 0.20))

    def c_box(ref, z0, z1, shrink=0.0):
        x0, y0, x1, y1 = COMP[ref]["box"]
        return pbox(x0 + shrink, y0 + shrink, x1 - shrink, y1 - shrink, z0, z1)

    # componenti bassi sotto i moduli
    low = [c_box(r, Zp, Zp + 4.0, 0.6) for r in COMP if r[:1] in "RD" or r.startswith("CC") or r in ("Q1", "Q2", "Q3")]
    bot["Passivi"] = (fuse_all(low), (0.80, 0.70, 0.50))

    # TP4056 e MT3608 su pettine con distanziale
    tz = Zp + MOD_GAP
    bot["TP4056"] = (fuse_all([
        c_box("PWM1", tz, tz + 1.2),
        pbox(-USB_OVERHANG, (TP_Y0 + TP_Y1) / 2 - 4.47, 7.3, (TP_Y0 + TP_Y1) / 2 + 4.47, tz + 1.2, tz + 1.2 + 3.26),
        pbox(10, 4, 20, 14, tz + 1.2, tz + 2.8),
    ]), (0.12, 0.30, 0.70))
    mx0, my0, mx1, my1 = COMP["PWM2"]["box"]
    bot["MT3608"] = (fuse_all([
        c_box("PWM2", tz, tz + 1.2),
        pbox(mx0 + 6, my0 + 4, mx0 + 16, my0 + 13, tz + 1.2, tz + 6.5),
        pbox(mx0 + 22, my0 + 4, mx0 + 31, my0 + 12, tz + 1.2, tz + 8.0),
    ]), (0.12, 0.30, 0.70))

    # HC-05: zoccolo 1x6 sul bordo, modulo coricato verso sinistra sopra l'MT3608
    bx0, by0, bx1, by1 = COMP["BT1"]["box"]
    hz = Zp + HC05_Z
    bot["HC-05"] = (fuse_all([
        c_box("BT1", Zp, Zp + SOCKET_H),
        pbox(bx0 - 37.0, by0, bx1 - 1.0, by0 + 16.0, hz, hz + 1.6),
        pbox(bx0 - 33.0, by0 + 1.5, bx0 - 6.0, by0 + 14.5, hz + 1.6, hz + 3.8),
    ]), (0.15, 0.45, 0.25))

    # Arduino Nano su zoccoli, USB verso il bordo
    nx1 = NANO_PIN1[0] + 1.27
    nx0 = NANO_PIN1[0] - 35.56 - 1.27
    rows = [pbox(nx0, yy - 1.27, nx1, yy + 1.27, Zp, Zp + SOCKET_H) for yy in NANO_ROWS]
    ny = sum(NANO_ROWS) / 2
    bot["Arduino_Nano"] = (fuse_all(rows + [
        pbox(0.9, ny - 9.0, 44.1, ny + 9.0, NANO_PCB_Z, NANO_PCB_Z + 1.6),
        pbox(-0.5, ny - 3.9, 8.5, ny + 3.9, NANO_PCB_Z + 1.6, NANO_PCB_Z + 1.6 + 4.0),
        pbox(14.0, ny - 4.0, 30.0, ny + 4.0, NANO_PCB_Z + 1.6, NANO_PCB_Z + 1.6 + 1.8),
    ]), (0.10, 0.30, 0.70))

    # TCA9548A su zoccoli
    ux0, uy0, ux1, uy1 = COMP["U5"]["box"]
    bot["TCA9548A"] = (fuse_all([
        pbox(ux0 + 1, uy0 + 0.5, ux1 - 1, uy0 + 3.0, Zp, Zp + SOCKET_H),
        pbox(ux0 + 1, uy1 - 3.0, ux1 - 1, uy1 - 0.5, Zp, Zp + SOCKET_H),
        pbox(ux0, uy0, ux1, uy1, Zp + SOCKET_H, Zp + SOCKET_H + 1.6),
        pbox(ux0 + 10, uy0 + 7, ux0 + 20, uy0 + 15, Zp + SOCKET_H + 1.6, Zp + SOCKET_H + 2.8),
    ]), (0.10, 0.10, 0.12))

    # elettrolitici
    ex, ey = comp_xy("EC0")
    bot["EC0_1000uF"] = (cyl(px(ex + 1.75), py(ey), Zp, 4.0, EC0_H), (0.15, 0.20, 0.55))
    ex, ey = comp_xy("EC1")
    bot["EC1_47uF"] = (cyl(px(ex + 1.0), py(ey), Zp, 2.5, EC1_H), (0.15, 0.20, 0.55))

    # connettori JST e ingombro di spine e cavi
    jst, cables = [], []
    for r in ["ENC0", "ENC1", "ENC2", "ENC3", "DIS0", "DIS1", "DIS2", "DIS3", "PW0", "SW0"]:
        xh = r[:3] in ("ENC", "DIS")
        jst.append(c_box(r, Zp, Zp + (7.0 if xh else 6.0), 0.5))
        cables.append(c_box(r, Zp + (7.0 if xh else 6.0), Zp + (JST_KEEPOUT if xh else PH_KEEPOUT), 0.5))
    bot["Connettori_JST"] = (fuse_all(jst), (0.93, 0.92, 0.88))
    bot["Cavi_JST_ingombro"] = (fuse_all(cables), (0.85, 0.55, 0.10))
    bot["Fili_pulsante_ingombro"] = (button_wires()[0], (0.95, 0.35, 0.10))

    b = BAT
    bot["Batteria_LiPo"] = (rbox(b["x"], b["y"], Z_BASE, b["x"] + b["l"], b["y"] + b["w"], Z_BASE + b["t"], 2.0), (0.75, 0.75, 0.78))

    # --- sul guscio ---
    for i, cx in enumerate(CH_X):
        n = i + 1
        kz1 = zt - EC11_BODY_H
        ky0 = KNOB_Y - KY_ENC_FROM_FRONT
        top[f"KY040_{n}"] = (fuse_all([
            box(cx - KY_W / 2, ky0, kz1 - 1.6, cx + KY_W / 2, ky0 + KY_L, kz1),
            box(cx - 6.2, KNOB_Y - 6.2, kz1, cx + 6.2, KNOB_Y + 6.2, zt),
            cyl(cx, KNOB_Y, zt, 3.5, 7.0),
            cyl(cx, KNOB_Y, zt + 7.0, 3.0, SHAFT_ABOVE),
        ]), (0.10, 0.10, 0.12))
        # fili saldati sotto ai pin tagliati a filo (niente pettine a 90 gradi)
        top[f"KY040_{n}_fili"] = (box(cx - 7.0, ky0 + KY_L - 4.0, kz1 - 1.6 - 2.5, cx + 7.0, ky0 + KY_L + 3.0, kz1 - 1.6), (0.85, 0.55, 0.10))
        top[f"Dado_M7_{n}"] = (cyl(cx, KNOB_Y, H, 5.0, 2.0).cut(cyl(cx, KNOB_Y, H - 1, 3.5, 4)), (0.7, 0.7, 0.72))
        g = OLED_GLASS
        gx = cx + OLED_GLASS_DX
        top[f"OLED_{n}"] = (fuse_all([
            box(cx - OLED_L / 2, OLED_Y - OLED_WD / 2, zt - OLED_PCB_T, cx + OLED_L / 2, OLED_Y + OLED_WD / 2, zt),
            box(gx - g[0] / 2, OLED_Y - g[1] / 2, zt, gx + g[0] / 2, OLED_Y + g[1] / 2, zt + g[2]),
        ]), (0.12, 0.25, 0.65))
        top[f"OLED_{n}_fili"] = (box(cx - OLED_L / 2 + 0.6, OLED_Y - 5.2, zt - OLED_PCB_T - 4.0, cx - OLED_L / 2 + 4.0, OLED_Y + 5.2, zt - OLED_PCB_T), (0.85, 0.55, 0.10))
        aw, ad = OLED_ACTIVE
        zpx = zt + g[2] + 0.005
        bar = box(gx - aw / 2 + 0.5, OLED_Y - ad / 2 + 0.6, zpx, gx - aw / 2 + 0.5 + (aw - 1) * (0.25 + 0.18 * i), OLED_Y - ad / 2 + 1.8, zpx + 0.01)
        txt = text_solid(f"CH{n}", 2.4, gx - aw / 2 + 0.5, OLED_Y + 1.0, zpx, 0.01)
        top[f"Schermo_{n}"] = (fuse_all([bar] + ([txt] if txt else [])), (0.92, 0.95, 1.0))
        kn0, kh, kr = H + 1.0, 12.0, 7.5
        knob = cyl(cx, KNOB_Y, kn0, kr, kh)
        e = [ed for ed in knob.Edges if abs(ed.BoundBox.ZMin - (kn0 + kh)) < 1e-6]
        knob = knob.makeFillet(1.5, e)
        knob = knob.cut(cyl(cx, KNOB_Y, kn0 - 1, 5.2, 4.0))
        knob = knob.cut(cyl(cx, KNOB_Y, kn0, 3.05, kh - 1.5))
        line = box(cx - 0.6, KNOB_Y + 2.2, kn0 + kh - 0.5, cx + 0.6, KNOB_Y + 6.2, kn0 + kh + 0.02)
        top[f"Manopola_{n}"] = (knob.cut(line), (0.09, 0.09, 0.10))
        top[f"Indice_{n}"] = (box(cx - 0.6, KNOB_Y + 2.2, kn0 + kh - 0.5, cx + 0.6, KNOB_Y + 6.2, kn0 + kh - 0.05), (0.95, 0.95, 0.93))

    # pulsante di accensione: fuori flangia e testa, dentro dado e corpo con i fili
    xw = W - WALL
    top["Pulsante_esterno"] = (fuse_all([
        xcyl(W, BTN_Y, BTN_Z, BTN_FLANGE_D / 2, BTN_FLANGE_H),
        xcyl(W + BTN_FLANGE_H, BTN_Y, BTN_Z, BTN_CAP_D / 2, BTN_CAP_H),
    ]), (0.78, 0.78, 0.80))
    top["Pulsante_interno"] = (fuse_all([
        xcyl(xw - BTN_NUT_H, BTN_Y, BTN_Z, BTN_NUT_AC / 2, BTN_NUT_H),
        xcyl(xw - BTN_BODY_L, BTN_Y, BTN_Z, BTN_BODY_D / 2, BTN_BODY_L),
        xcyl(xw - 0.01, BTN_Y, BTN_Z, BTN_HOLE / 2 - 0.15, WALL + 0.02),
    ]), (0.78, 0.78, 0.80))
    return top, bot


# ----------------------------------------------------------------------------
# Controlli, export
# ----------------------------------------------------------------------------
SKIP_CHECK = ("Schermo", "Indice")


def sweep_down(shape, length=80.0):
    """Volume spazzato da `shape` che scende (= guscio che si chiude dall'alto)."""
    parts = [shape]
    for f in shape.Faces:
        try:
            u0, u1, v0, v1 = f.ParameterRange
            nz = f.normalAt((u0 + u1) / 2, (v0 + v1) / 2).z
        except Exception:
            continue
        if nz < -0.01:
            parts.append(f.extrude(App.Vector(0, 0, -length)))
    return parts


def check(shell, base, top, bot):
    issues, gaps, closing = [], [], []

    def vol(a, b):
        try:
            return a.common(b).Volume
        except Exception:
            return -1

    # 1) compenetrazioni a scocca chiusa
    for n, (s, _) in top.items():
        if n.startswith(SKIP_CHECK):
            continue
        if vol(s, base) > 0.01:
            issues.append(("base", n, vol(s, base)))
        for m, (t, _) in bot.items():
            v = vol(s, t)
            if v > 0.01:
                issues.append((n, m, v))
            elif not n.startswith(("Manopola", "Dado", "Pulsante_esterno")) and "ingombro" not in m:
                d = s.distToShape(t)[0]
                if d < CLEAR - 0.01:      # gioco minimo richiesto: 1 mm
                    gaps.append((n, m, round(d, 2)))
    for n, (s, _) in {**top, **bot}.items():
        if n.startswith(SKIP_CHECK + ("Dado", "Manopola", "Pulsante")):
            continue
        v = vol(s, shell)
        if v > 0.01:
            issues.append(("guscio", n, v))
    # 2) giochi fra guscio e componenti sulla base (la PCB tocca apposta le colonnine)
    for m, (t, _) in bot.items():
        if m == "PCB_v0_3_0" or "ingombro" in m:
            continue
        d = shell.distToShape(t)[0]
        if d < CLEAR - 0.01:
            gaps.append(("guscio", m, round(d, 2)))
    walls = rbox(0, 0, PCB_Z, W, D, PCB_TOPZ, R_CORNER).cut(
        rbox(WALL, WALL, PCB_Z - 1, W - WALL, D - WALL, PCB_TOPZ + 1, R_CORNER - WALL))
    d = walls.distToShape(box(px(PCB_L), py(0), PCB_Z, px(0), py(PCB_W), PCB_TOPZ))[0]
    if d < CLEAR - 0.01:
        gaps.append(("pareti", "bordo PCB", round(d, 2)))
    for n, (s, _) in bot.items():
        if n == "PCB_v0_3_0":
            continue
        v = vol(s, base)
        if v > 0.01:
            issues.append(("base", n, v))
    v = vol(shell, base)
    if v > 0.01:
        issues.append(("guscio", "base", v))
    # fili del pulsante: non devono attraversare gli altri componenti sulla base
    fili = bot["Fili_pulsante_ingombro"][0]
    for m, (t, _) in bot.items():
        if m in ("Fili_pulsante_ingombro", "Cavi_JST_ingombro"):
            continue
        v = vol(fili, t)
        if v > 0.01:
            issues.append(("Fili_pulsante_ingombro", m, v))
    # 3) chiusura: il guscio (con encoder, display, pulsante) scende dall'alto sulla base
    # (i fili del pulsante sono flessibili e seguono il guscio: niente controllo in chiusura)
    moving = [("guscio", shell)] + [(n, s) for n, (s, _) in top.items()
                                    if not n.startswith(SKIP_CHECK + ("Manopola", "Dado", "Pulsante_esterno", "Indice"))]
    for m, (t, _) in list(bot.items()) + [("base", (base, None))]:
        if m == "Fili_pulsante_ingombro":
            continue
        for piece in sweep_down(t):
            bb = piece.BoundBox
            for n, s in moving:
                if not bb.intersect(s.BoundBox):
                    continue
                v = vol(piece, s)
                if v > 0.01:
                    closing.append((n, m, round(v, 2)))
    closing = sorted(set(closing))
    return issues, sorted(gaps, key=lambda g: g[2]), closing


def export_stl(shape, path, fine=0.03):
    try:
        import MeshPart
        MeshPart.meshFromShape(Shape=shape, LinearDeflection=fine, AngularDeflection=0.15, Relative=False).write(path)
    except Exception:
        shape.exportStl(path)


def build():
    shell = make_shell()
    base = make_base()
    top, bot = make_refs()
    issues, gaps, closing = check(shell, base, top, bot)
    fili, fili_len = button_wires()
    # minimo gioco dei fili verso guscio, pezzi del guscio e moduli (JST esclusi: ci arrivano)
    others = [shell] + [s for n, (s, _) in top.items() if not n.startswith(SKIP_CHECK + ("Pulsante",))] + \
             [s for n, (s, _) in bot.items() if n not in ("Fili_pulsante_ingombro", "Cavi_JST_ingombro", "Connettori_JST")]
    fili_gap = min(fili.distToShape(o)[0] for o in others)
    # scocca aperta "a libro": guscio capovolto dietro la base, cerniera sul bordo posteriore
    sx0, sy0, sx1, sy1 = COMP["SW0"]["box"]
    sw = V(px((sx0 + sx1) / 2), py((sy0 + sy1) / 2), PCB_TOPZ + 6.0)
    btn_open = V(W - WALL - BTN_BODY_L, 2 * D - BTN_Y, H - BTN_Z)
    open_len = (btn_open - sw).Length
    wire_need = math.ceil((max(fili_len, open_len) + WIRE_SPARE) / 10.0) * 10
    nano_gap = shell.distToShape(bot["Arduino_Nano"][0])[0]

    doc = App.newDocument("KLoud_Scocca")
    g_print = doc.addObject("App::DocumentObjectGroup", "Da_stampare")
    g_ref = doc.addObject("App::DocumentObjectGroup", "Riferimento")
    colors, side = {}, {}

    def add(name, shape, color, group, where):
        o = doc.addObject("Part::Feature", name)
        o.Shape = shape
        group.addObject(o)
        colors[o.Name] = color
        side[o.Name] = where
        if App.GuiUp:
            o.ViewObject.ShapeColor = color
            if "fili" in name or "ingombro" in name:
                o.ViewObject.Transparency = 60
        return o

    add("Guscio", shell, (0.11, 0.11, 0.12), g_print, "top")
    add("Base", base, (0.22, 0.22, 0.24), g_print, "bot")
    for n, (s, c) in top.items():
        add(n, s, c, g_ref, "top")
    for n, (s, c) in bot.items():
        add(n, s, c, g_ref, "bot")
    doc.recompute()

    os.makedirs(os.path.join(OUT, "stl"), exist_ok=True)
    doc.saveAs(os.path.join(OUT, "K-Loud_scocca.FCStd"))
    shell.exportStep(os.path.join(OUT, "K-Loud_guscio.step"))
    base.exportStep(os.path.join(OUT, "K-Loud_base.step"))
    s_print = shell.copy()
    s_print.rotate(V(W / 2, D / 2, H / 2), V(1, 0, 0), 180)
    s_print.translate(V(0, 0, -s_print.BoundBox.ZMin))
    export_stl(s_print, os.path.join(OUT, "stl", "K-Loud_guscio.stl"))
    export_stl(base, os.path.join(OUT, "stl", "K-Loud_base.stl"))

    render_dir = os.environ.get("KLOUD_RENDER_DIR")
    if render_dir:
        os.makedirs(render_dir, exist_ok=True)
        meta = {}
        for o in doc.Objects:
            if o.TypeId == "Part::Feature":
                export_stl(o.Shape, os.path.join(render_dir, o.Name + ".stl"), 0.05)
                meta[o.Name] = {"color": colors[o.Name], "side": side[o.Name]}
        with open(os.path.join(render_dir, "meta.json"), "w") as f:
            json.dump(meta, f)
        with open(os.path.join(render_dir, "dims.json"), "w") as f:
            json.dump([W, D, H], f)

    report = {
        "pcb": "v0.3.0 %.1f x %.1f mm" % (PCB_L, PCB_W),
        "esterno_mm": [W, D, H],
        "interno_utile_mm": [round(W - 2 * WALL, 1), round(D - 2 * WALL, 1), round(Z_TOP_IN - Z_BASE, 1)],
        "usb_c_centro_mm": {"y": round(USB_Y, 2), "z": round(USB_Z, 2)},
        "pulsante_centro_mm": {"y": round(BTN_Y, 2), "z": round(BTN_Z, 2)},
        "usb_nano_foro": NANO_USB_PORT,
        "usb_nano_centro_mm": {"y": round(NANO_USB_Y, 2), "z": round(NANO_USB_Z, 2)},
        "gioco_guscio_arduino_nano_mm": round(nano_gap, 2),
        "fili_pulsante_mm": {
            "percorso": round(fili_len, 1),
            "scocca_aperta_a_libro": round(open_len, 1),
            "lunghezza_consigliata": wire_need,
            "gioco_minimo": round(fili_gap, 2),
        },
        "volume_guscio_cm3": round(shell.Volume / 1000, 1),
        "volume_base_cm3": round(base.Volume / 1000, 1),
        "guscio_valido": shell.isValid(),
        "base_valida": base.isValid(),
        "interferenze": [(a, b, round(v, 2)) for a, b, v in issues],
        "giochi_sotto_1mm": gaps,
        "urti_in_chiusura": closing,
    }
    with open(os.path.join(OUT, "check_report.json"), "w") as f:
        json.dump(report, f, indent=2)
    print(json.dumps(report, indent=2))
    return doc


build()
