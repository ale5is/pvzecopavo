# Architecture migration status — PR #4

Date: 2026-12-14
Repository: `ale5is/pvzecopavo`
Branch: `refactor/architecture-audit`
Published base at start of this work: `5273a0ff35f2f399315cc60489e1f85f7b7b5c55`

This file records verified ownership and migration state. It does not represent a percentage-complete estimate.

## Integrated architecture batches

| Area | Verified state |
|---|---|
| FrontendCatalog | Eight roots migrated additively, including map/mode selection, mailbox, main navigation and custom-content editor; camera/audio owners have been extracted to CameraPresentation and CoreServices. |
| NormalSpriteCatalog | NormalSprite now has an independent CoreServices root; its catalog asset and all 75 original sprite/prefab references remain intact. |
| Battle roster | Presentation port and active Canvas adapter retain the original roster binding; both Shovel animation paths now dispatch through the port, and UIManager no longer serializes the duplicate roster reference. |
| StatsRecorder | Statistics writes routed through the recorder service; `StatsManager` remains the compatibility/view facade. |
| Weather ports | Weather-state and presentation contracts integrated; existing Canvas adapter remains bound. |
| Gameplay ports/global effects | `IGlobalEffectState` and registry already decoupled six gameplay queries; this session moved the state owner out of the HUD. |
| UIFocus overlay | BackPanel ownership extracted behind `IUIFocusOverlay`; existing Canvas object identity retained. |
| Multiplayer | Session, forms, feedback and code-presentation boundaries integrated and published in the existing PR head. |
| LogPanel presentation | `ILogPanelPresentation` and a scene-lifetime registry now decouple `LVManager` and multiplayer feedback from the concrete Canvas component; the original inactive view, Text/Button bindings and persistent `Confirm` UnityEvent are preserved. See `61-log-panel-presentation-registry.md`. |
| ConfirmPanel presentation | `IConfirmPanelPresentation` and a scene-lifetime registry now decouple six Canvas callers from the concrete confirmation view; the original inactive panel, three Text bindings, focus behavior and both persistent button events are preserved. See `63-confirm-panel-presentation-registry.md`. |
| MapBase dormant references | Removed four always-null inherited manager references from seven GameConf map prefabs while preserving their prior false/zero/no-op/true behavior; the earlier `gameManager` removal is also guarded. This does not activate dormant day/night, nature-temperature or sun-suppression behavior. See `MapBase-dormant-manager-references.md`. |
| Global effect state | GlobalEffectStateService owns an independent GameplayWorld root and keeps explicit same-scene PlantManager/ZombieManager references. GobalEffManager remains the six-Image presenter and compatibility facade. |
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
| WorldLighting | `GobalLight` owns the global Light2D, the inactive `Lightning` effect is exposed by a same-scene presentation adapter, and the global Volume profile is loaded additively with them. |
| Multiplayer network runtime | `ServerOnlineManager`, `ServerOnlineHost` and `ServerOnlineClient` now belong to `Multiplayer.unity`; NetworkManager, UnityTransport, UnityServicesInitializer, NetworkObject, OnlineNetworkServer and OnlineNetworkClient share the additive scene. The manager root persists through the existing NGO/Unity Services lifecycle, while host/client singleton consumers resolve through compatibility properties. |
| CoreServices | AudioManager and its four AudioSource children plus the shared NormalSprite catalog facade belong to CoreServices.unity; both initialize before gameplay/frontend consumers. |
| WorldRuntime | MapManager, CobCannonTarget and the independent LvItemManager belong to WorldRuntime.unity; SkyManager resolves the item manager through LvItemManager.Instance. |
| Boot application lifetime | `GameManager` now belongs to `Boot.unity`; UIManager, SkyManager, SeedChooser and Timetable resolve `GameManager.Instance`. Its identity-safe singleton cleanup and SubsystemRegistration reset are validated, and startup waits for all five required additive scenes. |
| WorldRuntime aim target | `CobCannonTarget` now belongs to `WorldRuntime.unity`; its original sprite, collider, transform and five code callers are preserved. Its singleton lifecycle is identity-safe and the WorldRuntime gate loads it before gameplay starts. |
| Gameplay world content | GameplayWorld.unity owns BlockSprite, the five-component Managers gameplay composition root, an independent PlayerManager root and the independent GlobalEffectStateService root. |

## Additional presentation and serialized-reference cleanup (2026-12-18)

- `ConfirmPanel` now implements `IConfirmPanelPresentation`; `ConfirmPanelPresentationRegistry` owns the live provider and `UIManager` discovers it even while the view is inactive. Six existing source callers use the interface. The old UIManager serialized field is removed without changing the panel GameObject/component IDs, text bindings, focus semantics or the two persistent Button events.
- `MapBase` no longer serializes `skyManager`, `lv`, `seedBank` or `playerManager`. All four were null/default in all seven GameConf map prefabs and had no runtime assignment paths. The cleanup deliberately preserves the old null-derived behavior: `GetIsDay()==false`, `RefreshNatureTemperature()` is a no-op and `SkySunCondition()==true`; it does not restore dormant gameplay features.
- `ProjectAuditRunner.RunBatch` validates MapBase, LogPanel and ConfirmPanel ownership after these changes. Final Unity run: `Architecture-after-ConfirmPanel-MapBase-2026-12-18-retry.log`, Unity 2022.3.62f3, exit code 0, 13 scenes/250 prefabs inspected, zero Missing Scripts and two pre-existing missing serialized references (the unresolved FTRuntime.SwfClip assets).
- `Assets/SCRIPT_MAP.csv` was regenerated to cover all 651 current C# files. Its test now asserts the three new ConfirmPanel scripts and exact current count. The migration catalog still has 14 pre-existing/new script rows not yet classified; this is audit metadata debt, not a missing SCRIPT_MAP row.
- Full Tools suite: **605/605 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS. Play Mode and Player build remain pending.

## OverPanel presentation registry (2026-12-18)

- `OverPanel` implements `IOverPanelPresentation`; `OverPanelPresentationRegistry` provides one scene-lifetime owner with duplicate rejection, identity-safe teardown and subsystem reset. `UIManager` discovers exactly one provider in inactive Canvas descendants and exposes the interface property. `LVManager.ResetLv` uses `Hide()` and `GameOver` uses `Over()`.
- Original behavior remains: `Over()` activates the original view then plays Animator state `OverPanel` at normalized time zero; `Hide()` deactivates it; `AnimtionOver()` remains the public animation event and calls `LVManager.Instance.OverPanelEvent()`.
- The actual current YAML identities are OverPanel GO `1372` / component `6199`, Animator `2295`, CanvasRenderer `3751`, child Image GO `898` / component `4452`, and BlackPanel GO `457` / Image component `4146`. Both child sprite bindings, Animator controller and animation event were validated. Only UIManager component `5764`'s `OverPanel` YAML field was removed; `OverPanel.anim` is unchanged.
- `OverPanelPresentationRegistryMigration` is integrated into `ProjectAuditRunner`. Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` passed (13 scenes, 250 prefabs, zero Missing Scripts, two known unresolved SWF references). Python focused tests: **23/23 PASS**; `compileall Tools` passed.
- `Assets/SCRIPT_MAP.csv` was regenerated for all **654** current C# files, with zero missing GUIDs. The migration catalog currently has 17 unclassified rows. Gameplay Play Mode and Player build remain pending; no commit or push was performed. Full details: `64-over-panel-presentation-registry.md`.

## Scene ownership extracted; functional validation still pending

- level0 is now an empty, enabled compatibility/entry scene. Runtime gameplay remains additive across GameplayWorld, GameplayEffects, CameraPresentation, GameplayUI, WorldRuntime and the other required domains; no monolithic replacement Gameplay scene was created.
- Main Camera now belongs to CameraPresentation.unity and retains the camera-following SeedBankOffline, ConveyorBelt, SlotMachine and weather subtrees. Their parentage, transforms and sibling order remain intact.
- CameraControl remains on Main Camera. Camera weather and presentation adapters replace direct cross-scene bindings; the refreshed exact graph has zero serialized references crossing scene boundaries.
- `SeedBank.Instance` remains a compatibility dependency for many gameplay, multiplayer and plant/zombie callers. This batch only removed the reverse singleton coupling between SeedBank and the ConveyorBelt/SlotMachine views.
- `GameManager` is a persistent root in Boot and delegates three data/storage domains, but it still owns active profile selection, `LocalPlayerSave`, scene transitions, and runtime application to PlayerManager/UI/audio/weather/gameplay. Its custom map/level content operations are not yet extracted.
- Canvas still contains mixed coordination/presentation systems, including CodeUI/chat and panels. Their contracts and persistent UnityEvents must be audited before moving them.
- Managers now retains five tightly-coupled gameplay managers and three internal serialized references. PlayerManager is a separate GameplayWorld root; its singleton callsites and serialized state are preserved. NormalSprite, LvItemManager and GlobalEffectStateService have separate CoreServices, WorldRuntime and GameplayWorld owners; further component splitting is deferred where it would alter initialization order or transform semantics.

## Additive Multiplayer scene extraction (2026-12-17)

- `Assets/Scenes/Multiplayer.unity` now owns the `MultiplayerScene` lobby root (89 GameObjects) and the `GameObject` root containing `GuestPlayerManager` (one GameObject). The scene is enabled in Build Settings and loaded additively with FrontendCatalog.
- `FrontendCatalogSceneBootstrap` waits for both additive scenes to finish loading before `GameManager` continues profile startup. The Editor migration validator checks both roots, the four Shovel/four Hammer animator bindings, selector/name presentation, the singleton owner and Build Settings.
- `MultiplayerScenePresentationAdapter` plus `MultiplayerScenePresentationRegistry` replace 16 Canvas-to-lobby serialized links while preserving `BattlePlayerList` and `PlayerShow` compatibility properties. `GuestPlayerManager` retains its eight cursor references internally in Multiplayer.
- `SeedChooser` and `SkyManager` resolve `SpectatorList` through its scene singleton; the serialized cross-scene fields are removed and singleton teardown is identity-safe.
- Exact Unity graph: four scenes, 1,633 GameObjects, 32 roots, zero serialized references crossing scene boundaries, zero Missing Scripts. `ProjectAuditRunner.RunBatch` and `MultiplayerSceneMigration.RunBatch` passed under Unity 2022.3.62f3. Python suite: **507/507 PASS**; `compileall Tools` passed.
- Play Mode and Player build remain pending. `level0` remains the functional gameplay scene; the next scene extraction requires a new ownership pass over the remaining Canvas/Managers/Main Camera boundaries.

## Additive WorldLighting scene extraction (2026-12-17)

- `Assets/Scenes/WorldLighting.unity` now owns the active `GobalLight` root (one GameObject), preserving GameObject fileID `1484`, Transform `2055`, GobalLight component `6312` and Light2D component `718916993`. The internal Light2D binding and active state remain unchanged.
- `MapBase` removed its concrete serialized `GobalLight` field and now reads `IGlobalLightContext` through `GlobalLightContextRegistry` in `LightOpenClose`. The existing map prefab fields were all null and had no code assignments.
- `FrontendCatalogSceneBootstrap` loads FrontendCatalog, Multiplayer and WorldLighting additively. `GameManager` waits for all three before profile/settings startup. `WorldLightingSceneMigration.ValidateCurrentProject` checks ownership, active state, Light2D binding, MapBase capability use, bootstrap and Build Settings; `ProjectAuditRunner` invokes it.
- Unity 2022.3.62f3 `WorldLightingSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed. Five scenes inspected, zero Missing Scripts, two pre-existing missing serialized object references (the SWF clips), and zero serialized references crossing scene boundaries.
- Composition: Boot 3/12 GameObjects; FrontendCatalog 8/359; level0 18/1,171; Multiplayer 2/90; WorldLighting 1/1. Total remains 32 roots/1,633 GameObjects. `Global Volume` and `Lightning` remain in level0.
- Play Mode and Player build remain pending. Runtime day/night lighting, map-light transitions, weather and additive scene load/unload still need execution in Play Mode.

## Multiplayer network runtime joins the additive scene (2026-12-17)

