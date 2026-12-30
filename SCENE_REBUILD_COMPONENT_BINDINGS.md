# Exact component bindings for scene reconstruction

Date: 2026-12-17
Source: refreshed Unity `GlobalObjectId` graph (`AuditReports/42-scene-reference-graph.csv`)
Scene: `Assets/Scenes/level0.unity`

This is the current binding snapshot after the eight-scene split. It resolves the remaining serialized fields on the `Managers` root and Canvas-owned presentation adapters to exact component fileIDs and assets. The persistent `GameManager` root is in Boot and has no incoming serialized bindings. It does not authorize moving `Managers` or `Canvas` as a block.

## `Managers` root: exact component ownership

Root GameObject local fileID: `597`. The serialized component order is part of the existing initialization contract and must not be changed casually.

| Order | Component | Component local fileID | Script | Serialized binding rows |
|---:|---|---:|---|---:|
| 1 | `PlayerManager` | 5451 | `Assets/Scripts/03_Multiplayer/PlayerManager.cs` | 0 |
| 2 | `PlantManager` | 5452 | `Assets/Scripts/00_Core/PlantManager.cs` | 0 |
| 3 | `ZombieManager` | 5453 | `Assets/Scripts/00_Core/ZombieManager.cs` | 0 |
| 4 | `LV` | 5455 | `Assets/Scripts/01_Gameplay/World/LV.cs` | 0 |
| 5 | `LV2` | 5459 | `Assets/Scripts/01_Gameplay/World/LV2.cs` | 0 |
| 6 | `LVManager` | 5454 | `Assets/Scripts/01_Gameplay/World/LVManager.cs` | 0 |
| 7 | `SkyManager` | 5456 | `Assets/Scripts/01_Gameplay/World/SkyManager.cs` | 11 |
| 8 | `NormalSprite` | 5457 | `Assets/Scripts/00_Core/NormalSprite.cs` | 1 |
| 9 | `LvItemManager` | 5458 | `Assets/Scripts/01_Gameplay/World/LvItemManager.cs` | 0 |
| 10 | `GlobalEffectStateService` | 5460 | `Assets/Scripts/00_Core/GlobalEffectStateService.cs` | 2 |

The table follows the exact component fileIDs and the order from Unity's current scene index; the human-readable component order labels above are one-based for readability. The CSV preserves the actual zero-based `component_order` in the exact graph's corresponding component index.

### Serialized field breakdown

- `LVManager` (component `5454`) no longer serializes any direct HUD object reference. Its former `battlePlayerList` dependency crosses `IBattlePlayerRosterPresentation`; `BattlePlayerListPresentationAdapter` component `196579828` on the always-active `Canvas` root GO `914` owns the exact reference to `Canvas/Battle/PlayerList`, GameObject `1069` / component fileID `5914`. UIManager component `5764` resolves and caches that provider during Awake; LVManager and both Shovel animation callsites dispatch through the cached interface. `UIManager` no longer serializes its duplicate `BattlePlayerList: {fileID: 5914}` binding; the adapter's `battlePlayerList: {fileID: 5914}` binding is retained. PlayerList GO `1069` remains inactive at startup while the Canvas adapter remains enabled/active. The unused `FlagMeterui` field was removed after a repository-wide code search found no reads; active FlagMeter calls still use `FlagMeter.Instance`. The existing LVManager `LoadAllSeedBank` port and behavior are unchanged.
- `SkyManager` (component `5456`): 11 exact bindings. The `statsManager` reference to `Canvas/MoreOption/StatisticsPage` (component `5721`) was removed; game-time recording now uses the static `StatsRecorder` service and no longer depends on the inactive statistics view. The concrete `timetable` field was replaced by `weatherPresentationComponent` → `Canvas`/`WeatherPresentationAdapter`, fileID `196579829`, implementing `IWeatherPresentation`. Its former `gobalEffManager` and `pvpSelector` bindings were consolidated into one `gameplayPortsComponent` → `Canvas`/`SkyManagerGameplayPortsAdapter`, fileID `196579830`, implementing `IGlobalEffectPresentation` and `IPvpTeamResolver`. The adapter owns the exact same-root targets `GobalEffManager` fileID `5086` and `PvPSelector` fileID `6292`; SkyManager no longer references either concrete type.
- `SkyManager` resolves `LV` and `LVManager` through `LV.Instance` and `LVManager.Instance`; these are runtime properties, not serialized bindings. Its `lvItemManager` is also singleton-backed. Its five camera/weather presentation fields are `NormalLightning` (GameObject fileID `308`), `ScrollFog` (SpriteRenderer `2807`), `RainParticle` (`2384`), `SnowParticle` (`2386`) and `HailParticle` (`2385`), all under `Main Camera`.
- `SkyManager` resolves `AudioManager.Instance` from CoreServices, `MapManager.Instance` from WorldRuntime and `OnlineNetworkServer.Instance` from Multiplayer through runtime properties. `SpectatorList.Instance` and the global-light/lightning registries provide their respective owners. None of those services remains a serialized component reference on SkyManager; `GobalLight`, `Lightning`, AudioManager, MapManager and the network roots now belong to their dedicated scenes.
- `SkyManager` still serializes the five environment presentation references listed above. They are candidates for a later world-presentation adapter; the current split has moved global lighting and the runtime services while preserving these camera-child bindings.
- `NormalSprite` (component `5457`) now has one serialized binding to `Assets/Data/NormalSpriteCatalog.asset`. Its former 75 direct asset bindings (74 sprites and the `SpriteDis` prefab) were migrated into that `ScriptableObject`; the exact before/after GUID/local-fileID map is `AuditReports/UnityEditor/NormalSpriteCatalog-migration-map.csv`. The original list order and repeated sprite entries are retained. `NormalSprite` is now a compatibility singleton/facade with read-only properties; the component script GUID and local fileID `5457` remain unchanged.
- `PlayerManager`, `PlantManager`, `ZombieManager`, `LV`, `LV2` and `LvItemManager` have no direct serialized object/asset fields on this scene instance in the exact graph. This does **not** mean they are independent: their code-level dependency index contains extensive type, singleton, component-lookup and static-call relationships.

