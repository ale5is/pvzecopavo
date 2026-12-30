# BigTitle text view adapter extraction — 2026-12-19

## Ownership boundary

`BigTitle` remains the battle-title presentation controller. It keeps the static `Instance`, its `Awake`/`OnDestroy` singleton lifecycle, `Start` self-deactivation, spark/intensity animation, coroutine timing, `LvReset`, and `DisPlayInfo` callback behavior. Its two serialized Text targets moved to `BigTitleViewAdapter` on the same original GameObject through `IBigTitleView`.

## Exact serialized scene evidence

- Original `Canvas/Battle/BigTitle` GameObject `204` and `BigTitle` controller component `5057` are unchanged.
- Same-object `BigTitleViewAdapter` component `196579861` owns the original title Text `4411` and shadow Text `4205`.
- The GameObject remains activeSelf but inactiveInHierarchy under the inactive Battle subtree; the adapter adds no lifecycle callbacks and does not alter the controller's `Start` deactivation.
- No external C# caller reads the removed public Text fields, and no persistent Button/Slider UnityEvent targets the BigTitle controller.

## Validation

- `Tools/test_big_title_presentation_migration.py`: **6/6 PASS**.
- Refreshed Canvas field inventory attributes both Text references to `BigTitleViewAdapter`; no stale `BigTitle.TitleText` or `BigTitle.BlackText` rows remain.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. The BigTitle validator checked both exact Text targets, singleton assignment/destruction fixture, activeSelf/inactiveInHierarchy state, and GameplayUI save/close/reopen.
- Current Unity inventory: 13 scenes, 250 prefabs, 731 MonoScripts, zero Missing Scripts; two documented original `FTRuntime.SwfClip` references remain unresolved. The only compiler warning is the pre-existing unused local in `ZombieManager.cs:1635` (CS0219); no new compile errors or warnings were introduced by this port.
- SCRIPT_MAP: 731 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: 12,914 rows / 9,146 scene-object edges; 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups, zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/BigTitle-presentation-validation.log`.