- `ServerOnlineManager` moved from `level0` to `Multiplayer.unity`, preserving GameObject `2117112843`, Transform `2117112845`, NetworkManager `2117112848`, UnityTransport `2117112847` and UnityServicesInitializer `2117112849`.
- The NetworkManager serialized transport binding and `DefaultNetworkPrefabs` reference remain intact. The root has no incoming serialized references or UnityEvents.
- NGO `NetworkManager.OnEnable` establishes its singleton and persists the root. `UnityServicesInitializer.Awake` establishes its singleton, persists the same root and starts asynchronous Unity Services initialization. Multiplayer is loaded by the required additive bootstrap before GameManager startup readiness.
- Current composition: Boot 4/13; FrontendCatalog 8/359; level0 14/1,162; Multiplayer 3/91; WorldLighting 3/8. Total 32 roots/1,633 GameObjects across five scenes.
- Unity 2022.3.62f3 `MultiplayerSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed. Python suite: **520/520 PASS**; `compileall Tools` passed. Play Mode and Player build remain pending.

## Host/client network components join Multiplayer (2026-12-17)

- `ServerOnlineHost` (GameObject `1604552142`, NetworkObject `1604552143`, OnlineNetworkServer `1604552144`) and `ServerOnlineClient` (GameObject `1183225678`, OnlineNetworkClient `1183225679`) moved from level0 into Multiplayer.
- The serialized references from `SkyManager`, `Timetable` and `SeedChooser` were replaced by singleton-backed properties. `SkyManager` retains its `ISkyManagerNetworkCommands` interface; the network command field and client/server serialized fields were removed. `OnlineNetworkServer` and `OnlineNetworkClient` clear their singleton references by identity on destroy.
- Current composition: Boot 4/13; FrontendCatalog 8/359; level0 12/1,160; Multiplayer 5/93; WorldLighting 3/8. Total 32 roots/1,633 GameObjects across five scenes. The regenerated graph has zero cross-scene serialized references and 43 root dependency groups.
- Unity 2022.3.62f3 `MultiplayerSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed; Python suite **520/520 PASS**, `compileall Tools` passed. Play Mode and Player build remain pending.

## AudioManager joins CoreServices (2026-12-17)

- `AudioManager` moved from level0 to `CoreServices.unity`, preserving GameObject `1328`, Transform `2008`, component `6149`, root AudioSource `2272` and its four child AudioSource references. CoreServices is enabled in Build Settings.
- The serialized audio fields were removed from `UIManager` and `SkyManager`; both resolve the live `AudioManager.Instance` through their existing call contracts. AudioManager clears its singleton by identity on destroy and resets at SubsystemRegistration while retaining `DontDestroyOnLoad`.
- `FrontendCatalogSceneBootstrap` loads CoreServices first, then the catalog, Multiplayer and WorldLighting scenes; its readiness gate requires all four.
- Current composition: Boot 4/13; CoreServices 1/5; FrontendCatalog 8/359; level0 11/1,155; Multiplayer 5/93; WorldLighting 3/8. Total 32 roots/1,633 GameObjects across six scenes. The regenerated graph has zero cross-scene serialized references and 41 root dependency groups.
- Unity 2022.3.62f3 `CoreServicesSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed. Python suite **525/525 PASS**; `compileall Tools` passed. Play Mode and Player build remain pending.

## MapManager joins WorldRuntime (2026-12-17)

- `MapManager` moved from level0 to `WorldRuntime.unity`, preserving GameObject `1364`, Transform `2017` and component `6191`. WorldRuntime is enabled in Build Settings.
- The serialized `SkyManager.mapManager` field was removed; SkyManager resolves `MapManager.Instance` through a runtime property. MapManager clears its singleton by identity on destroy and resets it at SubsystemRegistration.
- The bootstrap loads CoreServices, then WorldRuntime, then FrontendCatalog, Multiplayer and WorldLighting; its readiness gate requires all five additive scenes.
- Current composition: Boot 4/13; CoreServices 1/5; WorldRuntime 1/1; FrontendCatalog 8/359; level0 10/1,154; Multiplayer 5/93; WorldLighting 3/8. Total 32 roots/1,633 GameObjects across seven scenes. The regenerated graph has zero cross-scene serialized references and 40 root dependency groups.
- Unity 2022.3.62f3 `WorldRuntimeSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed. Python suite **530/530 PASS**; `compileall Tools` passed. Play Mode and Player build remain pending.

## Lightning presentation joins WorldLighting (2026-12-17)

- `Lightning` (root GameObject fileID `382`, Transform `1699`, Lightning component `5228`) moved from `level0` into `WorldLighting.unity`. Its inactive state, enabled component, child ParticleSystems, Light2D components and internal references (`MainLightning`, `SubLightning`, `MainSpotLight`, `AllLight`) were preserved.
- `WorldLightingPresentationAdapter` is attached to the active `GobalLight` root and holds the Lightning reference inside WorldLighting. `WorldLightingPresentationRegistry` registers the provider on enable, unregisters by identity and resets at subsystem registration.
- `SkyManager.lightning` is now a read-only compatibility property backed by `WorldLightingPresentationRegistry`; the serialized field was removed. The Time setter resolves one local provider for each strike, and `ClientLightningThis` fails closed if the provider is not available.
- The previous `Managers -> Lightning` serialized edge is now `WorldLighting/GobalLight -> Lightning`, an internal edge in the new scene. `Managers` falls from 19 to 18 direct serialized bindings.
- Unity 2022.3.62f3 `WorldLightingSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed. Five scenes inspected, zero Missing Scripts, two pre-existing missing serialized object references (the SWF clips), and zero references crossing scene boundaries.
- Current composition: Boot 3/12; FrontendCatalog 8/359; level0 17/1,165; Multiplayer 2/90; WorldLighting 2/7. Total remains 32 roots/1,633 GameObjects. Python suite and `compileall` verification for this batch are pending final run.
- Play Mode and Player build remain pending. Verify thunder strike timing, local/remote lightning, particle/light activation and scene unload/re-entry before claiming runtime equivalence.

## Global Volume joins WorldLighting (2026-12-17)

- The active `Global Volume` root (GameObject `1188`, Transform `1958`, Volume component `1401087722`) moved into `WorldLighting.unity`. Its global flag, weight `1`, priority `0` and shared profile GUID `47f94f6665a7ec24ba0af7e94a6bb15f` were preserved.
- The root had no references to other scene objects, code consumers or UnityEvents. `WorldLightingSceneMigration.ValidateCurrentProject` verifies that it remains active/global and retains its profile settings.
- WorldLighting now owns GobalLight, Lightning and Global Volume: three roots/eight GameObjects. `level0` now has 16 roots/1,164 GameObjects. Total project composition remains 32 roots/1,633 GameObjects across five scenes.
- Main Camera retains its own Volume component and `m_RenderPostProcessing=0`. The moved global volume is available if postprocessing is enabled later.
- Unity 2022.3.62f3 migration and ProjectAuditRunner passed. Python suite and compileall final results are recorded in `AuditReports/49-current-scene-dependency-refresh.md`. Play Mode and Player build remain pending.

## Persistent SWF runtime moves to Boot (2026-12-17)

- `SwfManager` moved from `level0` to the first Build Settings scene, `Boot`, preserving GameObject `1370`, Transform `2019` and component `6198`. It has no incoming serialized references or UnityEvents.
- `SwfManager` now sets its singleton in `Awake`, persists its root in Play Mode, clears the singleton by identity in `OnDestroy`, and resets it at SubsystemRegistration. `GetInstance(true)` remains the fallback when a scene is played directly without Boot. SWF clips/controllers continue to register from their own OnEnable/OnDisable callbacks.
- `BootLoader` moved from `Canvas/loader` to the root `Canvas`, preserving its scene target and progress references. The existing `DontDestroyOnLoad(gameObject)` now applies to a root, so the loading Canvas persists through the Single transition to level0 and is destroyed after `GameManager.IsStartupReady`.
- Current composition: Boot 4/13; FrontendCatalog 8/359; level0 15/1,163; Multiplayer 2/90; WorldLighting 3/8. Total remains 32 roots/1,633 GameObjects across five scenes.
- Unity 2022.3.62f3 `SwfManagerBootSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed. Python suite and compileall results are recorded in `AuditReports/49-current-scene-dependency-refresh.md`; Play Mode and Player build remain pending.

## Historical static inventory at the time of the earlier audit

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

## OutChat message presentation registry (2026-12-18)

- `OutChatTextGroup` implements `IOutChatMessagePresentation`; `OutChatMessagePresentationRegistry` enforces one scene-lifetime provider, duplicate rejection, identity-safe unregistration and subsystem reset. `UIManager.Awake` discovers the provider among inactive descendants; only `UIManager.OnDestroy` unregisters its owner.
- Both `ChatInput.AddMessage` overloads preserve main-history-before-overlay ordering and retain the `Color32` overload. The unused `OutChatTextGroup.Instance` singleton field/Awake were removed after confirming the two ChatInput overloads were the only consumers.
- No GameplayUI YAML or visual hierarchy changes. Original OutChat provider GO1200 / Transform4652 / component6035, ChatTextPrefab GUID `be2bbbedf8f3a19478081b8a11f7ae61`, parent OutChatView GO771 / Transform4359 and UIManager component5764 `OutChatBox` reference remain intact. Transform4652 remains parented to 4359. Main history ChatTextGroup GO259/component5116 is unchanged.
- `OutChatMessagePresentationRegistryMigration` is wired into `ProjectAuditRunner`; it validates scene identities and prefab binding, registry ownership/reset, both overloads and message delivery while the parent is inactive/reopened. Focused Python tests 6/6 and SCRIPT_MAP tests 5/5 pass; full Python suite 618/618 passes with `ResourceWarning` treated as an error; `compileall Tools` passes. SCRIPT_MAP contains 657 C# files and zero missing meta GUIDs. Unity Editor execution is deferred while prime validates the shared project; exact details are in `AuditReports/65-out-chat-message-presentation-registry.md`.
- EditMode validator is strictly source/YAML/prefab-binding and registry-only; it never calls the provider's `InputContent`, avoiding EditMode invocation of production delayed `Destroy`. Actual inactive-parent message delivery is a separate `[UnityTest]` in `OutChatMessagePresentationPlayModeSmokeTest`, which enters PlayMode before invoking the provider and exits during normal completion or teardown. This PlayMode smoke test is pending execution. Focused Python tests passed after this boundary correction; the full suite rerun is pending.

## Not yet validated

- Full gameplay Play Mode behavior, gameplay transitions after startup, and runtime visual equivalence. The Boot -> level0 + six additive-scene startup path and Canvas geometry now have one isolated Editor Play Mode smoke test.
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

## Latest verified scene migration state (2026-12-17)

`GameManagerBootSceneMigration.RunBatch`, `CobCannonTargetWorldRuntimeMigration.RunBatch`, `GameplayWorldSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` pass under Unity 2022.3.62f3. The refreshed eight-scene graph has 12,888 rows, 9,146 scene-object edges, 3,738 asset references, three built-in/non-persistent references, one known missing scene reference, 38 root groups, six cross-root pairs/27 edges and 31 Canvas groups. Serialized cross-scene references remain zero; Unity reports zero Missing Scripts and two known missing SWF object references.

Current composition is Boot 5 roots/14 GameObjects, CoreServices 1/5, WorldRuntime 2/2, GameplayWorld 1/1, FrontendCatalog 8/359, level0 7/1,151, Multiplayer 5/93 and WorldLighting 3/8 (32 roots/1,633 GameObjects). Python suite: **545/545 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and source/report `git diff --check` pass.

Root extraction is 22/29 original `level0` roots (75.9%). Seven remain: Canvas, Main Camera, Managers, New, TallNut_1, Hammer and debug. The smaller candidates are not cleared for extraction: Hammer needs activation-path and material-lifetime validation, TallNut_1 has no sprite, debug is inactive tooling, and New is mixed staging (Zombie_boss rig without owner/transitions, unowned sprite pieces, broken Icecone pool/collider and a SWF stage reference absent since the initial Git snapshot). Main Camera and Managers are tightly coupled to Canvas and to each other; keep both roots until subtrees and camera-relative semantics are resolved.

## Isolated Play Mode readiness smoke test (2026-12-17)

`SceneRuntimeReadinessSmokeTest` passed 1/1 under Unity 2022.3.62f3 / Test Framework 1.1.33 in a disposable copy with isolated Company/Product identity (`PavoAuditSandbox/CanvasReadiness`); the live checkout and its save data were never entered into Play Mode. Boot loaded level0 Single, then CoreServices, WorldRuntime, GameplayWorld, FrontendCatalog, Multiplayer and WorldLighting additively. `FrontendCatalogSceneBootstrap.IsReady` and `GameManager.IsStartupReady` became true; GameManager persisted in `DontDestroyOnLoad`; AudioManager, MapManager and CobCannonTarget were present.

