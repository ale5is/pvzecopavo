# Architecture migration status — PR #4

Date: 2026-12-14  
Repository: `ale5is/pvzecopavo`  
Branch: `refactor/architecture-audit`  
Published base at start of this work: `5273a0ff35f2f399315cc60489e1f85f7b7b5c55`

This file records verified ownership and migration state. It does not represent a percentage-complete estimate.

## Integrated architecture batches

| Area | Verified state |
|---|---|
| FrontendCatalog | Additive scene/catalog migration completed; the scene is not yet a complete replacement for all frontend ownership. |
| NormalSpriteCatalog | Asset catalog extraction completed; `NormalSprite` retains compatibility accessors and its existing serialized identity. |
| Battle roster | Presentation port and Canvas adapter integrated; original roster binding and activation order retained. |
| StatsRecorder | Statistics writes routed through the recorder service; `StatsManager` remains the compatibility/view facade. |
| Weather ports | Weather-state and presentation contracts integrated; existing Canvas adapter remains bound. |
| Gameplay ports/global effects | `IGlobalEffectState` and registry already decoupled six gameplay queries; this session moved the state owner out of the HUD. |
| UIFocus overlay | BackPanel ownership extracted behind `IUIFocusOverlay`; existing Canvas object identity retained. |
| Multiplayer | Session, forms, feedback and code-presentation boundaries integrated and published in the existing PR head. |
| Global effect state | `GlobalEffectStateService` on `Managers` owns weather-derived state/rules. `GobalEffManager` remains the six-Image presenter and compatibility facade. `SkyManager` provides temperature through `IWeatherStateProvider`; PlantManager/ZombieManager are explicit Inspector dependencies. |
| Profile storage | `ProfileStorageService` owns encrypted profile IO, managed-path validation, atomic writes, backup recovery and legacy filename migration. `GameManager` retains the public profile facade and active-profile lifecycle. |
| Settings persistence | `GameSettingsStore` owns settings file IO, backup fallback, empty-file rejection and legacy value normalization. `GameManager` still applies settings to SetPanel, Screen, audio, weather and gameplay. |
| Level progress | `LevelProgressStore` owns Wsave recovery, legacy migration, list/ID normalization, category routing and easy/hard result rules. `GameManager` still owns the active profile and SelectMap/LV integration. |
| SeedBank auxiliary presentation | `SeedBank` now uses `ISeedBankAuxiliaryPresentation`; its adapter on the existing `SeedBankOffline` object serializes the existing ConveyorBelt/SlotMachine. Both view components serialize their SeedBank dependency. Resource counters are now behind `ISeedBankResourcePresentation`; the adapter owns the original Sun/Moon TextMesh references and the old `UpdateSunNum`/`UpdateMoonNum` facade methods remain. No GameObjects were moved or recreated. |
| SeedBank plant validation, grid rules and mutation | `PlantPlacementService.CanPlacePlant` owns card-cost callback, FreeDay/resource checks, PvP grid/team checks, occupancy/Gravebuster/base-plant/special-plant validation and FirstAidNut permission resolution. `PlantPlacementRules` owns the stateless compatibility rules; `PlantPlacementService.ApplyGridInfo` owns base/carry/protect/FirstAidNut mutations and side effects. `PlantPlacementService.NoBasePlantExtra` is the shared base-plant surcharge used by both placement validation and CobCannon; `SeedBank.noBasePlantExtra` remains a compatibility property. `SeedBank.CheckPlant`/`NormalCheck`/`SetGridInfo` no longer contain placement logic; `PlantBase.MoveToGrid` calls the gameplay service directly. |
| Camera map-focus ports | `CameraControl.CurrMap` now publishes its current map through `MapFocusRegistry`; focus notifications preserve presentation-before-world-state order. `MapBase` temperature changes notify only the active presentation when that map is focused, rather than holding a serialized `Timetable` reference. `Timetable` and `SkyManager` no longer depend on `CameraControl`; level-start refresh uses the registry after the timetable's activation state is applied. Removed obsolete `MapBase.timetable` fields from five map prefabs and the unused `Timetable.cameraControl` binding from `level0`; retained the separate `WeatherPresentationAdapter.timetable` binding. |
| SeedBank placement transaction | `PlantPlacementService.TryPlacePlant` now owns map-membership preflight, PvP dependency checks, Imitater replacement/OnlineId preservation, `InitForPlace`, plant-manager membership, grid commit, resource debit, order advancement, PvP effects, placement event and authoritative network spawn. `SeedBank.PlantConfirm` remains a compatibility facade and implements `IPlantPlacementContext` only for card-cost resolution and legacy render-order state. Existing consumers keep their call signatures. |
| SeedBank zombie placement | `ZombiePlacementService` now owns `CheckZombie` validation and `ZombieConfirm` commit, including moon-cost lookup through `IZombiePlacementContext`, Bungi placement exception, PvP team/grid rules, manager update, rat effects and currency debit. `SeedBank` keeps its public methods as facades; PlantCard, RottenImitater and OnlineNetworkServer callers are unchanged. |
| FrozenEvolution replacement | `PlantPlacementService.TryReplacePlant` now owns replacement preflight, PvP dependency checks, prefab creation, old-plant consumption and the free `SPcode=3` replacement transaction. `SeedBank.PlantReplaceResult`, `ReplacePlant` and `TryReplacePlant` remain compatibility facades that map gameplay results; `PlantBase.Frozen` callers are unchanged. FrozenEvolution patch generators now validate the service owner. |
| Camera focus ownership completion | `MapFocusRegistry.FocusedMap` is the shared read boundary for current temperature and weather context. `MapBase` has no concrete UI field, and the current-map value is no longer serialized as a mutable field on `CameraControl`. Existing scene/prefab object identities and the separate weather-adapter binding are preserved. The Editor audit now exercises the registry with real FrontYard/BackYard prefab components. |
| SeedBank cooldown service | `SeedBankCooldownService` owns first-match cooldown reset, client-authority rejection, failed-card reset by CardId, bulk start and bulk clear. It consumes `ISeedBankCooldownCard`; `PlantCard` adapts its existing timer and `CanPlace` property without changing serialized fields. `SeedBank` retains `ClearCD`, `PlantFailClearCD`, `StartAllCD` and `ClearAllCD` as compatibility facades; the host publication callback remains supplied by SeedBank and is invoked only after a successful reset. |
| SeedBank selection persistence | `SeedBankSelectionPersistenceService` owns ordered snapshot capture and bank-specific restore routing through callbacks. `ISeedBankSelectedCard` exposes only selected data; `PlantCard` adapts existing type/Imitater state. `SeedBank.SaveSelectedCard` and `LoadLastCard` remain compatibility facades, and the existing `LastSelectCard` list plus `GameManager.SaveUserInfo` contract are unchanged. |
| SeedBank resource summon rules | `SeedBankResourceRules` owns the pure Normal/SlotMachine × Sun/Moon/combined-bank rules. `SeedBank.NeedSummonSun/Moon` remain compatibility properties; Sun and the five world map spawners now call the gameplay rules directly, removing their singleton dependency for these queries. Null `LV` retains the old false result. |

