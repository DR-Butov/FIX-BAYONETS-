"""Puts the plugin's procedural thrust beside the rig in the stab scene, as a reference to animate against.

Run headless from Blender 5.3 on the scene tools/make_stab_scene.py made; saves it in place:
  blender -b assets_private/blender/bayonet_stab.blend --python tools/add_procedural_reference.py

Adds Procedural_Stab, a copy of EFT_FP_Rifle with its gun, hands and bayonet, 0.8 m to its right, playing the action
Procedural_Stab_Reference: the idle pose, with the gun and both arms moved forward together as the plugin moves the
first-person rifle (BayonetStab, ThrustCurve: 0.25 m over 0.35 s, the peak and the hit at 40%; in game the hands
follow the gun by IK, so the arms are moved with it here). The action has a pose marker "hit" at the peak.
Run again, it replaces what it added before; the user's own rig and Bayonet_Stab are not touched.
"""
import bpy
from mathutils import Vector

RIG = "EFT_FP_Rifle"
IDLE = "EFT_FP_Rifle_ak74m_idle_armed"
COPY = "Procedural_Stab"
ACTION = "Procedural_Stab_Reference"
FPS = 30
# The plugin's defaults (Plugin.cs: Thrust distance, Thrust time; StabMath.cs: ThrustCurve.PeakAt).
DISTANCE = 0.25
TOTAL = 0.35
PEAK_AT = 0.4
# The rig's forward: Unity's +z of its root is Blender's +y.
FORWARD = Vector((0.0, 1.0, 0.0))
SIDE_OFFSET = 0.8


def thrust(t):
    """StabMath.cs ThrustCurve.Offset, the same formula."""
    if t <= 0 or t >= TOTAL:
        return 0.0
    peak = TOTAL * PEAK_AT
    if t < peak:
        u = t / peak
        return DISTANCE * (1 - (1 - u) * (1 - u))
    v = (t - peak) / (TOTAL - peak)
    return DISTANCE * (1 - v * v * (3 - 2 * v))


def remove_old():
    for obj in list(bpy.data.objects):
        if obj.name.startswith(COPY):
            bpy.data.objects.remove(obj, do_unlink=True)
    old = bpy.data.actions.get(ACTION)
    if old:
        bpy.data.actions.remove(old)


def main():
    remove_old()
    rig = bpy.data.objects[RIG]
    arm = rig.copy()
    arm.name = COPY
    arm.animation_data_clear()
    arm.location = rig.location + Vector((SIDE_OFFSET, 0, 0))
    bpy.context.scene.collection.objects.link(arm)
    for child in [o for o in bpy.data.objects if o.parent == rig]:
        c = child.copy()
        c.name = child.name.replace(RIG, COPY) if RIG in child.name else f"{COPY}_{child.name}"
        c.parent = arm
        c.parent_type, c.parent_bone = child.parent_type, child.parent_bone
        c.matrix_parent_inverse = child.matrix_parent_inverse.copy()
        for mod in c.modifiers:
            if mod.type == "ARMATURE" and mod.object == rig:
                mod.object = arm   # the hands are skinned: they must follow the copy, not the user's rig
        bpy.context.scene.collection.objects.link(c)

    scene = bpy.context.scene
    arm.animation_data_create()
    arm.animation_data.action = bpy.data.actions[IDLE]
    scene.frame_set(0)
    idle = {b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.rotation_euler.copy()) for b in arm.pose.bones}
    action = bpy.data.actions.new(ACTION)
    action.use_fake_user = True
    arm.animation_data.action = action

    # The bones that carry everything: the top of the gun's chain and of each arm (their parent, the rig's root, stays).
    movers = [b for b in arm.pose.bones if b.parent is None or b.parent.parent is None]
    movers = [b for b in movers if b.name == "Weapon_root" or "Collarbone" in b.name]
    last = int(TOTAL * FPS) + 1
    for frame in range(0, last + 1):
        d = thrust(frame / FPS)
        for b in arm.pose.bones:
            loc, quat, eul = idle[b.name]
            b.location, b.rotation_quaternion, b.rotation_euler = loc, quat, eul
            if b in movers:
                # location is in the bone's rest frame: take the armature-space step into it.
                b.location = loc + b.bone.matrix_local.to_3x3().inverted() @ (FORWARD * d)
            b.keyframe_insert("location", frame=frame)
            b.keyframe_insert("rotation_quaternion" if b.rotation_mode == "QUATERNION" else "rotation_euler", frame=frame)
    marker = action.pose_markers.new("hit")
    marker.frame = round(TOTAL * PEAK_AT * FPS)
    scene.frame_set(0)
    bpy.ops.wm.save_mainfile()
    print(f"@@ {COPY}: moved {[b.name for b in movers]}, frames 0-{last}, hit marker at {marker.frame}, peak {DISTANCE} m")


main()
