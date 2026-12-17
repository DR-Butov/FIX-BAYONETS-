---
tags: [fix-bayonets, rules]
---

# Working Rules

The full rules for agents are in `CLAUDE.md` at the repository root. The key ones:

## Long and costly processes need agreement first

Never start these without the user's explicit yes for that one run:

- builds and compilation (`dotnet build`), Unity AssetBundle builds
- renders, mass asset conversion, full decompilation
- anything inside the game: starting the SPT server or client, driving input, screenshots

**Agents do not test in the game.** The user tests in game and reports back.

Allowed without asking: reading files, writing code and documents, short read-only checks.

**Standing permission (the user, 2026-12-11):** building this mod (`dotnet build`), running its tests (`dotnet test`) and replacing the mod's own files in `D:\SPT\BepInEx\plugins\FixBayonets` need no question. Starting the game or the server, the profile and other folders of `D:\SPT` still do.

**Standing permission (the user, 2026-12-14):** rebuilding the SKS bayonet's bundle with `tools/unity/FixBayonetsSksBuilder.cs` in Unity's batch mode (it writes only to `Assets/FixBayonets` and `AssetBundles/FixBayonets` of the SDK project) and replacing the mod's files in `D:\SPT\SPT_Runtime\user\mods\FixBayonetsServer` need no question; back up the profiles before replacing server files. The rest of the SDK, starting the game or the server, the profile and other folders of `D:\SPT` still need agreement.

## Other rules

- The Escape With Pulchra repository is read-only from this project.
- No game files, decompiled code or builds in git.
- Big changes go through the `code-reviewer` agent before the commit.
- Same failure three times: stop, write it in `MODLOG.md`, change approach or ask.