The exact row-level mapping is `AuditReports/50-manager-component-binding-inventory.csv`. It stores both the full `GlobalObjectId` and local fileID for source and target components, property paths, target scene/path, asset GUID/local fileID and a suggested migration boundary.

## Canvas focus overlay: BackPanel ownership

- `UIManager` component `5764` no longer serializes `UIBackground` or `UIBackgroundImage`. Its only overlay binding is `focusOverlayComponent` → `Canvas/UIFocusOverlayAdapter`, component `196579831`, implementing `IUIFocusOverlay`.
- `UIFocusOverlayAdapter.overlayRoot` owns the original BackPanel GameObject `1243`. Its composition is unchanged: RectTransform `4676`, CanvasRenderer `3666`, Image `4677`; parent remains Canvas transform `4458`, and BackPanel remains inactive and first in sibling order.
- `UIManager.OpenAndFocusUI(bool)` and `UIManager.CloseUI()` remain public compatibility methods and delegate to the port. `Adventure` remains the only caller of those methods. The Image field formerly named `UIBackgroundImage` was null; adapter `overlayImage` remains null, so no alpha behavior was introduced. BackPanel Image retains BlockSprite GUID `46eff2bfa5ff457479bd977946ae1287`, alpha `0.4509804`, and raycast target enabled.
- BackPanel has no Animator or persistent UnityEvent listeners. The migration preserves UIManager `5764`, BackPanel `1243`, RectTransform `4676`, CanvasRenderer `3666` and Image `4677` GlobalObjectIds through scene save/reopen. Evidence: `AuditReports/UnityEditor/UIFocusOverlay-migration-map.csv`, `UIFocusOverlay-migration-summary.md` and `AuditReports/56-ui-focus-overlay-port-bindings.csv`.
- This is an ownership boundary extraction, not a relocation of BackPanel outside Canvas. Its transform, parent, sibling order, sprite, color, active state and raycast behavior remain unchanged. Runtime overlay appearance and Adventure transition timing still require Play Mode verification.

## Code-level dependency edges of the ten scripts

`AuditReports/52-manager-script-dependency-edges.csv` contains 535 static dependency records across the ten scripts on `Managers`. Counts are:

| Script | Static dependency records | Main concern |
|---|---:|---|
| `PlayerManager` | 13 | Economy/player state, LV, store and online seed-bank types |
| `PlantManager` | 78 | Plant catalogue/registry and many concrete plant types |
| `ZombieManager` | 98 | Zombie catalogue/registry, audio and GameManager singleton use |
| `LVManager` | 117 | Level lifecycle, application, audio, camera, pooling and network session; roster UI access now goes through the presentation contract |
| `LV` | 139 | Large level catalogue/runtime controller; do not move wholesale or convert wholesale to ScriptableObject |
| `SkyManager` | 30 | Weather state, effects and presentation hooks |
| `NormalSprite` | 1 | Type reference to `NormalSpriteCatalog`; its 75 content references now live on the catalog asset |
| `LvItemManager` | 35 | Vase/brain item lifecycle, GameManager, ZombieManager and pooling |
| `LV2` | 19 | Sublevel/mode-specific plant and zombie type dependencies |
| `GlobalEffectStateService` | 5 | Shared weather-derived gameplay state and rules |

These are static index records, not runtime call counts. `type-reference` rows are not proof of a method invocation; use the relationship, symbol and source-line columns for navigation. Dynamic reflection, serialized fields, `Resources`, `SendMessage` and runtime factories may add dependencies not represented by direct source edges.

## Persistent `GameManager` root

Root scene: `Assets/Scenes/Boot.unity`. Root GameObject local fileID: `1776070180`; `GameManager` component fileID `1776070181`. `GameManager.Awake` calls `DontDestroyOnLoad`, so this root initializes before and outlives the Single transition to `level0`. The former `ChooseSave` component `1776070183` has been moved to the always-active `Canvas` root (GameObject `914`) while preserving its component fileID and all serialized targets.

The current exact persistent GameManager binding inventory is empty: `AuditReports/51-persistent-game-manager-binding-inventory.csv` contains only its header. The five profile-presentation bindings are now owned by Canvas and listed in `AuditReports/56-choose-save-presentation-bindings.csv`:

1. `ChooseSave.SaveOption` → prefab `Assets/GameObject/SaveOption.prefab`, GUID `b4fb95f620e442b43bb75532b577e204`, local fileID `1709254077376921`.
2. `ChooseSave.Content` → `Canvas/ChooseSaveUI/ChooseSave/Scroll View/Viewport/Content` GameObject fileID `1075`.
3. `ChooseSave.AddUser` → `Canvas/AddUser`, `AddUser` component fileID `5290`.
4. `ChooseSave.EditUser` → `Canvas/EditUser`, `EditUser` component fileID `5904`.
5. `ChooseSave.ShowCanvas` → `Canvas/ChooseSaveUI` GameObject fileID `383`.

