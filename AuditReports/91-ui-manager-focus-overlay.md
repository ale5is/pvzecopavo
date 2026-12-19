# UIManager focus-overlay interface discovery — 2026-12-19

## Ownership boundary

`UIManager` no longer serializes a concrete `MonoBehaviour` pointer to the focus-overlay adapter. During its existing `Awake` composition pass it resolves exactly one `IUIFocusOverlay` provider from the Canvas hierarchy, stores the interface owner, and clears it during `OnDestroy`. The existing `OpenAndFocusUI` and `CloseUI` compatibility methods continue to dispatch through the interface.

This is a discovery/ownership port, not a new adapter: the original `UIFocusOverlayAdapter` remains the presentation owner and continues to own its overlay root and optional image.

## Exact serialized scene evidence

- Original Canvas GameObject `914`, `UIManager` component `5764`, and `UIFocusOverlayAdapter` component `196579831` are unchanged.
- `UIManager` no longer serializes `focusOverlayComponent`.
- `UIFocusOverlayAdapter` retains `overlayRoot` GameObject `1243` and its original null optional `overlayImage` reference.
- The Canvas hierarchy contains exactly one `IUIFocusOverlay` provider, the existing component `196579831` on GameObject `914`.
- Other `UIManager` controller/reference fields and their current scene values remain unchanged. Existing `Adventure` callers still use the same public Open/Close methods.

## Validation

- `Tools/test_ui_manager_focus_overlay_migration.py`: **5/5 PASS**. The earlier `Tools/test_ui_focus_overlay_port.py` assertions were updated for the new runtime-only interface-owner contract.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**. The validator exercised provider discovery and the original overlay Open/Close behavior in a binding fixture, checked exact Canvas component identities and the overlay-root reference, and passed GameplayUI save/close/reopen. All other registered presentation/ownership validators also completed.
- Full Python Tools suite: **782/782 PASS** with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Current Unity inventory: 13 scenes, 250 prefabs, 735 MonoScripts, zero Missing Scripts; two documented original `FTRuntime.SwfClip` references remain unresolved. The only compiler warning was the pre-existing unused local in `ZombieManager.cs:1635` (CS0219).
- SCRIPT_MAP: 735 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Static full-project audit reports zero duplicate GUIDs. Exact scene graph: 12,915 rows / 9,146 scene-object edges; 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups, zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/00-summary.md` and the local Unity log `AuditReports/UnityEditor/UIManagerFocusOverlay-validation.log` (ignored by Git unless explicitly added).
