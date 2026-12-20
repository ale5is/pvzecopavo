# Runtime map scene ownership — 2026-12-20

## Finding

- `FrontendCatalogSceneBootstrap` loads `WorldRuntime` and the other runtime scenes additively. It deliberately leaves `level0` as the active scene.
- `MapManager` is owned by `WorldRuntime`, but `MapManager.CreateMap` used `Object.Instantiate(mapPrefab)` without specifying a destination scene. Unity therefore created runtime map roots in the active scene (`level0`) even though the manager and map registry belonged to `WorldRuntime`.
- This split runtime ownership: unloading or independently resetting `WorldRuntime` would not own the map roots that its `MapManager` created. It also made the destination scene depend on whichever scene happened to be active.

## Correction

- `MapManager.CreateMap` now moves each instantiated map root into `gameObject.scene` (the scene that owns the `MapManager`) before retrieving the `MapBase` component and calling `BaseInitMap`.
- The fix does not change the active scene globally. It preserves the bootstrap's `level0` active-scene behavior and makes map ownership explicit at the point of creation. Map children initialized and parented under the map root follow that root's scene.

## Verification

- The Play Mode smoke now asserts that `level0` remains active, `MapManager` is in `WorldRuntime`, creates an actual `FrontYard` using `MapManager.CreateMap`, and asserts the resulting map root is in the same `WorldRuntime` scene. It then invokes the real `LVManager.ResetScence` and verifies the map root itself, map registry and transient objects are destroyed/cleared while the scene-owned manager identities and Inspector `RuntimeObjects` container survive.
- Unity 2022.3.62f3 Play Mode smoke: **1/1 PASS** with both the late weather-provider binding regression and runtime map scene ownership assertions enabled.
- Added `Tools/test_map_manager_scene_ownership.py` to guard the explicit scene move and its ordering before `BaseInitMap`. Focused tests: **2/2 PASS**. Full Python Tools suite: **896/896 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS.
- Fresh `ProjectAuditRunner.RunBatch` completed successfully after the `MapManager` code change. Inventory remains 774 MonoScripts, 250/250 prefabs, 13/13 scenes, 0 Missing Scripts, 2 previously documented SWF object references, 186 persistent UnityEvents and 0 unresolved event target methods.

## Scope still not covered

- The smoke creates and resets one real FrontYard map but does not launch a complete level definition with all its configured maps, exercise `GoOtherMap`/camera transitions, or prove multi-map gameplay/network synchronization. No new Player build, Android device run, visual weather parity pass, or LAN/Relay session was performed.
