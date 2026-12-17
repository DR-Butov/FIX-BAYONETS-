"""Exports a bayonet model for the Unity prefab, in the space of the barrel's bayonet anchor as placed in the scene.

Run headless from Blender 5.3 on the stab scene:
  blender -b assets_private/blender/bayonet_stab.blend --python tools/export_bayonet_mesh.py -- <mesh object> <anchor empty> <out.json>

The user places the bayonet on the reference gun (tools/add_gun_reference.py); its vertices are taken in the anchor's
space and turned into Unity's (the anchor's frame is the gun's mod_muzzle point: right +x, back +y, up +z in Unity; in
the scene forward is +y, so Unity (x, y, z) = (x, -y, z)). In game the mod makes the knife's blade node coincide with the
anchor (offsets.json, computed for this), so the model sits exactly as placed. Per corner (loop): position, normal, uv;
corners equal in all three are merged. The y flip turns the winding, so two corners of every triangle are swapped.
"""
import json
import sys

import bpy


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    obj, anchor, out_path = bpy.data.objects[args[0]], bpy.data.objects[args[1]], args[2]
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = obj.evaluated_get(depsgraph)
    mesh = evaluated.to_mesh()
    mesh.calc_loop_triangles()
    to_anchor = anchor.matrix_world.inverted() @ obj.matrix_world
    normal_matrix = to_anchor.to_3x3().inverted().transposed()
    uv = mesh.uv_layers.active.data
    corner_normals = mesh.corner_normals

    index = {}
    positions, normals, uvs, triangles = [], [], [], []
    for tri in mesh.loop_triangles:
        corners = []
        for loop in tri.loops:
            p = to_anchor @ mesh.vertices[mesh.loops[loop].vertex_index].co
            n = (normal_matrix @ corner_normals[loop].vector).normalized()
            u = uv[loop].uv
            key = (round(p.x, 6), round(p.y, 6), round(p.z, 6), round(n.x, 4), round(n.y, 4), round(n.z, 4),
                   round(u.x, 6), round(u.y, 6))
            if key not in index:
                index[key] = len(positions)
                positions.append([p.x, -p.y, p.z])
                normals.append([n.x, -n.y, n.z])
                uvs.append([u.x, u.y])
            corners.append(index[key])
        triangles.append([corners[0], corners[2], corners[1]])
    evaluated.to_mesh_clear()

    json.dump({"source": f"{obj.name} in {anchor.name}", "positions": positions, "normals": normals, "uvs": uvs,
               "triangles": triangles}, open(out_path, "w", encoding="utf8"))
    ys = [p[1] for p in positions]
    print(f"@@ {obj.name}: {len(positions)} vertices, {len(triangles)} triangles; Unity y (back) from {min(ys):.3f} to {max(ys):.3f}")


main()
