# QuickChatGroup delegated to existing MoreOption adapter — 2026-12-20

## Exact ownership

- Removed the serialized `UIManager.QuickChatGroup` field and its GameplayUI YAML reference to GameObject `69`.
- `MoreOptionPresentationAdapter` component `196579838` on inactive MoreOption GO `653` already serializes `MOQuickChatPage -> GO69` and exposes it through `IMoreOptionPresentation.MOQuickChatPage`; no duplicate adapter field or scene object was added.
- Added `SetPanel.SetQuickChatGroupActive(bool)`, which resolves the existing `MOQuickChatPage` property and calls `SetActive(active)` when present. `UIManager.OpenBattleUI()` delegates to this method at the same point as the old direct call: after `battleEntryPresentationOwner.OpenBattleUI()` and before `BattleUI.SetActive(true)`.

## Why behavior is preserved

- `SetPanel.Awake` already discovers `IMoreOptionPresentation` through `transform.root.GetComponentsInChildren<MonoBehaviour>(true)` and caches the inactive MoreOption adapter before the settings controller is used.
- The adapter has no Awake/OnEnable initialization requirement. The method only toggles the same GameObject `69` using the same `SetPanel.OpenQuickChat` value and at the same call position.
- `UIManager` no longer serializes the duplicate target. The MoreOption validator checks the exact GO69 binding, the new SetPanel delegate, the UIManager call order and absence of a QuickChatGroup field in both source and scene YAML. The UIManager legacy-binding validator now expects five restored active references.

## Inventory impact

- Canvas field inventory: **420 rows** (one duplicate UIManager row removed; the MoreOption adapter row remains).
- Cross-subtree matrix: **22 directed pairs / 24 candidate edges**, down from **23 / 25**. The `<CanvasRoot> -> MoreOption` edge is removed; the target is internal to the MoreOption adapter subtree.
- Canvas groups remain **28**. Exact graph, edge and script-map counts are recorded after regeneration in reports 40–47 and `Assets/SCRIPT_MAP.csv`.

## Validation

- Focused Python: MoreOption migration **14/14**, SetPanel/MoreOption port **7/7**, UIManager focus-overlay migration **5/5**, BattleEntry port **7/7**, Canvas field inventory **6/6**, dependency matrix **3/3** PASS.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0. `MoreOptionPresentationMigration`, `UIManagerFocusOverlayMigration`, `BattleEntryPresentationMigration`, chooser, chooser-panel and Shovel validators all passed. The refreshed Editor summary reports 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two existing missing serialized references, 186 persistent UnityEvents and zero unresolved event target methods.
- Full Python Tools suite: **876/876 PASS** with `ResourceWarning` treated as an error; `compileall Tools`, `Tools/audit_static.py` and `git diff --check`: PASS. SCRIPT_MAP: 770 current C# paths, zero missing metadata GUIDs/catalog rows/stale rows (one known `SwampStone.cs` basename collision).
- No Player build or broad gameplay Play Mode parity run is claimed.

## Subsequent Battle-root property follow-up ? 2026-12-20

- After removing QuickChatGroup, the remaining `UIManager.BattleUI` and `LastStandBtn` serialized references were moved into `BattleEntryPresentationAdapter` on inactive Battle GO `1153`. UIManager retains only `SetPanel`, `chatInput` and `OpenChatButton` as serialized view bindings.
- The public compatibility names remain read-only properties backed by the cached provider; the adapter owns the Battle root and LastStandBtn GO `1022`. Existing call order and the persistent `StartLastStand` event remain unchanged.
- Inventory advances from 420 to **419 rows**; cross-subtree matrix from **22/24** to **22/22**. See `AuditReports/112-battle-ui-root-properties.md`.