`ChooseSave` implements `IProfileSelectionPresentation` and registers through `ProfileSelectionPresentationRegistry`; both Awake orders are handled, and `OnDestroy` unregisters/unbinds by identity. `GameManager` only calls `ShowFirstAddUser()` through the interface and no longer references `ChooseSave`. `AddUser`/`EditUser` reopen the `ShowCanvas` panel instead of activating the entire `ChooseSave` component GameObject. The Editor migration verifies the Canvas owner, five serialized targets, original component GlobalObjectId and four persistent UnityEvent listener methods. Runtime profile creation/switching and scene-transition behavior still require Play Mode validation.

## Extraction order and gates

1. **Applied:** split `NormalSprite` content into `NormalSpriteCatalog` (assets only, preserve all GUID/local fileIDs and array order); keep the `Managers` root in place.
2. **Applied:** remove LVManager's direct `BattlePlayerList` reference and route roster loading through `IBattlePlayerRosterPresentation`; remove unused `FlagMeterui`. The adapter is on the always-active Canvas root and owns the old component binding. Continue extracting the remaining Battle UI/FlagMeter interactions behind narrow contracts before moving `GameplayHUD`.
3. **Applied:** extract statistics mutation/capacity initialization into `StatsRecorder`; gameplay code no longer needs `StatsManager.Instance` to record stats, and `SkyManager` no longer serializes the inactive StatisticsPage component. `StatsManager` remains the statistics view and a compatibility facade. `SkyManager` now consumes narrow ports for weather state/presentation and global effects/PvP; audio, map and network services resolve through CoreServices, WorldRuntime and Multiplayer singletons, while spectator and lighting owners resolve through their registries. The remaining serialized level, manager and camera-weather references are the next world-lifecycle boundaries.
4. **Applied:** persistent `GameManager` no longer owns the `ChooseSave` view component or any of its five UI references. `IProfileSelectionPresentation` plus `ProfileSelectionPresentationRegistry` connects startup to the Canvas-owned presenter; `ChooseSave` retains its legacy UI API/static facade for existing buttons and scripts. The same component fileID and all profile/UI serialization contracts are preserved.
5. **Applied:** `GameManager` no longer depends on concrete `SelectMap`/`MapStoneBase` types. `IMapSeriesSelectionContext` exposes only series count, one-based selection and the three level-category counts; `SelectMap` registers the existing scene component through `MapSeriesSelectionRegistry`. `Booty` and `LVManager` use the GameManager facade for selected-series counts. The original SelectMap component `4890`, GameObject `21` and two `Stones` references `5289`/`5821` are unchanged.
6. Only then split the remaining `Managers` components by lifetime: entity registries, level definition/runtime, wave director and item lifecycle. Preserve component fileIDs in the source scene until every consumer has a replacement binding.

For every batch, re-run the exact scene graph, regenerate reports 45–47 and 50–52, preserve GUID/fileID maps, validate all UnityEvents/AnimationEvents and run EditMode plus PlayMode. The current audit does not yet prove runtime behavior after any of these future extractions.

## Applied batch — NormalSprite catalog extraction

- Catalog: `Assets/Data/NormalSpriteCatalog.asset`, GUID `c931f6cb3e6eae740aa6d21bdaca7f24`, local fileID `11400000`.
- 38 serialized data fields and 75 asset references were copied and verified after disk reload: 74 `Sprite` references and one `GameObject` prefab reference; zero target GUID/local-fileID changes.
- `NormalSprite` component GlobalObjectId remains `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5457-0`; only its `catalog` field remains serialized on the component. Existing consumers continue using the same property names through read-only getters.
- At the catalog-only stage, `Managers` had 23 direct serialized bindings. The roster-port and StatsRecorder batches reduced that to 20 (LVManager 0, SkyManager 19, NormalSprite catalog 1). A subsequent intermediate snapshot recorded 14 direct Managers bindings (GlobalEffectStateService 2, SkyManager 11, NormalSprite catalog 1); later SkyManager LV singleton and service extractions are documented in the newer addenda below. The persistent GameManager inventory is empty; ChooseSave's five view bindings are Canvas-owned.
- Unity Editor batch migration and post-save/disk-reload verification: PASS. Python migration checks: 4 tests. This does not replace Play Mode validation of the consumers.

## Applied batch — battle roster presentation port

- Added `IBattlePlayerRosterPresentation` and `BattlePlayerListPresentationAdapter`; UIManager caches the Canvas provider and owns its scene lifetime.
- `LVManager` no longer stores a direct reference to `BattlePlayerList`; UIManager resolves and caches the adapter on the active `Canvas` root. The adapter remains active while `Canvas/Battle` and `PlayerList` are inactive and preserves the old behavior of activating `PlayerList` before calling `LoadAllSeedBank`.
- The old `FlagMeterui` field was not read by code and was removed. Other active `FlagMeter.Instance` calls are untouched.
- Editor migration preserved LVManager fileID `5454`, BattlePlayerList fileID `5914` and Canvas root fileID `914`; new adapter component fileID `196579828`. It saved/reopened `level0` and verified that only the adapter owns the `BattlePlayerList` serialized binding.
- At this battle-roster batch, the exact `Managers` inventory was 21 bindings (SkyManager 18, NormalSprite catalog 1, GlobalEffectStateService 2, LVManager 0); later extractions are recorded in the newer addenda below. The persistent `GameManager` had 0 bindings and its 5 ChooseSave presentation bindings lived on Canvas. The battle roster adapter binding is separately recorded in report 53.
- Exact adapter binding: `AuditReports/53-battle-player-roster-presentation-binding.csv` records `Canvas` component `196579828` → `Canvas/Battle/PlayerList` / `BattlePlayerList` component `5914`.
- Unity project audit with integrated exact scene graph: exit code 0; 8 scenes, 1,633 GameObjects, 4,982 component records, 166 persistent UnityEvents. Python checks for the new port are in `Tools/test_battle_roster_presentation_port.py`.
- Runtime Play Mode and PvP host/client behavior remain unverified; the Editor migration verifies wiring and identity, not actual multiplayer presentation.

