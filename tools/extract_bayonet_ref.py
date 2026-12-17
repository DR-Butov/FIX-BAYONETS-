"""The 6Kh5 bayonet's mesh as it sits on the AK-74M, in the gun's "weapon" space (Unity), for tools/make_stab_scene.py.

Usage (UnityPy 1.25, numpy), on the user's own game files (read only):
  extract_bayonet_ref.py <offsets.json> <output json>

Chain, as the plugin builds it: the AK-74M's mod_muzzle point (the gun's axes), the bayonet bone at it, the knife
model's root under it at the placement (offsets.json, the AK-74M entry) turned by the game's Euler(90, 0, 0), the
blade mesh at its rest pose in the knife model. Output stays in assets_private (gitignored).
"""
import json
import os
import sys

import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from place_bayonet import H, find, rx, ry, rz  # noqa: E402

W = "D:/SPT/EscapeFromTarkov_Data/StreamingAssets/Windows"
AK74M = "5ac4cd105acfc40016339859"
GUN = "assets/content/weapons/ak74m/weapon_izhmash_ak74m_545x39_container.bundle"
KNIFE = "assets/content/weapons/6x5/weapon_izhmash_6x5_container.bundle"
MESH_NODE = "weapon_izhmash_6x5_LOD0"


def model_root(env):
    for o in env.objects:
        if o.type.name == "Transform":
            t = o.read()
            name = t.m_GameObject.read().m_Name
            if t.m_Father.path_id == 0 and name.endswith(".generated") and "simple" not in name:
                return t
    raise SystemExit("no model root")


def load(key):
    manifest = json.load(open(os.path.join(W, "Windows.json"), encoding="utf8"))
    deps = [d for d in manifest.get(key, {}).get("Dependencies", []) if d not in ("shaders", "cubemaps")]
    return UnityPy.load(*[os.path.join(W, x) for x in [key] + deps if os.path.isfile(os.path.join(W, x))])


def main():
    offsets_path, out_path = sys.argv[1], sys.argv[2]
    o = json.load(open(offsets_path, encoding="utf8"))[AK74M]

    gun = model_root(UnityPy.load(os.path.join(W, GUN)))
    weapon = find(gun, np.eye(4), "weapon")
    muzzle = find(gun, np.eye(4), "mod_muzzle")
    muzzle_in_weapon = np.linalg.inv(weapon) @ muzzle

    env = load(KNIFE)
    knife = model_root(env)
    node = find(knife, np.eye(4), MESH_NODE)
    verts = tris = None
    for obj in env.objects:
        if obj.type.name != "MeshFilter":
            continue
        mf = obj.read()
        if mf.m_GameObject.read().m_Name != MESH_NODE or mf.m_Mesh.path_id == 0:
            continue
        handler = MeshHandler(mf.m_Mesh.read())
        handler.process()
        verts = np.array(handler.m_Vertices, dtype=float).reshape(-1, 3)
        tris = np.array([list(map(int, t)) for sub in handler.get_triangles() for t in sub], dtype=int)
        break
    if verts is None:
        raise SystemExit("no bayonet mesh")

    placement = H(ry(o["ry"]) @ rx(o["rx"]) @ rz(o["rz"]), (o["px"], o["py"], o["pz"]))
    chain = muzzle_in_weapon @ placement @ H(rx(90)) @ node
    v = (chain @ np.c_[verts, np.ones(len(verts))].T).T[:, :3]
    json.dump({"placement": o, "vertices": v.round(6).tolist(), "triangles": tris.tolist(),
               "muzzle_in_weapon": muzzle_in_weapon[:3, 3].round(5).tolist()}, open(out_path, "w"))
    tip = v[np.argmax(verts[:, 2])]
    print(f"@@ bayonet: {len(v)} vertices, {len(tris)} triangles; muzzle at {muzzle_in_weapon[:3, 3].round(3)}, tip at {tip.round(3)} (weapon space)")


if __name__ == "__main__":
    main()
