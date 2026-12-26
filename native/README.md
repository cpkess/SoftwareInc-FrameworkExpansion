# Native build and verification

The old Windows installer and pilot are historical. Use the compiled ZIP for installation. Only the mod assembly, the private Harmony dependency and its MIT license belong in the archive.

For maintainers, these commands run from the repository root with .NET 8. Set ManagedDir to the private game reference directory. Keep the game files outside the repository.

```sh
dotnet build native/FrameworkExpansion.Native.csproj -c Release -p:ManagedDir="$ManagedDir"
dotnet run --project tests/Tests.csproj -c Release
dotnet run --project verification/Verify.csproj -c Release -- "$ManagedDir" native/bin/Release/net48
```

The verification executable loads real game types and exercises the game's serializer on isolated objects. It also accepts the extracted DLLMods/FrameworkExpansion directory in place of the build directory. It does not start Unity. See the [audit](../docs/restart-audit.md) for remaining runtime checks.
