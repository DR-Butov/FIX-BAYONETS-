"""Exports the stab animation for the plugin: stab_clip.json.

Run headless from Blender 5.3 on the stab scene (assets_private/blender/bayonet_stab.blend):
  blender -b assets_private/blender/bayonet_stab.blend --python tools/export_stab_clip.py -- <out.json> [armature] [action]
Defaults: armature EFT_FP_Rifle, action Bayonet_Stab.

Each track is the bone's change from the clip's first frame, in the rig's space (the armature's space; in game the
first-person rig's root, HandsContainer.WeaponRoot.parent): D(f) = W(f) W(0)^-1. W is the bone's Unity transform in
that space, C M K^-1 C (M the pose bone's armature matrix, C the y/z swap, K the bone's own turn from
make_eft_aim_blend.py), so D(f) = C M(f) M(0)^-1 C and K cancels. Stored as position and quaternion (x, y, z, w).

Tracks: the gun (from the "weapon" bone, played on WeaponRootAnim) and both upper arms (played on the weapon rig's
upper arms, which the game copies onto the body before the hand IK). Trailing frames where no track moves are cut.
The hit: a pose marker "hit" of the action, else a timeline marker "hit", else an object named "hit" (an empty or a
sphere put where the blade should strike: the first frame where the bayonet's tip comes within 2 cm of it, the moment
the blade reaches it, else the closest frame; or the object's first keyframe if it is animated), else null (the plugin
takes 40%).
"""
import json
import sys

import bpy
from mathutils import Matrix

C = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
TRACKS = {"Weapon_root_anim": "weapon", "Base HumanLUpperarm": "Base HumanLUpperarm",
          "Base HumanRUpperarm": "Base HumanRUpperarm"}
STILL_METRES = 0.0005
STILL_DEGREES = 0.05


def hit_from_object(arm, first, last):
    """The frame the object "hit" stands for: its first key, or where the bayonet's tip passes closest to it."""
    target = bpy.data.objects.get("hit")
    if target is None:
        return None
    action = target.animation_data.action if target.animation_data else None
    if action is not None:
        return int(action.frame_range[0])
    bayonet = next((o for o in bpy.data.objects if o.parent == arm and "Bayonet" in o.name and o.type == "MESH"), None)
    if bayonet is None:
        print("@@ WARNING object 'hit' found but no bayonet mesh on the rig: no hit frame")
        return None
    scene = bpy.context.scene
    scene.frame_set(first)
    # The tip: the vertex furthest along the rig's forward (Blender +y) at the first frame.
    m = bayonet.matrix_world
    tip = max(bayonet.data.vertices, key=lambda v: (m @ v.co).y).index
    reach = 0.02
    best = None
    for f in range(first, last + 1):
        scene.frame_set(f)
        d = (bayonet.matrix_world @ bayonet.data.vertices[tip].co - target.matrix_world.translation).length
        if d <= reach:
            print(f"@@ hit from object 'hit': frame {f}, the first where the tip is within {reach * 100:.0f} cm ({d * 100:.1f} cm)")
            return f
        if best is None or d < best[1]:
            best = (f, d)
    print(f"@@ hit from object 'hit': frame {best[0]}, the closest (the tip {best[1] * 100:.1f} cm from it)")
    return best[0]


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    out_path = args[0]
    arm = bpy.data.objects[args[1] if len(args) > 1 else "EFT_FP_Rifle"]
    action = bpy.data.actions[args[2] if len(args) > 2 else "Bayonet_Stab"]
    scene = bpy.context.scene
    arm.animation_data_create()
    arm.animation_data.action = action
    start, end = int(action.frame_range[0]), int(action.frame_range[1])

    frames = []
    for f in range(start, end + 1):
        scene.frame_set(f)
        frames.append({name: arm.pose.bones[bone].matrix.copy() for name, bone in TRACKS.items()})
    first = frames[0]
    tracks = {name: [] for name in TRACKS}
    moving = []
    for pose in frames:
        any_moves = False
        for name in TRACKS:
            d = C @ pose[name] @ first[name].inverted() @ C
            p, q = d.to_translation(), d.to_quaternion()
            tracks[name].append([round(p.x, 6), round(p.y, 6), round(p.z, 6),
                                 round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)])
            if p.length > STILL_METRES or q.angle * 57.2958 > STILL_DEGREES:
                any_moves = True
        moving.append(any_moves)
    # Keep up to the first still frame after the last moving one (the clip ends at rest).
    last = max((i for i, m in enumerate(moving) if m), default=0)
    count = min(last + 2, len(frames))
    for name in tracks:
        tracks[name] = tracks[name][:count]

    hit = next((m.frame for m in action.pose_markers if m.name == "hit"), None)
    if hit is None:
        hit = next((m.frame for m in scene.timeline_markers if m.name == "hit"), None)
    if hit is None:
        hit = hit_from_object(arm, start, start + count - 1)
    if hit is not None:
        hit = min(max(hit - start, 0), count - 1)
    warnings = []
    if moving[count - 1]:
        warnings.append("the clip does not end at rest: the gun and arms will jump back when it stops")

    clip = {"fps": scene.render.fps / scene.render.fps_base, "hit": hit, "source": f"{arm.name}/{action.name}",
            "tracks": tracks}
    with open(out_path, "w", encoding="utf8") as f:
        json.dump(clip, f, indent=1)
    peak = max(range(count), key=lambda i: sum(v * v for v in tracks["Weapon_root_anim"][i][:3]))
    for w in warnings:
        print("@@ WARNING " + w)
    print("@@" + json.dumps({"frames": count, "of": len(frames), "fps": clip["fps"], "hit": hit, "peak_frame": peak,
                             "at_peak": {n: tracks[n][peak] for n in tracks}}))


main()
