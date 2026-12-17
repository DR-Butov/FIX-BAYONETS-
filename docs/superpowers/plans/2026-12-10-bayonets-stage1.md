---
tags: [fix-bayonets, plan]
---

# Fix Bayonets, stage 1: Implementation Plan

> **Done.** All tasks carried out and checked by the user in game (boxes ticked 2026-12-15 when tidying the docs). Current state: [[Status]].

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A bayonet (6Kh5 or ER Fulcrum) fixes into a new `mod_bayonet` slot of the rifles that have a lug in reality, is drawn on the rifle, and stabs with a procedural thrust on its own key.

**Architecture:** A SPT 4.1 server mod adds the slot, the conflicts and the slot label to the database at load. A BepInEx client plugin adds the missing `mod_bayonet` transform to the host's prefab so the knife's model is drawn, and runs the stab: key, thrust offset on the first-person weapon, sphere cast, damage through `GameWorld.HackShot`. Stage 2 (the user's Blender clip) gets its own plan after the user has tested this stage in game.

**Tech Stack:** C# .NET 10 + `SPTarkov.Server.Core` (server), C# netstandard2.1 + BepInEx 5.4.23.5 + Harmony (client), xUnit (tests, net10.0).

**Spec:** `docs/superpowers/specs/2026-12-10-bayonets-design.md`. Facts: `docs/Game Internals (bayonets).md`.

## Global Constraints

- **Every `dotnet build`/`dotnet test`, every install into `D:\SPT`, and anything in game needs the user's agreement first, for that run** (`CLAUDE.md`). Agents never test in game. Ask once per task: "build and run the tests of task N?".
- Escape With Pulchra (`D:\spt_vaib_mods\hideout pulchra`) is read-only. Copy patterns from it, never edit it.
- No game files, DLLs or decompiled code in git.
- Project layout and references copy Escape With Pulchra: `src/server/*.csproj` from `PulchraServer.csproj` (net10.0, `SptRuntime` property, `Private=false`), `src/client/*.csproj` from `PulchraCompanion.csproj` (netstandard2.1, `SptDir`, only the references used).
- Server mod GUID `fixbayonets.server`, name "Fix Bayonets Server", SPT range `~4.1.0`, license "MIT". Client plugin GUID `fixbayonets.client`, name "Fix Bayonets". Version 0.1.0 for both.
- Slot id: `mod_bayonet`. Locale key: `MOD_BAYONET`, `ru` = "ШТЫК-НОЖ", every other language = "BAYONET".
- Bayonet ids: 6Kh5 `5bffdc370db834001d23eca8`, ER Fulcrum `54491bb74bdc2d09088b4567`. Suppressor class (parent) `550aa4cd4bdc2dd8348b456c`.
- Stab key default `KeyCode.Mouse4`. Cooldown default 0.8 s. Reach past the fireport default 0.45 m, sphere radius 0.15 m. Thrust: forward 0.25 m, total 0.35 s, the hit checked once at the furthest point.
- Log prefix `[Fix Bayonets]`.

## Review Focus

1. **The sphere cast hits the player's own colliders** (the cast starts at the fireport, near the player's arms): own colliders must be skipped, or the player stabs himself. Test in Task 4 (`HitFilter`).
2. **The key pressed while the inventory, a menu or the console is open, or with the bayonet rifle on the back, not in hands**: nothing happens. Test in Task 4 (`StabGate`).
3. **A host in `hosts.json` that does not exist in the database (another mod removed) or already has a `mod_bayonet` slot (another mod, a second load)**: skipped with one warning, no duplicate slot, the server still starts. Test in Task 1.
4. **A host with no entry in the client's `offsets.json`** (a rifle added to `hosts.json` later): the bayonet is drawn at the anchor with zero offset, one log line, no exception. Test in Task 3.
5. **Exhausted hand stamina**: damage multiplied by the game's `ExhaustedMeleeDamageMultiplier`, as the game's own knife does. Test in Task 4 (`StabDamage`).

---

### Task 1: Server: host config and the database patcher (pure logic, tested)

