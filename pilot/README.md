# Beta 2.0.8 experimental pilot

**Uncompiled in the development environment; not a production release.** The built-in source compiler failed to resolve UnityEngine.GUI. The supplied game archive contains UnityEngine.IMGUIModule.dll; build externally using explicit references instead. Do not install the .cs source alongside the DLL.

## Windows build and install

1. Download the repository ZIP from https://github.com/cpkess/SoftwareInc-FrameworkExpansion/archive/refs/heads/main.zip and extract it.
2. Close Software Inc. Open the extracted `pilot` directory and run `Build-Windows.cmd` (or run `powershell -NoProfile -File .\\Build-Windows.ps1` from PowerShell if permitted). The launcher sets execution policy for that process only.
3. Paste the game root from Steam > Manage > Browse local files. The script uses the Windows .NET Framework compiler and explicit local game references, including IMGUI. No game DLL is copied or published.
4. If compilation succeeds, enter YES to install; prior mod source/DLL is backed up outside the mod folder. If it fails, send `pilot/build/compiler.log`. No installed files are modified on compiler failure.
5. Restart the game, enable the mod, and load a disposable test save. Leave experimental actions disabled for the first smoke test.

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
