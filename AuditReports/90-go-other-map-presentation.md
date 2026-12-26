# GoOtherMap button-image adapter extraction — 2026-12-19

## Ownership boundary

`GoOtherMap` remains the alternate-map controller. It retains the static `Instance`, keyboard shortcuts, map-order bookkeeping, `LoadInit`, `GoOtherYard`, `GoOtherYard2`, and the existing camera/audio/network/statistics behavior. Its two serialized button Images moved to `GoOtherMapViewAdapter` on the same original GameObject through `IGoOtherMapView`.

## Exact serialized scene evidence

- Original `Canvas/Battle/GotoOtherMap` GameObject `1060` and `GoOtherMap` controller component `5903` are unchanged.
- Same-object `GoOtherMapViewAdapter` component `196579862` owns the original Image components: GotoMap1 `4197` and GotoMap2 `1408608700`.
- The GameObject remains activeSelf but inactiveInHierarchy under the inactive Battle subtree.
- Both original persistent Button events remain attached to the original controller: Button component `4198` calls `GoOtherYard`; Button component `1408608699` calls `GoOtherYard2`. Both remain `RuntimeOnly`.
- No external C# caller reads the removed public Image fields.

## Validation

- `Tools/test_go_other_map_presentation_migration.py`: **6/6 PASS**.
- Refreshed Canvas field inventory attributes both Image references to `GoOtherMapViewAdapter`; no stale `GoOtherMap.GotoMap1/GotoMap2` rows remain.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. The GoOtherMap validator checked both exact Image targets, singleton/provider binding fixture, both persistent event source/method/state tuples, hierarchy inactive state, and GameplayUI save/close/reopen.
- Current Unity inventory: 13 scenes, 250 prefabs, 734 MonoScripts, zero Missing Scripts; two documented original `FTRuntime.SwfClip` references remain unresolved. The only compiler warning is the pre-existing unused local in `ZombieManager.cs:1635` (CS0219); no new compile errors or warnings were introduced by this port.
- SCRIPT_MAP: 734 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: 12,916 rows / 9,147 scene-object edges; 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups, zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/GoOtherMap-presentation-validation.log`.
