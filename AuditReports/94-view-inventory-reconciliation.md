# Canvas view ownership inventory reconciliation — 2026-12-19

The static field inventory had not yet been taught about three already-completed same-object view adapters. Their scene graph references were correct, but `AuditReports/40-canvas-script-field-dependency-audit.csv` still attributed those bindings to the old controllers. `Tools/refresh_canvas_field_inventory.py` now records the actual serialized owner and exact scene target for each binding.

| Controller | Adapter-owned view bindings | Controller-owned fields retained |
|---|---:|---|
| FlagMeter | 12 | `lvFlagPrefab` |
| BigTitle | 2 | none of the moved Text refs |
| GoOtherMap | 2 | none of the moved Image refs |
| GlobalEffect | 6 | state/event API only |
| Timetable | 11 | wind settings and weather/gameplay state |
| SetPanel | 11 | settings/gameplay state and public commands |
| MoreOption | 22 | page/controller state |

The three reconciled ports preserve the existing scene objects and adapters: FlagMeter component `196579860`, BigTitle component `196579861`, and GoOtherMap component `196579862`. Their existing Editor migration validators already verify exact targets, inactive hierarchy state, controller APIs and save/close/reopen behavior. No scene or runtime C# files were changed by this inventory reconciliation.

## Validation

- Canvas field inventory: **423 rows**; no stale view rows remain under `FlagMeter`, `BigTitle`, `GoOtherMap`, `GlobalEffect`, `Timetable`, `SetPanel` or the `MoreOption`-backed SetPanel controller.
- Cross-subtree summary remains **21 directed pairs / 23 candidate edges**.
- Focused tests: FlagMeter **6/6**, BigTitle **6/6**, GoOtherMap **6/6 PASS**.
- Full Python Tools suite: **800/800 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS.
- No Unity rerun was needed: this change only reconciles the generated static inventory and tests; the existing full Unity `ProjectAuditRunner.RunBatch` validations remain unchanged.

## Follow-up: restored UIManager scene bindings — 2026-12-20

- The additive-scene follow-up restored six still-live `UIManager` bindings that had been cleared: `BattleUI`, `SetPanel`, `LastStandBtn`, `chatInput`, `OpenChatButton` and `QuickChatGroup`. `ChatBox` and `OutChatBox` remain intentionally unbound per their presentation migrations.
- `Tools/refresh_canvas_field_inventory.py` now preserves/reconstructs those six exact graph bindings while continuing to prune the eight obsolete BattlePlayerList animation-array rows. The current Canvas field inventory is **421 rows**.
- At the UIManager restoration stage, the cross-subtree matrix was **25 directed pairs / 29 candidate edges**; the matrix and `Tools/test_scene_rebuild_dependency_matrix.py` included the six restored UIManager dependencies. Reports 45–47 were regenerated from graph 42.

## Shovel cursor view extraction — 2026-12-20

- `ShovelViewAdapter` is attached to the original Shovel GameObject `44` and owns no serialized object references; its cursor is resolved lazily by the exact original child name. It therefore adds no Canvas serialized-field row and leaves the **421-row** field inventory and **25-pair / 29-edge** cross-subtree matrix unchanged.
- The scene component index and exact graph were refreshed after the adapter was attached; see `AuditReports/107-shovel-view-presentation.md`.

## Chooser adapter moved under the inactive Battle root — 2026-12-20

- `ChooserPresentationAdapter` component `196579837` moved from Canvas GO `914` to the existing Battle GO `1153`; its `seedChooser` (`5330`) and `zombieChooser` (`4972`) references and both persistent `UIManager.ChangeChooser` events remain intact.
- This is safe because `UIManager.Awake` discovers `IChooserPresentation` with `GetComponentsInChildren<MonoBehaviour>(true)`, and the adapter has no Awake/OnEnable/OnDisable callbacks. The Editor validators verify it remains discoverable while Battle is inactive and still serves Almanac page-count queries.
- The 421-row Canvas field inventory now records both chooser fields as internal Battle-subtree bindings; the cross-subtree matrix is **25 directed pairs / 27 candidate edges**. The two edges no longer cross from Canvas root to Battle.

## Focus overlay adapter moved onto BackPanel — 2026-12-20

- `UIFocusOverlayAdapter` component `196579831` now lives on inactive BackPanel GO `1243`, with `overlayRoot` self-bound and `overlayImage` still null. UIManager discovers it with `GetComponentsInChildren<MonoBehaviour>(true)` and retains the interface reference while the adapter disables itself through Close.
- The 421-row Canvas field inventory now marks `UIFocusOverlayAdapter.overlayRoot` as internal to BackPanel. Cross-subtree matrix falls from **25 pairs / 27 edges** to **24 pairs / 26 edges**.
- BackPanel's Transform, Image, CanvasRenderer, inactive state, sibling order and visual settings are unchanged; see `AuditReports/109-ui-focus-overlay-backpanel-root.md`.

## Battle-entry adapter moved onto inactive Battle — 2026-12-20

- `BattleEntryPresentationAdapter` component `1776070185` now lives on inactive Battle GO `1153`; its Shovel `4912`, Glove `5019` and CreatePanel `5274` references are preserved. `UIManager.ResolveBattleEntryPresentation()` discovers it with the inactive-inclusive hierarchy scan and caches it before Battle activation.
- The Shovel edge is internal to Battle; Glove and CreatePanel remain explicit cross-subtree call-outs. The 421-row Canvas field inventory now records source path `Canvas/Battle`, and the cross-subtree matrix falls from **24 pairs / 26 edges** to **23 pairs / 25 edges**. Canvas groups remain **28**.
- See `AuditReports/110-battle-entry-adapter-battle-root.md` for the exact move, resolver fixture and validation evidence.

