---
tags: [fix-bayonets, status]
---

# Status

Installed: client 0.7.0, server 0.4.3 (2026-12-15). "Works" means checked by the user in game.

## Features

| What | State |
|---|---|
| 6Kh5 on the AK-74, AK-74N, AK-74M, AKS-74, AKS-74N, AKM, AKMN, AKMS, AKMSN, AK-101, AK-103, AK-12 | works |
| 6Kh5 on the SAG AK-545, VPO-136, VPO-209 and WTT-Content Backport's AK-308 (server 0.4.2; placement copied from the AK-74 / AKM / AK-12, to be tuned by the user) | installed, not yet seen |
| ER Fulcrum on the M4A1 front sight gas block (M4A1, ADAR 2-15, TX-15 DML, Radian Model 1), the G36 480 mm barrel, the AUG A1 508 mm barrel (AUG A1, A3, A3 black) | works |
| SKS needle bayonet (own item and model, Prapor LL1, 23 500 ₽) on the TOZ SKS and OP-SKS 520 mm barrels, with suppressors | works |
| Drawn on the rifle: modding screen, build editor, first person; placement tuned by the user for every host, now the defaults in `offsets.json` | works |
| Blue slot background, slot label «ШТЫК-НОЖ» / "BAYONET" | works |
| Empty slot picture: a 6Kh5 silhouette in the game's slot-icon style (`slot_bayonet.png`, `tools/make_slot_icon.py`) | works (user, 2026-12-16) |
| Stab (Mouse4): the user's Blender clip (gun and upper arms), damage and stamina as the knife, swing sound, Strength skill | works |
| Rifle with bayonet: +1 cell length, ergonomics -10 | works |
| Build editor: bayonet listed and fitted like a mod, install sound | works |
| Insurance of a fixed bayonet; death in a raid with it; selling the rifle with it | works |
| English and Russian texts | works |
| Jaeger's five bayonet quests ([[2026-12-14-jaeger-bayonet-quests-design]]): handover of a found-in-raid SKS with a found-in-raid bayonet, kills only by a fixed bayonet | works |
| F12: stab key, cooldown, reach and ergonomics shown; thrust, clip switch, placement sliders and debug log under "Advanced settings" | installed, not yet seen |
| Bots spawn with fixed bayonets (look only, `config/bots.json`, 10 %; APBS tiers too) | installed, not yet seen |

## Removed on the user's request (2026-12-15)

No bayonet on the AK-102, AK-104, AK-105 or the AUG 417 mm barrels (A1 and A3).

## Known limits

- Bots carry bayonets but never stab with them.
- Quest 2's start gear (TOZ SKS and bayonet) arrives found in raid: the SPT server marks every reward item so and ignores the reward's `findInRaid`.
- Quest icons are pictures of Jaeger's own quests.
- Removing the mod: take every bayonet off first; the quests' records stay in the profile (no clean-up code, the user's choice).

## Possible next work

- Bots that stab with their bayonets (AI work, SAIN involved).
- Own quest icons.
- A release package (see the publish notes in the universal-modder plugin).