Both Boot and level0 HUD Canvas reported runtime `pixelRect=640x480`, `scaleFactor=0.3333333` and `localScale/lossyScale=(0.33,0.33,0.33)`. The Boot loader Graphic bounds were 640x480 and the level0 `ChooseSaveUI` bounds were 640.3333x363.1667. This proves the serialized `(0,0,0)` scale is overridden by CanvasScaler at runtime; it does not collapse the Canvas, so the serialized value remains unchanged. The run validates startup and non-degenerate UI geometry at batchmode 640x480, not pixel-perfect visual parity at user display resolutions. Full gameplay, scene unload/reload, LAN/Relay, Windows Player build and visual parity remain pending. Evidence: `AuditReports/UnityEditor/SceneRuntimeReadinessSmokeTest.xml` and `.md`.

## Current ownership completion update (2026-12-18)

- All 29 original roots from level0 have been extracted (29/29, 100% by root ownership). level0 remains enabled but contains no GameObjects; it is retained as the compatibility/entry scene, not claimed as a completed replacement gameplay scene.
- Current inventory: 13 scene files, 11 enabled runtime scenes, two support scenes (PrototypeStaging and InputDebugTools), 35 roots, 1,636 GameObjects and 4,986 component records across the 12 nonempty scenes.
- CameraPresentation owns Main Camera and its 47-GameObject/114 non-Transform-component camera-relative subtree. It was intentionally kept intact; moving SeedBank/weather/ConveyorBelt/SlotMachine children independently would require a new transform contract and Play Mode parity checks.
- CoreServices owns AudioManager and NormalSprite. WorldRuntime owns MapManager, CobCannonTarget and LvItemManager. GameplayWorld owns BlockSprite, Managers (five gameplay manager components), PlayerManager and GlobalEffectStateService.
- ManagersServiceOwnershipSplitMigration moved NormalSprite, LvItemManager, GlobalEffectStateService and PlayerManager to explicit roots. PlayerManager's original serialized values were copied unchanged; its singleton API and 143 callsites remain intact. SkyManager now resolves LvItemManager.Instance; GlobalEffectStateService keeps explicit same-scene PlantManager/ZombieManager bindings.
- The current exact graph contains 39 root-dependency groups, three directed cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene object references.
- New and TallNut_1 remain non-runtime prototypes in PrototypeStaging; debug remains in InputDebugTools; Hammer is isolated in GameplayEffects. Two original FTRuntime.SwfClip _clip references remain unresolved: Zombie_digger/Digger_rising_dirt GUID 86d6e12196d2cea418c30c84446ebf2b and New/Zombie_boss.fla._Stage_ GUID e30b2d486f58dfc4f80a90d78687a533. No substitute asset was invented. Hammer activation/material cleanup and prototype behavior remain functional-validation items.
- Unity 2022.3.62f3: ManagersServiceOwnershipSplitMigration.RunBatch and ProjectAuditRunner.RunBatch completed their ownership validations. Python regression suite and Play Mode status are recorded in CONTINUATION_STATUS.md.
- No Player build, commit or push was performed for this update.

## SkyManager LV singleton ownership update (2026-12-18)

- `SkyManager.lv` and `SkyManager.lvManager` now resolve `LV.Instance` and `LVManager.Instance` through exact runtime properties. Their serialized YAML references were removed from `GameplayWorld.unity`; the existing callsite null guards and all component identities remain unchanged.
- `ManagersGameplayWorldMigration` validates both property types, rejects both serialized field names, and verifies identity-safe `OnDestroy` cleanup for `LV` and `LVManager`. Python suite: 612/612 PASS with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS. Unity Editor was not run in this batch.

## OutChat message presentation registry (2026-12-18)

- `OutChatTextGroup` implements `IOutChatMessagePresentation`; the scene-lifetime registry and UIManager Awake/OnDestroy ownership replace the unused singleton. Both ChatInput overloads preserve main-history-before-overlay order and Color32 behavior. No GameplayUI YAML or hierarchy changes.
- `ProjectAuditRunner`'s EditMode validator checks source contract, exact scene/prefab identities and registry duplicate/identity/reset behavior only. It never invokes `OutChatTextGroup.InputContent`, so it does not exercise production delayed `Destroy` in EditMode. Actual inactive-parent delivery/reopen behavior is isolated in the PlayMode `[UnityTest]` `OutChatMessagePresentationPlayModeSmokeTest`; it has not yet been executed.
- Focused OutChat tests 7/7, SCRIPT_MAP tests 7/7 and full Python suite 621/621 pass with ResourceWarning treated as an error; `compileall Tools` and targeted `git diff --check` pass. SCRIPT_MAP has 658 current C# rows and zero missing GUIDs.
- Refreshed `AuditReports/22-unity-serialized-field-candidates.csv` by removing only four stale rows: UIManager ConfirmPanel/OverPanel and SkyManager lv/lvManager. All other candidate metadata remains; regression tests assert these four are absent.

## LVStartEF Canvas presentation port (2026-12-18)

- `UIManager` component `5764` no longer serializes `LVStartEF`; its four public command wrappers resolve through the cached `ILVStartEffectPresentation` provider. Batch 33 removed the LVStartEF static registry and its adapter enable/disable callbacks.
- `LVStartEffectPresentationAdapter` component `196579836` on active Canvas root `914` owns the original `LVStartEF` component `5758` on GO `911`. It remains on Canvas because `LVStartEF.Awake` deactivates its own GameObject. Original Transform `4455`, Animator `2286`, CanvasRenderer `3465`, Image `5759`, controller and animation callback source remain unchanged.
- Editor save/reopen validator is registered in `ProjectAuditRunner.RunBatch`; Unity execution awaits prime. Focused tests 8/8 pass; SCRIPT_MAP covers 667 C# scripts with zero missing GUIDs/catalog rows. Full Python suite: 638 tests, 636 passed, 2 existing shared-snapshot failures documented in `CONTINUATION_STATUS.md`. `compileall` and `git diff --check` pass.
- Evidence: `AuditReports/68-lv-start-effect-presentation-bindings.csv` and `68-lv-start-effect-presentation.md`. The full Unity graph was refreshed after this port; see the consolidated verification below.

## Consolidated verification — 2026-12-18 22:33 UTC

- All 29 original `level0` roots are extracted. The scene remains empty and enabled as the compatibility/entry scene; this is ownership extraction, not a claim of complete runtime parity.
- Current populated-scene inventory: 35 roots, 1,636 GameObjects and 4,986 component records across 12 populated scenes (13 scene files). Exact graph: 12,864 rows, 9,121 scene-object edges, 38 root groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs inspected, zero Missing Scripts, two unresolved serialized references (the two original SWF clips in report 48). LVStartEF, BattlePlayerList/Shovel, MapBase, LogPanel, ConfirmPanel, OverPanel, OutChat and ChatText validators all completed in the same run.
- Python suite: **638/638 PASS** with `ResourceWarning` treated as an error. `compileall Tools`: PASS. `git diff --check`: PASS (Git reports only LF/CRLF normalization notices).
- `AuditReports/45`, `46` and `47` were regenerated from the latest exact graph 42. The LVStartEF report was updated to record the full Editor validation.
- Play Mode smoke tests for OutChat and ChatText previously passed 1/1 each. The broad 11-scene readiness smoke test remains NOT REVALIDATED after the service-owner split; no Player build or full gameplay Play Mode session was run.
- Remaining blockers: recover the two exact missing `FTRuntime.SwfClip` assets; verify Hammer activation/material cleanup; classify/repair the non-runtime prototypes (Zombie_boss has no owner/spawner, Icecone trigger/pool mismatch, TallNut_1 has no sprite); and prove full runtime visual/gameplay parity before claiming the migration is functionally complete.

## GameplayUI chooser presentation port (2026-12-18)

