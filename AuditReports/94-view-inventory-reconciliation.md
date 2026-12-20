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
- The current cross-subtree matrix is **25 directed pairs / 29 candidate edges**; the matrix and `Tools/test_scene_rebuild_dependency_matrix.py` now include the restored UIManager dependencies. `Tools/generate_scene_dependency_reports.py` regenerated reports 45–47 from graph 42.

## Shovel cursor view extraction — 2026-12-20

- `ShovelViewAdapter` is attached to the original Shovel GameObject `44` and owns no serialized object references; its cursor is resolved lazily by the exact original child name. It therefore adds no Canvas serialized-field row and leaves the **421-row** field inventory and **25-pair / 29-edge** cross-subtree matrix unchanged.
- The scene component index and exact graph were refreshed after the adapter was attached; see `AuditReports/107-shovel-view-presentation.md`.
