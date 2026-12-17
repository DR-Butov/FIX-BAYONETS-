---
tags: [fix-bayonets, install]
---

# Install

Builds and installs only with the user's agreement (see [[Working Rules]]).

## Build

```
dotnet test tests/server
dotnet test tests/client
dotnet build src/server -c Release
dotnet build src/client -c Release
```

## The SKS needle bayonet's bundle

Built in the EFT SDK (`C:\Users\User\EscapeFromTarkov-SDK`, Unity 2022.3.43f1), with the user's agreement each time:

```
Unity.exe -batchmode -quit -projectPath C:\Users\User\EscapeFromTarkov-SDK -executeMethod FixBayonetsSksBuilder.Build -logFile assets_private\unity_build_sks.log
```

Inputs: `assets_private/blender/sks_bayonet_mesh.json` (`tools/export_bayonet_mesh.py`), `assets_private/sks_texture_eft` (`tools/convert_pbr_textures.py`). The script (`tools/unity/FixBayonetsSksBuilder.cs`) is copied to the SDK's `Assets/FixBayonets/Editor`; output `AssetBundles/FixBayonets/fixbayonets_sks_needle.bundle` (about 11 MB). Copy it to `src/server/bundles/` before building the server.

## Back up first

```
um backup create "D:\SPT\SPT_Runtime\user\profiles" --name spt-profiles
um backup create "D:\SPT\BepInEx\config" --name spt-bepinex-config
```

Restore with `um backup restore`, using the full snapshot path from `C:\Users\User\.universal-modder\backups`.

## Copy

