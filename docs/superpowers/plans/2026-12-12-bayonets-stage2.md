---
tags: [fix-bayonets, plan]
---

# Fix Bayonets, stage 2: the stab from the user's Blender clip

> **Done.** All tasks carried out and checked by the user in game (boxes ticked 2026-12-15 when tidying the docs). Current state: [[Status]].

> Executed inline (the user's choice for stage 1, kept). Builds, tests and replacing the plugin's files need no question (standing permission).

**Goal:** The stab plays the user's `Bayonet_Stab` action from `assets_private/blender/bayonet_stab.blend`: the gun's motion and both upper arms; the forearms and hands follow by the game's own IK, as for every first-person pose.

**Spec:** `docs/superpowers/specs/2026-12-10-bayonets-design.md` (stage 2). User's choice 2026-12-12: the arms too (option 2), not the gun alone.

## How the game moves first-person arms (decompiled, `Player` late update)

1. `ProceduralWeaponAnimation.ProcessEffectors` places `HandsContainer.WeaponRootAnim` (our hook: `ApplyComplexRotation`/`ApplySimpleRotation`).
2. `PlayerBones.SetShoulders`: the body's upper arms take the weapon rig's upper arms (`PlayerBones.Shoulders_Anim[0]` left, `[1]` right) by position and rotation.
3. `PlayerBones.ShiftWeaponRoot`, then the limb IK brings the palms to the gun's markers and the elbows towards the bend goals.

So the clip is applied at step 1 to three transforms: `WeaponRootAnim` and the two `Shoulders_Anim`. The forearms and hands are the IK's.

## Clip

- Tracks, per frame, as a change in the rig's space (Unity; the rig's root is `HandsContainer.WeaponRoot.parent`, standing for the chest): `Δ(f) = W(f) · W(0)⁻¹`, W the bone's transform in the rig's space. From Blender: `C · M(f) · M(0)⁻¹ · C`, M the pose bone's armature-space matrix, C the y/z swap (the bones' own turn K cancels).
- `Weapon_root_anim` from the `weapon` bone; `Base HumanLUpperarm`, `Base HumanRUpperarm`.
- Trailing frames where nothing moves are cut. `hit`: a pose marker of the action, else a timeline marker, else none (the player uses 40% of the length).
- File `stab_clip.json` beside the DLL: `{"fps", "hit" (frame or null), "tracks": {name: [[px,py,pz,qx,qy,qz,qw], ...]}}`.

## Tasks

1. **`tools/export_stab_clip.py`** (Blender): writes the clip. Verified on `Procedural_Stab_Reference`: every track at frame 4 = translation (0, 0, 0.249), no rotation; on the user's action: the weapon track a pure +z translation peaking ≈0.249 at frame 4, 12 frames after trimming.
2. **`StabClip` (pure, System.Numerics, tested)**: `Parse(json)`, `FromProcedural(distance, total)`, `Duration`, `HitTime` (marker or 40%), `bool TrySample(track, t, out Vector3, out Quaternion)` (lerp/slerp between frames, identity outside). Tests: parse, frame values, midpoint interpolation, identity outside, default hit, broken file → null, procedural peak = distance at 40%.
3. **Player**: `BayonetStab` uses the clip when `stab_clip.json` is valid and the setting "Use Blender clip" is on, else `FromProcedural`; `ThrustPatch` becomes a general applier: for each track, the transform's pose in the rig's space is left-multiplied by the sample; the undo-if-untouched guard per transform stays.
4. Review by `code-reviewer`, build, install (`FixBayonets.dll`, `stab_clip.json`), docs (`Animation.md`, internals), commit. The user tests in game.