- `UIManager` component `5764` no longer serializes `seedChooser` or `zombieChooser`. A single `ChooserPresentationAdapter` component `196579837` on Canvas root `914` owns the exact existing chooser components `5330` and `4972`.
- `IChooserPresentation` exposes selection/toggle commands and narrow Almanac page/card methods without exposing `SeedChooser` or `ZombieChooser`. `UIManager.SetChooserType` and its public `ChangeChooser` wrapper delegate through the contract; both persistent `ChangeChooser` Button events still target component `5764` and remain RuntimeOnly.
- `AlmanacScence` now reads card/page data through the contract. Null guards, page wrapping and `PageNum` timing, card rendering and reset behavior are retained. Chooser component identities, singleton lifecycle and page/card bindings remain unchanged.
- `ChooserPresentationMigration` and `MoreOptionPresentationMigration` are wired into `ProjectAuditRunner`. Both validators passed Unity 2022.3.62f3 and independently save, close, reopen and recheck `GameplayUI.unity`.
- Chooser validation confirms one Canvas provider, exact component IDs `5330`/`4972`, Almanac card/page routing and both persistent `ChangeChooser` events.
- MoreOption validation confirms the 22 exact serialized view bindings on adapter `196579838` attached to inactive GO `653`, `SetPanel` component `6204` retained on GO `1375`, `FrameDisObj` still points to GO `954`, and all 19 persistent Button calls still target `SetPanel`.
- Python focused tests: chooser 6/6, MoreOption 13/13, SetPanel port 7/7, GameplayUI scene migration 5/5, SCRIPT_MAP 10/10. Full Python suite at this checkpoint: **672/672 PASS**; `compileall Tools`: PASS. Unity `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs inspected, zero Missing Scripts and the same two known missing SWF references. SCRIPT_MAP now indexes 685 C# paths after the subsequent AddUser/EditUser/ChooseSave ports, with zero missing metadata GUIDs/catalog rows or stale rows.
- Evidence: `AuditReports/69-chooser-presentation.md` and `AuditReports/70-more-option-presentation.md`; the full Unity batch log is retained outside the repository as a local verification artifact.

## AddUser profile-creation view port (2026-12-18)

- `AddUser` no longer serializes its `InputField` and duplicate-name `Text`. `AddUserPresentationAdapter` component `196579839` on the original GO `449` owns the exact components `1952922996` and `83239908` through `IAddUserPresentation`; profile creation, path sanitization, save failure cleanup, duplicate-name feedback timing and public Confirm/Cancel methods remain in `AddUser`.
- The adapter has no lifecycle callbacks; `AddUser.Awake` resolves the unique same-object provider, avoiding order dependencies. The two persistent Confirm/Cancel events still target AddUser component `5290` with RuntimeOnly call state.
- `AddUserPresentationMigration` is registered in `ProjectAuditRunner` and passed Unity 2022.3.62f3 save/close/reopen validation. Full Python suite after the EditUser/ChooseSave/ChatInput ports: **696/696 PASS**; `compileall Tools`: PASS. Static audit and graph reports refreshed; SCRIPT_MAP covers 688 C# files with zero missing meta GUIDs, missing catalog rows or stale catalog rows.
- Evidence: `AuditReports/71-add-user-presentation.md`; full Unity log retained outside the repository. No Play Mode profile-creation workflow or visual-parity claim is made.

## EditUser profile-edit view port (2026-12-18)

- `EditUser` no longer serializes its `InputField` or `ConfirmDelete` GameObject. `EditUserPresentationAdapter` component `196579840` on original GO `1061` owns exact InputField component `1944933426` and ConfirmDelete GO `1298` through `IEditUserPresentation`.
- `ChooseSave.ShowEditUser` no longer accesses the concrete InputField; it calls the `EditUser.SetPlayerName` facade. Rename, delete confirmation capture, active-profile deletion protection, cancel behavior and all five public Button commands remain in `EditUser`.
- `EditUserPresentationMigration` is registered in `ProjectAuditRunner` and passed Unity 2022.3.62f3 save/close/reopen validation, including all five persistent RuntimeOnly events. Full Python suite after the ChooseSave/ChatInput ports: **696/696 PASS**; `compileall Tools`: PASS. SCRIPT_MAP: 688 C# files, zero missing metadata GUIDs/catalog rows or stale rows.
- Evidence: `AuditReports/72-edit-user-presentation.md`; full Unity log retained outside repository. No Play Mode profile rename/delete workflow or visual-parity claim is made.

## ChooseSave profile-selection view port (2026-12-18)

- `ChooseSave` no longer serializes the SaveOption prefab, content container, AddUser/EditUser controller references or ShowCanvas root. `ChooseSavePresentationAdapter` component `196579841` on Canvas GO `914` owns those five exact references; `IChooseSavePresentation` exposes panel/form visibility, SaveOption create/attach/destroy and content sizing operations.
- `ChooseSave` retains its selected-profile state, disk enumeration, profile selection, load/cancel behavior, registry and `IProfileSelectionPresentation` compatibility facade. AddUser/EditUser persistent callbacks remain on their original components. `ShowAddUser` and `ShowEditUser` persistent events still target ChooseSave component `1776070183`.
- `GameManagerChooseSavePresentationMigration` was updated to validate the new adapter instead of removed ChooseSave fields. Both it and `ChooseSavePresentationMigration` passed Unity 2022.3.62f3; the latter verified the five exact references, prefab asset path, unique Canvas provider, persistent events and scene save/close/reopen.
- Full Python suite after the ChatInput port: **696/696 PASS**; `compileall Tools`: PASS. Static inventory: 688 C# scripts, zero missing metadata GUIDs; SCRIPT_MAP zero missing catalog rows/stale rows. Exact graph: 12,878 rows / 9,128 scene-object edges. Report 56 now indexes the five adapter-owned bindings.
- Evidence: `AuditReports/73-choose-save-presentation.md`; full Unity log retained outside repository. No Play Mode profile creation/selection or Player build was run.

## ChatInput presentation port (2026-12-18)

- `ChatInput` component `2015389941` on InputField GO `2015389939` no longer serializes the `InputField` component. `ChatInputPresentationAdapter` component `196579842` on the same GO owns the exact InputField component `2015389942` through `IChatInputPresentation`.
- Chat command parsing, chat history, networking, and SeedBank command-context lifecycle remain in `ChatInput`. `UIManager` no longer reaches into `ChatInput.InputField`; it calls `ChatInput.FocusInputField()`, preserving activation, focus and caret-to-end behavior.
- `ChatInputPresentationMigration` passed Unity 2022.3.62f3 save/close/reopen validation. Full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs, zero Missing Scripts, two known unresolved original SWF references.
- Full Python suite: **696/696 PASS**; `compileall Tools`: PASS. Static inventory: 688 C# scripts, zero missing metadata GUIDs; SCRIPT_MAP zero missing catalog rows/stale rows. Exact graph: 12,878 rows / 9,128 scene-object edges.
- Evidence: `AuditReports/74-chat-input-presentation.md`; full Unity log retained outside repository. No Play Mode chat send/command workflow or Player build was run.

## ConfirmPanel text-view adapter and refreshed verification (2026-12-19)

- The original inactive `ConfirmPanel` GameObject `498` now has `ConfirmPanelViewAdapter` component `196579843`; it owns the three existing Text components `1359486280`, `142026205` and `286437799` through `IConfirmPanelView`. `ConfirmPanel` retains its command interface and one-shot Confirm/Cancel semantics; `focusOn` is runtime-only and its prior serialized view fields are removed.
- `UIManager` and the six existing callers route through `IConfirmPanelPresentation` / `ConfirmPanelPresentationRegistry`. The original two persistent Confirm/Cancel Button events still target component `5344` with RuntimeOnly state. The Editor migration verifies exact bindings, inactive state, registry lifecycle and save/close/reopen identity.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs inspected, zero Missing Scripts, two unresolved serialized references (the two documented original SWF clips). Latest exact graph after the subsequent CreatePanel/ConfirmPanel/SetPanel/FlagMeter/BigTitle/GoOtherMap/UIManager focus-overlay ports: 12,915 rows, 9,146 scene-object edges, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups, zero serialized cross-scene references.
- Full Python Tools suite after the subsequent CreatePanel/ConfirmPanel/SetPanel/FlagMeter/BigTitle/GoOtherMap/UIManager focus-overlay work: **782/782 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS. SCRIPT_MAP indexes 735 C# paths with zero missing metadata GUIDs, missing catalog rows or stale rows. No Player build or broad Play Mode parity run is claimed.

## ReConnect presentation adapter and refreshed full verification (2026-12-19)

- `ReConnect` component `6263` on active GO `1438` keeps its singleton, multiplayer command facade, SeedBank cancellation-context lifecycle and persistent `ReConnectBtn` event. The three original Text bindings are now owned by same-object adapter `196579844` through `IReConnectPresentation`.
- Inactive `HostPassword` copy GO `429` / component `5271` is preserved; its former three fields were null and no adapter was added.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; migration validator saved, closed and reopened GameplayUI and checked exact identities/bindings and the persistent RuntimeOnly event. Two known unresolved source SWF references remain; Missing Scripts: 0.
- Current exact graph: 12,882 rows, 9,130 scene-object edges, 38 root groups, three cross-root pairs/11 edges and 27 Canvas subtree groups. SCRIPT_MAP indexes 694 C# files with zero missing metadata GUIDs, catalog rows or stale catalog rows.
- Full Python suite: **709/709 PASS**; `compileall Tools`: PASS; `git diff --check`: PASS (LF/CRLF normalization warnings only). No Player build or broad gameplay Play Mode parity run was performed.
- Evidence: `AuditReports/75-reconnect-presentation.md` and `AuditReports/UnityEditor/ReConnect-final-2026-12-19.log`.

## CodeUI TMP presentation adapter (2026-12-19)

- `CodeUI` component `205016629` retains Relay code state, copy listener and restore coroutine lifecycle but no longer serializes TMP_Text. Same-object adapter `196579845` owns original `TextMeshProUGUI` component `1173420129` through `ICodeUIPresentation`.
- Existing `MultiplayerCodePresentationAdapter` continues to own the CodeUI controller; batch 35 removes its static registry and has UIManager cache the active Canvas adapter. Its `OnEnable -> Hide()` behavior remains, but it no longer unregisters on disable. CodeButton hierarchy, Button, Image, CanvasRenderer, TMP child, sprite and persistent-event state remain unchanged. Full Python suite after the provider change: 985/985 PASS; Unity Editor/Play Mode validation remains pending.
- Both MultiplayerCodePresentationMigration and CodeUIPresentationMigration passed Unity 2022.3.62f3; full ProjectAuditRunner passed with zero Missing Scripts and two known missing source SWF references.
- Full Tools suite: 715/715 PASS; compileall PASS; SCRIPT_MAP indexes 697 C# files with zero missing GUIDs/catalog rows/stale rows. Exact graph: 12,884 rows and 9,131 scene-object edges.
- Evidence: `AuditReports/76-codeui-presentation.md`; no Player build or broad gameplay Play Mode parity run.
## LevelSelect card presentation adapters (2026-12-19)

- Four `LevelDisPlay` controllers retain level-save state, pointer handling, lock decisions and audio; their 20 original view bindings moved into four same-object `LevelDisplayPresentationAdapter` components.
- All original component IDs and references were validated after GameplayUI save/close/reopen. Unity ProjectAuditRunner passed; zero Missing Scripts and two known unresolved SWF refs.
- Full Tools suite: 720/720 PASS; compileall PASS; SCRIPT_MAP indexes 700 C# files with zero missing GUIDs/catalog rows/stale rows. Exact graph: 12,892 rows / 9,135 scene-object edges.
- Evidence: `AuditReports/77-leveldisplay-presentation.md`; no Player build or broad gameplay Play Mode parity run.

## UIManager focus-overlay provider discovery (2026-12-19)

- Removed `UIManager`'s serialized `MonoBehaviour focusOverlayComponent` pointer. `UIManager` now discovers the unique `IUIFocusOverlay` provider in its Canvas hierarchy during `Awake`, stores it as runtime-only ownership, and clears it on destruction. Existing public Open/Close compatibility methods remain unchanged.
- Existing `UIFocusOverlayAdapter` component `196579831` was moved from Canvas GO `914` to inactive BackPanel GO `1243`; its `overlayRoot` is now a self-reference and optional image remains null. No BackPanel hierarchy, transform, image, alpha, sibling-order or unrelated `UIManager` controller references changed.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; new provider-discovery validator verified runtime fixture behavior and GameplayUI save/close/reopen. 13 scenes/250 prefabs inspected; zero Missing Scripts; two known unresolved original SWF references.
- Full Python Tools suite: **782/782 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS. SCRIPT_MAP: **735 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Exact graph: **12,915 rows / 9,146 scene-object edges**, 38 root groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references. No remaining serialized `UIManager.focusOverlayComponent` edge.
- Evidence: `AuditReports/91-ui-manager-focus-overlay.md` and `AuditReports/UnityEditor/UIManagerFocusOverlay-validation.log`. No Player build or broad gameplay Play Mode parity run.

## Focus overlay adapter moved onto its inactive BackPanel — 2026-12-20

- Preserved `UIFocusOverlayAdapter` component `196579831` and moved its owner from Canvas GO `914` to the existing inactive BackPanel GO `1243`. `overlayRoot` is now a self-reference; `overlayImage` remains null. BackPanel Transform `4676`, CanvasRenderer `3666`, Image `4677`, sprite, alpha, raycast, sibling order and startup inactive state are unchanged.
- `UIManager.ResolveFocusOverlay` discovers providers with `GetComponentsInChildren<MonoBehaviour>(true)` during Awake. The adapter has no Awake/OnEnable/OnDisable callbacks, so UIManager caches it while BackPanel is inactive; its Open/Close calls can activate/deactivate the same object without losing the cached interface. The Editor fixture exercises close then reopen through the same cached provider.
- `UIManagerFocusOverlayMigration` now performs the guarded YAML owner move and validates the inactive self-owner. Its scene validation no longer calls SaveScene. The obsolete `UIFocusOverlayMigration.cs` menu script, which still wrote the removed `focusOverlayComponent` field, was deleted; the current validator is the single entry point.
- Canvas field inventory remains 421 rows; `UIFocusOverlayAdapter.overlayRoot` is now internal to BackPanel. Cross-subtree matrix falls from 25 pairs / 27 edges to **24 pairs / 26 edges**.
- Full Python Tools suite: **873/873 PASS**; `compileall Tools` and `git diff --check`: PASS. Focused UIManager focus-overlay **5/5**, UI focus-overlay port **9/9**, field inventory refresh **5/5**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0. `UIManagerFocusOverlayMigration`, `ChooserPresentationMigration`, `ChooserPanelPresentationMigration` and `ShovelViewPresentationMigration` all passed. SCRIPT_MAP: **770** C# paths, zero missing GUIDs/catalog rows/stale rows; Unity inventory: 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts.

## Battle-entry adapter moved onto inactive Battle — 2026-12-20

- Preserved `BattleEntryPresentationAdapter` component `1776070185` and moved its owner from Canvas GO `914` to inactive Battle GO `1153`. The original Shovel `4912`, Glove `5019` and CreatePanel `5274` references are unchanged.
- `UIManager.Awake` now calls the extracted `ResolveBattleEntryPresentation()` method, which uses `GetComponentsInChildren<MonoBehaviour>(true)` and caches the interface while Battle is inactive. The adapter has no Awake/OnEnable/OnDisable callbacks; `OpenBattleUI` still delegates before `BattleUI.SetActive(true)`.
- The Shovel binding is now internal to Battle; Glove and CreatePanel remain intentional external call-outs from the Battle-entry coordinator. The Editor fixture verifies the inactive provider is cached and callable before Battle activation.
- Canvas field inventory remains **421 rows**; cross-subtree matrix falls from **24 pairs / 26 edges** to **23 pairs / 25 edges**; Canvas groups remain **28**.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0. `BattleEntryPresentationMigration`, `UIManagerFocusOverlayMigration`, `ChooserPresentationMigration`, `ChooserPanelPresentationMigration` and `ShovelViewPresentationMigration` all passed. Evidence: `Logs/PvZ-full-audit-2026-12-20-battle-entry.log` and `Logs/BattleEntryPresentationMigration-2026-12-20-battle-root-verify5.log`.
- Focused Python: Battle-entry port **7/7**, field inventory refresh **6/6**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**, GameplayUI scene **5/5**. Full Tools suite: **875/875 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS. No Player build or broad gameplay Play Mode parity run.

## Global-effect icon view ownership extraction (2026-12-19)

- Original EffPanel GameObject `231` and `GobalEffManager` component `5086` remain unchanged. New same-object `GlobalEffectViewAdapter` component `196579864` owns the six original Image references; the controller consumes them through `IGlobalEffectView` and no longer serializes `EffImages`.
- `GobalEffManager` retains its singleton, registry event subscription/unsubscription, `IGlobalEffectPresentation` and public query/refresh compatibility methods. The original six Image targets and visual/layout state are unchanged; no external `EffImages` consumer or persistent UnityEvent target exists.
- Updated `GlobalEffectStateServiceMigration` to inspect the adapter-owned list in both project validation and preview fixtures. Its ownership report now attributes the six serialized image references to `GlobalEffectViewAdapter`.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; `GlobalEffectViewMigration` verified all six exact references, icon clearing, lifecycle neutrality and GameplayUI save/close/reopen. 13 scenes/250 prefabs inspected; zero Missing Scripts; two documented original SWF references remain unresolved.
- Focused global-effect tests **15/15 PASS**; full Python Tools suite **790/790 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS. SCRIPT_MAP: **738 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Exact graph: **12,917 rows / 9,147 scene-object edges**, 38 root groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references. Canvas field inventory has six adapter-owned image bindings and no stale controller rows.
- Evidence: `AuditReports/92-global-effect-view.md`, `AuditReports/UnityEditor/GlobalEffectView-validation.log`, and `AuditReports/60-global-effect-state-service-ownership.csv`. No Player build or broad gameplay Play Mode parity run.

## Timetable weather/time view ownership extraction (2026-12-19)

- Original `Canvas/Battle/Timetable` GameObject `1367` and controller component `6193` remain unchanged. Same-object `TimetableViewAdapter` component `196579865` now owns the eleven original Text/Image/Transform targets; `Timetable` consumes them through `ITimetableView` and no longer serializes UI references or imports `UnityEngine.UI`.
- Lazy same-object provider resolution preserves calls from the existing Canvas-root `WeatherPresentationAdapter` while Timetable is hierarchy-inactive. The adapter is lifecycle-neutral; controller singleton, map-focus contract, weather state, wind settings, forecast logic and public methods remain.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; `TimetablePresentationMigration` verified the pre-Awake inactive call path, all eleven exact scene references, current weather/wind/forecast/temperature view operations and GameplayUI save/close/reopen. All other registered validators completed.
- Full Python Tools suite **800/800 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS. SCRIPT_MAP: **741 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Exact graph: **12,919 rows / 9,148 scene-object edges**, 38 root groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references. Canvas field inventory has eleven adapter-owned Timetable view bindings and no stale controller view rows.
- Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0. Two pre-existing missing `FTRuntime.SwfClip._clip` references remain in Zombie_digger.prefab and PrototypeStaging.unity.
- Evidence: `AuditReports/93-timetable-presentation.md`, `AuditReports/UnityEditor/TimetablePresentationMigration-validation.log`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or broad gameplay Play Mode parity run.

## Canvas view-ownership inventory reconciliation (2026-12-19)

- Reconciled the static Canvas field inventory with already-validated adapters for `FlagMeter`, `BigTitle` and `GoOtherMap`. The 12 FlagMeter UI bindings now belong to `FlagMeterViewAdapter` (while `lvFlagPrefab` remains controller-owned); both BigTitle Text references belong to `BigTitleViewAdapter`; both GoOtherMap button Images belong to `GoOtherMapViewAdapter`.
- Existing SetPanel, MoreOption, GlobalEffect and Timetable ownership mappings remain intact. The 423-row field inventory has no stale controller view rows for these seven completed ports; the cross-subtree summary remains 21 directed pairs / 23 candidate edges.
- Focused tests: FlagMeter **6/6**, BigTitle **6/6**, GoOtherMap **6/6 PASS**. Full Python Tools suite: **800/800 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS.
- This was an audit/report/test reconciliation only: no scene, runtime C# or serialized ownership changes were made, so the already-passing full Unity `ProjectAuditRunner.RunBatch` evidence remains applicable.
- Evidence: `AuditReports/94-view-inventory-reconciliation.md` and `AuditReports/40-canvas-script-field-dependency-audit.csv`.

## UIManager legacy scene bindings and Canvas inventory follow-up — 2026-12-20

- Restored six original same-scene UIManager bindings cleared during the additive scene split: `BattleUI` GO `1153`, `SetPanel` component `6204`, `LastStandBtn` GO `1022`, `chatInput` component `2015389941`, `OpenChatButton` GO `539` and `QuickChatGroup` GO `69`. `ChatBox` and `OutChatBox` remain null by design under the chat presentation ownership boundary.
- `UIManagerFocusOverlayMigration` now verifies the six exact references, the two intentionally null fields, and the `LastStandBtn` persistent callback to `UIManager.StartLastStand`, in addition to the existing focus-overlay provider and scene reopen checks.
- The Canvas inventory refresh now retains these six live references while pruning eight obsolete BattlePlayerList animation-array rows. Report 40: **421 rows**; Canvas cross-subtree matrix: **25 directed pairs / 29 candidate edges**. Reports 45–47 were regenerated from exact graph 42.
- Evidence: `AuditReports/106-ui-manager-legacy-bindings-restoration.md`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, and `AuditReports/UnityEditor/00-summary.md`.

## Shovel cursor and visibility view adapter (2026-12-20)

- `Shovel` no longer caches or directly mutates its `shovel` child Transform. `IShovelView` / `ShovelViewAdapter` on the original Shovel GO `44` owns cursor world position, rotation, hover scale, pose reset and the original root visibility scale. Lazy same-object provider discovery preserves the inactive-in-hierarchy startup path without an adapter lifecycle dependency.
- `Shovel` retains singleton and card-placement context, pointer interfaces, keyboard/mouse input, grid targeting, snow/plant clearing, PvP checks, online preview, client/server tool application, shovel animation dispatch, audio and statistics. No external access to the removed `shovelImg` field remains.
- Original Shovel component `4912`, root Transform `3874`, cursor GO `407` and RectTransform `4111` remain unchanged. Adapter component `4914` is attached to GO `44`; root/cursor layout and inactive Battle ancestry are preserved.
- `ShovelViewPresentationMigration` is registered in `ProjectAuditRunner` and passes exact provider/identity checks plus scene save/close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit code 0. Full Python Tools suite: **871/871 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Current SCRIPT_MAP: **771 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows; the existing `SwampStone.cs` basename collision remains distinct. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0, two previously documented SWF references remain unresolved, 186 persistent UnityEvents and zero unresolved target methods.
- Exact graph: **13,219 rows / 9,301 scene-object edges / 3,914 asset references**, 38 root groups, three cross-root pairs/11 edges, zero cross-scene serialized references. Component index: **5,161 rows / 1,636 GameObjects / 5,158 components**; GameplayUI has 3,653 component-index rows. Canvas field inventory remains 421 rows and cross-subtree matrix 25 pairs / 29 candidate edges because the new adapter has no serialized references.
- Evidence: `AuditReports/107-shovel-view-presentation.md`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/00-summary.md` and `Logs/PvZ-full-audit-2026-12-20-shovel-view.log`. No Player build or broad gameplay Play Mode parity run.

