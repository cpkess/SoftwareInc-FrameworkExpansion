# Framework Expansion

A Software Inc. mod for adding features to an existing framework through real development work while retaining its original identity and licensing history.

## Intended workflow

**Your Releases > Frameworks > Update Framework**

Extend the normal framework update dialog to support new features, technology upgrades, or both. Use the game's normal team assignment, progress and Finish action. No floating interface or separate release workflow.

- [Native UI design and acceptance criteria](docs/native-ui-design.md)
- [Beta 2 compatibility notes](docs/beta-2-compatibility.md)

## Status

Target: BetaSteam 2.0.8 and future beta builds after compatibility validation. Native integration is not yet implemented or tested. The earlier IMGUI overlay in [pilot/](pilot/) is an experimental historical prototype, not the intended interface or a recommended installation. The src/ and tests/ folders contain the standalone rules prototype. No game DLLs or user saves are included.

Do not use the pilot on a valued save. No production release is available.