## QuickChatGroup duplicate reference removed — 2026-12-20

- Removed `UIManager.QuickChatGroup` (GO `69`) because `MoreOptionPresentationAdapter.MOQuickChatPage` already owns that exact target. `SetPanel.SetQuickChatGroupActive(bool)` delegates to the existing view adapter, and UIManager preserves the call position before Battle activation.
- UIManager's six previously restored bindings are now five; the two chat roots remain null. The exact Canvas field inventory removes the duplicate UIManager row while retaining the MoreOption adapter row.
- Cross-subtree matrix moves from **23 pairs / 25 edges** to **22 pairs / 24 edges**; Canvas groups remain **28**. See `AuditReports/111-quick-chat-group-moreoption-owner.md` for validation.
- Focused Python: MoreOption **14/14**, SetPanel/MoreOption **7/7**, UIManager focus-overlay **5/5**, BattleEntry **7/7**, inventory **6/6**, matrix **3/3** PASS. Full Tools suite: **876/876 PASS**; `compileall Tools`, static audit and `git diff --check`: PASS.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit code 0; 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two existing missing serialized references and zero unresolved persistent UnityEvent methods. Evidence: `AuditReports/111-quick-chat-group-moreoption-owner.md` and `Logs/PvZ-full-audit-2026-12-20-quickchat-moreoption-pass2.log`.

## BattleUI and LastStandBtn moved into the inactive Battle adapter ? 2026-12-20

- `BattleEntryPresentationAdapter` component `1776070185` on inactive Battle GO `1153` now owns the root through `BattleRoot => gameObject` and original LastStandBtn GO `1022` through `lastStandButton`.
- `UIManager.BattleUI` and `UIManager.LastStandBtn` remain public compatibility accessors but are no longer serialized fields. UIManager's three remaining serialized bindings are `SetPanel`, `chatInput` and `OpenChatButton`; ChatBox/OutChatBox remain null.
- Canvas field inventory: **419 rows**. Cross-subtree matrix: **22 directed pairs / 22 candidate edges**. The `<CanvasRoot> -> Battle` group is reduced to the single lifecycle-dependent `LVStartEffectPresentationAdapter.lvStartEf` edge.
- Exact graph: **13,217 rows / 9,299 scene-object edges / 3,914 asset references**; component index: **5,161 rows / 1,636 GameObjects / 5,158 components**. Canvas groups remain 28.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` PASS, read-only; full Tools suite **878/878 PASS**. See `AuditReports/112-battle-ui-root-properties.md`.
## UIManager null chat bindings removed ? 2026-12-20

- Removed serialized `ChatBox` and `OutChatBox` from UIManager component `5764`: both were `{fileID: 0}` and all `SetActive` calls guarded by them were no-ops. Removed only those fields/branches and null YAML keys; preserved actual Chatbox GO `310`, OutChatView GO `771`, child hierarchies and both message providers.
- Regression coverage updated in ChatInput, ChatTextHistory, OutChat and UIManager focus-overlay validators. Full Tools suite **879/879 PASS**; Unity full ProjectAuditRunner exit code 0, read-only. See `AuditReports/112-battle-ui-root-properties.md`.
## UIManager.ChatInput now resolves the existing singleton ? 2026-12-20

- Removed UIManager's serialized `chatInput` reference and replaced it with `private ChatInput chatInput => ChatInput.Instance`. ChatInput already sets/clears this singleton in Awake/OnDestroy and existing callers use it directly; UIManager does not read it in Awake. The ChatInput component and its same-object InputField adapter remain unchanged.
- UIManager now has two serialized bindings: SetPanel `6204` and OpenChatButton GO `539`. Canvas field inventory **418 rows**; graph **13,216 rows / 9,298 scene-object edges**; cross-subtree matrix **21/21**. Full suite **879/879 PASS**; Unity ProjectAuditRunner exit 0, read-only. See `AuditReports/112-battle-ui-root-properties.md`.
## OpenChatBtn visibility delegated to its own GameObject ? 2026-12-20

- Added `OpenChatButtonPresentationAdapter` component `196580121` to original GO `539`. UIManager discovers it in the inactive-inclusive Canvas hierarchy and delegates the existing Android-only visibility toggle from Start. `GameManager.Awake` initializes `isAndroid` before Start.
- Removed UIManager's serialized `OpenChatButton` pointer; preserved original Button `173571582` and its single persistent callback to UIManager `OpenChatBtn`. UIManager now retains only SetPanel `6204`.
- Canvas field inventory **417 rows**; graph **13,217 rows / 9,298 scene-object edges**; component index **5,162 rows / 1,636 GameObjects / 5,159 components**; cross-subtree matrix **20/20**. Full suite **884/884 PASS**; Unity ProjectAuditRunner exit 0, read-only. See `AuditReports/112-battle-ui-root-properties.md`.
## SetPanel controller resolved without a UIManager serialized field ? 2026-12-20

- UIManager now resolves the original inactive SetPanel component `6204` on GO `1375` with `GetComponentsInChildren<SetPanel>(true)` and exposes the existing public `SetPanel` name as a compatibility property. No external assignment existed; all existing reads remain unchanged.
- Preserved SetPanel's 11-target same-object adapter `196579859`, inactive startup state, 31 persistent events and SeedBank settings-context binding in either initialization order.
- UIManager now has zero serialized view bindings. Canvas inventory **416 rows**, graph **13,216 rows / 9,297 scene-object edges**, cross-subtree matrix **19/19**. Full suite **885/885 PASS**; Unity ProjectAuditRunner exit 0, read-only. See `AuditReports/112-battle-ui-root-properties.md`.
