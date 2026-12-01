"""Forge l'épée d'arcade et exporte le même maillage vers Unity."""

import sys
from pathlib import Path

import bpy


project = Path(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)
vertices, faces = [], []


def section(*profiles):
    """Relie des profils en losange pour créer des reflets sur les biseaux."""
    first = len(vertices)
    for distance, width, thickness in profiles:
        y = -distance
        vertices.extend(((-width, y, 0), (0, y, thickness),
                         (width, y, 0), (0, y, -thickness)))
    faces.append(tuple(range(first, first + 4)))
    for ring in range(first, len(vertices) - 4, 4):
        for side in range(4):
            a = ring + side
            b = ring + (side + 1) % 4
            faces.append((a, a + 4, b + 4, b))
    faces.append(tuple(reversed(range(len(vertices) - 4, len(vertices)))))


# Le pivot est au centre du personnage en jeu. Le -Y de Blender devient le +Z de Unity.
section((0.58, 0.19, 0.16), (0.78, 0.14, 0.12))
section((0.72, 0.12, 0.12), (1.22, 0.13, 0.13))
section((1.08, 0.46, 0.17), (1.34, 0.66, 0.13))
section((1.23, 0.34, 0.16), (3.18, 0.42, 0.13), (3.8, 0.006, 0.008))

mesh = bpy.data.meshes.new("Lame facettée")
mesh.from_pydata(vertices, [], faces)
mesh.update()
assert not mesh.validate(), "Le maillage doit être valide avant l'export."
obj = bpy.data.objects.new("Épée orbitale", mesh)
bpy.context.collection.objects.link(obj)
obj.select_set(True)
bpy.context.view_layer.objects.active = obj

# Le fichier source reste éditable, tandis que Unity importe l'OBJ directement.
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(project / "ArtSource" / "EpeeOrbitale.blend"))
bpy.ops.wm.obj_export(filepath=str(project / "Assets" / "DiceMayhem" / "Art" / "EpeeOrbitale.obj"),
                      export_materials=False)
