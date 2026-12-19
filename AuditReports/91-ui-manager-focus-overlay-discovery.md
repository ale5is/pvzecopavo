# UIManager focus-overlay provider discovery — 2026-12-19

## Ownership change

`UIManager` no longer serializes a `MonoBehaviour focusOverlayComponent` pointer. It keeps a runtime-only `IUIFocusOverlay focusOverlayOwner`, resolves the unique provider from the Canvas hierarchy during `Awake` (including inactive descendants), and clears that owner during `OnDestroy`. The existing `OpenAndFocusUI` and `CloseUI` compatibility methods still dispatch through the interface.

The existing `UIFocusOverlayAdapter` remains the only provider on Canvas root GO `914`, component `196579831`. Its `overlayRoot` still targets the original inactive `BackPanel` GO `1243`; its optional `overlayImage` remains null. The original BackPanel hierarchy, transforms, image, color/alpha behavior and sibling ordering were not changed. Other serialized `UIManager` controller references and their scene values were preserved.

## Validation

- `UIManagerFocusOverlayMigration` is registered in `ProjectAuditRunner`. It verifies the source contract, a runtime provider fixture and Open/Close behavior, exact saved YAML IDs, unique Canvas provider, original overlay-root identity, and GameplayUI save/close/reopen.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**. The new validator logged `PASS`; all previously registered presentation/ownership validators also completed. Inventory: 13 scenes, 250 prefabs, 735 MonoScripts; Missing Scripts: 0; two previously documented original FTRuntime.SwfClip references remain unresolved.
- Python Tools suite: **782/782 PASS** with `ResourceWarning` treated as an error. This includes updating the original UIFocusOverlay regression tests to assert the new nonserialized interface-owner behavior. `compileall Tools`: PASS; `git diff --check`: PASS.
- SCRIPT_MAP: **735 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale rows. Static full-project audit reports zero duplicate GUIDs.
- Refreshed exact graph: **12,915 rows / 9,146 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene edges. No `UIManager.focusOverlayComponent` serialized edge remains; the adapter still points to `Canvas/BackPanel`.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/UIManagerFocusOverlay-validation.log` and `AuditReports/UnityEditor/00-summary.md`.