## Applied batch — StatsRecorder service extraction

- Added `Assets/Scripts/00_Core/StatsRecorder.cs` as a UI-independent service over `GameManager.Instance.StatsAcvSave`. It owns capacity initialization, saturating addition and clear operations; achievement thresholds remain unchanged.
- `StatsManager` stays in `Canvas/MoreOption/StatisticsPage` as the view and a compatibility facade. Its public `AddStatsNum`/`ClearStatsNum` methods delegate to `StatsRecorder`.
- All 22 gameplay stat-write callsites now call `StatsRecorder`; no `StatsManager.Instance.AddStatsNum` or `GameManager.Instance.StatsManager` source references remain. `GameManager` initializes statistics capacity without requiring the view to have awakened.
- `SkyManager.statsManager` and `GameManager.StatsManager` serialized bindings were removed. Their component fileIDs remain `5456` and `1776070181`; `StatsManager` view component remains `5721`. The later ChooseSave move removes all serialized bindings from the persistent GameManager root; its five view bindings are now Canvas-owned.
- Editor migration `Pavo.EditorAudit.StatsRecorderMigration.RunBatch` verifies both removed fields, saves/reopens the scene, preserves all three component GlobalObjectIds and executes service behavior checks against a temporary in-memory save: list capacity, addition, positive/negative saturation, clear and null-GameManager guards. The original save object and static singleton are restored before exit.
- Evidence: `AuditReports/UnityEditor/StatsRecorder-migration-map.csv` and `StatsRecorder-migration-summary.md`; Python contract tests: `Tools/test_stats_recorder_service.py` and `Tools/test_centralize_stats_recording.py`.
- Local validation: Unity migration PASS, ProjectAuditRunner PASS, Python suite 147/147 PASS, `git diff --check` PASS. Play Mode profile-switch persistence and actual achievement unlocks remain pending.

## Applied batch — weather presentation/state ports

- Added `IWeatherStateProvider`, `WeatherStateRegistry`, `IWeatherPresentation` and `WeatherPresentationAdapter`.
- `SkyManager` implements the read-only weather-state contract and registers/unregisters with the registry through its enabled lifecycle. `Timetable` reads the provider instead of serializing or calling the concrete `SkyManager` component.
- `SkyManager` now holds a serialized `MonoBehaviour` port cast to `IWeatherPresentation`; `WeatherPresentationAdapter` on the always-active `Canvas` root owns the existing inactive `Canvas/Battle/Timetable` component and delegates time/weather/report updates. `LV.cs` no longer reaches through `SkyManager.Instance.timetable`.
- The concrete serialized cycle `SkyManager.timetable` ↔ `Timetable.skyManager` was removed. SkyManager fileID `5456`, Timetable `6193`, Canvas root `914`, battle adapter `196579828` and StatsRecorder-related component IDs remain unchanged; the new weather adapter is `196579829`.
- Exact port bindings are in `AuditReports/54-weather-presentation-port-bindings.csv`; Editor migration evidence is in `AuditReports/UnityEditor/WeatherPresentationPort-migration-map.csv` and `WeatherPresentationPort-migration-summary.md`.
- At this weather-port stage the root graph had 21 cross-root pairs/70 edges. The current report 52 covers ten Managers scripts and 535 static code-dependency records. Unity migration and ProjectAuditRunner passed; Play Mode weather icon/indicator behavior, inactive panel activation and scene-transition behavior remain unverified.
- Validation: weather migration Editor batch PASS, ProjectAuditRunner PASS, Python suite 154/154 PASS and `git diff --check` PASS. Runtime visual and multiplayer weather synchronization remain pending.

## Applied batch — Canvas-owned SkyManager gameplay ports and effect-state query

- Added `SkyManagerGameplayPortsAdapter` to the always-active `Canvas` root. It implements `IGlobalEffectPresentation` and `IPvpTeamResolver`, owns the concrete `GobalEffManager`/`PvPSelector` fields, delegates weather-effect refresh and both team-query overloads, and exposes `IsReady` so `SkyManager` preserves the old fail-closed guard if the selector is absent.
- `SkyManager` now has one `gameplayPortsComponent` reference instead of separate concrete-effect and PvP references. `SkyManager` still owns the weather presentation adapter separately. Component IDs: SkyManager `5456`, Canvas root `914`, GobalEffManager `5086`, PvPSelector `6292`, weather adapter `196579829`, new combined adapter `196579830`.
- The Editor migration `Pavo.EditorAudit.SkyManagerGameplayPortsMigration.RunBatch` verifies adapter ownership, scene save/reopen and all four GlobalObjectIds. Exact migration map: `AuditReports/UnityEditor/SkyManagerGameplayPorts-migration-map.csv`; exact graph rows: `AuditReports/55-sky-manager-gameplay-port-bindings.csv`.
- Added `IGlobalEffectState` and null-safe `GlobalEffectStateRegistry`. Six plant/zombie effect queries now use the registry rather than `GobalEffManager.Instance`; the provider registers on enable and unregisters on disable/destroy. `GobalEffManager` still owns `CurrEffects`, so this is query decoupling, not a completed extraction of effect-state ownership. One prior `PlantBase.ResetSpeedRate` query whose boolean result was discarded was removed as dead code.
- Current `Managers` bindings: 19 total (SkyManager 18, NormalSprite catalog 1); GameManager 5. Root graph: 21 pairs/69 edges. Unity Editor migration and ProjectAuditRunner pass; Python suite 168/168 PASS and `git diff --check` PASS. Play Mode for effect timing, PvP team behavior, Canvas enable/disable and scene transitions remains pending.

