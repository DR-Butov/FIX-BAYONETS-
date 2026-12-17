"""A gun as its default preset in the SPT database, for a Blender reference, using Escape With Pulchra's extractor.

Usage (UnityPy 1.25, numpy), on the user's own game files (read only):
  extract_gun_ref.py <EscapeFromTarkov_Data> <SPT database folder> <gun template id> <root name key> <output json>

Runs <pulchra>/tools/extract_range_weapons.py's code without its main() (that file is never edited from here; it calls
main() at import, so its source is executed minus that last call), then its extract() for the given gun. Besides its
meshes and markers (in the gun's "weapon" space, Unity), every mod_muzzle point met while assembling is kept, in order:
the barrel's own is where this mod hangs a bayonet. Output stays in assets_private (gitignored).
"""
import json
import os
import sys

PULCHRA = r"D:\spt_vaib_mods\hideout pulchra\tools\extract_range_weapons.py"


def main():
    data, database, tpl, key, out_path = sys.argv[1:6]
    source = open(PULCHRA, encoding="utf8").read()
    tail = source.rstrip().rsplit("\n", 1)
    if tail[1].strip() != "main()":
        raise SystemExit("the extractor no longer ends with main(): check it before running this")
    ns = {"__name__": "pulchra_extract_range_weapons", "__file__": PULCHRA}
    exec(compile(tail[0], PULCHRA, "exec"), ns)

    muzzles = []
    original_gather = ns["gather"]

    def gather(nodes, out, take_markers, take_meshes):
        for t, matrix in nodes:
            if t.m_GameObject.read().m_Name == "mod_muzzle":
                muzzles.append(matrix.tolist())
        return original_gather(nodes, out, take_markers, take_meshes)

    ns["gather"] = gather
    result = ns["extract"](data, database, tpl, key)
    result["mod_muzzles"] = muzzles
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    json.dump(result, open(out_path, "w", encoding="utf8"))
    print(f"@@ {result['root']}: {len(result['meshes'])} meshes, markers {sorted(result['markers'])}, "
          f"mod_muzzle points {[[round(m[i][3], 3) for i in range(3)] for m in muzzles]}")


if __name__ == "__main__":
    main()
