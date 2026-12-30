# FlagMeter UI view adapter extraction — 2026-12-19

## Ownership boundary

`FlagMeter` remains the gameplay progress/flag controller and keeps its singleton, server/client synchronization, wave calculations, flag creation/destruction, and all existing public gameplay methods. Its twelve UI references moved to `FlagMeterViewAdapter` on the same original GameObject through `IFlagMeterView`. The `LVFlag` prefab remains serialized on `FlagMeter`; it is a gameplay spawn dependency, not a view binding, and was deliberately not moved.

The three level-name labels remain on the sibling `Canvas/Battle/LvText` subtree, while the head, meter mask, size marks, special-wave labels and next-sublevel label remain in `Canvas/Battle/FlagMeter`. The adapter preserves all exact component identities across this same-Battle-root boundary.

## Exact serialized scene evidence

- Original `Canvas/Battle/FlagMeter` GameObject `574` and `FlagMeter` controller component `5428` are unchanged; the GameObject remains activeSelf but inactiveInHierarchy under the inactive Battle subtree.
- Same-object `FlagMeterViewAdapter` component `196579860` owns the original targets: Head `1330785236`, MaskImg `1082318308`, SizeMark1 `4858`, SizeMark2 `3894`, SizeMark3 `4321`, name1 `795245468`, name2 `912737642`, name3 `1235774095`, LvSpText1 `1431906639`, LvSpText2 `1213788410`, LvSpText3 `4150`, and NextSubLvText `945275252`.
- Controller retains `lvFlagPrefab` with its original asset GUID `a4f71e517825f4c4c963634c79941773` and local fileID `114703437598541787`.
- No external C# caller reads the removed UI fields; callers continue using `FlagMeter.Instance` methods. No persistent Button/Slider UnityEvent targets the FlagMeter controller.

## Validation

- `Tools/test_flag_meter_presentation_migration.py`: **6/6 PASS**.
- Refreshed Canvas field inventory attributes all twelve UI references to `FlagMeterViewAdapter`; `lvFlagPrefab` remains the one controller-owned external asset reference.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. The FlagMeter validator checked singleton assignment/provider resolution in a runtime binding fixture, all twelve exact targets, retained LVFlag prefab GUID/fileID, hierarchy inactive state, and GameplayUI save/close/reopen.
- Current Unity inventory: 13 scenes, 250 prefabs, 728 MonoScripts, zero Missing Scripts; two documented original `FTRuntime.SwfClip` references remain unresolved. The compiler still reports the pre-existing unused local warning in `ZombieManager.cs:1635`; no new compile errors or warnings were introduced by this port.
- SCRIPT_MAP: 728 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: 12,912 rows / 9,145 scene-object edges; 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups, zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/FlagMeter-presentation-validation.log`.