**Files:**
- Create: `src/server/FixBayonetsServer.csproj`, `src/server/ModMetadata.cs`
- Create: `src/server/HostConfig.cs`, `src/server/BayonetPatcher.cs`
- Create: `src/server/config/hosts.json` (copied to output)
- Create: `tests/server/FixBayonetsServer.Tests.csproj`, `tests/server/BayonetPatcherTests.cs`

**Interfaces:**
- Produces:
  - `record HostEntry(string Host, string Bayonet, string Comment)`; `record HostConfig(List<HostEntry> Hosts)`; `static HostConfig HostConfig.Load(string path)` (System.Text.Json, camelCase, comments and trailing commas allowed).
  - `record PatchReport(int SlotsAdded, List<string> Warnings)`.
  - `static PatchReport BayonetPatcher.Apply(IDictionary<MongoId, TemplateItem> items, HostConfig config)`: for each entry, adds to the host's `Properties.Slots` a `Slot { Name = "mod_bayonet", Id = <new MongoId>, Parent = host id, Required = false, MergeSlotWithChildren = false, Prototype = "55d30c4c4bdc2db4468b457e", Properties = new SlotProperties { Filters = [ new SlotFilter { Filter = { bayonet id } } ] } }`; a second entry for the same host with another bayonet adds that id to the existing slot's filter. Then, for each bayonet used, adds to its `Properties.ConflictingItems` every template whose parent is the suppressor class, and every id in the `mod_launcher` filter of each of its hosts.
- `config/hosts.json` default content: the 15 AK ids of the spec's Goals with 6Kh5 (ids from `items.json`: AK-74 `5bf3e03b0db834001d2c4a9c`, AK-74N `5644bd2b4bdc2d3b4c8b4572`, AK-74M `5ac4cd105acfc40016339859`, AKS-74 `5bf3e0490db83400196199af`, AKS-74N `5ab8e9fcd8ce870019439434`, AKM `59d6088586f774275f37482f`, AKMN `5a0ec13bfcdbcb00165aa685`, AKMS `59ff346386f77477562ff5e2`, AKMSN `5abcbc27d8ce8700182eceeb`, AK-101 `5ac66cb05acfc40198510a10`, AK-102 `5ac66d015acfc400180ae6e4`, AK-103 `5ac66d2e5acfc43b321d4b53`, AK-104 `5ac66d725acfc43b321d4b60`, AK-105 `5ac66d9b5acfc4001633997a`, AK-12 `6499849fc93611967b034949`) and the spec's ER Fulcrum hosts (M4A1 FSB `5ae30e795acfc408fb139a0b`, G36 480 mm `622b38c56762c718e457e246`, AUG barrels `62e7c7f3c34ea971710c32fc`, `6333f05d1bc0e6217a0e9d34`, `630e39c3bd357927e4007c15`), each with a `comment` naming the item.

- [x] **Step 1: Write the failing tests** in `BayonetPatcherTests.cs`, on a hand-built dictionary (an AK with `mod_launcher` filtering `L1`, an FSB with no slots, two suppressors under the suppressor class, an unrelated item, both bayonets):
  - `AddsSlotWithBayonetFilter`: after `Apply`, the AK has one slot named `mod_bayonet`, `Required == false`, filter == { 6Kh5 }, `SlotsAdded == 1` per host.
  - `BayonetConflictsWithSuppressorsAndHostLaunchers`: 6Kh5's `ConflictingItems` ⊇ {both suppressors, `L1`}; it does not contain the unrelated item.
  - `UnknownHostIsSkippedWithWarning`: an entry whose host is not in the dictionary gives one warning containing its id and no exception.
  - `ExistingSlotIsNotDuplicated`: `Apply` twice leaves exactly one `mod_bayonet` slot on the AK.
  - `TwoBayonetsOnOneHostShareTheSlot`: entries (AK, 6Kh5) and (AK, Fulcrum) give one slot with filter {6Kh5, Fulcrum}.
  - `HostWithNullSlotsGetsSlotList`: the FSB (`Slots == null`) ends with one slot.
  - `LoadsDefaultConfig`: `HostConfig.Load("config/hosts.json")` gives 20 entries.