## Scene ownership still pending

- `level0` remains the authoritative functional gameplay scene during migration. A complete new Gameplay scene has **not** been created or activated.
- `Main Camera` still owns the camera and the existing camera-following `SeedBankOffline`, `ConveyorBelt`, and `SlotMachine` subtrees. Their parentage, transforms and sibling order were preserved in the adapter migration; no hierarchy regrouping was attempted.
- `CameraControl` remains on Main Camera. Canvas still has explicit camera/SeedBank references; Managers still owns references to camera-following weather effects. These cross-root edges require their own ownership/lifecycle migration.
- `SeedBank.Instance` remains a compatibility dependency for many gameplay, multiplayer and plant/zombie callers. This batch only removed the reverse singleton coupling between SeedBank and the ConveyorBelt/SlotMachine views.
- `GameManager` is smaller and delegates three data/storage domains, but it still owns active profile selection, `LocalPlayerSave`, scene transitions, and runtime application to PlayerManager/UI/audio/weather/gameplay. Its custom map/level content operations are not yet extracted.
- Canvas still contains mixed coordination/presentation systems, including CodeUI/chat and panels. Their contracts and persistent UnityEvents must be audited before moving them.
- Managers still has lighting, audio, weather, camera-facing effects and other global services to separate. The GlobalEffectStateService is one completed slice, not completion of Managers.

