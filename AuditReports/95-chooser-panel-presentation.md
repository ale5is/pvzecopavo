# SeedChooser / ZombieChooser page-control view extraction — 2026-12-19

## Ownership change

`SeedChooser` and `ZombieChooser` no longer serialize their page roots, card-size reference, or three page/control transforms. The same-object `ChooserPanelViewAdapter` owns these bindings through the shared `IChooserPanelView` contract.

| Original owner | Original GameObject / controller | Adapter | Preserved targets |
|---|---|---|---|
| SeedChooser | GO `486` / component `5330` | component `196579866` | Pages `4295`, `4605`; card-size `4915`; controls `4599`, `4656`, `4114` |
| ZombieChooser | GO `102` / component `4972` | component `196579867` | Page `4689`; card-size `5386`; controls `3993`, `4097`, `4834` |

Both controllers lazily discover exactly one same-object `IChooserPanelView`, including before `Awake`, because the chooser GameObjects are inactive in the hierarchy during normal Canvas startup. Existing compatibility properties and consumers remain available. Page activation, card discovery, and control visibility now dispatch through the adapter. The adapter itself has no `Awake` or `OnEnable` dependency.

`ChooserPresentationAdapter`, `UIPlantCardAnimation`, and SeedBank card-context binding continue using the same original chooser controllers. The two existing Editor fixture migrations now add the adapter before constructing chooser controllers, so their setup matches the actual runtime composition.

## Validation

- Focused Unity `ChooserPanelPresentationMigration`: PASS. It exercises pre-Awake compatibility access, both page counts, card discovery, page switching, control activation, exact scene references, original controller dependencies, inactive hierarchy, and saved-scene close/reopen.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. 744 scripts, 250 prefabs and 13 scenes inspected; Missing Scripts: 0; missing serialized references: 2 (the previously documented missing SWF clips); 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python tests: **8/8 PASS**.
- Full Python Tools suite: **808/808 PASS**, with `ResourceWarning` treated as an error.
- `compileall Tools`, `audit_static.py`, `generate_script_map.py`, `refresh_canvas_field_inventory.py`, `generate_scene_dependency_reports.py`, and `git diff --check`: PASS.
- SCRIPT_MAP: 744 C# paths; missing metadata GUIDs: 0; missing catalog rows: 0; stale catalog rows: 0. The existing two-path `SwampStone.cs` basename collision remains separately represented.
- Exact scene graph: 12,923 rows / 9,150 scene-object edges; 38 root-dependency groups; three cross-root pairs / 11 edges; 27 Canvas subtree groups. Canvas field inventory records the 11 new adapter bindings and no stale chooser view-field rows.

No Player build or broad gameplay Play Mode parity run was performed. This extraction is validated by Editor fixtures and exact serialized-scene checks, not by a live match.

## Parent chooser-port ownership follow-up — 2026-12-20

- The parent `ChooserPresentationAdapter` component `196579837` now resides on inactive Battle GO `1153`, not Canvas GO `914`. Its two original serialized targets remain SeedChooser `5330` and ZombieChooser `4972`.
- This does not change either same-object `ChooserPanelViewAdapter` (`196579866` / `196579867`). `UIManager` discovers the parent port through `GetComponentsInChildren<MonoBehaviour>(true)`; both Editor validators confirm inactive-hierarchy discovery and exact component ownership.
