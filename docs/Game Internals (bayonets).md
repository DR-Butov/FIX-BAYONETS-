---
tags: [fix-bayonets, internals]
---

# Game Internals

Facts from the SPT 4.1 database and the decompiled client (0.16.9.5.40743). Checked by reading, not yet in game.

## Bayonets in the database

Both vanilla bayonets are ordinary knives (parent `5447e1d04bdc2dff2f8b4567`, Knife):

| Id | Item | Slash / stab dmg | Size |
|---|---|---|---|
| `5bffdc370db834001d23eca8` | 6Kh5 bayonet (`weapon_izhmash_6x5`) | 24 / 31 | 2x1 |
| `54491bb74bdc2d09088b4567` | ER Fulcrum Bayonet | 25 / 27 | 2x1 |

No installed mod adds or references other bayonets (searched `user/mods` and `BepInEx/plugins`).

## Slots accept any item their filter names

`Slot.CheckCompatibility` only checks `Filters` (plus conflicting items). Nothing requires the item to be a `Mod`, so a knife can sit in a weapon slot.

Stats ignore it: `Weapon.Mods` is `AllSlots...OfType<Mod>()`, so ergonomics, recoil and so on skip a knife in a slot Weight does count: `ContainerCollection.TotalWeight` sums every item in every slot.

## How mod models are placed on a weapon

`ObjectsFactory.AttachMods`: for each slot it searches the weapon's GameObject for a transform named exactly like the slot ID (case ignored). If none is found it logs `bone <slot> not found in GameObject ...` and the item stays in the slot but is never drawn. A new slot such as `mod_bayonet` therefore needs a transform added to the weapon prefab at run time by the client plugin.

## Rifles with a real bayonet lug

The AK family in the database (AK-74, AK-74N, AK-74M, AKS-74/N, AKM/AKMN/AKMS/AKMSN, AK-101..105, AK-12; the mod uses AK-101, AK-103, AK-12 of these) all have `mod_launcher` (the GP-25 slot), which sits under the barrel near the gas block, close to where the real lug is. AKS-74U/UN/UB have no lug in reality.

## No rifle melee in the game

The client has no bayonet or butt-strike code. Melee lives only in the knife controllers (`Player.BaseKnifeController`, `KnifeController`, `QuickKnifeKickController`, hit casts in `KnifeCast`/`ProcessHit`).

## Realism

Only `spt-realism-common-lib.dll` is installed (not Realism itself). Its weapon stats carry `HasBayonet`, `BaseMeleeDamage`, `BaseMeleePen`: upstream Realism has some gun-melee idea worth reading later.

## How a knife hit deals damage

`Player.BaseKnifeController.ProcessHit` builds a `DamageInfo` (`EDamageType.Melee`, `KnifeHitStabDam`/`KnifeHitSlashDam` times `1 + Skills.StrengthBuffMeleePowerInc`, times `Stamina.ExhaustedMeleeDamageMultiplier` when hand stamina is exhausted, `StabPenetration`/`SlashPenetration`, `ArmorDamage = 1`, `Weapon` = the knife, `IsForwardHit = true`, `StaminaBurnRate`) and sends it through `GameWorld.HackShot(DamageInfo)`. `KnifeCast` is `Physics.SphereCast(knife position, 0.15, LookDirection, out hit, 0.5, mask)`; the target must have a `BallisticCollider`. A body-part hit completes the `FistfightAction` skill.

## Slot names in the UI

The modding screen parses the slot id into `EWeaponModType` inside a try/catch; an unknown id such as `mod_bayonet` falls back to `mod_tactical` safely. `Slot.Name` is the first enum name the id contains, else the id itself.

## Keys

The user's game bindings (`Control.ini`) put the quick knife on U, fire mode on B, vault on V. Escape With Pulchra takes J and F6-F11. Mouse4 is free in both.

## Mods get their own AttachMods

`ObjectsFactory.CreateItemAsync` builds any item with slots through `AssembleMods`, which makes a `ContainerCollectionView` for that item's own model and calls `AttachMods` on it; `AttachMods` builds each child with `CreateItemAsync` again. So a mod's own model (the M4 front sight gas block, a G36 or AUG barrel) gets its own `AttachMods` call, and the bayonet bone is made in that model. For an item in hands the view's object is the first-person weapon hierarchy.

