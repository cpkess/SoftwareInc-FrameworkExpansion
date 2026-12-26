# Static native integration audit

Inspected the user-supplied Assembly-CSharp.dll directly using ECMA-335 metadata and method-body token inspection. No proprietary DLLs or method bodies are included in this repository.

- SHA-256: 9a0dd0666596a9e4f9fc0ce073568b85e1a1b10bbc3d1fa740e36631a9b40faa
- MVID: 6636b8ef-8608-4adf-b8c3-3135bf735494
- Reported game version: BetaSteam 2.0.8

| Verified game entry point | Role |
|---|---|
| HUD.MyReleasesButton() / ProductWindow.ShowPlayer() | Player release management |
| ProductWindow.InitMode(int) | Mode 2 selects framework columns |
| ProductWindow.DoButtonCheck() | Native selection/action availability |
| ProductWindow.CreateUpdate() | Calls UpdateWindow.Show(SoftwareFramework) for a selected framework |
| UpdateWindow.Show(SoftwareFramework) | Framework-specific dialog initialization |
| UpdateWindow.GetActualTechs() | Changed technology levels, not a complete dictionary |
| UpdateWindow.RefreshData() | Native technology update estimates |
| UpdateWindow.LaunchUpdate() | Native work creation, team assignment, competency and dialog closing |
| WindowManager.SpawnLabel(), SpawnCheckbox(), SpawnScrollView(), SpawnButton() | Native themed UI components |
| SoftwareUpdate(SoftwareFramework, Dictionary<string, TechLevel>, string, int, uint, NetworkDeal) | Native work item constructor |
| SoftwareWorkItem.FeatureProgress | Native feature work effort and progress |
| SoftwareUpdate.Finish() / ActualFinish() | Normal completion and work item cleanup |
| SoftwareFramework.Update(...) | Changes technology; empty changes are a no-op |
| SoftwareFramework.Features | FeatureBase-keyed coverage dictionary |
| SoftwareUpdate.WriteSubData(Stream) | Writes framework ID, technology and feature records; actual save/reload behavior not validated |

The game UI factory's own scroll-view code accesses ScrollRect.content directly, and its checkbox factory accesses a child Text, supporting the selected native prefab approach. The asset/prefab hierarchy and layout cannot be verified from managed assemblies alone.

The source uses actual nested enum types (ScriptSystem.EntryPoint and DialogWindow.DialogType), actual ModBehaviour activation method OnActivate, and has no OnGUI, GUI or GUILayout usage. Runtime patching is via pinned Lib.Harmony 2.3.6, with an exact assembly compatibility gate.

## Verification boundaries
No C# compiler or Unity runtime was available in the development environment; a NuGet network attempt failed at DNS. Source was reviewed against metadata, but not compiled. Game runtime, visual layout, patch binding, native employee progress, normal Finish and save compatibility remain unverified. UI tests must precede gameplay tests on a disposable save. Partial native completion failure recovery, cached design availability, estimates and active-project persistence remain outstanding. Do not label this a release.
