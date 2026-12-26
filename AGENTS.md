# Codex handoff — Framework Expansion

The owner wants a working installable Software Inc. mod, not another prototype. Prior pilot and native experiments failed to install reliably. Start from verified game APIs; reuse prior code only after auditing it.

## Local environment
Prefer Codex on the owner's Windows gaming PC. Game root: E:\SteamLibrary\steamapps\common\Software Inc. Target BetaSteam 2.0.8. Managed references are in Software Inc_Data\Managed. Use these locally for compilation/inspection; never publish game DLLs or saves. Set up compiler/tooling in the agent environment with appropriate approvals, not by asking the owner to run build scripts. Do not edit the installed game, overwrite mod files or alter real saves without explicit permission. Use a disposable save for runtime testing.

## Required UX
Your Releases > Frameworks > select owned framework > Update Framework. Extend native update dialog with native game-styled controls for multiple new features, technology upgrades or both, and normal team assignment. Use native development progress, cancellation and Finish. No floating button, IMGUI overlay, separate release action or experimental toggle. Feature eligibility and effort must reflect game rules. Preserve framework ID, owner, previous coverage and licensing; existing products unchanged; future products can use new features. Support repeated expansions, save/reload during and after work, single-player first. Protect future betas with verified API and version checks, leaving vanilla untouched when incompatible.

## Build and acceptance
1. Inspect actual game assemblies and verify native hooks, UI lifetimes, serialization and task completion. Treat old static audit as hypotheses, not proof. Prior source compiler error was unresolved GUI; do not use built-in source compiler or the old installer.
2. Implement in a fresh branch, run compilation against real local game references and fix all errors. Run automated tests where feasible.
3. Validate native UI and development lifecycle with a disposable save where runtime access is available. Verify ordinary updates, cancellation, persistence, feature availability and framework identity. Explicitly distinguish tests run from tests not run.
4. Produce a ready-to-install ZIP containing compiled mod DLL and redistributable dependencies/licenses in correct DLLMods layout. No user compilation, CMD files or manual dependency installation. Publish a GitHub release/artifact if permissions allow, otherwise provide local ZIP path. Do not label it a verified working release if runtime tests remain outstanding.
5. Commit changes and report build/test evidence and remaining limitations. Do not publish private/proprietary files.

Prior attempts are in pilot/, native/, and src/. The owner specifically rejected the floating overlay and repetitive installation troubleshooting. Read docs/native-ui-design.md for acceptance criteria but verify independently. The repository currently has no working release.