## Superseded intermediate implementation

The direct-field approach in the previous intermediate batch was consolidated into the Canvas-owned adapter and read-only state registry documented in the applied batch above. Use that batch and report 55 as the authoritative design.

## Applied batch — SkyManager level-owner singleton properties (2026-12-18)

- `SkyManager.lv` and `SkyManager.lvManager` are now exact runtime properties backed by `LV.Instance` and `LVManager.Instance`; neither name remains a serialized field. Their former same-root YAML bindings were removed from `GameplayWorld.unity` without changing component identities or callsite null guards.
- `ManagersGameplayWorldMigration` requires exact property types, rejects both field names, and verifies identity-safe `OnDestroy` cleanup for `LV` and `LVManager`. The Python report generator filters obsolete serialized graph rows for these two properties; reports 42/45 had the two stale rows removed, and report 50 now contains only its header because Managers has no direct serialized binding rows in this inventory.
- Focused Python tests and full-suite results are recorded in `CONTINUATION_STATUS.md`. Unity Editor validation was intentionally not run in this batch.

## Applied batch — multiplayer connection/session/presentation boundaries (14-12-2026)

- `Canvas` root GameObject `914` remains the composition root. `MultiplayerUI` component `196579827` remains in place as the compatibility facade for its eight persistent Button UnityEvents; the new scene-owned adapters/services are components on the same Canvas, not new visual GameObjects:
  - `MultiplayerCodePresentationAdapter` `196579832` owns the existing `CodeUI` component `205016629`; UIManager caches this active Canvas provider during Awake, while MultiplayerUI consumes the interface through UIManager.
  - `MultiplayerSessionService` `196579833` owns local/Relay host, join, leave, cancellation and IP validation against the existing `OnlineNetworkServer`/`OnlineNetworkClient` services.
  - `MultiplayerConnectionFormsAdapter` `196579834` owns the four connection form roots and their nine distinct TMP_InputFields.
  - `MultiplayerConnectionFeedbackAdapter` `196579835` owns the existing `UIManager.LogPanel` feedback route.
- The form roots and original fileIDs remain unchanged: Local Host `HostGameC` `160702175`; Local Join `JoinGameLoc` `1451`; Relay Host `HostGameOnline` `1910760105`; Relay Join `JoinGameOnline` `1450873265`. Their nine input components remain in their original subtrees: `2118488488`, `1339219824`, `1570423566`, `1994178970`, `1855897975`, `112486459`, `1100387161`, `1303685558`, `705957819`. The adapter owns the original port default `7777`; Relay max connections moved to the serialized `MultiplayerSessionService` field with effective default `3` (Unity omits a redundant YAML override while the value equals the field initializer).
- `MultiplayerUI` consumes `IMultiplayerConnectionForms`, `IMultiplayerSessionService`, `IMultiplayerConnectionFeedback` and `IMultiplayerCodePresentation`; it no longer references `GameManager`, concrete network components, `NetworkManager`, TMP or `UnityWebRequest`. `OnlineNetworkClient` no longer references `MultiplayerUI`/`UIManager`; `MultiplayerSessionService` forwards its connection/message/confirm events and owns service access.
- The four legacy status TMP fields remain null because the actual form hierarchy has no dedicated status/error/message text. `AuditReports/UnityEditor/MultiplayerConnectionStatus-TMP-inventory.csv` inventories the 39 TMP_Text objects in the four roots and identifies input-field owners. Errors fall back through the feedback adapter to the existing `UIManager` `5764` → `LogPanel` `6016` → Text `2092101504` and Confirm Button `1554633400`; the persistent listener remains `LogPanel.Confirm`. No status visuals or layout were invented. Progress/success text is not surfaced until a designed inline status view exists.
- The eight persistent UnityEvents retain exact source Button IDs, form ownership, listener index, target and method: Local Join `388361120` → `JoinGame`, `1029397678` → `CloseJoinCanvas`; Relay Join `1977520011` → `JoinRelayGame`, `1286702588` → `CloseRelayJoinCanvas`; Local Host `431953534` → `CreateGame`, `1874130445` → `CloseHostCanvas`; Relay Host `1257705016` → `CreateRelayGame`, `1247638896` → `CloseRelayHostCanvas`. The editor migration also compares serialized form and CodeButton GameObjects/components, activeSelf, RectTransforms, Button/Image/TMP properties, sprite references and nested persistent UnityEvent data before/after save/reopen.
- Prefab review found no prefab containing any of the four connection roots and no prefab references to these scene-only adapter scripts. No prefab was modified or created; moving the form roots into prefabs would add no reuse supported by the current asset graph.
- Lifecycle contracts: Relay host/client awaits are generation-guarded; navigation invalidates pending operations; `OnlineNetworkClient` cancellation stops allocation/handshake coroutines and unregisters callbacks; service event subscriptions are idempotent and removed on disable/destroy; destroying a connected client-only component closes that client without shutting down a host/server role. Disabling the session service aborts pending public-IP HTTP, Relay host allocation and client-only joins; post-await guards close a host or cancel a client if the service became inactive before completion, without shutting down established sessions. Public-IP requests use generation invalidation and `UnityWebRequest.Abort`; the UI no longer owns HTTP access. A failed code presentation closes the newly created host rather than leaving an inaccessible session.
- The three session events (`ConnectionEstablished`, `ConnectionMessageRequested`, `ConnectionConfirmRequested`) are forwarded with their original payloads. Preview Scene tests exercise the actual success, server-rejection and timeout producers, client replacement, duplicate subscription prevention, disabled-service rejection, destroyed-client cleanup, and disable/re-enable subscription lifecycle.
- Evidence: `AuditReports/58-multiplayer-connection-forms-bindings.csv`, `59-multiplayer-connection-service-bindings.csv`, `AuditReports/UnityEditor/MultiplayerConnectionArchitecture-migration-map.csv`, `MultiplayerConnectionArchitecture-migration-summary.md` and `MultiplayerConnectionStatus-TMP-inventory.csv`.
- `MultiplayerConnectionArchitectureMigration.RunBatch` passed with scene save/reopen, exact GlobalObjectId/serialized-state/UnityEvent validation and Preview Scene integration tests for forms, duplicate clicks, async navigation cancellation, service errors, presentation failure, actual network event producers, LogPanel confirmation, disable/destroy and listener re-subscription. A second migration run preserved the exact scene SHA-256; the level0 diff is 96 lines (75 insertions/21 deletions), with no hierarchy/RectTransform/layout rewrite.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit code 0; 250 prefabs and 3 scenes inspected; 0 missing scripts; 186 persistent UnityEvents with 0 unmatched target methods; 427 AnimationEvents with 0 unmatched method candidates. The two remaining serialized references are unrelated FTRuntime SWF `_clip` references in `Zombie_digger` and `level0/New/Zombie_boss.fla._Stage_`; neither is in the multiplayer hierarchy.
- Python suite: **205/205 PASS**; static generators and `py_compile` pass; `git diff --check` passes. No standalone Player build or Play Mode/real Relay connection was executed. LAN/Relay behavior with actual remote peers remains the functional validation gate.