| From | To |
|---|---|
| `src/server/bin/Release/FixBayonetsServer.dll` | `D:\SPT\SPT_Runtime\user\mods\FixBayonetsServer\` |
| `src/server/bin/Release/bundles.json`, `bundles/fixbayonets_sks_needle.bundle` | `D:\SPT\SPT_Runtime\user\mods\FixBayonetsServer\` (the bundle: put the SDK build into `src/server/bundles/` first) |
| `src/server/bin/Release/config/hosts.json`, `bots.json`, `quests.json`, `quest_locales.json` | `D:\SPT\SPT_Runtime\user\mods\FixBayonetsServer\config\` |
| `src/client/bin/Release/FixBayonets.dll`, `slot_bayonet.png` | `D:\SPT\BepInEx\plugins\FixBayonets\` |
| `src/client/bin/Release/offsets.json` | `D:\SPT\BepInEx\plugins\FixBayonets\` (only the first time: it holds the placement the user saves) |

Restart the server and the game.

## Removing the mod

**Take every bayonet off its rifle first** and put it in the stash or a scabbard. Nothing moves them back for you (the user's choice: no clean-up code). What the server does with a bayonet left in a slot that no longer exists was not checked. The bayonet quests' records also stay in the profile.

## Installed

2026-12-10, version 0.1.0 (stage 1), with the user's agreement. Backups taken first:
- `C:\Users\User\.universal-modder\backups\spt-profiles-before-fixbayonets\20261210-235308.zip`
- `C:\Users\User\.universal-modder\backups\spt-bepinex-config-before-fixbayonets\20261210-235309.zip`
- 2026-12-11: client 0.1.1 (bayonet hung from the muzzle point, computed default placement) replaced `FixBayonets.dll` and `offsets.json` (the installed one still held only zeros).
- 2026-12-11: client 0.1.2 (bone at the mount, placement on the knife's model; the user's AK-74 placement) replaced `FixBayonets.dll` and `offsets.json` (the installed one had no saved changes).
- 2026-12-11: client 0.1.3 (BayonetPin keeps the blade on the rifle in hands) replaced `FixBayonets.dll` only.
- 2026-12-11: client 0.1.4 (blue background for a bayonet in its slot) replaced `FixBayonets.dll` only.
- 2026-12-11: `offsets.json` replaced: the user's AK-74 placement on all 15 AK hosts (no saved changes in the installed file).
- 2026-12-12: client 0.1.5 (placement saved by itself a second after a slider stops) replaced `FixBayonets.dll` only. The user's slider edits of 2026-12-11 had not been saved (no save in the log); only the last rifle's values were left in the BepInEx config.
- 2026-12-12: client 0.2.0 (stage 2: the user's Blender stab clip on the gun, upper arms and elbow goals) added `stab_clip.json` and replaced `FixBayonets.dll`; `offsets.json` left as the user saved it (its five changes are in the repository).
- 2026-12-12: client 0.2.1 (the procedural thrust moves the upper arms with the gun, as the Blender reference) replaced `FixBayonets.dll` only.
- 2026-12-12: client 0.3.0 (bayonet in the weapon build editor; the user's updated clip) replaced `FixBayonets.dll` and `stab_clip.json`. Server 0.2.0 (one forced cell per fixed bayonet) installed the same day with the user's agreement, after a backup: `C:\Users\User\.universal-modder\backups\spt-profiles-before-fixbayonets-server-0.2.0\20261212-154307.zip`.
- 2026-12-12: client 0.3.1 (a bayonet put on in the modding/build screens plays its take-off sound) replaced `FixBayonets.dll` only.
- 2026-12-13: client 0.4.0 (ergonomics -10 with a bayonet, swing sound, Strength from body hits; the clip's hit at frame 4 from the user's sphere) replaced `FixBayonets.dll` and `stab_clip.json`.
- 2026-12-13: client 0.5.1 (insurable fixed bayonet; patches applied one by one) replaced `FixBayonets.dll` only. Server 0.3.0 (bots' bayonets, `config/bots.json`) built, waiting for the user's agreement to install.
- 2026-12-13: server 0.3.0 (bots' bayonets, `config/bots.json`) installed with the user's agreement, after a backup: `C:\Users\User\.universal-modder\backups\spt-profiles-before-fixbayonets-server-0.3.0\20261213-212547.zip`.
- 2026-12-14: server with the SKS needle bayonet (item, Prapor's offer, scabbard exclusion, `bundles/fixbayonets_sks_needle.bundle`, `hosts.json` with the SKS barrels) installed with the user's agreement, after a backup: `C:\Users\User\.universal-modder\backups\spt-profiles-before-fixbayonets-sks\20261214-030259.zip`; the SKS barrels' placement merged into the installed `offsets.json`.
- 2026-12-14: SKS needle bayonet rebuilt (laid like the 6Kh5 blade, the 6Kh5's preview and material highlight, lighter textures) and installed with the new description: `FixBayonetsServer.dll`, `bundles/fixbayonets_sks_needle.bundle`; the SKS barrels' entries of the installed `offsets.json` updated. Backup: `C:\Users\User\.universal-modder\backups\spt-profiles-before-fixbayonets-sks-icon\20261214-032938.zip`. The icon cache (`%LOCALAPPDATA%\Temp\Battlestate Games\EscapeFromTarkov\Icon Cache\live`) holds only clothing and player icons: item icons are not cached there, nothing to clear.
- 2026-12-14: SKS needle bayonet bundle rebuilt with the icon turned 180 degrees about the view axis and replaced (standing permission); backup `C:\Users\User\.universal-modder\backups\spt-profiles-before-fixbayonets-sks-icon2\`.
- 2026-12-14: SKS bayonet bundle rebuilt with the icon facing left (another 180 degrees about the vertical) and replaced; backup `spt-profiles-before-fixbayonets-sks-icon3`.
- 2026-12-15: Jaeger bayonet quests installed (standing permissions): client 0.6.0 `FixBayonets.dll`; server 0.4.0 `FixBayonetsServer.dll`, `config/quests.json`, `config/quest_locales.json`. Backup: `C:\Users\User\.universal-modder\backups\spt-profiles-before-fixbayonets-quests\20261215-060423.zip`.
- 2026-12-15: quest 1 opens with no level gate, from loyalty 1 (user's request): `config/quests.json` replaced. Backup: `spt-profiles-before-fixbayonets-quests\20261215-174850.zip`.
- 2026-12-15: quest condition texts simplified (no "needle", no note in brackets), `config/quest_locales.json` replaced. Backup: `spt-profiles-before-fixbayonets-quests\20261215-180457.zip`. The user confirmed the quests work and complete in game.
- 2026-12-15: client 0.6.1 (the user's placements as defaults, tuning and debug settings under F12 "Advanced settings") and server 0.4.1 (no bayonet on the AK-102, AK-104, AK-105 or the AUG 417 mm barrels) installed; `offsets.json` replaced with the user's values less the removed hosts. No bayonet sat on the removed hosts in the profile. Backup: `spt-profiles-before-fixbayonets-hosts-trim\20261215-194114.zip`.
- 2026-12-15: server 0.4.2 (6Kh5 on the SAG AK-545, VPO-136, VPO-209 and WTT-Content Backport's AK-308): `FixBayonetsServer.dll`, `config/hosts.json`; four entries added to the installed `offsets.json` (the user's values kept). Backup: `spt-profiles-before-fixbayonets-new-hosts\20261215-232717.zip`.
- 2026-12-15: server 0.4.3 (the AK-308 entry marked optional: without WTT-Content Backport it is skipped with an info line, not a warning): `FixBayonetsServer.dll`, `config/hosts.json`. Backup: `spt-profiles-before-fixbayonets-new-hosts\20261215-234411.zip`. On the first look at the AK-308, "Log bones" (F12, Advanced) shows which bone the bayonet hangs under (should be mod_muzzle).
- 2026-12-16: the user's latest placements (only the AKMS changed: Y -0.225 to -0.215) taken as the defaults in `src/client/offsets.json`; nothing installed (the installed file is the source).
- 2026-12-16: client 0.7.0 (empty bayonet slot picture): `FixBayonets.dll`, `slot_bayonet.png`.
