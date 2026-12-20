# Shovel cursor and visibility presentation extraction — 2026-12-20

## Ownership change

Shovel retains its singleton, card-placement cancellation context, pointer interfaces, keyboard/mouse input, grid targeting, snow/plant clearing, PvP team checks, preview messages, network tool application, shovel animation dispatch, audio and statistics. The cache-only child Transform lookup and all mutations of that cursor now live in a same-GameObject ShovelViewAdapter through IShovelView.

The adapter owns:

- Lazy resolution of the original direct child named shovel.
- Cursor world position, local rotation, local scale and pose reset.
- Original root visibility scaling (Vector3.one / Vector3.zero) used by LvStart.

It has no serialized scene references and no lifecycle callbacks. Lazy discovery is intentional because the Shovel GameObject is activeSelf but remains inactiveInHierarchy under the inactive Battle parent; no adapter Awake/OnEnable ordering is required.

## Exact scene identity

- Original Shovel GameObject 44, Transform 3874, component Shovel 4912.
- Original cursor GameObject 407, RectTransform 4111, direct child of Transform 3874.
- The original root startup scale (0, 1, 1), cursor local scale (1, 1, 1), anchored position (4.8, 8.3) and inactive Battle ancestry are preserved.
- ShovelViewAdapter is added to the original GameObject 44; no child, parent, Image, Button, EventSystem, or animation object is moved or recreated.

## Regression guards

- Tools/test_shovel_view_presentation_migration.py checks the contract, adapter operations, lazy provider discovery, controller/gameplay ownership, pointer handlers, network call paths, exact original scene identities and lifecycle-neutral/no-serialized-reference constraints.
- ShovelViewPresentationMigration is registered in ProjectAuditRunner. It validates unique same-object provider discovery, exact component/transform IDs, inactive startup hierarchy, original cursor layout, absence of direct cursor cache in Shovel, and scene save/close/reopen YAML.

## Validation

- Focused Python tests: **6/6 PASS**. Full Tools suite: **871/871 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Unity 2022.3.62f3 `ShovelViewPresentationMigration.RunBatch`: PASS, including scene save/close/reopen. Full `ProjectAuditRunner.RunBatch`: PASS, exit code 0.
- Unity inventory: 771 MonoScripts, 250 prefabs and 13 scenes; zero Missing Scripts, two pre-existing unresolved `FTRuntime.SwfClip._clip` references, 186 persistent UnityEvents and zero unresolved target methods.
- Exact graph: 13,219 rows, 9,301 scene-object edges, 3,914 asset references, zero cross-scene references; 38 root dependency groups and three cross-root pairs / 11 edges. Component index: 5,161 rows, 1,636 GameObjects and 5,158 component records. GameplayUI: 3,653 component-index rows.
- SCRIPT_MAP: 771 C# paths, zero missing GUIDs, zero missing catalog rows, zero stale catalog rows and the existing single `SwampStone.cs` basename collision preserved as two distinct paths.
- Ownership review report 36 now records the new editor validator, view contract and same-object adapter; the existing Shovel controller row reflects its new GameplayUI attachment and preserved gameplay responsibilities.
- No Player build or broad gameplay Play Mode parity run is claimed by this change.