## Chooser presentation adapter moved under inactive Battle — 2026-12-20

- Preserved ChooserPresentationAdapter component `196579837` and both exact chooser references while moving its owner from Canvas GO `914` to Battle GO `1153`. Battle remains inactive at startup; SeedChooser `5330`, ZombieChooser `4972`, both same-object ChooserPanelViewAdapters and both persistent ChangeChooser events targeting UIManager `5764` remain unchanged.
- This is safe because UIManager Awake searches the full Canvas hierarchy with `GetComponentsInChildren<MonoBehaviour>(true)`. ChooserPresentationAdapter has no Awake/OnEnable/OnDisable callbacks, so its page-count/card API remains callable through the cached interface while hierarchy-inactive. The validator checks `enabled == true`, `isActiveAndEnabled == false`, unique provider discovery and actual plant/zombie page-count calls.
- Updated the dependent ChooserPanelPresentationMigration validator, which had still hard-coded the old Canvas-root owner. Both chooser validators and the full Unity 2022.3.62f3 ProjectAuditRunner now pass.
- The 421-row Canvas field inventory now marks both chooser fields as internal Battle-subtree references. Cross-subtree pairs remain 25; candidate edges fall from 29 to **27**. The `<CanvasRoot> -> Battle` group falls from five edges to three.
- Exact scene graph remains 13,219 rows / 9,301 scene-object edges / 3,914 asset references; component index remains 5,161 rows / 1,636 GameObjects / 5,158 components. No cross-scene references were introduced.
- Focused Python: ChooserPresentationMigration 6/6, ChooserPanel view 8/8, field inventory refresh 4/4, scene dependency matrix 3/3, SCRIPT_MAP 11/11, GameplayUI scene 5/5 PASS. Full Tools suite: **872/872 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Evidence: `AuditReports/108-chooser-adapter-battle-root.md`, `AuditReports/69-chooser-presentation.md`, `AuditReports/95-chooser-panel-presentation.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv` and `Logs/PvZ-full-audit-2026-12-20-chooser-root-pass2.log`.

## Focus overlay adapter moved onto inactive BackPanel — 2026-12-20

- Preserved `UIFocusOverlayAdapter` component `196579831` and moved its owner from Canvas GO `914` to inactive BackPanel GO `1243`. UIManager discovers it with `GetComponentsInChildren<MonoBehaviour>(true)` and retains the cached interface; BackPanel visual/layout state and public Open/Close facades remain unchanged.
- Deleted the obsolete `UIFocusOverlayMigration.cs` tool that still wrote the removed `focusOverlayComponent` field. Cross-subtree matrix after the move: **24 pairs / 26 edges**; Canvas groups **28**. Full Python suite at that stage: **873/873 PASS**; Unity ProjectAuditRunner PASS.
- Evidence: `AuditReports/109-ui-focus-overlay-backpanel-root.md`, `AuditReports/91-ui-manager-focus-overlay.md` and `Logs/PvZ-full-audit-2026-12-20-backpanel-root.log`.

## Battle-entry adapter moved onto inactive Battle — 2026-12-20

- Preserved `BattleEntryPresentationAdapter` component `1776070185` and moved it from Canvas GO `914` to inactive Battle GO `1153`. Shovel `4912`, Glove `5019` and CreatePanel `5274` references remain exact.
- `UIManager.Awake` calls `ResolveBattleEntryPresentation()`, which discovers the provider with `GetComponentsInChildren<MonoBehaviour>(true)` before Battle activation. The adapter has no Awake/OnEnable/OnDisable callbacks; the existing dispatch order is unchanged.
- The Shovel reference is internal to Battle; Glove and CreatePanel remain external coordinator targets. Matrix: **23 pairs / 25 edges**; Canvas groups **28**. Full Python suite at that stage: **875/875 PASS**; Unity ProjectAuditRunner PASS.
- Evidence: `AuditReports/110-battle-entry-adapter-battle-root.md`, `AuditReports/69-battle-entry-presentation-port.md` and `Logs/PvZ-full-audit-2026-12-20-battle-entry.log`.

## QuickChatGroup delegated to MoreOption adapter — 2026-12-20

- Removed duplicate `UIManager.QuickChatGroup` reference to GO `69`; `MoreOptionPresentationAdapter.MOQuickChatPage` already owns that target on inactive MoreOption GO `653`. `SetPanel.SetQuickChatGroupActive(bool)` delegates to the existing view property, and `UIManager.OpenBattleUI()` preserves the old call position before activating Battle.
- UIManager now retains five restored active serialized bindings; ChatBox/OutChatBox remain intentionally null. Expected Canvas field inventory: **420 rows**; cross-subtree matrix: **22 pairs / 24 edges**; Canvas groups **28**.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS, exit code 0. The refreshed Editor summary reports 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two existing missing serialized references, 186 persistent UnityEvents and zero unresolved event target methods.
- Focused Python: MoreOption **14/14**, SetPanel/MoreOption **7/7**, UIManager focus-overlay **5/5**, BattleEntry **7/7**, inventory **6/6**, matrix **3/3** PASS. Full Tools suite: **876/876 PASS**; `compileall Tools`, `Tools/audit_static.py` and `git diff --check`: PASS. SCRIPT_MAP: 770 paths, zero missing GUID/catalog/stale rows; one known duplicate basename `SwampStone.cs`.
- Evidence: `AuditReports/111-quick-chat-group-moreoption-owner.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/41-canvas-cross-subtree-dependency-summary.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/UnityEditor/00-summary.md` and `Logs/PvZ-full-audit-2026-12-20-quickchat-moreoption-pass2.log`. No Player build or broad gameplay Play Mode parity run.
## BattleUI and LastStandBtn delegated to the inactive Battle adapter ? 2026-12-20

