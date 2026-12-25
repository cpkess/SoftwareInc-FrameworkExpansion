# Beta 2.0.8 experimental pilot

**Uncompiled, untested in-game source. Not a production release.** This is a standalone code mod; do not install the older src/ diagnostic or tests with it. No Harmony dependency. Designed for the supplied BetaSteam 2.0.8 Windows assembly.

## Install for a first smoke test

1. Back up the original save and create a separate disposable test save. Do not test on the only copy of a real save.
2. Steam > Software Inc. > Manage > Browse local files. Create DLLMods/FrameworkExpansion in the game root (not in Managed).
3. Save the raw pilot/FrameworkExpansion.cs from this repo into that directory. Only that one file belongs in the folder for source-mode installation.
4. Restart the game. Enable the code mod from the Mods settings. The source uses C# 3 syntax for the built-in compiler (see https://swinc.net/wiki/index.php/Code_Modding). If compilation fails, collect the error; do not change game libraries or bypass checks.
5. Load the disposable save. Look for Framework Expansion near the upper-right corner. Initially the panel only lists owned frameworks and candidate features; it cannot create projects without the explicit experimental checkbox.
6. Report whether the panel appears, whether it displays Exact assembly match, and which features are listed. Collect any errors.

If the game's compiler cannot resolve a reference, the optional build project is for use with .NET SDK and the .NET Framework 4.8 developer pack: dotnet build pilot/FrameworkExpansion.Pilot.csproj -c Release -p:GameDir="YOUR GAME DIRECTORY". Install only the resulting mod DLL instead of the .cs. Never distribute the game's DLLs.

## Experimental native development test (only after smoke test passes)

- Keep the original save untouched. Activate experimental actions on the disposable copy only. Choose an owned framework with a missing eligible feature. The pilot accepts same-technology, non-hardware, non-scripted level 0–2 features with supported tool dependencies only (currently no external tool dependencies). A subfeature needs the base specialization.
- Pause the game before starting, cancelling or releasing. Start one feature, then unpause to allow employee work. A native SoftwareUpdate work card should appear. It uses the normal update team defaults and native feature development effort; you can inspect its employee assignments and progress in the game's UI.
- Do NOT click vanilla Finish, save/reload, switch companies, move maps, or disable the mod while the task is active. Finish or cancel only through the mod panel. Session identity is deliberately not persisted yet.
- At native completion, pause and confirm release in the panel. The implementation calls the native task finish with no technology changes, then replaces the framework's feature dictionary with a merged copy. It retains framework ID, owner and existing entries. Verify that the native framework window shows the feature and that a new product design can use it.
- Save to another disposable slot **only after** the task is finished. Reload it and check the expanded feature, framework ID, licensing, and old products. This is an open test, not a promise of persistence.
- Also test cancellation (no feature added), early release (not available), third-party ownership (not listed), existing updates (blocked), mod removal after completed release, and unexpected beta builds (writes blocked).

For bugs, report the version and messages starting [Framework Expansion] from the game log or console. On Windows the Unity log is normally under %USERPROFILE%/AppData/LocalLow; search for Player.log and the mod's prefix. Avoid sending private save data publicly.

## Limitations

Exact assembly MVID gate is intentionally conservative. Future beta builds need new checks and actual runtime validation before enabling writes. The first pilot uses the native code/art update stage, not a distinct design/alpha/beta cycle. External tool-dependent features, new technologies, multiple simultaneous selections, automatic native finish interception, mid-task save persistence, AI frameworks, multiplayer and Steam Workshop packaging are not implemented. Do not use this on a valued save.
