---
tags: [fix-bayonets, design]
---

# SKS needle bayonet: design

Date: 2026-12-13. Status: approved by the user on 2026-12-13, with these changes: weight 0.25 kg; no conflict with suppressors (its mount clears them); price 23 500 ₽.

## Intent

The SKS and OP-SKS get a bayonet of their own: the user's model `bayonet_SKS` (in `assets_private/blender/bayonet_stab.blend`, textures in `assets_private/sks_texture`) as a new item that fixes like the 6Kh5 does on the AK.

## Decisions (the user's)

- A separate item, fixed into a slot (not built into every SKS, no folding).
- Into the game through a Unity AssetBundle made in the user's EFT SDK (`C:\Users\User\EscapeFromTarkov-SDK`, Unity 2022.3.43f1).
- Only fixable: it cannot go into the scabbard.
- Name: ru «Игольчатый штык-нож для СКС», en "SKS needle bayonet". Stab damage 40. Weight 0.25 kg. It fits together with suppressors. Price 23 500 ₽.

## The item (server)

- Cloned from the 6Kh5 (`5bffdc370db834001d23eca8`) with `CustomItemService.CreateItemFromClone`, a fixed new id, `Prefab.path` = the bundle's key. Changed: names and descriptions (ru, en), `knifeHitStabDam` 40, `knifeHitSlashDam` 10 *(builder's call: a needle bayonet does not cut; never used, the item is never held)*; weight 0.25; size 2x1 and the rest as the 6Kh5.
- Hosts (`hosts.json`): both SKS barrels, TOZ `634f02331f9f536910079b51` and Molot `634eff66517ccc8a960fc735` (each fits the SKS and the OP-SKS), anchored at their `mod_muzzle` like the G36 and AUG barrels. Everything the other bayonets get comes with it but the suppressor conflict (a `suppressorsAllowed` flag on its `hosts.json` entries): the slot, one forced extra cell, ergonomics -10, insurance on the rifle, the build editor, the stab, bots at 10%.
- Not in the scabbard: the equipment template's `Scabbard` slot filter (`55d7217a4bdc2d86028b456d`, filter = the Knife class) gets the new id in its `ExcludedFilter`.
- Sold by Prapor at loyalty 1 for 23 500 ₽ (handbook price the same); handbook category as the 6Kh5.
- The bundle: `bundles.json` and `bundles/` in the server mod's folder (SPT 4.1 loads them by itself, as Hawks-Beowulf and ManeraIta-DSR1 do), dependency `shaders`, as the user's own SDK parts declare in FurryArmies (the shader, sounds and animator travel inside the bundle).

## The prefab (Unity)

- From the SDK's melee example `Assets/Examples/Weapons/ExampleWeapon/Melee/Penetrator` (container with `WeaponPrefab`, model with the knife rig, animator, static data, sounds), copied to `Assets/FixBayonets/SKSBayonet`; nothing of the user's existing SDK content is changed.
- The user's mesh replaces the example's under `bone_mele`, and `bone_mele` gets the 6Kh5's rest pose in the model (position (0.20872, -0.08481, 0.37484), rotation (-0.71374, -0.19983, 0.05439, 0.66909)), so the client's `BayonetPin` and the placement maths work unchanged. The mesh is exported from Blender with the blade along +Z of its node, tip forward, the attachment side towards -Y, as the 6Kh5's.
- Material: EFT's `p0/Reflective/Bumped Specular SMap` (what the user's working parts use). Textures from the 8K atlas, cropped to the bayonet's UV area and remapped *(builder's call: the atlas is ~130 MB for the whole SKS)*: `_MainTex` = base colour × AO, alpha = specular from metallic and colour; `_SpecMap` = gloss (1 − roughness); `_BumpMap` = the OpenGL normal map.
- Sounds: the example's knife sounds; the stab plays `SndSwing`, as now.

## Client

- `offsets.json`: entries for the two SKS barrels, computed with `tools/place_bayonet.py` from the new prefab's ring point (needs the bundle) and tuned by the user with the sliders.
- Nothing else expected: the code already works by slot and by `bone_mele`.

## Steps needing the user's agreement

The Unity bundle build (batch mode, `BuildAssetBundles`); installing the server part (`user/mods/FixBayonetsServer`, including `bundles/`). Blender export and texture conversion are short and run without asking.

## Left to the builder

The new item id, descriptions, file names in the SDK folder, the crop's margins, log lines.
