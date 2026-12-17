---
tags: [fix-bayonets, animation]
---

# Animating the stab (stage 2)

The scene: `assets_private/blender/bayonet_stab.blend` (Blender 5.3; gitignored, made from the user's own game files).

## What is in it

- `EFT_FP_Rifle`: EFT's own first-person rig of the AK-74M, as the game animates it. Its root stands for the chest (Base HumanRibcage); below it the arms from the collarbones down to the fingers, and `Weapon_root` → `Weapon_root_anim` → `weapon` with the gun's moving parts.
- `EFT_FP_Rifle_Gun` (grey AK-74M), `EFT_FP_Rifle_Hands` (BEAR hands, skinned to the rig), `Bayonet_6Kh5` (the bayonet where the mod puts it, on the `weapon` bone).
- `Procedural_Stab` (0.8 m to the right): a copy of the rig with its gun, hands and bayonet playing **`Procedural_Stab_Reference`**, the plugin's current procedural thrust: gun and arms 0.25 m forward and back over 0.35 s (frames 0-11), the peak and the hit at frame 4 (pose marker `hit`). In game the hands follow the gun by IK, so here the arms move with it. A reference only: the exporter ignores it.
- Actions: the game's own clips for reference (`EFT_FP_Rifle_ak74m_idle_armed`, `_fire`, `_look`, `_patrol`, reloads...), and **`Bayonet_Stab`**, the one to animate: the idle pose keyed at frames 0 and 30, at 30 fps.

## How to animate

1. Open the file, select `EFT_FP_Rifle`, Pose Mode. `Bayonet_Stab` is the active action.
2. Animate between the first and the last frame: the gun through `Weapon_root` (or `Weapon_root_anim`), the arms through their bones. Keep frame 0 and the last frame at the idle pose: the clip is played as a change from the rifle's normal pose, so it must start and end there.
3. Mark the moment of the hit: a pose marker named **`hit`** (Action Editor, Marker → Show Pose Markers, then M and F2), a timeline marker `hit`, or an object named **`hit`** (an empty or sphere) put where the blade should strike: then the hit is the first frame where the bayonet's tip comes within 2 cm of it (the user's sphere: frame 4, tip 1.3 cm from it; on frame 5 the tip passes 1 mm from its centre on the way back). Without any of them the hit falls at 40% of the clip.
4. The length is free: set the scene's end frame to the last frame of the stab. Keep 30 fps.
5. Do not move or rename the armature object or its bones. Save the file in place.

## Exporting and what the game takes from it

```
blender -b assets_private/blender/bayonet_stab.blend --python tools/export_stab_clip.py -- src/client/stab_clip.json
```

The exporter writes three tracks, each the change from the first frame in the rig's space: the gun (from the `weapon` bone) and both upper arms. Trailing frames where nothing moves are cut; the hit comes from the `hit` marker, else 40% of the length. The plugin (client 0.2.0) plays them on the first-person rig before the body takes the rig's upper arms and the hand IK runs: the gun moves as animated, each upper arm turns as animated and turns its elbow's bend goal with it, and the IK puts the forearms and hands on the gun. So the forearms, wrists and fingers come from the game, not from the clip. "Use Blender clip" (F12, Stab) switches back to the procedural thrust.

The user's first clip (2026-12-12): 12 frames after trimming (0.37 s), the gun straight forward 0.249 m at frame 4, left upper arm turned 28 degrees, right 52; no `hit` marker. Shipped as `src/client/stab_clip.json` (the user's own work, not game data).

## How the scene was made

From the repository root, with UnityPy 1.25 and numpy for the Python steps, all read-only on the game files:

```
<pulchra>/tools/extract_eft_aim_clips.py  D:\SPT\EscapeFromTarkov_Data assets_private/blender/eft_aim_clips.json
<pulchra>/tools/extract_eft_fp_clips.py   D:\SPT\EscapeFromTarkov_Data assets_private/blender/eft_fp_clips.json
<pulchra>/tools/extract_range_weapons.py  D:\SPT\EscapeFromTarkov_Data D:\SPT\SPT_Runtime\SPT_Data\database assets_private/blender/range_weapons.json
<pulchra>/tools/extract_eft_hands.py      D:\SPT\EscapeFromTarkov_Data assets_private/blender/eft_aim_clips.json assets_private/blender/eft_hands.json assets_private/blender/eft_fp_clips.json
blender -b --factory-startup --python <pulchra>/tools/make_eft_aim_blend.py -- eft_aim_clips.json range_weapons.json eft_reference_full.blend eft_hands.json eft_fp_clips.json
tools/extract_bayonet_ref.py src/client/offsets.json assets_private/blender/bayonet_ref.json
blender -b assets_private/blender/eft_reference_full.blend --python tools/make_stab_scene.py -- assets_private/blender/bayonet_ref.json <absolute path>/bayonet_stab.blend
blender -b assets_private/blender/bayonet_stab.blend --python tools/add_procedural_reference.py
```

`add_procedural_reference.py` saves the scene in place and replaces only what it added before. Backup before it was first run: `assets_private/blender/bayonet_stab_before_procedural.blend`. Checked by numbers: at frame 4 the copy's gun, bayonet and hands are 0.249 m ahead of frame 0, the user's rig unmoved.

`<pulchra>` is `D:\spt_vaib_mods\hideout pulchra`: its tools are run, never edited from here. Checked by numbers after building: the bayonet runs from 13 cm behind the muzzle to 16 cm past it, its top overlapping the barrel's underside (the ring), centred under the bore.

## The OP-SKS reference (for the SKS needle bayonet)

`OP_SKS_Reference`: the OP-SKS as its default preset in the database (Molot 520 mm barrel), made with `tools/extract_gun_ref.py` (Escape With Pulchra's extractor run as a library) and `tools/add_gun_reference.py`: forward +y, up +z like the rig, at x = -0.903. `OP_SKS_Reference_bayonet_anchor` (arrows) is the barrel's `mod_muzzle` point, where the mod hangs the bayonet in game. The user places `bayonet_SKS` on it as it should look in game (scale, position, turn); the bundle's mesh and the placement in `offsets.json` are both taken from that. Backup before it was added: `assets_private/blender/bayonet_stab_before_op_sks.blend`.

```
tools/extract_gun_ref.py D:\SPT\EscapeFromTarkov_Data D:\SPT\SPT_Runtime\SPT_Data\database 587e02ff24597743df3deaeb op_sks_762x39_model.generated assets_private/blender/op_sks_ref.json
blender -b assets_private/blender/bayonet_stab.blend --python tools/add_gun_reference.py -- assets_private/blender/op_sks_ref.json OP_SKS_Reference -0.903 0 1.0
```
