"""Crée le masque du pilote, exporté en maillage Blender modifiable et en OBJ pour Unity."""
import math
import sys
from pathlib import Path

import bpy

# Trois anneaux décalés donnent des facettes nettes et gardent le modèle lisible en vue de dessus.
out = Path(sys.argv[-1])
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
vertices, faces = [], []
for z, radius, depth in [(-0.45, 0.43, 0.38), (0.03, 0.65, 0.49), (0.48, 0.44, 0.34)]:
    for i in range(8):
        angle = math.tau * (i + 0.5) / 8
        vertices.append((math.cos(angle) * radius, math.sin(angle) * depth, z))
for ring in (0, 8):
    for i in range(8):
        j = (i + 1) % 8
        faces.append((ring + i, ring + j, ring + 8 + j, ring + 8 + i))
faces.extend((tuple(reversed(range(8))), tuple(range(16, 24))))
mesh = bpy.data.meshes.new("Masque facetté")
mesh.from_pydata(vertices, [], faces)
mesh.update()
obj = bpy.data.objects.new("Masque", mesh)
bpy.context.collection.objects.link(obj)
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.wm.save_as_mainfile(filepath=str(out / "ArtSource" / "Masque.blend"))
bpy.ops.wm.obj_export(filepath=str(out / "Assets" / "DiceMayhem" / "Art" / "Masque.obj"),
                      export_materials=False)

