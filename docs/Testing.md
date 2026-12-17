---
tags: [fix-bayonets, testing]
---

# Testing

The user tests in game; agents do not (see [[Working Rules]]). Send back the log lines and screenshots asked for below.

Log: `D:\SPT\BepInEx\LogOutput.log` (client, overwritten at each game start) and the server console.

Stage 1, the stab clip, the SKS bayonet, insurance, the build editor and the quests are checked (see [[Status]]). Still to see: bots with bayonets (the server console shows `[Fix Bayonets] bots: …`; a bot now and then carries a rifle with a bayonet), and the F12 menu (tuning settings only with "Advanced settings").

## Stage 1 checklist (done 2026-12-11; kept for re-tests)

### Server

1. The server console shows `[Fix Bayonets] bayonet slot on 21 items` (20 without WTT-Content Backport, which adds the AK-308; then an info line says the AK-308 was skipped, not a warning) and no `[Fix Bayonets]` warnings.

### Fixing the bayonet

2. Stash: drag a 6Kh5 onto an AK-74M. It goes into a slot labelled "ШТЫК-НОЖ" / "BAYONET". Screenshot.
3. Modding screen of the AK-74M: the slot is there, the 6Kh5 fits, a GP-25 is refused while it is on, a suppressor is refused while it is on (and the bayonet is refused while either is on).
4. M4A1 with its standard front sight gas block takes the ER Fulcrum; with a low-profile gas block it has no bayonet slot.
5. The bayonet is drawn on the rifle: modding screen, first person in a raid. Screenshots. It will sit wrong at first: that is expected, see Placement.

### Placement

6. In a raid with the rifle in hands, or in the modding screen (the sliders follow the last rifle with a bayonet that was built), press F12, tick "Advanced settings", section "Placement (rifle in hands)". Move the six sliders until the bayonet sits under the barrel, (it is saved by itself a second after the slider stops; "Save placement" saves at once). Send the six numbers (or `D:\SPT\BepInEx\plugins\FixBayonets\offsets.json`).

### Stab

7. Rifle with bayonet in hands, press Mouse4 (F12, "Stab key", to change it). The rifle thrusts forward and back.
8. Stab a bot in front of you: the log shows `[Fix Bayonets] stab: hit ... for <damage>`, the bot is hurt. Stab the air: `stab: miss`.
9. Nothing happens with the inventory open, while sprinting, while reloading, or with a rifle without bayonet in hands. The game's quick knife still works with its own key.

### Profile safety (most important)

10. The bayonet stays on the rifle after the raid (survived and died-with-insurance), after a game restart, in a weapon preset, and when the rifle is sold to a trader (the bayonet goes with it).
11. Taken off, the bayonet goes back into the scabbard and works as a knife.

If anything in 10 loses the item or breaks the profile, stop playing that profile and tell the agent: restore the backup (see [[Install]]).