## Current static inventory

- 539 C# scripts; 6,666 `.meta` files; `SCRIPT_MAP` has no missing or stale rows.
- 3 scenes, 250 prefabs, 1,633 scene GameObjects, 14,377 component records.
- 17,344 serialized GUID references; 0 duplicate GUIDs.
- 427 AnimationEvents; 0 names without same-name method candidates.
- 186 persistent UnityEvent candidates; 0 unresolved target/method candidates.
- 6 Animator states still have empty motion references. Their intended state/content has not been established.
- 2 SWF references remain unresolved. Their source assets have not been recovered or proven disposable.
- 38 static frame-loop candidates remain profiling leads, not measured regressions.

## Validation actually executed

- Python static suite: **292/292 passed**.
- Python `compileall`: passed.
- Unity 2022.3.62f3 batchmode script compilation: passed after the extraction; one unrelated existing `CS0219` warning remains in `ZombieManager.cs`.
- `git diff --check`: passed for source, tests, workflows, tools and reports. `level0.unity` retains Unity's canonical empty serialized scalars (which Git flags as trailing whitespace); it was checked through Unity save/reopen and scene-identity validation instead of mass-normalizing YAML.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: completed successfully.
- `MapFocusRegistryMigration.ValidateCurrentProject`: PASS against loaded FrontYard and BackYard prefab components; verifies focused/unfocused temperature dispatch, focused-map refresh, focused-map ownership and presentation-before-world ordering. `ProjectAuditRunner.RunBatch` completed after this integration.
- `SeedBankCooldownServiceMigration.ValidateCurrentProject`: PASS with fake card contracts; verifies client rejection before mutation/publication, first matching host reset, post-reset server callback, CardId-scoped failed reset, and the distinct bulk `CanPlace`/timer operations.
- `SeedBankSelectionPersistenceMigration.ValidateCurrentProject`: PASS with fake selected-card contracts; verifies ordered snapshot, Imitater identity, empty-slot filtering, and Sun/Moon/combined-bank restore routing without touching player files or scene UI.
- `SeedBankResourceRulesMigration.ValidateCurrentProject`: PASS for every `BankType`/`SeedBankType` combination and null-LV compatibility; `ProjectAuditRunner.RunBatch` completed after all four integration checks.
- Editor integration checks passed for multiplayer presentation/session, global effect state/presenter, profile filesystem storage, settings persistence/normalization, level progress recovery/result rules, and SeedBank auxiliary presentation dispatch.
- SeedBank resource-counter migration passed Editor save/reopen; original Sun/Moon TextMesh component fileIDs `2334` and `2335` remain bound on the adapter. Preview Scene verified both counter updates through `ISeedBankResourcePresentation`.
- Plant/grid compatibility extraction passed five focused source-contract tests; the existing plant-placement transaction tests also passed. Unity Play Mode behavior for these placement rules has not yet been exercised in this slice.
- Plant/grid mutation extraction passed six focused tests for base/carry/protect/FirstAidNut branches, statistics/cost side effects, UI facade delegation, direct `PlantBase.MoveToGrid` service use and a normalized baseline hash proving the extracted mutation body matches the original logic. Play Mode plant stacking/replacement remains untested.
- `PlantConfirm` transaction extraction passed six focused tests for map ownership preflight, Imitater identity, cost/order callbacks, grid commit/resource order, PvP validation and post-commit network publication. All existing `PlantConfirm` callers retain their public facade and failure handling; end-to-end multiplayer placement remains untested in Play Mode.
- FrozenEvolution replacement extraction passed three additional tests proving PvP/prefab preflight before consuming the old plant, free `SPcode=3` delegation, result mapping and compatibility facade behavior. The existing client/server FrozenEvolution contract generators remain idempotent.
- `CheckPlant` validation extraction passed seven focused tests covering card-cost/FreeDay/resource ordering, PvP team checks, blockers/Gravebuster, base-plant extra cost, special checks, FirstAidNut permission ownership and a normalized baseline hash matching the original method body after explicit context substitutions. `SeedBank.NormalCheck`'s duplicate logic was removed.
- FrozenEvolution patch-preparation tools now validate the `PlantPlacementService` transaction owner (including SPcode=3/no-cost and `SpectatorList` safety) instead of searching for implementation inside the `SeedBank` facade; both generators remain idempotent.
- Zombie placement extraction passed six focused tests for card-cost preflight, Bungi/team rules, PvP initialization, manager update failure cleanup, rat behavior, resource debit and compatible SeedBank facade dispatch. No live multiplayer or Play Mode zombie placement test has been run.
- Camera map-focus extraction and completion are guarded by twelve focused tests covering registry order, focused-map ownership, temperature notifications, identity-safe unregistration, subsystem reset, enabled-component registration, scene/prefab binding removal, Editor integration invocation, and the preserved `UpdateTempt` guards. No Play Mode map-switch test has been run yet.
- SeedBank cooldown extraction passed eight focused tests for interface boundaries, client authority, first-match host reset/publication, CardId failure reset, bulk operation semantics, PlantCard adapter mapping and SeedBank compatibility facades. The Editor migration also executed those operations against fake cards. Live network publication and Play Mode coroutine timing remain untested.
- SeedBank selection-persistence extraction passed eight focused tests for data-only contracts, destination clearing, ordered capture, Imitater identity, bank-specific restore, PlantCard adapter mapping, compatibility facade ordering and Editor integration. The Editor migration exercised capture and each bank routing mode; actual profile-file round-trip remains covered by GameManager's existing storage path, not by this selection test.
- SeedBank resource-rule extraction passed seven focused tests for the pure rules, Normal/SlotMachine gating, null-LV compatibility, legacy property facades, all six world callsite files and Editor exhaustive mode validation. The five map spawners and Sun collection no longer read these two rules through `SeedBank.Instance`.
- Scene migration checks verified existing GlobalObjectIds, component identities, serialized bindings, and the unchanged GameObject count/Transform/sibling state for the SeedBank auxiliary adapter migration.

