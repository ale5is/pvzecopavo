# Code-review follow-up — LevelSelector and external-asset inventory — 2026-12-19

## Findings addressed

The read-only CoS review of `7a17d6b8` identified two correctness gaps:

1. `LevelSelectorPresentationMigration.ValidateCompatibilityFixture` originally added its controller to an active fixture GameObject. That did not prove the public `IconPrefab` compatibility property worked before `Awake`. The fixture now deactivates its owner before adding either component, verifies the previous `LevelSelector.Instance` remains unchanged, then exercises adapter getter/setter access while the controller is still before `Awake`.
2. `Tools/refresh_canvas_field_inventory.py` hardcoded external-asset adapter source GameObject fileID `259`. It now resolves the source owner from the unique `m_GameObject` edge in `42-scene-reference-graph.csv`, keyed by scene, adapter component type and exact GameObject path. When an existing row differs only by its source GO fileID (or prior scene name), it refreshes that row; unrelated stale fields still fail closed.

The corrected inventory attributes `LevelSelectorPresentationAdapter.iconPrefab` to GO `753`, and all six `GloveViewAdapter` sprite references to GO `158`. Other external-asset owners remain grounded in their own graph edges (for example, `ChatTextGroupPresentationAdapter` remains GO `259`).

## Validation

- Test-first regression: the new LevelSelector inactive-fixture and source-GO assertions failed against the previous implementation; both now pass.
- `Tools/test_level_selector_icon_prefab_migration.py`: **6/6 PASS**.
- `Tools/test_glove_presentation_migration.py`: **7/7 PASS**.
- Full Unity `LevelSelectorPresentationMigration.ValidateCurrentProject`: PASS with the inactive pre-Awake fixture.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; 756 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two previously documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- Full Python Tools suite: **841/841 PASS**, `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Canvas inventory remains 423 rows; scene graph remains 12,945 rows / 9,161 scene-object edges; component index 5,027; SCRIPT_MAP 756 C# paths with zero missing metadata GUIDs, missing catalog rows or stale rows.

This follow-up changes validation and inventory attribution only; it does not change runtime gameplay behavior or scene ownership bindings.
