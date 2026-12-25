# Framework Expansion

A Software Inc. mod for adding features to an existing framework through real development work, retaining its original identity and licensing history.

**Status: experimental source pilot for BetaSteam 2.0.8.** Not compiled or tested in the game. Do not use on a valued save.

- [Install and smoke-test the pilot](pilot/README.md)
- [Standalone source mod](pilot/FrameworkExpansion.cs)
- [Validation matrix](docs/test-matrix.md)
- [Beta 2 compatibility notes](docs/beta-2-compatibility.md)

The pilot uses the real game's feature catalog, technology checks and native SoftwareUpdate work item. Its guarded release adds feature coverage to the same framework after employees complete the work. Unknown game assembly fingerprints cannot enable writes. Single-player only.

Current limitations: one feature per active pilot task, existing tech levels only, no external tool dependencies, native code/art stage only, explicit release through the mod panel, no mid-task save/reload support. Pause the game before starting, cancelling, or releasing. Use the test checklist before any wider release.

The src/ and tests/ folders contain the original standalone development model and diagnostic code, not the installable pilot. Do not combine them with pilot/FrameworkExpansion.cs. No game DLLs or user saves are included.
