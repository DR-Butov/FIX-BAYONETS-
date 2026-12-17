---
tags: [fix-bayonets, design]
---

# Fix Bayonets: design

Date: 2026-12-10. Status: approved by the user on 2026-12-10.

## Intent

In reality the 6Kh5 bayonet fixes to the AK-74 and the AK-74M; in Escape From Tarkov (SPT 4.1) it is only a knife. The mod lets the player fix a real bayonet to a rifle that has a bayonet lug in reality and stab with it without putting the rifle away. The reason is realism: what the real weapon can do, the game's weapon should do too.

## Goals

- The bayonet items that exist in the game fix to the rifles they fit in reality:
  - **6Kh5 bayonet** (`5bffdc370db834001d23eca8`): the AK family with a lug: AK-74, AK-74N, AK-74M, AKS-74, AKS-74N, AKM, AKMN, AKMS, AKMSN, AK-101, AK-102, AK-103, AK-104, AK-105, AK-12. (2026-12-15, the user: AK-102, AK-104, AK-105 removed.)
  - **ER Fulcrum Bayonet** (`54491bb74bdc2d09088b4567`): the M4/M16 family, the HK G36 and the Steyr AUG (the user's choice).
- The fixed bayonet is the **same item** as the knife in the scabbard: it is moved into a slot and out again by drag and drop, and stays a normal knife when taken off (approach A, chosen by the user).
- With a bayonet fixed to the rifle in hands, the player stabs with a key. The stab hits what is in front of the blade and deals the bayonet's own stab damage.
- The stab's motion comes in two stages:
  1. **Stage 1:** a procedural thrust (the rifle is pushed forward and back by code). Needed first, and stays as the fallback.
  2. **Stage 2:** a clip the user animates in Blender on EFT's own first-person rig, exported to a file and played by the plugin. When the file is present and valid it replaces the procedural thrust; otherwise the procedural thrust plays.

## Non-goals

- Bots: they neither get bayonets nor stab (the user: "only the player, at least to begin with").
- Fika / co-op and what other players see in third person.
- New bayonet items (except the fallback item of approach B, and only if the user chooses it), new 3D models, Unity AssetBundles.
- Rifle-butt strikes without a bayonet.

## Anti-goals

- Changing the files of Escape With Pulchra (`D:\spt_vaib_mods\hideout pulchra`): its tools are read, run or copied, never edited.
- Breaking the profile: a bayonet in a rifle must survive saving, insurance, selling, presets and raids. If any of these breaks on a knife inside a weapon and cannot be patched cleanly, stop and ask the user whether to switch to approach B (below) instead of hacking around it.
- The rifle becoming better at shooting with a bayonet fixed. Stats must not improve (see "Stats").

## Constraints

- SPT 4.1 server (C#, .NET 10, `SPTarkov.Server.Core`), client 0.16.9.5.40743, Unity 2022.3.43f1 Mono, BepInEx 5.4.23.5, Harmony. Same project layout and references as Escape With Pulchra (`src/server`, `src/client`).
- Builds, renders and anything in game only with the user's agreement each time. Agents never test in game; the user does and reports back (`CLAUDE.md`).
- No game files or decompiled code in git.
- Other installed mods add rifles (WTT-Armory, Russian-SF-Pack, Hawks-*, and others). Only the vanilla ids above are in scope by default; the host list is a config file so more can be added later.

## Approaches considered

**How the bayonet is held by the rifle:**
- **A. The real knife in a new `mod_bayonet` slot (chosen).** One item, moved by drag and drop. Risk: the game does not expect a knife inside a weapon. Checked so far: `Slot.CheckCompatibility` only checks the slot's filter, and `Weapon.Mods` is `OfType<Mod>()`, so stats skip it. Unchecked: insurance, presets, flea, the item's weight, the hideout weapon stand.
- B. A separate "fixed bayonet" mod item, swapped for the knife at a trader or a craft. Safe for the engine, but two items and extra steps. The fallback if A breaks the profile.
- C. Client-only fixing by a key, without inventory. Rejected: nothing in the modding screen, no record after a raid.

**How the stab looks:**
- **Procedural thrust (chosen for stage 1)**, then **the user's Blender clip (stage 2)**. Rejected: playing the knife's own quick-strike (the rifle vanishes from the hands) and a new clip inside the game's Animator (needs Unity bundle builds and risks the animator).

## How it works

### Server mod (`src/server`, SPT 4.1)

On load, for each host template in the config:
- Add a slot `mod_bayonet` (not required) whose filter is that host's bayonet id(s).
- The bayonet's template gets `ConflictingItems` for what blocks it in reality: all suppressors (parent `550aa4cd4bdc2dd8348b456c`) and the AK underbarrel grenade launchers (GP-25, GP-34 and any item in `mod_launcher` filters of the AK hosts). Conflicts are checked both ways by `Slot.CheckConflictingItems`, so the launcher or suppressor cannot go on while the bayonet is fixed.
- Add the slot's label to the locales: key `MOD_BAYONET`, "BAYONET" / "ШТЫК-НОЖ" (the modding screen shows `MOD_<SLOT>` text, and unknown slot ids fall back safely: `ModdingScreenSlotView` catches the failed `Enum.Parse`).

Hosts (the item that carries the lug in reality; config file `config/hosts.json`, default content):

| Host | Template id | Bayonet |
|---|---|---|
| The AK rifles listed in Goals (the weapon itself: the front sight and lug are part of the barrel, which is not a separate item on these rifles) | per rifle | 6Kh5 |
| M4A1 front sight with gas block | `5ae30e795acfc408fb139a0b` | ER Fulcrum |
| HK G36 480 mm barrel | `622b38c56762c718e457e246` | ER Fulcrum |
| Steyr AUG barrels: A1 20", A1 16", A3 16" | `62e7c7f3c34ea971710c32fc`, `6333f05d1bc0e6217a0e9d34`, `630e39c3bd357927e4007c15` | ER Fulcrum (2026-12-15, the user: the 508 mm A1 barrel only) |

So an M4 build only takes the bayonet with the A2-style front sight gas block, as in reality (low-profile gas blocks have no lug). The G36C (228 mm) and G36K (318 mm) barrels are left out: they have no lug in reality *(builder's call, editable in the config)*.

### Client plugin (`src/client`, BepInEx 5)

**1. Drawing the bayonet.** `ObjectsFactory.AttachMods` looks for a transform named like the slot inside the host's prefab and, if it is missing, logs `bone mod_bayonet not found` and draws nothing. A Harmony prefix on `AttachMods` adds an empty child `mod_bayonet` to the host's prefab before the lookup when the host has that slot. Its parent is the host's transform that sits nearest the lug (for the AK weapon prefab, the parent of `mod_launcher`; for the other hosts, the host's root). Its local position and rotation come per host from the config, so the knife's loot model (its `_container` prefab, what the game builds for any item in a slot) sits under the barrel, blade forward. The same code runs for the first-person weapon, the third-person weapon, the modding screen and loot on the ground.
- The offsets are tuned by the user in game with live BepInEx settings (ConfigurationManager, F12), then written back to the config. The agent does not try to tune them.

**2. The stab.**
- Key: a separate key of the mod's own, a BepInEx setting, default **Mouse4**, the second side mouse button (free in the user's game bindings and in Escape With Pulchra, which takes J for its order menu and F6-F11; in the user's setup the game's quick knife is on U, fire mode on B, and V vaults). The game's quick knife key is never touched, so a second knife in the scabbard stays usable (the user's choice).
- Allowed when the player could fire: not reloading, not sprinting, not mid-inventory operation, not in a stationary weapon; aiming is dropped for the stab. A cooldown of about 0.8 s *(builder's call, a setting)*.
- Hit: at the thrust's furthest point a sphere cast like the game's own `KnifeCast` (radius 0.15 m) runs from the rifle's fireport along the look direction, length = the bayonet's reach (a setting, about 0.45 m past the muzzle).
- Damage: the same `DamageInfo` the game's knife builds in `BaseKnifeController.ProcessHit`: `EDamageType.Melee`, the bayonet's `KnifeHitStabDam` and `StabPenetration`, the strength skill bonus and the exhausted-stamina multiplier, `Weapon` = the bayonet item, sent through `GameWorld.HackShot`. Hand stamina is spent with the bayonet's `DeflectionConsumption` / `StaminaBurnRate` as the knife does. Impact effects and sounds come from `HackShot`; a swing sound from the bayonet's knife sounds if one can be played simply *(builder's call)*.

**3. The motion.**
- Stage 1: a procedural thrust: an offset added to the first-person weapon's position (forward about 0.25 m and slightly up, eased out and back over about 0.35 s), on top of the game's own procedural animation. The hit is checked at the furthest point.
- Stage 2: a clip file. The user animates the thrust in Blender on EFT's first-person rifle rig (arms and `Weapon_root`), made with Escape With Pulchra's `tools/extract_eft_fp_clips.py` and `tools/make_eft_aim_blend.py` (run from that folder, or copied into this repo; never edited there). A new exporter in this repo writes, per frame, each bone's offset from the clip's first frame (the idle pose), so one clip fits every rifle and stock. The plugin plays it in `LateUpdate` over the first-person arms, blending in and out, and fires the hit at a frame marked in the clip (a marker or a named frame range in the action). The left hand: EFT keeps it on the handguard by IK; whether it follows by itself is checked in game by the user.

### In raid

The client's in-raid modding restrictions (`RaidModdable`) only apply to `Mod` items; a knife is not one, so the bayonet can be fixed and taken off during a raid. This matches reality and is accepted.

### Removing the mod

No clean-up code. The README warns: take every bayonet off its rifle before removing the mod (the user's choice). What the server does with an orphaned `mod_bayonet` item is not checked.

### Stats

A knife in a slot is not a `Mod`, so ergonomics, recoil and accuracy ignore it. The bayonet's weight counts towards the rifle's weight with no code: `ContainerCollection.TotalWeight` sums every item in every slot, whatever its type. No other stat changes in the first version *(builder's call: an ergonomics penalty can come later)*.

## Things to verify early (stage 1 vertical slice)

1. A 6Kh5 in an AK-74M's `mod_bayonet`: stash, modding screen, raid, after the raid, selling the rifle, insuring it, a weapon preset with it. If any of these loses the item or breaks the profile, stop and ask the user (approach B is then designed with them: trader swap or craft, cost). Keep the server's slot, locale and conflict code and the client's drawing code independent of the item being a knife, so B can reuse them.
2. The bayonet is drawn on the rifle in first person, third person and the modding screen.
3. The stab hits a bot and the log shows the damage.

## Left to the builder

- Exact default offsets (the user tunes them in game).
- The thrust curve and timings.
- Log lines and their wording.
- Code structure, file names, settings names, the clip file format.
- The order of work inside stage 1, as long as the vertical slice above comes first.

## Rules for the work

From `CLAUDE.md`: builds and anything in game only with the user's agreement each time; the user tests in game; Escape With Pulchra is read-only; big changes go through the `code-reviewer` agent before the commit.
