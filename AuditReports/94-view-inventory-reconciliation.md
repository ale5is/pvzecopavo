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