## The knife's hit layers

`BaseKnifeController` setup: `_knifeMask = LayerMask.GetMask("HitCollider", "HighPolyCollider", "TransparentCollider", "Water")`; `"Player"` is a separate "spirit" mask. A hit's owner: `BodyPartCollider.Player` (an `IPlayer`, through `playerBridge`).

## Where the first-person rifle is placed each frame

`ProceduralWeaponAnimation.ApplyComplexRotation` (and `ApplySimpleRotation`) reads `HandsContainer.WeaponRootAnim.position` at the start and writes it back with `SetPositionAndRotation` at the end. The thrust adds its offset after that (Harmony postfix).

## Server load order

`OnLoadOrder` (SPT 4.1): Preload 100000, GameCallbacks 200000, TraderRegistration 300000, ..., PostLoad 1000000. Mods that add items usually load at Preload + n; the bayonet loader runs at TraderRegistration − 1 so their items exist.

## How a knife's model sits in a slot (measured 2026-12-11)

- `SlotView.InsertItem` parents the item's model to the slot bone with local position 0 and rotation `Euler(90, 0, 0)` unless the model has a `ModPlacer` (knives do not).
- A knife's model (`weapon_izhmash_6x5_container`, `weapon_extrema_ratio_fulcrum_container`) is the in-hand rig: `Weapon_root/Weapon_root_anim/weapon/bone_mele/<LOD0 mesh>`, the blade tilted and offset to where the palm holds it. So at a zero offset it stands almost upright near the rifle's grip (seen in game, matches the calculation).
- The blade meshes: long axis +Z of the mesh node, tip at +Z (6Kh5 to 0.213 m, Fulcrum to 0.26 m), the guard with its ring on the -Y side (6Kh5 ring about (0, -0.03, 0.053), Fulcrum about (0, -0.035, 0.058)).
- Axes: the weapon's `mod_*` points: forward -Y, up +Z. A mod model's root: forward +Z, up +Y (the slot's frame turned by the 90 degrees above).
- Muzzle points: AK-74 `mod_muzzle` 0.856 m ahead of `weapon`, on the bore axis. G36 480 mm barrel `mod_muzzle`; AUG A1 20" `mod_muzzle_000` (muzzle) and `_001` (behind); AUG 16" `mod_muzzle`. The M4 front sight gas block has no muzzle point.

The plugin hangs the bayonet bone under the muzzle point (else the model root), and `tools/place_bayonet.py` computes the offset that puts the ring on the bore axis at the muzzle, blade under the barrel, tip forward. On the M4 the ring goes 13 cm ahead of the front sight, the handle's end at the sight's lug.

## The modding screen's line points at the slot bone

`ModdingScreenSlotView` draws its line to the slot's bone. With the placement on the bone itself the bone sat about 35 cm under the barrel (the knife's rig carries the blade back up), so the line pointed down. Since client 0.1.2 the bone stays at its anchor (the muzzle point, or the M4 front sight's root) and the placement goes on the knife's model under it, after the game's own `InsertItem` (Harmony postfix): bone offset × 90-degree turn becomes model offset × 90-degree turn, the same result, so `offsets.json` keeps its meaning.

## What the modding screen lists for a slot

`WeaponModdingManipulation.GetItemCollections`: only top-level items lying in a grid (`CurrentAddress is GridItemAddress`) that the slot accepts. A knife in the scabbard, in a backpack or on another weapon is not offered, as with any mod. The preset editor (`EditBuildManipulation`) lists every examined item of the collections instead.

## Not ours: the AK-74 dust cover's mount slot

The vanilla AK-74 and AK-74M dust covers have a `mod_mount` slot ("КРЕПЛ."); it is in the game's own database.

## In hands the knife's animator moves the blade

`ObjectsFactory.CreateItemAsync` treats any item with a `KnifeComponent` as a weapon model: after building it calls `WeaponPrefab.Init(player, player != null)`. With a player (the rifle built for the hands in a raid) that starts the knife model's own animator, which poses the blade as if held: the user saw it floating beside the rifle in first person, while it sat right in the modding screen. Since client 0.1.3 `BayonetPin` (on the bayonet bone) puts `bone_mele` back every `LateUpdate`: placement × slot turn × its rest pose in the knife model (position (0.20872, -0.08481, 0.37484), rotation (-0.71374, -0.19983, 0.05439, 0.66909), the same for both knives, `tools/rest_pose.py`).

## The weapon build editor lists only mods

`EditBuildScreen` builds its choices from `ItemFactory.CreateAllModsEver()` and from the stash's items `OfType<Mod>()`, and `GetItemsInBuild` keeps only `x is Mod`. A knife is not a `Mod`, so the build editor never offers a bayonet and would leave it out of a build. The stash's own modding screen (`WeaponModdingScreen`, "Modify" on a rifle) offers any accepted item lying loose in a stash grid, a knife included. Since client 0.3.0 `BuildEditorPatches` widens each place for knives (see below).

## Item background colour

`Item.BackgroundColor` returns the template's `BackgroundColor` (`JsonType.TaxonomyColor`). Knives are `grey`, weapon parts `blue`. Since client 0.1.4 a Harmony postfix on that getter returns `blue` for a `Knife` whose address is the `mod_bayonet` slot, so only a fixed bayonet looks like a part.

## How first-person arms are posed each frame (Player late update)

1. `ProceduralWeaponAnimation.ProcessEffectors` places `HandsContainer.WeaponRootAnim` (`ApplyComplexRotation`/`ApplySimpleRotation`).
2. `PlayerBones.SetShoulders`: the body's upper arms take the weapon rig's (`Shoulders_Anim[0..1]`, from `TransformLinks` `HumanLUpperarm`/`HumanRUpperarm`) position and rotation, weighted by animator curves.
3. `PlayerBones.ShiftWeaponRoot`, `RotateHead`.
4. Limb IK (`_limbs`, FinalIK) puts the palms on the gun's markers, `AdjustElbows` steers the elbows, `IkApply`; with `RIGHT_HAND_WEIGHT` the gun may instead follow the right palm (`PlayerBones.Kinematics`).

The weapon prefab is the first-person arms rig: its root stands for the chest, `Weapon_root` and the collarbones under it, the bend goals `Bend_Goal_Left/Right` under `weapon`. The stab clip (client 0.2.0) is played at step 1 on `WeaponRootAnim`, the rig's upper arms and the bend goals.

## The left hand cannot follow a gun pushed past its reach

The user saw the procedural thrust's left hand trail behind the handguard in game, while in the Blender reference it stayed on it. The limb IK (`IkProcess`) aims the palm at `weapon_L_IK_marker` from the body's upper arm, which the game copies from the rig's (`SetShoulders`); with only the gun 25 cm ahead the arm is fully stretched before the palm gets there. Since client 0.2.1 the procedural thrust slides the rig's upper arms with the gun, as `tools/add_procedural_reference.py` does in Blender; the elbow goals are left alone there (they hang under the gun and already slide with it). (Not the cause, checked: `RestoreIKPos` pulls the left marker back only while the left-hand actions layer has weight.)

## Bayonets in the build editor (client 0.3.0)

- `ItemFactory.CreateAllModsEver` (called only by the build editor, cached) gets every knife template; the slots' filters keep only the bayonets on offer.
- `EditBuildScreen.IsAcceptableItem` also accepts a free knife: its own root, in a stash grid, not equipped, not locked, not in a hideout area's stash.
- `_useAvailableManipulation` ("available items", created only in `CreateBuildManipulation`) is rebuilt with those knives; `method_15` rebuilds only the "all items" one, through `IsAcceptableItem`.
- `GetItemsInBuild` (missing items window, flea search; not used for saving, which clones with the same ids) gets the bayonets; `GetMissingBuildItems` drops a bayonet already fixed to the rifle being built.
- `WeaponAssembler` moves mods only. After `PerformAssemble`, when the rifle's mods now match the build (`CheckIfAlreadyBuilt`), the build's bayonet is moved from the stash into the matching `mod_bayonet` slot (`BayonetFit.Plan`, then `TryRunNetworkTransaction(ItemManipulator.Move(..., simulate: true))`, the game's own pattern), with `_assemblingInProgress` held on. `CheckForVitalParts` hides "Assemble" when the mods already match: it is offered again while the bayonet can still be fixed.

## Item size: a fixed bayonet adds one forced cell

Client (`CompoundItem` extra size, `ExtraSize.Merge`) and server (`InventoryHelper`, SPT 4.1) agree: plain extra cells take the largest, forced ones (`ExtraSizeForceAdd`) are summed, over every item in merging containers whatever its type; an item's own extra size is skipped for itself. Server 0.2.0 gives the used bayonets `ExtraSizeLeft = 1`, `ExtraSizeForceAdd = true`, as suppressors have. Rifles already holding a bayonet in a grid would grow on the next load and could overlap a neighbour (the game adds loaded items without the size check); on 2026-12-12 the user's two such rifles sat in weapon slots, not grids.

## Ergonomics, swing sound, Strength (client 0.4.0)

- Ergonomics: `Weapon.ErgonomicsTotal = base * (1 + ErgonomicsDelta)`, `ErgonomicsDelta` = the mods' summed ergonomics over `max(1, base)`; the player's handling (`Player` ~12915), the stats window and quest conditions read `ErgonomicsTotal`. A knife is not a mod, so a postfix on `ErgonomicsDelta` adds the bayonet's penalty (setting, -10).
- Sound: the knives' model carries `BaseSoundPlayer.AdditionalSounds`: `SndSwing` (2 clips), `SndStab` (empty: the knife's stab uses the swing), `WeapOut`, `WeapIn`, `SndDropBackpack` (6Kh5 and Fulcrum alike). The stab plays a random `SndSwing` clip through `BetterAudio.PlayNonspatial` (the player's own action); the hit's sound and decal come from `GameWorld.HackShot`.
- Strength: the knife's `ProcessHit` runs `ExecuteSkill(() => Skills.FistfightAction.Complete())` on a `BodyPartCollider`; the stab does the same.
- Insurance: the client's `InsuranceCompany._restrictedTypes` refuses every `Knife`, and `GetItemChildren` lists a weapon's direct parts `OfType<Mod>()`. Since client 0.5.1 a knife in a bayonet slot is insurable and listed with its rifle; a loose knife stays uninsurable. Both bayonets carry `DiscardLimit` 0, which with `DiscardLimitsEnabled` (on) also forbids insurance in the client; it is ignored for a fixed bayonet (the server does not read it). The server keeps insurance by item id: a bayonet insured on a rifle stays insured when taken off. The server (`InsuranceController.Insure`) takes any item id and prices it from the handbook; returned insured parts follow the attachment rules (`IsAttachmentAttached`).

## Bots and melee

`BotMeleeWeaponData.Activate`: a bot has melee only with an item in `EquipmentSlot.Scabbard`; `BotWeaponSelector` switches to the scabbard's knife (`KnifeController`) and `TryHit` calls `MakeKnifeKick`. A bayonet on a rifle is unknown to it.

## Bots' bayonets (server 0.3.0)

The game builds a bot's weapon from a mod pool (`BotTypeInventory.Mods`: item → slot → items) and rolls each slot's chance (`Chances.WeaponModsChances`); a missing chance reads as 0 (`ShouldModBeSpawned` → skip), and the generator does not check the item's base class, only the slot's filter and conflicts. `BotBayonetLoader` (priority 1100000, after Progressive Bot System's last load step at 1090010) gives every pool that already holds a host the bayonet slot, and every bot kind the slot's chance (`config/bots.json`, 10%). With Progressive Bot System, which builds weapons from its own tier data (`DataLoader.AllTierDataDirty.Tiers[n].ModsData`, `ChancesData.<kind>.Chances`), the same goes into its working data by reflection. Its chances: `weaponMods`, and per weapon class (`assaultRifle`, `assaultCarbine`...), which it uses instead when `EnablePerWeaponTypeAttachmentChances` is on (the default): every non-equipment table gets the slot. Its clean copy is left alone: its web page saves that copy into its preset files. A reload from its web page rebuilds the working copy, and the bayonets are gone until the next server start. A look only: bots still fight in melee with the scabbard's knife.

## The SKS needle bayonet's bundle (2026-12-14)

- The SDK's melee example "Penetrator": the container (`WeaponPrefab._weaponObject` points at the model, `BaseSoundPlayer` with the knife sounds, `PreviewPivot`) and the model `.generated` (the knife rig, `bone_mele` with a `KnifeCollider`, a `LODGroup`). Its mesh `weapon_penetrator_LOD0` is a `SkinnedMeshRenderer` on a leaf object that also carries a component requiring the renderer, so removing the renderer alone fails silently: the builder removes the leaf object whole and stops if a foreign renderer is left.
- The user's SDK parts (FurryArmies) use EFT's `p0/Reflective/Bumped Specular SMap` built into their bundles and declare the dependency `shaders` in `bundles.json`; the bayonet does the same.
- The built bundle (verified with UnityPy): one mesh `weapon_fixbayonets_sks_needle_mesh` under `bone_mele`, its material, three 2048 textures, the knife sounds, the container's muzzle jet mesh (vanilla knives have it too).
- `SlotFilter` in SPT 4.1 has no `ExcludedFilter`: the scabbard's exclusion travels in the filter's extension data; the client's `ItemFilter.ExcludedFilter` reads it.

## Quests (checked in decompiled code, 2026-12-14)

- Kill conditions: `BaseStatisticsManager.OnEnemyKill` takes `damage.Weapon` and calls `CheckKillConditionCounter` synchronously; `ConditionHitProgressChecker.Test` compares the weapon's template with the condition's `weapon` list. A bayonet stab's weapon is the bayonet. `OnEnemyKill` has no overrides.
- `weaponModsInclusive` sees only `Weapon.Mods`, never a knife in a slot.
- Weapon handover (`WeaponAssembly`): the client's `Inventory.GetWeaponAssembly` takes `target.First()` only and ignores `onlyFoundInRaid`; `containsItems` checks `AllSlots`, which goes into nested slots (a bayonet on a barrel is seen). The server's `QuestController.HandoverQuest` accepts any template in `target` and checks no found-in-raid either.
- `CompoundItem.MarkedAsSpawnedInSession`: the item and all its slot items found in raid.
- Daytime windows across midnight work (`TimeBetween`, e.g. 21 to 4 as Eagle-Owl). The `Equipment` condition sees nested items (NVG on a helmet, scope on a weapon) via `EquippedInSlotsTemplateIds`.
- Night-vision and thermal goggles and scopes all descend from the special-scope node `55818aeb4bdc2ddc698b456a`.
- Skill rewards: the server adds the value as points without low-level scaling, 100 points a level.

## Other mods' rifles (2026-12-15)

WTT-Content Backport creates its items at `TypePriority` 100002 (Preload + 2, read from its `Injectable` attribute bytes), before the bayonet loader (TraderRegistration - 1), so its AK-308 (`689166b6c2d6fa42e7044756`) gets the slot. Without that mod the host is missing; the entry is marked `optional`, so the loader logs an info line, not a warning. The ADAR 2-15's default build already carries the M4A1 front sight gas block, so it takes the ER Fulcrum with no entry of its own.

## Empty slot pictures (2026-12-16)

`ModSlotView.Show` takes the picture from `ResourcesCache.Pop<Sprite>("Slots/" + slot.Name)` (launchers: `Slots/grenade_patron_in_weapon`; armour: `Slots/armor_plate`) and logs "Icon ... is null" when there is none. `ResourcesCache._storage` is a public static dictionary, so a sprite put there under `Slots/mod_bayonet` is used everywhere with no patch. The game's slot sprites (`resources.assets`, read with UnityPy through the `ResourceManager` in `globalgamemanagers`) are 46-75 px, 100 pixels a unit, pivot centred, point filtering: a part from the side, laid diagonally, dark see-through fill (grey 45-115 at about 0.3 alpha), a 1 px light outline (130,145,145 at about 0.55) and a faint black halo.
