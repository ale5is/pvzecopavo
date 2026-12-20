# GameplayWorld Inspector and runtime ownership closure — 2026-12-20

## Scene hierarchy

- `GameplayWorld.unity` now has a Transform-only `Managers` composition root (GameObject `597`, Transform `1765`) with six independently selectable children: `PlantManager`, `ZombieManager`, `LV`, `LVManager`, `SkyManager`, and `RuntimeObjects`.
- The original manager component identities are preserved: PlantManager `5452`, ZombieManager `5453`, LV `5455`, LVManager `5454`, and SkyManager `5456`. Their new child GameObjects are `6000000001` through `6000000005`; `RuntimeObjects` is GameObject `6000000006`, Transform `6000000016`.
- The five runtime managers expose a labelled, serialized `RuntimeObjectsRoot` field with a Tooltip. PlantManager, ZombieManager, LVManager, and SkyManager reference the same `RuntimeObjects` Transform; LV remains the level-definition/configuration component.
- `PlayerManager` remains a separate GameplayWorld root (GameObject `613636323`, component `613636324`). `GlobalEffectStateService` remains its own root (GameObject `468067431`, component `468067432`). `BlockSprite` retains its original GameObject/component identity and presentation data.
- `GlobalEffectStateService` still serializes the original PlantManager and ZombieManager component references. The Editor validator checks the exact hierarchy, component uniqueness, active state, shared runtime-root bindings, and effect ownership.

## Runtime object ownership

- `PoolManager.GetObj(prefab)` retains its detached-parent behavior for existing callers. New `GetRuntimeObj(prefab)` attaches transient pooled instances to `LVManager.RuntimeObjectsRoot` before activation, so `OnEnable` never observes the hidden pool bucket and reset owns the active effect.
- Pooled plant/combat particles now use `GetRuntimeObj`; `ZombieBase.GetPooledEffectObject` uses the same route. Non-pooled level effects (`Melt`, `Doom`, `CharredZombie`, `EquipDropEF`, `ArmDropEF`, `HeadDropEF`, `JalapenoBoom`, the moneybag, and Imitater particles) attach to the shared runtime root. Jalapeno fire segments are children of their owning `JalapenoBoom`.
- Map-bound transient objects use their owning `MapBase`: Basketball, SteelWheel, Crater, Iceroad, Puddle, MapCloud, and Snow. Crater, Puddle, and Snow reject creation without a live map rather than leaving unowned objects in the scene.
- Short-lived equipment sprite copies from GoldMagnet and Magnetshroom are parented to their plant. Existing zombie-owned and map-owned objects (for example Sled, DizzyObject, Ladder, GraveStone, PortalController, FallHail, and Cage) retain their local owners.
- `LVManager.ResetScence` clears `RuntimeObjects` after map reset and pool cleanup. Active effects are destroyed while the five Inspector manager objects and their shared container remain intact.

## Verification

- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0. `GameplayWorldSceneMigration`, `ManagersServiceOwnershipSplitMigration`, and `GameplayManagersInspectorMigration.ValidateCurrentProject` passed. Full Editor audit inspected 13 scenes and 250 prefabs: 0 Missing Scripts, 2 missing serialized references in the wider scene/prefab scope (the `PrototypeStaging` Zombie_boss clip and the `Zombie_digger` prefab clip), 186 persistent UnityEvents, and 0 unresolved event target methods.
- Play Mode `SceneRuntimeReadinessSmokeTest`: **1/1 PASS**. It loads the additive startup scenes, verifies readiness and usable UI geometry, creates a real pooled PeaParticle under `Managers/RuntimeObjects`, invokes level cleanup, confirms the particle is destroyed, and confirms all five manager Inspector targets remain.
- Python Tools suite: **893/893 PASS** with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Static inventory: 774 C# files, 6,911 `.meta` files, 0 duplicate GUIDs, 0 missing/stale SCRIPT_MAP rows, one known `SwampStone.cs` basename collision. Scene graph: 13,239 rows, 9,320 scene-object edges, 39 root-dependency groups, 3 cross-root pairs / 11 edges, and 28 Canvas groups.
- The nine-manager code dependency inventory contains 518 edges; the added `LVManager -> PoolManager.AttachToRuntimeRoot` edge is the explicit ownership route for the level-completion moneybag.
- The final Unity scene-reference pass reports 13 scenes, 1,643 GameObjects, 5,169 components, 13,238 serialized references, 1 missing scene reference, and 166 persistent UnityEvents. The single scene-level missing reference is the already-known `FTRuntime.SwfClip._clip` GUID `e30b2d486f58dfc4f80a90d78687a533` on `New/Zombie_boss.fla._Stage_` in `PrototypeStaging.unity`; that staging scene is not in Build Settings. The duplicate object/reference was removed from `level0` by `ResidualSceneRootsMigration`; the missing source clip remains unavailable. The full Editor audit separately reports two missing serialized references across its wider scene/prefab scope (the staging clip and the known `Zombie_digger` prefab clip). No placeholder clip or unrelated scene deletion was introduced.
- No Windows/Android Player build or broad gameplay visual/network parity run was performed for this ownership change. The Play Mode smoke is a focused startup, hierarchy, UI geometry, and reset-ownership check.
