# Native update integration — BetaSteam 2.0.8 development build

This supersedes the historical floating-overlay pilot. **The source is implemented but has not been compiled or tested in Software Inc.** Do not use it on a valued save. No game binaries or player saves are published.

## Build and install on Windows

1. Download and extract the repository ZIP. Close Software Inc. and cancel any old pilot project on a disposable save before replacing the old mod.
2. In the extracted **native** folder (not pilot), inspect and double-click Build-Windows.cmd. Paste the game root from Steam > Manage > Browse local files.
3. The script verifies the known 2.0.8 game assembly hash, asks before downloading the pinned Lib.Harmony 2.3.6 package from official NuGet.org, and compiles against the local Managed libraries with the Windows .NET Framework compiler.
4. If compilation succeeds, type YES to install the DLL and private Harmony dependency under DLLMods/FrameworkExpansion. The prior mod directory is backed up outside the game folder. On compiler failure no installed files change; send native/build/compiler.log.
5. Restart and enable the code mod. It uses the game's full-trust DLL-mod mechanism to patch native methods. No network requests are made by the mod itself. The build script requires internet only for its explicitly approved dependency download.

Alternative: dotnet build native/FrameworkExpansion.Native.csproj -c Release -p:GameDir="YOUR GAME ROOT" with .NET SDK and framework reference assemblies. Install only FrameworkExpansion.dll and place 0Harmony.dll in the mod's lib subfolder. Do not install any source .cs files or combine with the historical pilot.

## In-game workflow

Your Releases > Frameworks > select one owned framework > use the existing Update action (a guarded native button is added in the release action panel if no existing action is recognized). In the normal update dialog, the mod adds a native scrollable list of missing subfeatures alongside the technology controls. Check one or more eligible features, optionally raise existing technology levels, use native team assignment and launch the update as usual. Pause before launching or finishing the first development build. Normal update work, cancellation, and Finish are used; no floating panel or separate release action.

Ordinary technology-only updates and product updates are passed to the unmodified game. The new list uses WindowManager.SpawnLabel, SpawnCheckbox and SpawnScrollView; it is attached only when a vertical layout in the native dialog hierarchy is present. If the layout is different, the mod logs a warning and leaves the vanilla UI intact. Scene layout and exact button caption are not verified.

## First test: UI only

Use a copy of your save. Open the update window and check:
- The normal update action is visible when a single owned framework is selected.
- The new scrollable feature list appears inside the existing dialog, without overlapping native controls.
- Technology controls, team selection, and native estimates remain usable.
- Missing features show localized names; changing technology enables/disables eligibility correctly.
- Closing/reopening resets selections; product update windows have no new controls.
- The log contains [Framework Expansion] Native update integration active.

Report a screenshot of the whole dialog and any log errors. Do not start feature work until the UI test passes.

## Second test: disposable save only

- Same-tech single and multiple features; mixed existing-spec tech upgrade plus features.
- Native employee effort increases; normal Finish blocks incomplete expansion; cancel leaves features unchanged.
- Completion adds the intended entries only, retains framework ID, owner, prior feature coverage and licenses; new designs can use additions.
- Verify old products, framework technology/date, royalties, native estimate behavior and completed save/reload.
- Mid-project reload, task renaming and mod deactivation with active work are not yet supported/tested. Do not rename or save/reload an active expansion, or remove the mod during one.
- Unknown game assemblies must leave vanilla UI alone. Multiplayer unsupported.

## Limitations

Only non-scripted level 0–2 subfeatures on existing specializations, with available technology and no external tool dependencies, are enabled initially. No new specialization technology, hardware or script-dependent features. Existing native ETA does not include additional feature work yet; the feature list explicitly notes this. The finish hook builds a merged coverage dictionary, invokes normal native completion, and assigns the dictionary afterward; rollback of a partial native failure and cache refresh remain to be verified. Native work items carry feature progress and an explicit name marker; persistence of active intent is not yet verified. No Steam Workshop build (compiled Harmony mods use full-trust DLL loading). Compatibility is deliberately locked to the inspected assembly; new betas require validation and updated fingerprints.

Dependency: [Lib.Harmony 2.3.6](https://www.nuget.org/packages/Lib.Harmony/2.3.6), MIT. No Unity or game DLL redistribution.