## Applied migration batch 10: Canvas-owned ChooseSave presentation

- The `ChooseSave` component was moved off the persistent `GameManager` GameObject and onto the existing always-active `Canvas` root. No UI object or prefab was created, and the component local fileID `1776070183` and script GUID were preserved. The persistent root `GameManager` (`1776070180`) now owns only its Transform and `GameManager` component (`1776070181`); `Canvas` (`914`) owns the existing `ChooseSave` controller.
- The five serialized view bindings were preserved exactly: `SaveOption` prefab GUID/local fileID `b4fb95f620e442b43bb75532b577e204`/`1709254077376921`, `Content` `1075`, `AddUser` `5290`, `EditUser` `5904` and `ShowCanvas` `383`. The four persistent Button UnityEvents still target component `1776070183` and retain `ShowAddUser`, `ShowEditUser`, `Confirm` and `Cancel`.
- `GameManager` no longer references the concrete `ChooseSave` class or any UI view. Startup consumes `IProfileSelectionPresentation`; `ProfileSelectionPresentationRegistry` plus symmetric Awake binding handles either component initialization order, and `ChooseSave.OnDestroy` unregisters the exact presenter. `ChooseSave` keeps its legacy static/API surface for existing `AddUser`, `EditUser`, `ChangeUser` and `SaveOption` callers.
- `ChooseSave.ShowPanel()` now activates the referenced `ChooseSaveUI` panel. `AddUser` and `EditUser` use this method rather than activating the controller's GameObject; startup calls `ShowFirstAddUser()` through the presentation contract, ensuring the panel and first-profile form are both made visible.
- `GameManagerChooseSavePresentationMigration.ValidateCurrentProject` checks owner roots, exact GlobalObjectIds, all five serialized targets, the SaveOption prefab and all four persistent UnityEvent targets. It is part of `ProjectAuditRunner.RunBatch`. Exact current bindings: `AuditReports/56-choose-save-presentation-bindings.csv`; the persistent GameManager binding report 51 is now empty.
- Exact graph after migration: 52 root groups, 20 cross-root pairs/60 edges and 38 Canvas subtree groups. The root graph loses the former GameManager-to-Canvas view edges; ChooseSave's five view bindings now remain inside Canvas ownership.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: Tundra build success (5.15 s), exit code 0, migration validation passed. Python suite: **459/459 PASS**; `compileall Tools` and `git diff --check` pass. No Play Mode visual/profile-creation test or standalone Player build was run; first-run profile creation, edit/delete, scene reload and canvas activation still require runtime verification.

## Applied migration batch 11: GameManager map-series selection context

