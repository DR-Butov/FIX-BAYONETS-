"""Puts a gun (tools/extract_gun_ref.py) into the stab scene as a reference to fit a bayonet model on.

Run headless from Blender 5.3; saves the scene in place:
  blender -b assets_private/blender/bayonet_stab.blend --python tools/add_gun_reference.py -- <gun json> <object name> <x> <y> <z>

The gun's "weapon" space (Unity: right +x, forward -y, up +z) is laid out in Blender with forward +y and up +z, the
same as the stab rig: a Unity point (x, y, z) goes to (x, -y, z), placed at the given location. The barrel's mod_muzzle
point (where the mod hangs a bayonet) becomes an empty <object name>_bayonet_anchor, parented to the gun, with the
point's axes. Run again, it replaces what it added before.
"""
import json
import sys

import bpy
from mathutils import Matrix

# Unity weapon space to this scene's: flip y (a reflection, as any left- to right-handed change).
F = Matrix(((1, 0, 0, 0), (0, -1, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    gun_path, name = args[0], args[1]
    location = tuple(float(v) for v in args[2:5])
    gun = json.load(open(gun_path, encoding="utf8"))

    for obj in list(bpy.data.objects):
        if obj.name == name or obj.name.startswith(name + "_"):
            bpy.data.objects.remove(obj, do_unlink=True)

    verts, faces = [], []
    for part in gun["meshes"]:
        base = len(verts)
        verts += [(x, -y, z) for x, y, z in part["vertices"]]
        # The flip turns the triangles' winding: swap two corners back.
        faces += [(base + a, base + c, base + b) for a, b, c in part["triangles"]]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.validate()
    grey = bpy.data.materials.get("Gun reference") or bpy.data.materials.new("Gun reference")
    mesh.materials.append(grey)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    bpy.context.scene.collection.objects.link(obj)

    muzzles = gun.get("mod_muzzles") or []
    if muzzles:
        anchor = bpy.data.objects.new(name + "_bayonet_anchor", None)
        anchor.empty_display_type = "ARROWS"
        anchor.empty_display_size = 0.05
        anchor.parent = obj
        anchor.matrix_parent_inverse = Matrix.Identity(4)
        # The point's frame in Unity weapon space, flipped like the mesh on both sides (F M F) to stay a rotation.
        anchor.matrix_basis = F @ Matrix(muzzles[-1]) @ F
        bpy.context.scene.collection.objects.link(anchor)
    bpy.ops.wm.save_mainfile()
    print(f"@@ {name}: {len(verts)} vertices at {location}; anchor {'yes' if muzzles else 'none'}")


main()
