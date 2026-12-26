# Framework Expansion

A Software Inc. mod for adding features to existing frameworks through real development work, without replacing the framework's identity or licensing history.

## Workflow

**Your Releases > Frameworks > select an owned framework > Update Framework**

The native update integration extends the normal game dialog with a scrollable list of missing features using the game's own controls. Select multiple eligible features, optionally upgrade existing technology, use normal development teams, then use the usual native Finish action. No floating UI or separate release panel.

## Current build

**Native development preview for the supplied BetaSteam 2.0.8 assembly; not compiled or runtime-verified.** Do not use on a valued save.

- [Build, install and UI smoke test](native/README.md)
- [Native integration source](native/FrameworkExpansionNative.cs)
- [Windows build launcher](native/Build-Windows.cmd)
- [Native UI acceptance criteria](docs/native-ui-design.md)
- [Static API audit](docs/native-static-audit.md)

Download the repository ZIP, extract it, and run the build launcher in the **native** folder. The previous pilot folder is obsolete. The new version uses a pinned private Harmony dependency; no game DLLs or saves are distributed. Unknown beta assemblies leave vanilla functionality untouched.

Current limitations: existing specialization subfeatures only, no external tool or script-dependent features, single-player, vanilla ETA excludes new feature effort, pause for launch and completion, active-project save/reload and atomic failure recovery not yet validated. No tested production release.
