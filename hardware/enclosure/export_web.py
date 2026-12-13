"""Modello 3D della scocca per la documentazione (glTF binario con compressione Draco).

Prima esporta le mesh con FreeCAD:
  KLOUD_RENDER_DIR=/percorso/render freecadcmd -c "exec(open('kloud_enclosure.py').read())"
poi:
  Blender -b -P export_web.py -- /percorso/render ../../docs/images/scocca/k-loud-scocca.glb

Il file ha due nodi, "top" (guscio e cio' che porta: encoder, display, pulsante, manopole)
e "bot" (base, PCB, moduli, batteria): il visualizzatore (docs/javascripts/enclosure3d.js)
li separa per la vista esplosa. Gli ingombri dei fili hanno "fili" o "ingombro" nel nome.
Unita': mm, con Y verso l'alto (convenzione glTF).
"""

import json
import math
import os
import sys

import bpy

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SRC, OUT = argv[0], os.path.abspath(argv[1])
meta = json.load(open(os.path.join(SRC, "meta.json")))

bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, color, rough=0.55, metal=0.0, emit=0.0, alpha=1.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    if emit:
        p.inputs["Emission Color"].default_value = (*color, 1)
        p.inputs["Emission Strength"].default_value = emit
    if alpha < 1:
        p.inputs["Alpha"].default_value = alpha
        m.blend_method = "BLEND"
    return m


def material_for(name, color):
    """Stessi materiali di render_blender.py; gli ingombri in arancio trasparente."""
    low = name.lower()
    if "fili" in low or "ingombro" in low:
        return mat("ingombro", (1.0, 0.45, 0.08), 0.5, alpha=0.45)
    if name == "Guscio":
        return mat("guscio", (0.035, 0.035, 0.04), 0.62)
    if name == "Base":
        return mat("base", (0.10, 0.10, 0.11), 0.6)
    if name.startswith("Schermo"):
        return mat("pixel", (0.85, 0.92, 1.0), 0.4, emit=2.5)
    if name.startswith("Indice"):
        return mat("indice", (0.92, 0.92, 0.90), 0.4)
    if name.startswith("Manopola"):
        return mat("manopola", (0.05, 0.05, 0.055), 0.45)
    if name.startswith("OLED"):
        return mat("oled", (0.005, 0.005, 0.008), 0.08)
    if name.startswith(("Dado", "Pulsante")):
        return mat("dado", (0.7, 0.7, 0.72), 0.3, 0.9)
    return mat("m_" + name, tuple(color or (0.5, 0.5, 0.5)), 0.5)


groups = {}
for side in ("top", "bot"):
    g = bpy.data.objects.new(side, None)
    bpy.context.scene.collection.objects.link(g)
    groups[side] = g

for name, m in meta.items():
    bpy.ops.wm.stl_import(filepath=os.path.join(SRC, name + ".stl"))
    o = bpy.context.selected_objects[0]
    o.name = o.data.name = name
    o.data.materials.append(material_for(name, m["color"]))
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
    o.parent = groups[m["side"]]

os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.gltf(
    filepath=OUT,
    export_format="GLB",
    export_yup=True,
    export_apply=True,
    export_draco_mesh_compression_enable=True,
    export_draco_mesh_compression_level=7,
    export_draco_position_quantization=14,
    export_draco_normal_quantization=10,
)
print("GLB:", OUT, round(os.path.getsize(OUT) / 1e6, 2), "MB")