## Not yet validated

- Play Mode behavior and end-to-end transitions between Boot, FrontendCatalog and gameplay.
- Live LAN/Relay multiplayer behavior and remote peer reconnects.
- Windows Player build and profile migration under installed/locked-down paths.
- Runtime visual equivalence of the full game after all migrations.
- Unity Profiler CPU/GPU/memory/GC/scene-load baselines and before/after optimization measurements.
- Resolution of the six empty Animator motions and two SWF references.

## Next coherent work

1. Continue SeedBank ownership separation: many callers still use `SeedBank.Instance` for card selection, resource UI and auxiliary behavior; move those remaining contracts incrementally while preserving the gameplay-owned placement rules, grid mutation, transaction and cooldown services.
2. Continue auditing camera-following weather effects against Canvas/Managers references and lifecycle. Do not move camera children until renderer ordering and scene transitions are verified.
3. Continue `GameManager` extraction for active profile state and presentation orchestration; keep its facade until every caller has migrated.
4. Extract remaining Canvas coordination only after persistent UnityEvent and serialized-field contracts are mapped.
5. Build the Gameplay scene incrementally from ownership-resolved groups; keep `level0` as the reference until Play Mode parity passes.
6. Establish comparable Profiler captures before claiming performance improvements.

Publication status is recorded in the PR head and GitHub Actions result after the authorized push; the PR remains Draft and unmerged.
