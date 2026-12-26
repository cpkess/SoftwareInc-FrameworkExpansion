# Restart audit — 2026-12-25

Incomplete implementation checkpoint, not a release.

## Evidence

Inspected AGENTS.md and historical src/, pilot/ and native/ implementations. Extracted user-supplied managed.zip outside the checkout; proprietary assemblies and decompiled inspection files must never be committed or distributed.

Installed .NET SDK and ILSpy in the cloud workspace. Native Release build against supplied Managed assemblies succeeds with zero warnings and zero errors after adding the missing UnityEngine.TextRenderingModule reference. Existing tests/Tests.csproj model checks pass. These tests exercise src/Expansion.cs, not native integration.

## Confirmed blockers

- pilot/ uses the rejected OnGUI overlay. src/DiscoveryMod.cs is discovery tooling, not an implementation.
- Native expansion identity depends on editable task names.
- Inspected WorkItem.ReadData: framework update reconstruction invokes the normal SoftwareUpdate constructor from saved technology changes, then LoadProgressData. Inspected SoftwareUpdate.LoadProgressData: it restores progress only for feature IDs already present. Appended expansion features are not reconstructed. The old implementation therefore does not support required mid-project persistence.
- Native completion runs framework Update and Kill before the mod postfix assigns feature coverage. Transactional failure handling and derived-state refresh remain unverified.
- Layout attachment relies on finding a vertical layout ancestor. Scene behavior and control lifetime remain untested.
- Feature effort is appended to work but the selection UI does not include it in native estimates.

## Continuation

The owner selected continuation on their Windows gaming PC. Read AGENTS.md there and inspect E:\SteamLibrary\steamapps\common\Software Inc. Validate actual assembly identity and native persistence hooks before implementing durable expansion records. Implement and test native UI, work creation, cancellation, repeated completion, rename safety and save/reload using a disposable save. Do not install over existing mod files or alter real saves without permission.

No ready-to-install release ZIP has been produced. Native runtime testing has not run. A successful build of the historical implementation is not acceptance. Finish implementation, run feasible tests, package only compiled mod plus redistributable dependencies/licenses in DLLMods layout, and push the completed work. Never package game DLLs or user saves.
