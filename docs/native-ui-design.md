# Native framework update workflow (BetaSteam 2.0.8)

The floating IMGUI pilot is rejected as a product interface. The supported release must integrate with the vanilla Your Releases > Frameworks workflow. Do not ship the floating overlay or require a separate release action.

## Player flow

1. Open Your Releases, select Frameworks, and select a player-owned framework.
2. Use the existing Update Framework action if present; otherwise add a native action to that framework's selection/context controls.
3. In the native update dialog, show the existing technology upgrade controls and add a feature selection section using the game's own UI controls, styles, localization conventions and selection behavior. Existing features are marked as included; missing features show native technology, prerequisite and dependency requirements. Allow multiple eligible features and combined technology upgrades.
4. Use the normal team assignment and project creation controls. Create a single native update work item with the selected technology changes and full incremental development effort for the selected new features.
5. Manage the update through the game's normal work item interface. The normal Finish action applies both changes exactly once. Cancellation leaves the framework unchanged. No second release button.
6. Save/reload must preserve pending expansion intent; completed expansion preserves framework identity, ownership, prior coverage and licensing. New products can use the added features; existing products remain unchanged.

## Integration plan

The supplied Beta 2.0.8 assembly contains FrameworkWindow, UpdateWindow and FrameworkDialog identifiers. The actual UI entry point, call signatures and event lifetimes must be verified before patching. Prefer extending the existing update dialog rather than cloning it. Inspect framework list selection callbacks and native update creation/completion; verify the chosen feature identifiers can be persisted using the native work item serializer or a versioned per-save record. If hooks require Harmony, use a separately licensed, explicitly declared compatible dependency; do not redistribute game binaries.

Use capability/signature checks plus a tested assembly fingerprint. Disable the extension (leave vanilla update functionality untouched) on incompatible builds. Single-player initially. Never intercept unrelated update work items.

## Acceptance criteria

- No floating button, IMGUI overlay, separate mod window, experimental checkbox or custom release button in the supported release.
- Native framework list and update dialog; player ownership respected.
- Existing technology-only update behavior is unchanged.
- Multi-feature and mixed update selection; costs and employee effort reflect additions.
- Native progress, team selection, cancellation and finish; persistence during work and after completion.
- No new framework identity or license reset; no duplicate or partial feature release.
- Verify against a disposable BetaSteam 2.0.8 save before distribution; revalidate new beta builds.

## Status

The native source implementation is in native/FrameworkExpansionNative.cs. Static inspection confirms the release list action, framework update dialog, native UI factories and update completion hook. The mod no longer uses IMGUI. It attaches to the existing update action or provides a guarded fallback within the game's release action panel. Multi-feature and mixed-technology work creation and normal Finish hooks are implemented in source. Build, runtime layout, employee work, save persistence, estimate accuracy and release atomicity still require validation. The pilot directory is historical only.