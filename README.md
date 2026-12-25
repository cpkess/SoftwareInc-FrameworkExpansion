# Framework Expansion
A Software Inc. mod project to add new features to existing frameworks without replacing their identity or licensing history.

**Developer preview — not playable yet.** The standalone expansion model and diagnostic mod are separate from the pending game integration. No proprietary game DLLs are included.

## Build
Install .NET SDK 8 and the .NET Framework 4.8 developer pack. Run `dotnet run --project tests/Tests.csproj` for standalone checks. Build the diagnostic mod with `dotnet build src/FrameworkExpansion.csproj -c Release -p:GameDir="YOUR SOFTWARE INC INSTALL DIRECTORY"`. API signatures and build compatibility are unverified.

## Roadmap
- Inspect actual game framework and feature APIs.
- Add feature eligibility and dependency validation.
- Connect expansion phases to native development tasks and employee work.
- Preserve original framework identity, licenses and royalties.
- Add UI, save persistence and atomic release with rollback.
- Test on disposable saves before distribution.

The diagnostic mod is intended to log API signatures only; no framework mutation is implemented. See https://swinc.net/wiki/index.php/Code_Modding.
