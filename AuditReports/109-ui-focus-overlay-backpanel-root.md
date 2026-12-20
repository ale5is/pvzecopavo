# UI focus-overlay adapter moved onto inactive BackPanel — 2026-12-20

## Exact move

- Preserved `UIFocusOverlayAdapter` component fileID `196579831` and script GUID `839d81c53cbd428b852f39520f9870f6`.
- Moved only its owning GameObject from Canvas root `914` to the existing inactive BackPanel GameObject `1243`. Canvas no longer lists component `196579831`; BackPanel now lists it after its original Image component `4677`.
- The serialized `overlayRoot` now references BackPanel itself (`1243`); optional `overlayImage` remains null. The existing `UIManager` component `5764` remains on Canvas `914` and no longer has a concrete adapter pointer.
- BackPanel stays inactive at startup (`m_IsActive: 0`), first in Canvas sibling order, with its original RectTransform `4676`, CanvasRenderer `3666`, Image `4677`, sprite GUID `46eff2bfa5ff457479bd977946ae1287`, alpha, raycast state and local transform unchanged.

## Why the inactive owner is safe

- `UIManager.ResolveFocusOverlay` discovers providers with `GetComponentsInChildren<MonoBehaviour>(true).OfType<IUIFocusOverlay>()` during Awake, so it includes inactive BackPanel.
- `UIFocusOverlayAdapter` has no Awake/OnEnable/OnDisable callbacks. UIManager caches the interface while BackPanel is inactive. `Open` activates the owner and `Close` deactivates it; the cached interface remains valid and can reopen the same component.
- The Editor binding fixture now places the adapter on an inactive child, resolves it through UIManager, closes it, confirms the cached provider is retained, then reopens it again. The scene validator verifies one inactive BackPanel provider, exact self-reference, and close/reopen without saving or reserializing GameplayUI.
- The obsolete `Assets/Editor/UIFocusOverlayMigration.cs` was deleted. It exposed a menu that still tried to serialize the removed `UIManager.focusOverlayComponent` field. `UIManagerFocusOverlayMigration` is now the sole migration/validation entry point.

## Inventory impact

- Canvas field inventory remains **421 rows**. `UIFocusOverlayAdapter.overlayRoot` now has source subtree `BackPanel`, source path `Canvas/BackPanel`, target path `Canvas/BackPanel`, and `dependency_class=same Canvas subtree`.
- Cross-subtree dependency count changes from **25 directed pairs / 27 candidate edges** to **24 directed pairs / 26 candidate edges**. The `<CanvasRoot> -> BackPanel` edge is removed; the adapter's self-binding is internal to BackPanel.
- Canvas subtree/root groups increase from 27 to **28** because BackPanel is now an explicit source subtree; this is a grouping change, not an added cross-subtree edge.
- Exact graph remains **13,219 rows / 9,301 scene-object edges / 3,914 asset references**; component index remains **5,161 rows / 1,636 GameObjects / 5,158 components**. Only the adapter owner path changed.

## Validation

- `UIManagerFocusOverlayMigration.RunBatch`: PASS; exact YAML move, inactive provider discovery, Open/Close/reopen through the cached interface, original BackPanel IDs and self-binding verified.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0. `UIManagerFocusOverlayMigration`, `ChooserPresentationMigration`, `ChooserPanelPresentationMigration` and `ShovelViewPresentationMigration` all passed.
- Focused Python: UIManager focus overlay **5/5**, UI focus overlay port **9/9**, field inventory refresh **5/5**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**. Full Tools suite: **873/873 PASS**; `compileall Tools` and `git diff --check`: PASS.
- SCRIPT_MAP contains **770** current C# paths with zero missing GUIDs, missing catalog rows or stale rows. Unity inventory: 770 MonoScripts, 250 prefabs, 13 scenes and zero Missing Scripts.
- Evidence: `Logs/UIManagerFocusOverlayMigration-2026-12-20-backpanel.log`, `Logs/UIManagerFocusOverlayMigration-2026-12-20-backpanel-verify.log` and `Logs/PvZ-full-audit-2026-12-20-backpanel-root.log`.
- No Player build or broad gameplay Play Mode parity run is claimed.