- `BattleEntryPresentationAdapter` component `1776070185` on inactive Battle GO `1153` now exposes `BattleRoot => gameObject` and serializes `lastStandButton` to the original LastStandBtn GO `1022`. Existing Shovel `4912`, Glove `5019` and CreatePanel `5274` bindings remain unchanged.
- `IBattleEntryPresentation` exposes `BattleRoot`/`LastStandButton`; `UIManager.BattleUI` and `UIManager.LastStandBtn` are read-only compatibility properties backed by the cached inactive-inclusive provider. Their old serialized fields were removed. `UIManager.Start`, `InitializeBattleUIOnSceneStart` and existing `LVManager` reads continue unchanged.
- LastStandBtn retains its activeSelf state and its single persistent callback to UIManager component `5764`, `StartLastStand`. No object, component, transform or event was recreated.
- Canvas field inventory **419 rows**; cross-subtree matrix **22 directed pairs / 22 candidate edges**; Canvas groups 28. UIManager now retains three serialized bindings. The one remaining `<CanvasRoot> -> Battle` edge is the lifecycle-dependent LVStartEffect adapter.
- Exact graph **13,217 rows / 9,299 scene-object edges / 3,914 asset references**; component index **5,161 rows / 1,636 GameObjects / 5,158 components**. SCRIPT_MAP **770 paths**, zero missing GUID/catalog/stale rows; one known SwampStone basename collision.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS, exit code 0, read-only. The final summary reports 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two documented missing serialized references, 186 persistent UnityEvents and zero unresolved event methods.
- Full Tools suite **878/878 PASS**; `compileall Tools`, `Tools/audit_static.py`, Canvas inventory, dependency report generation, SCRIPT_MAP generation and `git diff --check` PASS. ProjectAudit read-only regression guard **2/2**.
- Evidence: `AuditReports/112-battle-ui-root-properties.md`, reports 40?47, `AuditReports/UnityEditor/00-summary.md`, and `Logs/PvZ-full-audit-2026-12-20-battle-root-properties-readonly-final.log`. No Player build or broad gameplay Play Mode parity run.
## UIManager null chat bindings removed ? 2026-12-20

- Removed UIManager's serialized `ChatBox` and `OutChatBox` fields, both null in the scene, plus the no-op activation branches and YAML keys. The actual chat history/message view objects and providers remain intact.
- Updated the ChatInput/ChatTextHistory/OutChat/UIManager focus-overlay validators and tests. Full Tools suite **879/879 PASS**; Unity ProjectAuditRunner **PASS**, exit 0, read-only. See `AuditReports/112-battle-ui-root-properties.md`.
## UIManager.ChatInput singleton resolution ? 2026-12-20

- Removed UIManager's redundant serialized `chatInput` field/YAML pointer. UIManager keeps a private accessor to `ChatInput.Instance`, whose lifecycle is established in ChatInput Awake and cleared in OnDestroy. Existing keyboard/send/focus callsites remain unchanged; the original ChatInput and InputField adapter stay on their original objects.
- UIManager retains only SetPanel and OpenChatButton serialized bindings. Canvas inventory **418 rows**, cross-subtree matrix **21/21**, exact graph **13,216 rows / 9,298 scene-object edges**. Full Tools suite **879/879 PASS**; Unity ProjectAuditRunner **PASS**, exit 0, read-only.
## OpenChatBtn local visibility owner ? 2026-12-20

- `OpenChatButtonPresentationAdapter` component `196580121` now owns visibility on original OpenChatBtn GO `539`. UIManager discovers the interface and delegates the unchanged Android platform gate in Start. `GameManager.Awake` initializes the flag before Start.
- Removed UIManager's final visual binding `OpenChatButton`; original Button component and its persistent `OpenChatBtn` event remain unchanged. UIManager now retains only SetPanel `6204` as a serialized view binding.
- Canvas inventory **417 rows**, cross-subtree matrix **20/20**, exact graph **13,217 rows / 9,298 scene-object edges**, component index **5,162 rows / 1,636 GameObjects / 5,159 components**. Full Tools suite **884/884 PASS**; Unity ProjectAuditRunner **PASS**, exit 0, read-only.
## SetPanel runtime discovery ? 2026-12-20

- Removed UIManager's final serialized view binding `SetPanel`. The original inactive component `6204` on GO `1375` is discovered with `GetComponentsInChildren<SetPanel>(true)`; `UIManager.SetPanel` remains a public read-compatible property. Existing callsites are unchanged and no external assignments existed.
- Preserved the SetPanel controller, its 11-field view adapter and all 31 persistent events. SeedBank settings context still binds correctly in either initialization order; Editor fixture now tests hierarchy discovery rather than direct assignment.
- UIManager now has **zero serialized view bindings**. Canvas inventory **416 rows**, cross-subtree matrix **19/19**, exact graph **13,216 rows / 9,297 scene-object edges**, component index **5,162 rows / 1,636 GameObjects / 5,159 components**. Full Tools suite **885/885 PASS**; Unity ProjectAuditRunner **PASS**, exit 0, read-only.
## GlobalEffectStateService ownership documentation reconciliation (2026-12-20)

- Confirmed the service is a separate active root in `GameplayWorld.unity`: GO `468067431`, component `468067432`, script GUID `08b56b4999cf41fab7d9a445cb7c8209`. It retains same-scene PlantManager `5452` and ZombieManager `5453` references. `Managers` GO `597` has six gameplay components and no GlobalEffectStateService component.
- Updated the source ownership summary and its regression assertion only; no runtime behavior or serialized scene data changed.
- Fresh full Python Tools suite **885/885 PASS**; `compileall Tools`, static audit, scene dependency report generation and `git diff --check` PASS. Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` exit 0, read-only; GlobalEffectStateService, Managers split and all registered validators executed. Unity inventory: 13 scenes/250 prefabs, 0 Missing Scripts, 2 known missing serialized object references.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-global-effect-world-owner-readonly.log`, `AuditReports/UnityEditor/00-summary.md`, and `AuditReports/60-global-effect-state-service-ownership.csv`. No Player build or broad gameplay Play Mode parity run.
## PlayerManager root extraction (2026-12-20)

- `PlayerManager` now owns dedicated active root GO `613636323` in `GameplayWorld.unity`, component `613636324`, script GUID `1d2db03a7c38d7976cf46ea1cb8019e9`. Original state (`IsDebug`, `Coins`, `GetSunUp`, `NormalSunUp`) was copied unchanged. Public `PlayerManager.Instance` and all 143 callsite lines across 25 scripts are preserved.
- `Managers` GO `597` now holds only PlantManager `5452`, ZombieManager `5453`, LV `5455`, LVManager `5454` and SkyManager `5456`. Their strong internal singleton dependency graph remains co-located. PlayerManager has no transform/gameObject consumers, serialized inbound scene references or persistent UnityEvent targets; SeedBank context binds in either Awake order.
- Updated both Managers ownership validators, GameplayWorld root allowlist and the runtime readiness smoke assertion. Editor migration is idempotent and the root split is included in the Managers migration chain.
- Focused tests: GameplayWorld root allowlist 6/6, Managers migration 9/9, service ownership 5/5. Full Tools suite **887/887 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS.
- Unity 2022.3.62f3 ProjectAuditRunner after the root-allowlist fix: exit 0/read-only; GameplayWorldSceneMigration and ManagersServiceOwnershipSplitMigration PASS; 0 Missing Scripts, 2 known missing serialized references. No Player build or Play Mode run (runtime smoke requires a disposable sandbox). Sandbox creation was deferred because only 0.19 GB remained free on C: and no other filesystem volume was available; the main `Library` cache and project assets were retained.
- Evidence: `Logs/PlayerManagerOwnershipMigration-2026-12-20.log`, `Logs/PvZ-full-audit-2026-12-20-player-manager-owner-readonly.log`, `Assets/Scenes/GameplayWorld.unity`, graph reports 42/45/46 and `Tools/test_managers_service_ownership_split_migration.py`.

## UIManager cached presentation provider consolidation — 2026-12-22

- Removed the five remaining UI presentation registries and their metadata. `UIManager` now owns the cached `ILogPanelPresentation`, `IConfirmPanelPresentation`, `IOverPanelPresentation`, `IOutChatMessagePresentation` and `IChatTextHistoryPresentation` providers directly; all are discovered from the Canvas hierarchy including inactive children.
- `ChatInput` preserves history-before-OutChat delivery and the colored overload through the cached UIManager properties. Multiplayer connection feedback continues through the `LogPanel` interface.
- No scene YAML, serialized IDs, prefab bindings, animation callbacks, persistent UnityEvents or visual state changed. Runtime readiness assertions cover all five providers; the EditMode validator checks the exact five provider identities without saving the scene.
- Static source reports and SCRIPT_MAP regenerated: 796 scripts, zero missing GUIDs, zero missing/stale catalog rows. Full Python suite 985/985 PASS; static audit, compileall and diff-check PASS. GitHub Actions static audit run #337 (`51034022204`) passed. Unity Editor workflow #185 skipped its actual Editor audit after the license gate; no Unity Editor/Play Mode/Player validation was run.
- See `AuditReports/113-uimanager-cached-presentation-providers.md`.

## Remaining presentation registry boundary audit — 2026-12-22

- The remaining six registries (MultiplayerScene, ProfileSelection, Weather, WeatherWorld, CameraVolume and WorldLighting) bridge separate additive scenes with different startup order. They are intentionally retained; replacing them with the UIManager Canvas cache would break late provider availability or cross-scene ownership.
- `BattleEntryPresentationAdapter` remains a command orchestrator with an order-sensitive sequence; no mechanical move is recommended.
- No additional safe mechanical presentation-owner extraction was found. See `AuditReports/114-cross-scene-presentation-registry-boundaries.md`.

## Profile-selection registry subsystem reset — 2026-12-22

- Added the missing `SubsystemRegistration` static-state reset to `ProfileSelectionPresentationRegistry`; its other five cross-scene peers already reset. The ChooseSave Editor validator now requires the reset method and attribute. Normal Awake/OnDestroy binding and scene lifetime are unchanged.
- Focused ChooseSave tests 5/5 and 6/6, Multiplayer scene 5/5, Weather 11/11; full Python suite 985/985 PASS. Static audit, compileall and diff-check PASS. No scene YAML or serialized binding changes. See `AuditReports/116-profile-selection-registry-subsystem-reset.md`.

## Frontend off-screen Animator culling — 2026-12-23

- Set `CullCompletely` on the five FrontendCatalog preview animators that are outside the main-menu view: StoreScence/CrazyDave, StoreScence/StoreCar, CustomScence/Plantern, AlmanacScence/Sunflower and AlmanacScence/Zombie. The seven main-menu animators remain `AlwaysAnimate` so navigation and ambient menu motion are unchanged.
- Added `Tools/test_frontend_animator_culling.py`, which parses the scene hierarchy and asserts all 12 Animator identities and their expected culling modes. Focused tests: **3/3 PASS**. Full Python Tools suite: **1002/1002 PASS**; `compileall Tools` and `git diff --check` PASS.
- This is a conservative CPU-side optimization candidate, not yet a measured performance win. The current menu benchmark predates this change; no before/after Profiler capture or Play Mode navigation test has been completed. The 12 Multiplayer tool/selector animators and the GameplayUI start/defeat effects remain unchanged because they participate in active interaction or gameplay presentation.
- Unity Editor 2022.3.62f3 remains open and responsive. The latest inspected Editor.log tail contains no C# compilation errors, shader errors or compilation-failed marker. No new Unity Player build or runtime validation is claimed.
- The static inventory reports were regenerated by the test/audit workflow. User save files remain local and unstaged.

## SetPanel fullscreen polling consolidation — 2026-12-23