- [x] **Step 2: Run them to see them fail** (with the user's agreement): `dotnet test tests/server` → compile errors / FAIL.
- [x] **Step 3: Implement** `HostConfig.Load` and `BayonetPatcher.Apply` as specified in Interfaces.
- [x] **Step 4: Run the tests** (with agreement): `dotnet test tests/server` → all PASS.
- [x] **Step 5: Commit** `src/server tests/server`: "Server: bayonet slot and conflicts from hosts.json".

### Task 2: Server: wire the patcher in at load and add the slot label

**Files:**
- Create: `src/server/BayonetLoader.cs`
- Modify: `docs/Game Internals (bayonets).md` (what was learned), `docs/Home.md` (link Install)
- Create: `docs/Install.md`

**Interfaces:**
- Consumes: `HostConfig.Load`, `BayonetPatcher.Apply` (Task 1).
- Produces: `[Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 1)] class BayonetLoader(TemplateTable templates, LocaleTable locales, ModHelper modHelper, ISptLogger<BayonetLoader> logger) : IOnLoad`. The priority puts it after other mods' items exist (check the `OnLoadOrder` constant name in `SPTarkov.Server.Core.DI`; Pulchra uses `int.MaxValue, TypePriority = 100001`, copy that if no named constant fits).

- [x] **Step 1: Implement `OnLoadAsync`**: load `config/hosts.json` from the mod's folder (`modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly())`), `Apply` to `templates.Items`, log `[Fix Bayonets] bayonet slot on N items` and each warning; for every key of `locales.Global` add a transformer setting `MOD_BAYONET` (pattern: `CustomItemService.AddItemLocales` in `D:\spt_vaib_mods\decomp\sptcore\CustomItemService.cs:296-312`).
- [x] **Step 2: Build** (with agreement): `dotnet build src/server -c Release` → 0 errors.
- [x] **Step 3: Write `docs/Install.md`**: back up `SPT_Runtime\user\profiles` and `BepInEx\config` (`um backup create`); copy `FixBayonetsServer.dll` and `config\hosts.json` to `SPT_Runtime\user\mods\FixBayonetsServer`; the client part comes in Task 3; **before removing the mod, take every bayonet off its rifle** (the user's choice: no clean-up code).
- [x] **Step 4: Commit**: "Server: patch the database at load, slot label in every language".

### Task 3: Client: draw the bayonet on the rifle

**Files:**
- Create: `src/client/FixBayonets.csproj`, `src/client/Plugin.cs`
- Create: `src/client/BayonetOffsets.cs` (pure, no Unity types), `src/client/BayonetBonePatch.cs`
- Create: `src/client/offsets.json` (copied to output; empty entries for every host of `hosts.json`)
- Create: `tests/client/FixBayonets.Tests.csproj` (net10.0; links `src/client/BayonetOffsets.cs` and later pure files with `<Compile Include=...>`), `tests/client/BayonetOffsetsTests.cs`

**Interfaces:**
- Produces:
  - `const string Slots.Bayonet = "mod_bayonet"` (in `Plugin.cs`).
  - `struct Offset { float Px, Py, Pz, Rx, Ry, Rz; }`; `class BayonetOffsets { static BayonetOffsets Parse(string json); Offset Get(string hostTemplateId, out bool found); void Set(string hostTemplateId, Offset value); string ToJson(); }` (Newtonsoft.Json, which the game ships).
  - `BayonetBonePatch`: Harmony prefix on `EFT.ObjectsFactory.AttachMods(ContainerCollection, ContainerCollectionView, ECameraType, IPlayer, bool, CancellationToken, YieldDelegate)`. When `containerCollection` is an `Item` with a `Slot` whose `ID` is `mod_bayonet` and `collectionView.GameObject` has no transform of that name: anchor = the parent of the `mod_launcher` transform if there is one, else `collectionView.GameObject.transform`; create an empty child `mod_bayonet` with the host's offset (position in metres, rotation in degrees, local). Missing offset: zero, log once per host id.
  - Settings (`Plugin.cs`, BepInEx `Config.Bind`, section "Placement"): six float sliders (`Position X/Y/Z` -0.5..0.5, `Rotation X/Y/Z` -180..180) bound to the host of the rifle in hands; changing one moves the live `mod_bayonet` transforms of that host; a "Save placement" bool button writes `offsets.json`. Section "Debug": `Log bones` (false).
- Also in this task: verify by reading `ObjectsFactory.CreateItemAsync` (`decomp/Assembly-CSharp/EFT/ObjectsFactory.cs:1018`) that a mod's own prefab (the M4 FSB, a G36/AUG barrel) goes through `AttachMods` with its own `collectionView`; write the answer in `docs/Game Internals (bayonets).md`.

- [x] **Step 1: Write the failing tests** `BayonetOffsetsTests`: `ParsesEntry` (known host → its six numbers, `found == true`), `MissingHostGivesZero` (`found == false`, all zero), `RoundTrip` (`Set` then `ToJson` then `Parse` gives the same numbers), `EmptyFileIsValid` (`"{}"` parses).
- [x] **Step 2: Run** (with agreement) `dotnet test tests/client` → FAIL.
- [x] **Step 3: Implement** `BayonetOffsets`, `Plugin` (settings, Harmony `PatchAll`, loads `offsets.json` beside the DLL), `BayonetBonePatch`.
- [x] **Step 4: Run** (with agreement) `dotnet test tests/client` → PASS; `dotnet build src/client -c Release` → 0 errors.
- [x] **Step 5: Code review**: run the `code-reviewer` agent on Tasks 1-3; fix what it confirms.
- [x] **Step 6: Commit**: "Client: draw a fixed bayonet, placement sliders and offsets file".

### Task 4: Client: the stab

**Files:**
- Create: `src/client/StabMath.cs` (pure: `ThrustCurve`, `StabDamage`, `StabGate`, `HitFilter`), `tests/client/StabMathTests.cs`
- Create: `src/client/BayonetStab.cs` (MonoBehaviour on the main player), `src/client/ThrustPatch.cs`
- Modify: `src/client/Plugin.cs` (settings "Stab": key, cooldown, reach, thrust distance, thrust time)

**Interfaces:**
- Produces (pure, in `StabMath.cs`):
  - `static float ThrustCurve.Offset(float t, float total, float distance)`: 0 at `t <= 0` and `t >= total`, `distance` at `t == total * 0.4`, smooth (ease-out to the peak, ease-in back); `static bool ThrustCurve.IsHitFrame(float prevT, float t, float total)`: true exactly once, on the frame that crosses `total * 0.4`.
  - `static float StabDamage.Compute(int stabDamage, float strengthBuff, bool exhausted, float exhaustedMultiplier)` = `(exhausted ? (int)(stabDamage * exhaustedMultiplier) : stabDamage) * (1 + strengthBuff)` (the game's integer truncation kept, from `BaseKnifeController.ProcessHit`).
  - `static bool StabGate.CanStab(bool hasBayonetInHands, bool cursorVisible, bool sprinting, bool reloading, bool changingWeapon, bool cannotInterrupt, bool stationary, float sinceLast, float cooldown)`.
  - `static int HitFilter.FirstValid(IReadOnlyList<(string ownerProfileId, bool hasBallistic)> hits, string selfProfileId)`: index of the first hit that has a ballistic collider and is not the player's own; −1 if none.
- Produces (Unity side):
  - `BayonetStab`: added to the main player when the raid starts (Harmony postfix on `GameWorld.OnGameStarted`, as Pulchra does). Each `Update`: reads the key; finds the bayonet as the item in a slot with ID `mod_bayonet` anywhere under the weapon of `player.HandsController as Player.FirearmController`; gates with `StabGate` (cursor visible = `Cursor.visible`; sprint `player.MovementContext.IsSprintEnabled`; reload `fc.IsInReloadOperation()`; `player.InventoryController.IsChangingWeapon`; `player.HandsController.InCanNotBeInterruptedOperation()`; `player.MovementContext.StationaryWeapon != null`); drops aim with `fc.SetAim(false)`; runs the thrust timer; on `IsHitFrame` does `Physics.SphereCastAll(fireport, radius, player.LookDirection, reach, layer mask of the game's knife hits)`, sorted by distance, picks with `HitFilter`, builds the `DamageInfo` exactly as `BaseKnifeController.ProcessHit` (`decomp/Assembly-CSharp/EFT/Player.cs:18489-18525`) with `StabDamage.Compute`, stab penetration, `Weapon` = the bayonet, `Direction` = `LookDirection`, and calls `Singleton<GameWorld>.Instance.HackShot`; spends `player.Physical.ConsumeAsMelee(template.DeflectionConsumption)`; logs `[Fix Bayonets] stab: hit <name> for <damage>` or `stab: miss`.
  - `ThrustPatch`: Harmony postfixes on `ProceduralWeaponAnimation.ApplyComplexRotation(float)` and `ApplySimpleRotation(float)`: for the main player's animation only, `HandsContainer.WeaponRootAnim.position += lookDirection * BayonetStab.CurrentOffset`.
  - The knife hit layer mask: take the one the game's knife uses (find the field passed to `KnifeCast` in `BaseKnifeController`); record it in `docs/Game Internals (bayonets).md`.

- [x] **Step 1: Write the failing tests** `StabMathTests`:
  - `CurveIsZeroAtEnds`, `CurvePeaksAtFortyPercent` (`Offset(0.14f, 0.35f, 0.25f) == 0.25f` within 1e-4), `CurveNeverExceedsDistance` (sampled every 1 ms);
  - `HitFrameFiresOnce` (stepping 0..0.35 by 16 ms gives exactly one true);
  - `DamageFresh` (`Compute(31, 0, false, 0.5f) == 31`), `DamageStrength` (`Compute(31, 0.2f, false, 0.5f)` == 37.2 within 1e-3), `DamageExhausted` (`Compute(31, 0, true, 0.5f) == 15`);
  - `GateBlocksCursor`, `GateBlocksWithoutBayonet`, `GateBlocksDuringCooldown`, `GateAllowsNormal`;
  - `FilterSkipsSelf` (own hit first, enemy second → 1), `FilterSkipsNonBallistic`, `FilterNoneGivesMinusOne`.
- [x] **Step 2: Run** (with agreement) → FAIL.
- [x] **Step 3: Implement** `StabMath.cs`.
- [x] **Step 4: Run** (with agreement) → PASS.
- [x] **Step 5: Implement** `BayonetStab`, `ThrustPatch`, the settings; build (with agreement) → 0 errors.
- [x] **Step 6: Code review**: `code-reviewer` agent on Task 4; fix what it confirms.
- [x] **Step 7: Commit**: "Client: stab with a fixed bayonet, procedural thrust".

### Task 5: Vertical slice hand-over to the user

**Files:**
- Create: `README.md` (what it does, install, the removal warning, settings, credits, made with AI help)
- Modify: `docs/Install.md` (client part: `FixBayonets.dll` and `offsets.json` to `BepInEx\plugins\FixBayonets`), `docs/Home.md`, create `docs/Testing.md`

- [x] **Step 1: Write `docs/Testing.md`**: the user's checklist, from the spec's "Things to verify early": a 6Kh5 into an AK-74M's slot in the stash and in the modding screen; GP-25 and a suppressor refused while it is on; drawn in first person, third person, the modding screen; placement sliders (F12) and "Save placement"; a stab on a bot with the log line; the rifle sold, insured, saved as a preset, carried through a raid; the bayonet taken off and used as a knife. Which log lines to send back.
- [x] **Step 2: Ask the user** for agreement to back up and install (server and client), then do it, and hand over `docs/Testing.md`. Do not launch the game.
- [x] **Step 3: Commit**: "Install notes, README and the in-game checklist".
- [x] **Step 4: Stop.** Wait for the user's results. A broken profile path → stop and ask about approach B (spec). Placement numbers from the user → write them into `offsets.json` and commit. Stage 2 (the Blender clip) gets its own plan after this.