- `GameManager` no longer reads `SelectMap.Instance.SelectedStone` or references `MapStoneBase`. `IMapSeriesSelectionContext` exposes only series count, one-based selection and the three selected-series level counts. `MapSeriesSelectionRegistry` provides a scene-lifetime endpoint with identity-safe unregister and SubsystemRegistration reset.
- `SelectMap` remains the owner of the original scene data and implements the contract. Its component GlobalObjectId/fileID remains `4890`, GameObject `21`, and the two `Stones` entries remain `5289` and `5821`; no scene hierarchy or serialized list change was needed.
- `GameManager.FirstLoadLvSeries` and `LoadLvInfo` use the registry. `Booty` and `LVManager` now obtain the selected adventure count through `GameManager.TryGetSelectedSeriesCounts`; there are no remaining `GameManager.Instance.SelectedStone` call sites.
- `GameManagerMapSeriesSelectionMigration` verifies exact component/GameObject/stone IDs and exercises registry replacement, stale-owner unregister, range checking and all three count outputs with fake contexts. `LevelProgressStoreMigration` now verifies the new context boundary while retaining its temporary-filesystem progress recovery tests.
- Evidence: `Tools/test_map_series_selection_context.py`, `Tools/test_game_manager_map_series_selection_port.py`, `Tools/test_level_progress_store.py`; at that stage `AuditReports/52-manager-script-dependency-edges.csv` dropped from 535 to 534 code edges after removing the concrete `MapStoneBase` dependency. The current 535-row report includes the later GlobalEffectStateService edge set.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: Tundra build success (1.95 s); ChooseSave ownership, map-series selection and LevelProgressStore integration validations PASS. Python suite: **475/475 PASS**; `compileall Tools` and `git diff --check` pass. Runtime selection of both map stones and profile/level progression still needs Play Mode verification.

## Applied migration batch 12: SeedBank card-placement cancellation registry

- Added `SeedBankCardPlacementCancellationRegistry` over the existing `ISeedBankCardPlacementCancellationContext`. `SeedBank` registers/unregisters by identity and clears its static singleton only when it is the current owner.
- `Shovel` and `ReConnect` no longer access `SeedBank.Instance`; they resolve the narrow cancellation context from the registry. SeedBank still binds consumers that have already awakened, covering the inverse Awake order; a later activation of the inactive HostPassword ReConnect reads the registry.
- No serialized fields, scene objects, UI layout or public cancellation method signatures changed. Preserved SeedBank `5673`/GO `821`, Shovel `4912`/GO `44`, active ReConnect `6263`/GO `1438`, and inactive HostPassword ReConnect `5271`/GO `429`.
- `SeedBankCardPlacementCancellationMigration` is part of `ProjectAuditRunner.RunBatch` and validates all four component/GameObject identities plus registry replacement, identity-safe unregister and `cancelSelection=true` forwarding. Glove's richer `IGloveSeedBankContext` remains separate.
- Unity 2022.3.62f3: Tundra build success (3.94 s), cancellation registry migration PASS, ProjectAuditRunner completed. Python suite: **479/479 PASS**; static audit: 593 scripts, 6.720 `.meta`, zero GUID duplicates/missing meta GUIDs and zero SCRIPT_MAP missing/stale rows. Play Mode cancellation/reconnect flows remain pending.

## Applied migration batch 13: Sun resource anchors

- Added `SeedBankResourceAnchorRegistry` for the existing `ISeedBankResourceAnchorContext`. `SeedBank` registers/unregisters the provider by identity; `Sun` resolves the context from the registry in `Awake` and again immediately before selecting the Sun/Moon collection destination.
- Removed the remaining `SeedBank.Instance` access from `Sun`. If a cached Unity provider has been destroyed, Sun clears it and re-resolves; if an anchor is unavailable, it retains its previous target position.
- No serialized scene/prefab field or component identity changed. The existing `SeedBank.SunPos` and `MoonPos` remain the anchor source.
- The Editor registry validation now checks both Transform anchors, replacement of the current provider, stale-owner unregister and cleanup of temporary objects. Unity 2022.3.62f3 Tundra build success (4.11 s), resource anchor registry PASS; Python suite at that point 484/484 PASS.

## Applied migration batch 14: Glove-specific SeedBank context

- Added `GloveSeedBankContextRegistry` for the richer `IGloveSeedBankContext` (placement cancellation plus plant/zombie destination checks). `SeedBank` registers/unregisters by identity; `Glove.Awake` resolves from the registry rather than `SeedBank.Instance`.
- `SeedBank` retains the reverse bind/unbind to `Glove.Instance`, so both Awake orders work. `GloveSeedBankContextMigration` exercises both orders, verifies registration and teardown, and preserves the existing `CheckPlant`, `CheckZombie` and cancellation behavior.
- The three contracts remain separate: cancellation-only for Shovel/ReConnect, resource anchors for Sun/Moon, and plant/zombie validation for Glove. No scene serialization changed.
- Latest audit: Unity 2022.3.62f3 Tundra build success (5.51 s), Glove/anchor/cancellation/map-series/ChooseSave/LevelProgressStore validations PASS; Python suite **481/481 PASS**; 595 scripts and 6.722 `.meta`, no duplicate/missing GUIDs or missing/stale SCRIPT_MAP rows. Play Mode use of glove and collection targets remains pending.

## Applied migration batch 15: PlantManager composite SeedBank context

- Added `IPlantManagerSeedBankContext`, composing only the existing plant-transformation and cooldown contracts, plus `PlantManagerSeedBankContextRegistry`. `SeedBank` registers/unregisters by identity and implements the composite without changing either public service contract.
- `PlantManager` resolves the provider from the registry and binds both existing runtime-only context fields. It no longer references `SeedBank.Instance`; SeedBank retains reverse binding for the other Awake order.
- `PlantManagerSeedBankContextMigration` validates both Awake orders, both context fields, registry ownership and cleanup. Mint/Imitater and the initial plant placement continue to use the same specialized methods.
- No serialized fields, scene objects or prefab bindings changed. Latest Unity 2022.3.62f3 audit: Tundra build success (6.81 s), PlantManager migration PASS; Python **481/481 PASS**; static inventory 597 scripts/6.724 `.meta`, zero GUID duplicates/missing meta GUIDs and zero SCRIPT_MAP missing/stale rows. One pre-existing CS0219 warning remains in `ZombieManager.cs:1629`; no compilation errors.

