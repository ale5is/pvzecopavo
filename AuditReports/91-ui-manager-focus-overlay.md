# UIManager focus-overlay interface discovery — 2026-12-19

## Ownership boundary

`UIManager` no longer serializes a concrete `MonoBehaviour` pointer to the focus-overlay adapter. During its existing `Awake` composition pass it resolves exactly one `IUIFocusOverlay` provider from the Canvas hierarchy, stores the interface owner, and clears it during `OnDestroy`. The existing `OpenAndFocusUI` and `CloseUI` compatibility methods continue to dispatch through the interface.

This is a discovery/ownership port, not a new adapter: the original `UIFocusOverlayAdapter` remains the presentation owner and continues to own its overlay root and optional image.

## Exact serialized scene evidence

- Original Canvas GameObject `914`, `UIManager` component `5764`, BackPanel GameObject `1243`, and `UIFocusOverlayAdapter` component `196579831` are unchanged.
- `UIManager` no longer serializes `focusOverlayComponent`.
- `UIFocusOverlayAdapter` retains `overlayRoot` GameObject `1243` and its original null optional `overlayImage` reference.
- The Canvas hierarchy contains exactly one `IUIFocusOverlay` provider, the existing component `196579831` on inactive BackPanel GameObject `1243`.
- Other `UIManager` controller/reference fields and their current scene values remain unchanged. Existing `Adventure` callers still use the same public Open/Close methods.

## Validation

- `Tools/test_ui_manager_focus_overlay_migration.py`: **5/5 PASS**. The earlier `Tools/test_ui_focus_overlay_port.py` assertions were updated for the new runtime-only interface-owner contract.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**. The validator exercised provider discovery and the original overlay Open/Close behavior in a binding fixture, checked exact Canvas component identities and the overlay-root reference, and passed GameplayUI save/close/reopen. All other registered presentation/ownership validators also completed.
- Full Python Tools suite: **782/782 PASS** with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Current Unity inventory: 13 scenes, 250 prefabs, 735 MonoScripts, zero Missing Scripts; two documented original `FTRuntime.SwfClip` references remain unresolved. The only compiler warning was the pre-existing unused local in `ZombieManager.cs:1635` (CS0219).
- SCRIPT_MAP: 735 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Static full-project audit reports zero duplicate GUIDs. Exact scene graph: 12,915 rows / 9,146 scene-object edges; 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups, zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/00-summary.md` and `AuditReports/UnityEditor/UIManagerFocusOverlay-validation.log`.

## BackPanel self-owned adapter follow-up — 2026-12-20

- Preserved adapter component `196579831` and moved its owner from Canvas GO `914` to the existing inactive BackPanel GO `1243`. The `overlayRoot` field now points to the same BackPanel GameObject; optional `overlayImage` remains null. BackPanel RectTransform `4676`, CanvasRenderer `3666`, Image `4677`, inactive startup state, sibling order, sprite, alpha and raycast state remain unchanged.
- `UIManager.ResolveFocusOverlay` already scans `GetComponentsInChildren<MonoBehaviour>(true)` during Awake. The adapter has no Awake/OnEnable/OnDisable callbacks, so UIManager caches it while BackPanel is inactive; `Open` activates the owner and `Close` deactivates it without losing the cached interface.
- The Editor fixture now places the adapter on an inactive child, resolves it through UIManager, closes it, and reopens it again through the same cached interface. The scene validator verifies one inactive BackPanel provider, exact owner/self-reference and close/reopen without saving or reserializing GameplayUI.
- The stale `Assets/Editor/UIFocusOverlayMigration.cs` menu tool was deleted: it still attempted to write the removed `UIManager.focusOverlayComponent` field and duplicated the active validator. `UIManagerFocusOverlayMigration` is now the single migration/validation entry point.
- Canvas field inventory remains **421 rows**; `UIFocusOverlayAdapter.overlayRoot` is now an internal BackPanel-subtree binding. Cross-subtree matrix falls from **25 pairs / 27 edges** to **24 pairs / 26 edges**.
- Focused tests: `UIManagerFocusOverlayMigration` **5/5**, UI focus-overlay port **9/9**, field inventory refresh **5/5**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**. Full Tools suite: **873/873 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS, exit code 0. `UIManagerFocusOverlayMigration`, `ChooserPresentationMigration`, `ChooserPanelPresentationMigration` and `ShovelViewPresentationMigration` all passed. Evidence: `Logs/PvZ-full-audit-2026-12-20-backpanel-root.log` and `Logs/UIManagerFocusOverlayMigration-2026-12-20-backpanel-verify.log`.

## Follow-up: QuickChatGroup is now owned by MoreOption — 2026-12-20

- `UIManager.QuickChatGroup` was a duplicate serialized pointer to GO `69`; `MoreOptionPresentationAdapter.MOQuickChatPage` already owned the same object. Removed the UIManager field and scene YAML line.
- `SetPanel.SetQuickChatGroupActive(bool)` delegates to the existing MoreOption adapter binding. `UIManager.OpenBattleUI()` calls it in the original position before activating Battle. The MoreOption validator verifies the GO69 target and rejects a UIManager QuickChatGroup field.
- The UIManager legacy-binding validator now expects five active restored references; `ChatBox` and `OutChatBox` remain null. Full Unity/Python validation for this follow-up is recorded in `AuditReports/111-quick-chat-group-moreoption-owner.md`.
- Validation: MoreOption **14/14**, UIManager focus-overlay **5/5**, full Tools suite **876/876 PASS**; Unity `ProjectAuditRunner.RunBatch` PASS, exit code 0. The final audit reports zero Missing Scripts and zero unresolved persistent UnityEvent methods.

## Follow-up: Battle root accessors now come from inactive Battle provider ? 2026-12-20

- `UIManager.BattleUI` and `UIManager.LastStandBtn` are now read-only compatibility properties backed by `IBattleEntryPresentation`; their serialized fields were removed from component `5764`.
- `BattleEntryPresentationAdapter` on inactive Battle GO `1153` exposes its own root and owns LastStandBtn GO `1022`. `UIManager.Awake` already discovers the provider with `GetComponentsInChildren<MonoBehaviour>(true)`; the adapter has no lifecycle callbacks.
- UIManager now retains three serialized bindings (`SetPanel`, `chatInput`, `OpenChatButton`); the LastStand button's original persistent `StartLastStand` callback is unchanged. Inventory 419 rows; matrix 22 pairs / 22 edges.
- The full audit's scene validators now close/reopen without saving the open scene, and `.gitattributes` pins Unity `.unity` assets to LF. Full suite 878/878 and Unity ProjectAuditRunner PASS. See `AuditReports/112-battle-ui-root-properties.md`.
