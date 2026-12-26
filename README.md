# Framework Expansion

Precompiled test build for Software Inc. BetaSteam 2.0.8 on Windows. The build and headless checks passed. The mod still needs an in-game test on a disposable save.

## Installation

Close Software Inc. Extract the ZIP into the game folder so the mod is at `DLLMods/FrameworkExpansion/FrameworkExpansion.dll`. Keep the included `lib/0Harmony.dll` in place. Move any older Framework Expansion or pilot folder outside DLLMods first. Start the game and enable Framework Expansion in the code mod settings. Use a disposable single-player save and keep the mod enabled while work is pending.

## Updating a framework

In Your Releases, open Frameworks, select one framework you own and choose Update Framework. Drag the lower-right corner to resize the window. The feature cards use the same categories and star levels as New Software. Included features are checked and locked. Hover over a disabled feature for the reason. Select additional features and optionally raise technology levels. Choose development teams and start the update. Use the normal project controls to cancel or Finish. An update with no added features follows the original game path.

The supported additions are compatible, unlocked level 0–2 subfeatures on existing specializations. Hardware, scripted features, specializations with external tooling dependencies and multiplayer are excluded. Existing features and unavailable choices appear as disabled rows. The extension requires a supported native layout and the inspected assembly version.

See [build and verification](native/README.md) and [audit](docs/restart-audit.md) for test scope and remaining checks.