- Removed the redundant `SetPanel.Update()` callback. `UIManager.Update()` already polls `SetPanel?.SyncFullScreenState()` at the player level, including while the settings root is inactive; keeping both callbacks caused duplicate fullscreen-state checks while the panel was active.
- Preserved the single `SyncFullScreenState()` implementation, mobile-platform early return, settings toggle synchronization and the player-level poll. No scene YAML, serialized fields, persistent UnityEvents or UI state changed.
- Added a regression assertion to `Tools/test_set_panel_presentation_migration.py` and added that test file to the static-audit workflow's path filters (the test command was already part of the workflow).
- Focused SetPanel tests: **9/9 PASS**. Full Tools suite after the change: **1003/1003 PASS** with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check` PASS. The interactive Editor remains responsive; its inspected log tail contains no C# or shader errors, but no new Player build or runtime Alt+Enter test has been performed.
- This removes a redundant per-frame callback; the magnitude of any performance improvement is not measured. User save files remain local and unstaged.

## Runtime validation preparation and Android artifact recheck — 2026-12-23

- Prepared a fresh isolated Unity test project at `C:/Users/Administrator/Downloads/trabajo/pvzecopavo-runtime-sandbox-20261223` from the current checkout. Its `Assets` copy matches exactly (13,811 files / 339,769,076 bytes); `Packages`, `ProjectSettings` and Unity `2022.3.62f3` ProjectVersion were copied. Only the sandbox has `companyName=PavoAuditSandbox` and `productName=CanvasReadiness`. `saves`, `custom`, `Builds`, `Library` and `.git` are absent. The original checkout and four user save files were not changed by this preparation.
- The current Editor PlayMode test is `Assets/Editor/SceneRuntimeReadinessSmokeTest.cs`; its guard explicitly requires the sandbox root, isolated Company/Product identity and no profile/custom data. It covers all 11 Build Settings scenes, nine additive scenes, startup readiness, Canvas geometry, service/provider ownership, save isolation and a real level start/reset. Historical sandbox PlayMode results exist, but their source snapshot predates the current scene and test changes and is not treated as current validation.
- Current Unity Editor log still reports `No ULF license found` / `Token not found in cache`; no `.ulf` license file was found in the standard Unity data locations and Unity Hub is not installed in `C:/Program Files/Unity Hub`. Therefore the fresh sandbox has been prepared but the current PlayMode test and new Player builds have not been run.
- Rechecked the retained Android APK `Builds/Android/PAVOPVZ.apk` (145,003,043 bytes; SHA-256 `48A4BA4978459C82B198860A39709A47CF247736B8197885E82538737DACBF53`). `aapt dump badging` confirms package `com.DefaultCompany.PAVOPVZ`, minSdk 22, target/compile SDK 36, ABIs `arm64-v8a` and `armeabi-v7a`; ZIP CRC test (5,249 entries), `zipalign -c -v 4` and `apksigner verify` pass. It is signed with the Android Debug certificate, not a release key; two META-INF metadata entries are outside the JAR signature. This APK predates the latest fullscreen-polling cleanup and is not a new build.
- The only connected Android target is `emulator-5554`, ABI `x86`, API 22; it cannot validate this ARM-only APK. No ARM physical device is currently connected. `Builds/Windows` is absent, so there is no current Windows Player artifact. Real Relay allocation also remains blocked by the unlinked Unity Cloud project (`cloudProjectId`/organization ID absent and Unity Services disabled).
- The latest local static validation after the source change is **1003/1003 Tools tests PASS**, `audit_static.py` PASS (796 scripts, 13 scenes, 250 prefabs, zero duplicate GUIDs, zero unresolved AnimationEvent names and zero unresolved UnityEvent method candidates), `compileall Tools` PASS and `git diff --check` PASS. These static results do not replace PlayMode/device/network acceptance.

## ZombieManager unused-local warning cleanup — 2026-12-23

- Removed the unused `int num = -1;` local from `ZombieManager.GetZombieWeight`; the method's exhaustive switch expression and all return values are unchanged. This is the source-level `CS0219` warning previously identified in the Windows Player build log.
- Regenerated `audit_static.py` and the exact scene-component dependency report affected by the shifted source line. Full Tools suite: **1003/1003 PASS**; focused `test_generate_scene_component_binding_reports.py`: **4/4 PASS**; `compileall Tools` and `git diff --check` PASS.
- No current Player rebuild is claimed because Unity licensing remains unavailable. The interactive Editor log tail contains no C# or shader errors, but the source warning count must be confirmed by the next licensed Unity build.

## StatsAndAchievementStore extraction — 2026-12-23

- Extracted statistics/achievement file recovery and persistence from `GameManager` into `Assets/Scripts/00_Core/StatsAndAchievementStore.cs`. The service owns encrypted JSON read/write, managed-profile path validation, candidate selection, empty-file rejection and recovery from canonical `SAAInfo.config`, its `.bak`, legacy `SAinfo.smf` and its `.bak`.
- `GameManager` retains the lifecycle and compatibility boundary: it resets `StatsAcvSave` on profile load, handles invalid profile paths, calls `StatsRecorder.EnsureStatsCapacity`, reloads achievement presentation, awards Plant49 when applicable and keeps the existing `SaveSAInfo()` facade. All profile reads/writes still use `ProfileStorageService` for encryption and the existing file writer.
- Added `StatsAndAchievementStoreMigration` to `ProjectAuditRunner` and a static regression test to the GitHub workflow. Its temporary-filesystem cases cover canonical round-trip, canonical backup recovery, corrupt canonical+backup fallback to legacy, legacy filename and legacy-backup recovery (including empty canonical candidates), empty canonical fallback to populated backup, all-empty candidates, invalid path rejection and null-save rejection. The test uses a unique temp directory and never touches user saves.
- After a successful migration from either legacy source, the service writes a persistent marker only after the canonical write reports success, then removes the superseded `SAinfo.smf.bak` (the legacy main file is preserved for backward compatibility). Future loads skip the legacy backup whenever that marker exists, even if deletion fails because the file is locked. If a downgraded older version subsequently rewrites the legacy main file, its modification time is newer than the marker; the next upgrade prefers that legacy file and migrates its newer values back to canonical. The Editor validator covers the locked-backup case and this downgrade → save → upgrade round-trip.
- Full Tools suite after the downgrade/upgrade compatibility guard: **1022/1022 PASS** with `ResourceWarning` treated as an error. `audit_static.py` reports 800 C# scripts, 13 scenes and 250 prefabs; zero duplicate GUIDs, zero missing script-map GUIDs, zero unresolved AnimationEvent names and zero unresolved UnityEvent method candidates. `generate_script_map.py`, `compileall Tools` and `git diff --check` PASS.
- The Editor filesystem migration has been added and is registered, but has **not** been executed in Unity because the machine still has no ULF license token. No Unity C# compile or Player build is claimed. `ProfileStorageService.TryWriteFile` is the pre-existing shared writer: `File.Replace` is the primary path; its inherited fallback copies the backup, deletes the destination and moves the temp file, so strict atomicity is not guaranteed on fallback/platforms. This extraction does not change that existing behavior.

## Custom map deletion reference guard — 2026-12-23

- Hardened `GetCustomMapReference` with a tri-state internal scan: verified no reference, verified reference, or unable to verify. `DeleteCustomMapFile` now refuses deletion when the custom-level directory cannot be enumerated or any candidate level is unreadable/corrupt/empty, rather than interpreting a failed scan as “unused”.
- Legacy levels with `mapTypes == null` or `CustomYard` slots whose `customMapFiles` entry is missing/blank are treated conservatively as references. Valid explicit references remain case-insensitive and only `CustomYard` slots participate. The public string facade remains compatible with existing panel callers.
- Added `Tools/test_custom_map_reference_guard.py` and registered it in the static-audit workflow. Focused tests: **4/4 PASS**. Full Tools suite: **1012/1012 PASS** with `ResourceWarning` treated as an error. `audit_static.py`, `generate_script_map.py`, `compileall Tools` and `git diff --check` PASS. Unity PlayMode/C# compilation remains blocked by the missing ULF license; no runtime result is claimed. User save files remain unstaged.
- Follow-up: added `DeleteCustomMapFile(map, out reason)` so the panel performs the reference scan and delete in one service call rather than scanning once for the UI message and again before deletion. The old bool-only API remains as a compatibility facade. Focused tests: **5/5 PASS**; full Tools suite after this follow-up: **1013/1013 PASS** with `ResourceWarning` treated as an error. `audit_static.py`, `generate_script_map.py`, `compileall Tools` and `git diff --check` PASS.

## Custom content file-store extraction — 2026-12-23

- Extracted managed custom map/level path validation, encrypted saves and managed deletion into `Assets/Scripts/00_Core/CustomContentStore.cs`. `GameManager` retains platform-specific custom root selection and all existing public save/delete facades; panels and serialized models keep their existing contracts.
- `CustomContentStore` requires the resolved file's immediate parent to equal the selected category directory and requires `.config`; path comparison remains Windows case-insensitive and ordinal on other platforms. Saves continue through `ProfileStorageService` encryption and its existing durable writer. Deletion preserves the established backup-first, canonical-last order and logs failures without reporting success.
- Also moved default map/level creation and unique filename selection into the store. Defaults remain a 5×9 Grass CustomYard map and a Normal/Yard level with one FrontYard slot and aligned empty custom-map filename; uniqueness checks canonical, canonical backup, legacy and legacy backup names, and the chosen suffix is reflected in `MapName`/`LvName`. Focused CustomContentStore tests: **5/5 PASS**; script-map tests: **11/11 PASS**. Full Tools suite: **1018/1018 PASS** with `ResourceWarning` treated as an error. `audit_static.py` reports 799 C# scripts, 13 scenes, 250 prefabs and zero duplicate GUIDs; `generate_script_map.py` reports 799 current scripts with zero missing metadata/catalog rows; `compileall Tools` and `git diff --check` PASS.
- Moved both custom-content loaders into `CustomContentStore` as well. Canonical → canonical backup → legacy → legacy backup enumeration order, parse/semantic validation, model normalization, `SavePath` assignment, migration writes and default-on-empty behavior are retained. The level loader returns an explicit completeness flag; unreadable, corrupt or empty candidates mark the scan incomplete so map deletion remains fail-closed. `GameManager` now supplies the selected category root and keeps its public load/create/save/delete facades.
- Moved the custom-map reference scan into `CustomContentStore.TryFindMapReference`; `GameManager` now only supplies the level directory and retains the compatibility facade. Null map-slot metadata and unresolved `CustomYard` filenames still block deletion; an incomplete level scan still returns “unable to verify”.
- Added `CustomContentStoreMigration` to `ProjectAuditRunner` for real temporary-filesystem validation of default map/level creation, unique-name serialization, legacy migration, incomplete level scan, path traversal/sibling/wrong-extension rejection and backup-first deletion when the canonical file is locked. It uses a unique system temp directory and removes it in `finally`; it never touches project custom content or user saves. This Editor validator is registered but not executed yet because Unity licensing is still unavailable.
- Hardened custom-content candidate loading and saves against symlink/reparse-point files and directory junctions: loaders validate every existing path component and reject reparse points; a rejected level candidate marks the scan incomplete, so map deletion cannot proceed on a partial scan. Writes reject reparse-point targets and any reparse-point directory ancestor. Unique-name selection now treats files or directories occupying `.config`, `.config.bak`, legacy or legacy-backup names as collisions too.
- Both map and level loading now return an integrity flag. Corrupt, invalid, unsafe or unreadable candidates mark it incomplete; a failed scan no longer silently creates a fresh default map or level over hidden/unreadable content. Existing valid backups may still recover, but the scan remains flagged incomplete until the bad candidate is resolved.
- The Editor temporary-filesystem validator creates live and dangling Windows directory junctions, confirms both loaders fail closed, checks that reference scans and direct default map/level creation do not traverse them, and confirms map/level saves reject them without writing outside. It also creates file symlinks at the `.tmp` and `.bak` write sidecars and verifies the external sentinel is unchanged; cleanup checks the junction/link command exit status and verifies the directory entry is gone. It tests corrupt-only directories with `createDefault=true`, unique-name collisions across all four suffix classes (including directories), and backup-first deletion with a locked canonical file. Junction and file-symlink cases are WindowsEditor-only.
- Added loader-order, model-normalization, incomplete-scan, reparse-point, direct-create and write-sidecar regression assertions. Focused tests: `CustomContentStore` **9/9 PASS**, map-reference guard **5/5 PASS**, statistics store **5/5 PASS**. Latest full Tools suite after all current changes: **1039/1039 PASS** with `ResourceWarning` treated as an error; `audit_static.py` and `generate_script_map.py` PASS (800 scripts, no missing meta/catalog rows, zero duplicate GUIDs); `compileall Tools` and `git diff --check` PASS.
- GitHub Unity Editor workflow license check succeeded but skipped the actual Editor audit because `UNITY_LICENSE` is unavailable. The temporary-filesystem Editor validators have not been executed in Unity. No PlayMode or Player build is claimed. User saves remain unstaged.

## Statistics migration marker v2 — 2026-12-23

- Replaced the fragile timestamp-only downgrade detector with a v2 marker containing SHA-256 hashes of the last synchronized legacy main file and canonical file. Every canonical save refreshes the canonical hash while retaining the legacy baseline when the canonical snapshot still matches; if canonical has advanced since the marker, the baseline is refreshed. Marker reads fall back to `.bak` if the primary is missing/corrupt; the exact validated backup is restored before writes so the shared writer cannot copy corrupt primary contents over the only valid marker.
- V2 downgrade recovery hashes both legacy main and `.bak` against the migrated legacy-main baseline. An unchanged stale backup cannot override a changed main even if its timestamp is newer; a changed backup is recoverable even when its timestamp ties the marker; if both changed candidates tie, main wins, while a strictly newer changed backup is preferred and the main remains a fallback. If canonical has advanced since the marker, stale legacy candidates are excluded. The previous plain-text marker remains supported with a timestamp compatibility check for both legacy candidates.
- Editor temporary-filesystem validation covers matching legacy fallback, stale legacy suppression after newer canonical saves, marker `.bak` recovery including a corrupt newer primary with a valid older backup, restoring the validated marker before replacement, preserving the migration baseline when only `.bak` exists, stale-backup-vs-changed-main recovery, changed-backup marker-timestamp tie recovery, equal-timestamp main preference, strictly newer backup preference when both candidates changed, corrupt-backup fallback to valid changed main, changed-backup recovery when main is missing, locked legacy-backup cleanup, old-marker ordering, and downgrade → save → upgrade recovery.
- GitHub Actions static audit **#387** (`51450197670`) completed **SUCCESS**; Unity Editor audit **#216** (`51450197672`) completed its license check but skipped Editor execution because `UNITY_LICENSE` is unavailable.
- Custom map/level writes now validate both `.tmp` and `.bak` sidecar paths before calling the shared writer; the Windows Editor fixture creates file symlinks at both sidecars and checks that the external sentinel remains unchanged. Residual limitation: path validation remains a check-then-write sequence; a hostile process replacing the category directory with a junction between validation and file creation is a TOCTOU race that would require platform-specific no-follow file/directory handles to eliminate completely.

## Debug CPU-loop lifecycle and unused field cleanup — 2026-12-23

- Removed `MapManager.pointList`: it was a private, non-serialized list with no reads/writes anywhere in the Assets tree. A repository-wide source search confirmed no remaining references.
- Preserved the intentional `/test b` debug CPU-load command, but made its stop flag `volatile`, prevented duplicate worker threads, marked the worker as background, and stop-requested it from `ChatInput.OnDestroy`. `/test a` still stops the loop and retains its grid-selector behavior. This prevents an unsynchronized foreground thread from burning a core indefinitely or holding process exit open if the chat component is destroyed.
- Added `Tools/test_chat_input_debug_thread.py` and registered it in the static-audit workflow. Focused tests: **4/4 PASS**; full Tools suite at that checkpoint: **1026/1026 PASS** with `ResourceWarning` treated as an error; `audit_static.py`, `generate_script_map.py`, `compileall Tools` and `git diff --check` PASS. Unity compilation/PlayMode remains blocked by the missing ULF license; no runtime result is claimed.

## Light2D animation-binding remap completion — 2026-12-23

- A deeper recursive audit found **42 additional stale Light2D script references inside AnimationClip curve bindings**, not only the six prefab `m_Script` components previously repaired. They were spread across `Boom`, `Doom_Normal`, `EnergyBall`, `Fire`, `FirePeaDead`, `FirePeaShark`, `PlanternLgiht` and `Shark`.
- Extended `Tools/apply_unity_script_remaps.py` to inventory exact per-clip counts and remap only the AnimationClip `script` pointer from the obsolete Light2D GUID/fileID to URP 14.0.12's current `Light2D` MonoScript GUID/fileID. No curve attributes, paths, values, timing, PPtr references or unrelated DebugUI script bindings are changed. Dry-run: DebugUI **195/195**, Light2D components **6/6**, DebugUI animation bindings **16/16**, Light2D animation bindings **42/42**; after apply, dry-run is idempotent with zero files to update.
- Unity import/visual verification of the eight clips remains blocked by the missing ULF license token. The remap test now passes **9/9**, and the full Tools suite passes **1039/1039** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` pass. Do not claim visual or Play Mode confirmation until Unity can import and run the project.
- GitHub Actions static full-project audit **#381** (`51446773505`) completed **SUCCESS**, including the extended script-remap dry-run, report validation and artifact upload. Unity Editor asset audit **#213** (`51446773526`) completed its license-check job but skipped the actual Editor audit because the repository secret `UNITY_LICENSE` is unavailable.

