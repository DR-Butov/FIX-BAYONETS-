"""Makes the Blender scene for animating the bayonet stab, from the reference Escape With Pulchra's tools build.

Run headless from Blender 5.3 on that reference (tools there: extract_eft_aim_clips.py, extract_range_weapons.py,
extract_eft_fp_clips.py, extract_eft_hands.py, make_eft_aim_blend.py; run, never edited from here):
  blender -b <eft_reference_full.blend> --python tools/make_stab_scene.py -- <bayonet_ref.json> <out.blend>

Keeps only EFT's first-person rifle rig, EFT_FP_Rifle: the AK-74M's prefab as the game animates it in first person
(its root stands for Base HumanRibcage; the arms from the collarbones; Weapon_root/Weapon_root_anim/weapon), with the
grey gun and the BEAR hands, and its own clips as actions (EFT_FP_Rifle_ak74m_idle_armed, _fire, ...). The armature
is moved to the origin (its bones' local motion is what the game plays, so its place in the scene does not matter).
Adds the 6Kh5 bayonet (from tools/extract_bayonet_ref.py) on the "weapon" bone where the mod puts it, and a new
action Bayonet_Stab: the idle clip's first pose keyed at frames 0 and 30 (30 fps), the start to animate from.
"""
import json
import sys

import bpy
from mathutils import Matrix

RIG = "EFT_FP_Rifle"
IDLE = "EFT_FP_Rifle_ak74m_idle_armed"
STAB = "Bayonet_Stab"
FPS = 30
LENGTH = 30


def on_bone(obj, arm, bone_name):
    """As make_eft_aim_blend.py: obj's own space is the bone's (a bone child otherwise sits at the bone's tail)."""
    obj.parent = arm
    obj.parent_type = "BONE"
    obj.parent_bone = bone_name
    obj.matrix_parent_inverse = Matrix.Translation((0, -arm.data.bones[bone_name].length, 0))


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    bayonet_path, out_path = args[0], args[1]
    bayonet = json.load(open(bayonet_path, encoding="utf8"))

    arm = bpy.data.objects[RIG]
    keep = {arm} | {o for o in bpy.data.objects if o.parent == arm}
    for obj in list(bpy.data.objects):
        if obj not in keep:
            bpy.data.objects.remove(obj, do_unlink=True)
    for action in list(bpy.data.actions):
        if not action.name.startswith(RIG + "_"):
            bpy.data.actions.remove(action)
    arm.location = (0, 0, arm.location.z)

    # The bayonet, in the gun's "weapon" space like the gun mesh (Unity x, y, z is Blender x, z, y).
    mesh = bpy.data.meshes.new("Bayonet_6Kh5")
    mesh.from_pydata([(x, z, y) for x, y, z in bayonet["vertices"]], [],
                     [(a, c, b) for a, b, c in bayonet["triangles"]])
    mesh.validate()
    steel = bpy.data.materials.new("Bayonet reference")
    steel.diffuse_color = (0.75, 0.75, 0.8, 1)
    mesh.materials.append(steel)
    obj = bpy.data.objects.new("Bayonet_6Kh5", mesh)
    bpy.context.scene.collection.objects.link(obj)
    on_bone(obj, arm, "weapon")

    # The action to animate: the idle clip's first pose on every bone, keyed at the start and the end, so the stab
    # starts and ends at rest.
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = 0
    scene.frame_end = LENGTH
    arm.animation_data_create()
    arm.animation_data.action = bpy.data.actions[IDLE]
    scene.frame_set(0)
    pose = {b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.rotation_euler.copy()) for b in arm.pose.bones}
    stab = bpy.data.actions.new(STAB)
    stab.use_fake_user = True
    arm.animation_data.action = stab
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")
    for frame in (0, LENGTH):
        for b in arm.pose.bones:
            loc, quat, eul = pose[b.name]
            b.location, b.rotation_quaternion, b.rotation_euler = loc, quat, eul
            b.keyframe_insert("location", frame=frame)
            b.keyframe_insert("rotation_quaternion" if b.rotation_mode == "QUATERNION" else "rotation_euler", frame=frame)
    bpy.ops.object.mode_set(mode="OBJECT")
    scene.frame_set(0)

    bpy.ops.wm.save_as_mainfile(filepath=out_path)
    print("@@" + json.dumps({"rig": RIG, "objects": sorted(o.name for o in bpy.data.objects),
                             "actions": sorted(a.name for a in bpy.data.actions), "stab": STAB,
                             "frames": [0, LENGTH], "fps": FPS}))


main()