## Applied migration batch 16: command and card chooser registries

- Added `SeedBankCommandContextRegistry` for `ISeedBankCommandContext`; `ChatInput` and `CreatePanel` now resolve from it instead of `SeedBank.Instance`. The reverse SeedBank bind/unbind remains to support Awake order where the consumers start first.
- Added `SeedBankCardChooserContextRegistry` for `ISeedBankCardChooserContext`; `UIPlantCardNC` and `ZombieChooser` resolve from it. `SeedChooser` uses it only when its existing serialized `SeedBank` reference is absent, preserving the serialized field and precedence. SeedBank continues binding existing chooser/card hierarchies and unbinding them on teardown.
- Editor migrations verify both initialization orders and destruction for all four components plus SeedChooser/card views. No serialized scene/prefab fields were changed. `ZombieChooser.OnDestroy` now clears its singleton by identity.
- Unity 2022.3.62f3 ProjectAuditRunner: ChatInput, CreatePanel and UIPlantCardNC migrations PASS; suite remains 481/481 after updating the existing source-contract tests.

## Applied migration batch 17: persistence, settings and PlayerManager composite context

- Added `SeedBankPersistenceContextRegistry` for `GameManager` and `SeedBankSettingsContextRegistry` for `UIManager`/`SetPanel`; both retain the original reverse binding from SeedBank and unregister by identity.
- Added `IPlayerManagerSeedBankContext` and `PlayerManagerSeedBankContextRegistry` to compose card-inventory operations with the optional resource-presentation adapter. PlayerManager resolves both through the composite interface; the adapter can remain null as before.
- Editor migrations validate both Awake orders, registry ownership, teardown and existing persistence forwarding. Save format, selected-card data, settings, card slots, cooldown and HUD presentation behavior remain unchanged.
- The first shallow scan reported **zero `SeedBank.Instance` references**, but omitted nested source directories. Batch 18 records the complete recursive scan, the 13 missed callsites and their migration; do not treat this batch-17 count as final.
- Unity 2022.3.62f3 Tundra build success (5.89 s), all relevant ProjectAuditRunner migrations PASS; Python **481/481 PASS**, `compileall`, audit generators and `git diff --check` PASS. Play Mode flows remain pending.

## Applied migration batch 18: final recursive SeedBank consumers (world and multiplayer)

- A complete recursive scan corrected the earlier shallow-glob count: it found 13 additional callsites in `LV`, `LVManager`, `LvItemManager`, `GuestPlayerManager`, `OnlineNetworkClient` and `OnlineNetworkServer`.
- Added four capability registries for level orchestration, vase operations, local guest placement and network peer operations. `SeedBank` owns their registration and identity-safe teardown; the existing reverse bindings remain for both Awake orders.
- `LV.SpSeedBankMove` now resolves `ILevelSeedBankContext` from `LevelSeedBankContextRegistry`; the other consumers resolve their existing interfaces from their respective registries. Existing SeedBank server authority, guest validation, vase spawn and peer message operations were not changed.
- Added lifecycle cleanup for `LVManager`, `LvItemManager`, `GuestPlayerManager`, `OnlineNetworkClient`, and the existing `OnlineNetworkServer.OnDestroy` override.
- Full recursive scan: **560 C# files, 0 `SeedBank.Instance` callsites**. Unity 2022.3.62f3 Tundra build success (6.41 s); all five new/updated Editor migrations PASS; Python **484/484 PASS**. Static inventory: 607 scripts, 6.734 `.meta`, zero missing/duplicate GUIDs and zero missing/stale SCRIPT_MAP rows. Manager dependency edges are now 533 after the new level-registry edge, with generated reports and assertions updated.
- No serialized scene/prefab data changed. Runtime multiplayer, vase spawning, level transitions and card selection still require Play Mode.

## LVStartEF presentation binding

- `UIManager` component `5764` no longer serializes `LVStartEF`. It resolves and caches the `ILVStartEffectPresentation` provider from the Canvas hierarchy during Awake; no static LVStartEF registry is used.
- `LVStartEffectPresentationAdapter` component `196579836` is attached to the existing active Canvas root GameObject `914`; its `lvStartEf` binding targets the original `LVStartEF` component `5758` on GameObject `911` (`Canvas/Battle/LVEF`). The adapter has no enable/disable lifecycle callbacks because `LVStartEF.Awake` deactivates its own GameObject; the provider must remain on the active Canvas.
- The target's Transform `4455`, CanvasRenderer `3465`, Image `5759`, Animator `2286`, Animator controller GUID `095bf465d83d9d2478364062c5d64023`, and LVStartEF component `5758` remain in place. The existing `LVStartEF.cs` animation callbacks and all four public UIManager wrapper method names are preserved. No persistent UnityEvent target or visual object was edited.
- Exact static binding evidence: `AuditReports/68-lv-start-effect-presentation-bindings.csv`; report 40/41 owner rows are refreshed. The exact scene graph reports 47/50/52 remain pending the next authorized Unity Editor graph refresh.