## DebugUI AnimationClip binding remap completion — 2026-12-23

- A recursive audit found **16** remaining synthetic uGUI Image script references inside AnimationClip bindings in `BigWave`, `LastWave`, `LVStartEF` and `OverPanel`. All use synthetic GUID `d3e719b59ab71ba3f6b398058c866280` with synthetic fileID `-765806418` (Image), which the checked-in GUID map resolves to the actual uGUI Image script.
- Extended the deterministic remapper to map only that exact `(GUID, fileID)` pair to `fileID: 11500000`, Image GUID `fe87c0e1cc204ed48ad3b37840f39efc`. This repairs the Image color and sprite/PPtr animation bindings while preserving every curve key, path, channel and timing value. It rejects unexpected synthetic fileIDs and leaves all unrelated `d3e7`-family component mappings and Light2D curves untouched.
- Remapper dry-run now verifies DebugUI components **195/195**, Light2D components **6/6**, DebugUI animation bindings **16/16**, and Light2D animation bindings **42/42**; after applying four animation files, the second dry-run is idempotent with **0 files** to update. Remap tests: **9/9 PASS**. Unity import/visual checks of these four clips remain blocked by missing `UNITY_LICENSE`.

## FTRuntime missing-clip controller guard — 2026-12-23

- The two missing `SwfClipAsset` references remain an external visual-recovery blocker; their atlas assets do not contain SWF sequence/frame geometry. Static source review confirmed `SwfClip` already disables its mesh renderer and reports zero frames when `_clip` is null, and `SwfClipController.Internal_Update()` does not advance without a clip. However, `SwfClipController.Play()` previously set `_isPlaying=true` for a null clip, leaving a permanently-playing controller in the manager list.
- `Play(bool rewind)` now clears `_isPlaying` and `_tickTimer` and returns before firing events when no clip is assigned. `DiggerZombie.MoveOut()` now checks that its `SwfClipController` has a valid clip before enabling the dirt MeshRenderer; the prefab's `MeshFilter.m_Mesh` is null, so it no longer enables an empty renderer when the clip is missing. The coroutine and zombie emergence continue normally; only the unavailable dirt animation is omitted. Valid SWF playback is unchanged.
- Added `Tools/test_swf_clip_null_safety.py` (6/6 PASS) and registered it in static CI. Full Tools suite: **1039/1039 PASS** with `ResourceWarning` treated as an error. This hardens the runtime against missing assets but does not recreate the two missing SWF animations.
- GitHub Actions static full-project audit **#391** (`51453886586`) completed **SUCCESS**, including the new SWF null-safety test, remap dry-run, report validation and artifact upload. Unity Editor audit **#219** (`51453886694`) completed its license gate but skipped Editor execution because the `UNITY_LICENSE` secret is unavailable.

## BigGreenStar abstract hit callback cleanup — 2026-12-23

- The only remaining `NotImplementedException` in `Assets/Scripts` was `BigGreenStar.HitEvent()`. The class uses its own `UpdateThis`/`TriggerEnter` collision and damage path and declares `canBlow == false`; its direct projectile flow does not use the inherited catapult-impact callback. Replaced the throw with an explicit no-op explaining that boundary, preventing a latent exception if the abstract callback is reached through a future shared path. No projectile damage, animation, hit effect, pool or collision behavior was changed.
- Added `Tools/test_big_green_star_contract.py` and wired it into static CI. Focused tests: **3/3 PASS**; no `NotImplementedException` remains in `Assets/Scripts`. Full Tools suite at this checkpoint: **1032/1032 PASS** with `ResourceWarning` treated as an error. Unity compile/PlayMode remains blocked by the unavailable `UNITY_LICENSE`; no runtime result is claimed.
- GitHub Actions static full-project audit **#383** (`51447763155`) completed **SUCCESS**, including the BigGreenStar contract test, remap dry-run, report validation and artifact upload. Unity Editor asset audit **#214** (`51447763231`) passed its license-check job but skipped the actual Editor audit because `UNITY_LICENSE` is unavailable.

## GameplayEffects Hammer animation safety review — 2026-12-23

- Read-only review found the `GameplayEffects/Hammer` root has an active Animator whose default `anim_open_pot` clip starts when the additive scene loads; `anim_whack_zombie` has no controller transition or script Play/CrossFade caller. The clips animate child local transforms, SpriteRenderer material properties and `SpriteRenderer.m_Enabled` (the open-pot clip disables its three renderers at the end). `UniqueMaterialController` owns the three material instances and releases them on destroy.
- Rejected offscreen culling for this root: `CullUpdateTransforms` advances the state machine but skips offscreen transform/component-property writes; because the one-shot clip changes `m_Enabled`, culled renderers could remain enabled/stale until the camera returns. Restored/preserved `AlwaysAnimate` (`m_CullingMode: 0`) so the offscreen one-shot completes and disables its renderers on schedule. The Editor validator and static regression test now explicitly preserve this behavior. No frame-time improvement is claimed for this root; it remains a runtime visual review item if its intended use changes.
- GitHub Actions static full-project audit **#394** (`51454906402`) completed **SUCCESS** with the restored `AlwaysAnimate` invariant. Unity Editor audit **#220** (`51454906414`) completed its license gate but skipped Editor execution because `UNITY_LICENSE` is unavailable.

## Current ownership corrections and remaining validation (2026-12-28)

The historical sections above describe the migration as of their stated dates. The following current-state corrections supersede older statements where they conflict:

- `SeedBank.Instance` has **zero external C# callsites**; only its compatibility declaration remains in `SeedBank.cs`. The older statement that many gameplay/multiplayer callers still depend on it is stale.
- Statistics writes are owned by `StatsRecorder`; the `StatsManager` compatibility/view facade is used only by `SetPanel` statistics-page commands. Built-in level dispatch uses `BuiltInLevelMethodCatalog` and no longer uses reflection.
- `PvPTeamRules`, `ClientMessageRouter` and `CameraScrollPolicy` are pure services with compiled Editor behavioral validators. `FadeEffPanel` no longer owns a singleton; UIManager resolves its inactive Canvas provider through `IFadeEffectPresentation`, and the view activates only for the fade duration.
- The six empty Animator motions are intentional default `New State` nodes. Two use authored transitions; four are entered by explicit script calls. `EmptyAnimatorDefaultStateMigration` verifies the exact six controllers and their entry paths.
- Latest full Tools suite: **1474/1474 PASS** with warnings treated as errors; `compileall Tools`: PASS. Latest Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0; all current validators and `[PvZ Audit] Completed`. Current static inventory: 1069 C# scripts, 7209 `.meta`, zero duplicate GUIDs, zero missing/stale catalog rows.
- Targeted isolated runtime smoke coverage: **55/55 Unity tests PASS**, including Boot/GameplayWorld scene loading and Canvas geometry, real-level placement/projectile combat, consecutive waves/big-wave, mower defeat/restart, and chat/OutChat PlayMode presentation. Still not proven: broader gameplay parity, LAN/Relay end-to-end workflows, Windows Player build, visual parity at target display resolutions, and the two original missing `FTRuntime.SwfClip` assets. Hammer is active in GameplayEffects with `AlwaysAnimate`; its three SpriteRenderer bindings and `UniqueMaterialController.OnDestroy` clone cleanup are validated, and the source material survives the isolated cleanup test. Only visual review of its startup `anim_open_pot` and currently uncalled `anim_whack_zombie` remains.
- The 29 original `level0` roots are extracted (29/29); `level0` remains empty as the compatibility/entry scene. `New` and `TallNut_1` are preserved in non-build `PrototypeStaging`, not treated as runtime roots.
- The next project phase after source-refactor closure is the requested Philips TV performance/input/UI optimization. Previously reported target: QM152E / `philips_MT5593HT_LT`, TP Vision `TPM156L`, Android 5.1 ARMv7 32-bit, MediaTek `mt5861`, Mali-450 Utgard, Linux 3.10.27; OSD modes 960x540 and 1280x720. RAM, exact GLES version/extensions, panel refresh, CPU frequency, and commercial retail model remain unverified. See `AuditReports/PhilipsQM152E-target-profile.md`; query the actual TV before selecting render scale or quality targets.

## Philips QM152E build-profile preparation (2026-12-28)

- Added `PavoPvZ.Editor.BuildCI.BuildAndroidGLES2Armv7`, a dedicated validation entry point for the reported 32-bit Philips QM152E target. It temporarily selects ARMv7-only, OpenGLES2, Gamma, ETC texture subtarget and 16-bit ETC2 fallback, emits a separate validation APK, and restores all temporary settings in `finally`. The existing ARMv7+ARM64 GLES2 method remains unchanged.
- Profile source tests: 4/4 PASS; full Python suite 1475/1475 PASS; static map audit 1069 scripts / 7209 meta with no duplicate GUIDs or missing/stale rows; Unity batch audit exit 0.
- No target APK has been produced yet. The first multi-architecture build was stopped early (329/5645 native tasks) because ARM64 is unnecessary for the reported 32-bit TV. The project `PlayerSettings` were restored to the original Git baseline.
- Live TV ADB is still unreachable at the last known address; no RAM/GLES/refresh or on-device frame-time measurements are available.
