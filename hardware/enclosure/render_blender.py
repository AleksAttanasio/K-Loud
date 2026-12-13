"""Render della scocca K-Loud con Blender (Cycles).

Prima esporta le mesh con FreeCAD:
  KLOUD_RENDER_DIR=/percorso/render freecadcmd -c "exec(open('kloud_enclosure.py').read())"
poi:
  Blender -b -P render_blender.py -- /percorso/render ../../docs/images/scocca
"""

import json
import math
import os
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SRC = argv[0]
OUTDIR = os.path.abspath(argv[1])   # Blender risolve i relativi in modo diverso
os.makedirs(OUTDIR, exist_ok=True)
meta = json.load(open(os.path.join(SRC, "meta.json")))

W, D, H = json.load(open(os.path.join(SRC, "dims.json")))  # scritto da kloud_enclosure.py


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 160
    sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = 1800, 1200
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
    sc.unit_settings.scale_length = 0.001
    world = bpy.data.worlds.new("w")
    sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.93, 0.91, 0.88, 1)
    bg.inputs[1].default_value = 0.35
    return sc


def mat(name, color, rough=0.55, metal=0.0, emit=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    if emit:
        p.inputs["Emission Color"].default_value = (*color, 1)
        p.inputs["Emission Strength"].default_value = emit
    return m


def load(name, offset=(0, 0, 0)):
    bpy.ops.wm.stl_import(filepath=os.path.join(SRC, name + ".stl"))
    o = bpy.context.selected_objects[0]
    o.name = name
    o.location = Vector(offset)
    c = meta[name]["color"] or (0.5, 0.5, 0.5)
    if name == "Guscio":
        o.data.materials.append(mat("guscio", (0.035, 0.035, 0.04), 0.62))
    elif name == "Base":
        o.data.materials.append(mat("base", (0.10, 0.10, 0.11), 0.6))
    elif name.startswith("Schermo"):
        o.data.materials.append(mat("pixel", (0.85, 0.92, 1.0), 0.4, emit=2.5))
    elif name.startswith("Indice"):
        o.data.materials.append(mat("indice", (0.92, 0.92, 0.90), 0.4))
    elif name.startswith("Manopola"):
        o.data.materials.append(mat("manopola", (0.05, 0.05, 0.055), 0.45))
    elif name.startswith("OLED"):
        o.data.materials.append(mat("oled", (0.005, 0.005, 0.008), 0.08))
    elif name.startswith(("Dado", "Pulsante")):
        o.data.materials.append(mat("dado", (0.7, 0.7, 0.72), 0.3, 0.9))
    else:
        o.data.materials.append(mat("m_" + name, tuple(c), 0.5))
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))
    return o


def ground(z=0.0):
    bpy.ops.mesh.primitive_plane_add(size=4000, location=(W / 2, D / 2, z))
    g = bpy.context.object
    g.data.materials.append(mat("ground", (0.80, 0.78, 0.74), 0.85))
    return g


def lights(target):
    bpy.ops.object.light_add(type="AREA", location=(target[0] - 250, target[1] - 300, 420))
    k = bpy.context.object
    k.data.energy = 2.2e6
    k.data.size = 300
    k.rotation_euler = (Vector(target) - k.location).to_track_quat("-Z", "Y").to_euler()
    bpy.ops.object.light_add(type="AREA", location=(target[0] + 380, target[1] + 250, 260))
    f = bpy.context.object
    f.data.energy = 7e5
    f.data.size = 400
    f.rotation_euler = (Vector(target) - f.location).to_track_quat("-Z", "Y").to_euler()


def camera(loc, target, lens=70, ortho=None):
    bpy.ops.object.camera_add(location=loc)
    c = bpy.context.object
    c.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    c.data.lens = lens
    c.data.clip_end = 10000
    if ortho:
        c.data.type = "ORTHO"
        c.data.ortho_scale = ortho
    bpy.context.scene.camera = c
    return c


def render(name):
    bpy.context.scene.render.filepath = os.path.join(OUTDIR, name + ".png")
    bpy.ops.render.render(write_still=True)


SKIP = ("dupont", "fili", "ingombro")


def visible(n, show_dupont=False):
    return show_dupont or not any(s in n.lower() for s in SKIP)


# 1. vista principale, montato
sc = reset()
for n in meta:
    if visible(n):
        load(n)
ground()
lights((W / 2, D / 2, 20))
camera((W / 2 + 200, -250, 210), (W / 2 + 8, D / 2, 8), lens=60)
render("01_assemblato")

# 2. vista dall'alto
camera((W / 2, D / 2, 900), (W / 2, D / 2, 0), ortho=205)
render("02_dall_alto")

# 3. esploso: guscio sollevato, base con tutti i moduli
sc = reset()
LIFT = 70
for n, m in meta.items():
    if not visible(n):
        continue
    load(n, (0, 0, LIFT) if m["side"] == "top" else (0, 0, 0))
ground()
lights((W / 2, D / 2, 60))
camera((W / 2 + 230, -300, 260), (W / 2 + 10, D / 2, 40), lens=50)
render("03_esploso")

# 4. guscio visto da sotto: cornici a scatto degli OLED, colonnine, guide
sc = reset()
for n, m in meta.items():
    if m["side"] == "top" and visible(n) and not n.startswith(("Manopola", "Indice", "Dado", "Schermo")):
        o = load(n)
        o.rotation_euler = (math.pi, 0, 0)
        o.location = (0, D, H)
ground()
lights((W / 2, D / 2, 30))
camera((W / 2 - 40, -120, 330), (W / 2, D / 2, 8), lens=50)
render("04_guscio_interno")

# 5. base popolata, con gli ingombri dei Dupont (arancio trasparente)
sc = reset()
for n, m in meta.items():
    if m["side"] == "bot":
        o = load(n)
        if any(k in n.lower() for k in SKIP):
            mt = mat("dupont", (1.0, 0.55, 0.1), 0.5)
            mt.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.35
            o.data.materials.clear()
            o.data.materials.append(mt)
ground()
lights((W / 2, D / 2, 10))
camera((W / 2 + 140, -170, 230), (W / 2 + 25, D / 2, 5), lens=55)
render("05_base")
