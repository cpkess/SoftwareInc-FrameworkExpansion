# BetaSteam 2.0.8 implementation audit

The historical src project logs API discovery and contains an independent model. The pilot uses a floating overlay. The native attempt depended on editable project names, used a fallback release button and excluded additional work from estimates. The current native project reuses the inspected game UI factories, update constructor and employee work records. It extends the existing Update action only.

The supplied Assembly-CSharp.dll has SHA-256
`9a0dd0666596a9e4f9fc0ce073568b85e1a1b10bbc3d1fa740e36631a9b40faa`.
The mod checks the module ID and hook signatures before use.

## Save and completion

The earlier audit incorrectly inferred single-player data loss from WorkItem.ReadData. Its caller is NetworkMessaging. Single-player saves use AltSerialize and native feature references are reconciled by SoftwareWorkItem.FixReferences. Framework Expansion stores a versioned list of intended feature IDs in the game's ModData under the framework and work item IDs. New projects also store the technology year for each selected ID. The native upgrade estimate and project details assume a previous technology exists, so new technology keys join the upgrade dictionary only at Finish. Native progress remains on the SoftwareUpdate. Finished and cancelled work is excluded when saving. Task names play no role.

Finish validates the intended IDs and completed progress before native ActualFinish. Coverage is prepared separately and published after native cleanup reports Done. A finalizer restores technology, date and update count if publication fails. It cannot undo arbitrary game or third-party cleanup side effects.

## Validation

The Release build used the supplied game libraries. Standalone model checks passed. The verification executable exercises the native serializer with isolated objects, hook discovery, pending record matching, missing and incomplete work, mixed updates, duplicate completion and repeat expansions. Group tests use the real feature unlock predicate, technology lookup and SoftwareFramework.ActuallyUpdate with isolated data. Live market checks, script execution and Unity interaction require the game.

No game runtime or Steam drive is mounted in the cloud instance. Validate the following on a disposable Windows save before public release.

- Verify mod loading, Harmony resolution and the native dialog layout, scrolling, selection reset, team changes, estimates and technology gating.
- Check ordinary product and technology-only updates, a feature-only project and a mixed project. Observe employee progress and cancel one project.
- Save and reload a renamed partial project, finish it, save again and repeat an expansion. Check framework identity, ownership, coverage, licensing, existing products and availability in a new design.
