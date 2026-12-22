# Scene rebuild dependency matrix

Based on the last Unity Editor scene-reference graph for all 13 scene files (2026-12-21), with the single batch-32 `frameDisObj` deletion reconciled in the tracked graph and derived reports on 2026-12-22. The graph covers the 12 nonempty scenes; level0 is intentionally empty and remains enabled as the compatibility/entry scene. This matrix is a migration gate, not a move script; it is not a fresh `ProjectAuditRunner` snapshot. Source evidence: AuditReports/40-canvas-script-field-dependency-audit.csv, 41-canvas-cross-subtree-dependency-summary.csv, 42-scene-reference-graph.csv, 43-scene-component-fileid-index.csv, 44-scene-unityevent-exact-index.csv, 45-scene-object-reference-edges.csv, 46-scene-root-dependency-summary.csv and 47-canvas-subtree-exact-dependency-summary.csv.

## Root-to-root dependencies

The reconciled graph contains **39 root-to-root dependency groups** across 12 nonempty scenes. It has **3 directed cross-root pairs and 11 serialized edges**. There are **36 scene root GameObjects and 1,643 scene GameObjects**. The graph contains **13,258 rows and 9,331 scene-object edges**, plus 3,923 asset references, three built-in references and one pre-existing unresolved object-reference row. No serialized object-reference edges cross scene boundaries. All 29 original level0 roots are extracted (**29/29, 100%**); level0 has no remaining GameObjects and is retained only as an enabled compatibility/entry scene. Eleven scenes are enabled in Build Settings; PrototypeStaging and InputDebugTools are non-runtime support scenes. The graph count differs from the last Editor snapshot by the one verified batch-32 field deletion; a fresh Editor audit is still pending.

Current ownership: Boot owns GameManager, SwfManager and the persistent loading Canvas; CoreServices owns AudioManager and the shared NormalSprite catalog facade; WorldRuntime owns MapManager, CobCannonTarget and LvItemManager; GameplayWorld owns the five-component Managers gameplay composition root, a dedicated PlayerManager root, BlockSprite and the independent GlobalEffectStateService; CameraPresentation owns Main Camera and its camera-relative presentation subtree; GameplayUI owns Canvas/HUD; GameplayEffects owns Hammer; PrototypeStaging owns New and TallNut_1; InputDebugTools owns debug; FrontendCatalog, Multiplayer and WorldLighting retain their extracted domains.

The remaining directed cross-root edges are explicit same-scene dependencies, not cross-scene leaks:

| Source root | Target root | Edges | Required boundary |
|---|---|---:|---|
| GlobalEffectStateService | Managers | 2 | Explicit PlantManager and ZombieManager dependencies for weather-effect speed reset |
| GameObject | MultiplayerScene | 8 | GuestPlayerManager owns the four cursor visual/text pairs inside Multiplayer |
| GobalLight | Lightning | 1 | Same-scene WorldLighting presentation adapter; preserves Lightning's inactive state |

Managers no longer carries the sprite catalog facade, world item spawner, global-effect state service or PlayerManager. Its root identity remains fileID 597 and it retains five tightly-coupled gameplay manager components (PlantManager, ZombieManager, LV, LVManager and SkyManager). PlayerManager is a separate active GameplayWorld root and retains its public singleton API and serialized wallet/resource state. Its 143 singleton callsites across 25 scripts remain unchanged; it has no transform/gameObject consumers, no serialized inbound references and no persistent UnityEvent targets. SkyManager resolves LV and LVManager through their live singleton properties; GlobalEffectStateService is a separate GameplayWorld root with two explicit serialized references back to Managers (PlantManager and ZombieManager). NormalSprite is a CoreServices root and LvItemManager is a WorldRuntime root. This keeps scene initialization ordered CoreServices, then WorldRuntime, then GameplayWorld.

Main Camera remains one scene root with its original 47-GameObject camera-relative subtree (114 non-Transform components). Weather, SeedBank, ConveyorBelt and SlotMachine presentation remain parented to the camera because detaching those children would require a new transform/presentation contract; no speculative child move was made. Canvas remains the GameplayUI composition root. New and TallNut_1 stay in PrototypeStaging. Two FTRuntime.SwfClip _clip references remain missing: Zombie_digger/Digger_rising_dirt GUID 86d6e12196d2cea418c30c84446ebf2b and New/Zombie_boss.fla._Stage_ GUID e30b2d486f58dfc4f80a90d78687a533. No atlas or substitute was used. Hammer is isolated in GameplayEffects but its activation path/material cleanup still needs a dedicated functional validation. debug remains isolated in InputDebugTools.

## Canvas subtree crossings

The current property-level field audit resolves **18 unique directed subtree pairs and 18 candidate edges** (including `<CanvasRoot>` as the source owner). These are remaining script-owned serialized field bindings; completed adapters and removed fields are no longer counted. Reports 42–47 contain the prior Unity Editor graph with the single batch-32 `frameDisObj` deletion reconciled; they are not a replacement for a fresh `ProjectAuditRunner` run.

| Source subtree | Target subtree | Candidate edges | Migration concern |
|---|---|---:|---|
| `<CanvasRoot>` | Battle | 1 | Keep `LVStartEffectPresentationAdapter.lvStartEf` on active Canvas: its `OnEnable`/`OnDisable` registry lifecycle must run while Battle is inactive; defer moving it until the registry supports inactive providers. |
| `<CanvasRoot>` | Battle/PlayerList | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | Chatbox | 1 | Preserve the `ChatInput` controller binding; the ChatBox root itself remains unbound per the chat presentation boundary. |
| `<CanvasRoot>` | CodeButton | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | HostGameC | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | HostGameC/HostGame/HostIPInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | HostGameC/HostGame/HostPassInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | HostGameC/HostGame/HostPortInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | HostGameOnline | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | HostGameOnline/HostGame/HostPassInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| Battle | CreatePanel | 1 | `BattleEntryPresentationAdapter.createPanel` remains an intentional call-out to the independent CreatePanel root. |
| Battle | Inicio/Glove | 1 | `BattleEntryPresentationAdapter.glove` remains an intentional call-out to the independent Inicio/Glove root. |
| `<CanvasRoot>` | JoinGameLoc | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | JoinGameLoc/JoinGame/JoinIPInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | JoinGameLoc/JoinGame/JoinPassInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | JoinGameLoc/JoinGame/JoinPortInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | JoinGameOnline | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | JoinGameOnline/JoinGame/JoinCodeInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | JoinGameOnline/JoinGame/JoinPassInputField(TMP) | 1 | Resolve the exact component instance and lifecycle before changing ownership. |
| `<CanvasRoot>` | OpenChatBtn | 1 | Preserve the original Android chat-entry button controlled by UIManager. |
| `<CanvasRoot>` | SetPanel | 1 | Preserve UIManager's settings-controller reference; this is not an adapter-owned view field. |
| SetPanel | FrameDisplay | 1 | `SetPanelViewAdapter.frameDisObj` preserves the original sibling-root GameObject 954 binding. |

## Ambiguous field bindings that block safe moves

The following entries record both unresolved ambiguities and completed binding decisions; resolved items remain here to prevent accidental reintroduction:

Resolved: `BattleEntryPresentationAdapter` on inactive `Canvas/Battle` owns the Battle root through `gameObject` and the original `LastStandBtn` child through its `lastStandButton` field. `UIManager.BattleUI` and `UIManager.LastStandBtn` are read-only properties backed by the cached inactive-inclusive provider; neither is a serialized Canvas-root edge.

- Resolved in applied migration batch 10: LAN and Relay host password fields now have separate exact component references in `LocalHostConnectionFormPresenter` (`1570423566`) and `RelayHostConnectionFormPresenter` (`1100387161`).
- Resolved in applied migration batch 10: LAN and Relay join password fields now have separate exact component references in `LocalJoinConnectionFormPresenter` (`112486459`) and `RelayJoinConnectionFormPresenter` (`705957819`).
- `Battle/SeedChooser/StartButton.StartText` and `Battle/ZombieChooser/StartButton.StartText` each match six candidate text objects.
- Resolved: the two `ChooserPresentationAdapter` targets are now internal to Battle. Component `196579837` lives on inactive Battle GO `1153`; `UIManager.Awake` discovers it with `GetComponentsInChildren<MonoBehaviour>(true)`, and the lifecycle-neutral adapter continues to serve the Almanac while inactive.
- Resolved: `UIFocusOverlayAdapter` component `196579831` lives on inactive BackPanel GO `1243`; UIManager discovers it through the inactive-inclusive hierarchy scan and retains the cached provider while Close deactivates BackPanel.
- Resolved: `BattleEntryPresentationAdapter` component `1776070185` lives on inactive Battle GO `1153`; `UIManager.ResolveBattleEntryPresentation()` is called from Awake and discovers it with `GetComponentsInChildren<MonoBehaviour>(true)`. The adapter has no lifecycle callbacks and `OpenBattleUI` invokes it before activating Battle. Its Shovel target is now internal to Battle; only Glove and CreatePanel remain external.
- Resolved: UIManager's duplicate `QuickChatGroup` reference to GO `69` was removed. `MoreOptionPresentationAdapter.MOQuickChatPage` already owns that exact target; `SetPanel.SetQuickChatGroupActive()` delegates to it, and `UIManager.OpenBattleUI()` preserves the same call position before Battle activation.
- Resolved: `StartButton.StartText` was removed from both chooser controllers; exact same-object `StartButtonViewAdapter.startText` bindings now own each original target, so the historical six-name candidate set is no longer used for rebinding.
- Resolved: `PlayerShow` visual fields `State`, `MapSprite` and `nameText` are owned by the four same-object PlayerShow view adapters. `GridSeletor` and `GridSeletorName` are obtained through `MultiplayerScenePresentationRegistry`, not serialized name-based references; do not attach either to one of the repeated `PlayerName` candidates.
- `CreatePanel` fields `SelectedGridText`, `SelectedGridText2`, `EntityNameText`, `MapNameInput` and `MapBriefInput` match multiple editor panels/fields.
- Resolved in the SetPanel/MoreOption presentation split: 22 MoreOption-page bindings now belong to `MoreOptionPresentationAdapter`; eleven SetPanel controls belong to `SetPanelViewAdapter`. `FrameDisObj` is the one explicit sibling-subtree binding to `Canvas/FrameDisplay` and is no longer an ambiguous controller field.
- `LevelSelector.Title` and `LevelDisPlay` fields have broad same-name candidates. The old `LevelSelector.AdventureText` serialized field was moved to `StartSceneManager.adventureText`; the exact Canvas field row was removed from report 40.
- TMP_InputField internal `m_TextComponent`/`m_Placeholder` fields naturally repeat names; they must be resolved by component fileID/instance, not global name search.

The ambiguity rows are recorded in `40-canvas-script-field-dependency-audit.csv` with source component, property path, target candidate paths/fileIDs and match status. Before moving any of these groups, add an explicit instance-level binding inventory and verify component fileIDs against `43-scene-component-fileid-index.csv` and `44-scene-unityevent-exact-index.csv`.

## Target ownership and extraction contracts

Los bindings exactos por componente de `Managers` y la raíz persistente `GameManager` en Boot, incluidos sus fileIDs actuales y los contratos que deben sustituirlos, están en `SCENE_REBUILD_COMPONENT_BINDINGS.md` y los CSV 50–52. El puerto de clima se registra en `54-weather-presentation-port-bindings.csv`; el adaptador combinado de efectos globales/PvP está en `55-sky-manager-gameplay-port-bindings.csv`; el overlay se registra en `56-ui-focus-overlay-port-bindings.csv`; y los formularios multiplayer en `58-multiplayer-connection-forms-bindings.csv` más el mapa de migración de Unity. No usar los nombres de componentes de la matriz como reemplazo del binding exacto.

El primer límite de contenido de `Managers` ya se extrajo: `NormalSprite` conserva su componente y API de lectura, pero los recursos viven en `NormalSpriteCatalog`. El grafo exacto registra un solo binding `NormalSprite.catalog`; los 75 asset references se verifican en el mapa de migración del catálogo. El acceso de `LVManager` al roster también se movió a `IBattlePlayerRosterPresentation`; el único binding al `BattlePlayerList` ahora está en el adaptador del root `Canvas` (informe 53). El ciclo concreto `SkyManager`↔`Timetable` se sustituyó por `IWeatherPresentation`/`IWeatherStateProvider`; el adaptador de clima vive en `Canvas` (informe 54). `SkyManager` ahora conserva un solo binding de gameplay hacia `SkyManagerGameplayPortsAdapter`, que es owner de los targets concretos `GobalEffManager` y `PvPSelector` (informe 55). `UIManager` ya no conserva la referencia a BackPanel; `UIFocusOverlayAdapter` la posee en el BackPanel inactivo y expone `IUIFocusOverlay`, sin cambiar los métodos públicos que llama `Adventure` (informe 56). `BattleEntryPresentationAdapter` vive ahora bajo Battle inactivo; `UIManager` lo cachea mediante `ResolveBattleEntryPresentation()` antes de activar Battle, internalizando su referencia a Shovel y manteniendo los call-outs a Glove/CreatePanel (informe 110). `MultiplayerUI` ya no serializa raíces ni TMP_InputFields ni accede directamente a servicios de red: consume `MultiplayerConnectionFormsAdapter` y `MultiplayerSessionService` mediante contratos (informe 58). `GameManager` dejó de depender de `SelectMap`/`MapStoneBase`: consume `IMapSeriesSelectionContext`, con el componente `SelectMap` y los dos MapStoneBase originales intactos; las 535 dependencias de los diez scripts Managers están en el reporte 52.

| Current owner | Destination responsibility | Contract to introduce before moving |
|---|---|---|
| GameManager | Boot / application lifetime | `IProfileSession`, `ISettingsStore`, `IProgressStore`, `IStatisticsService`; no UI references in persistent service |
| GameplayWorld/Managers (completed) | GameplayWorld | Extracted as one owner; 17 internal object-reference edges, zero external scene-object bindings; runtime ports supply UI/camera presentation |
| Canvas + its subtrees | Frontend and GameplayHUD | Presenter/view-model ports; actions/events rather than serialized references to managers/camera/network components |
| `Multiplayer.unity` (`MultiplayerScene`, `GuestPlayerManager`, `ServerOnlineManager`, `ServerOnlineHost`, `ServerOnlineClient`) | MultiplayerSession | `IMultiplayerSession`, `INetworkAuthority`, transport/session lifecycle and protocol DTOs |
| `CoreServices.unity` (`AudioManager`) | CoreServices | `IAudioService` commands/events; no UI-owned audio object lifecycle |
| `WorldRuntime.unity` (`MapManager`) | WorldRuntime | Map/grid queries; `SkyManager` resolves the live MapManager singleton |
| Main Camera weather/camera effects (retained in level0) | GameplayWorld presentation | `WeatherWorldPresentationAdapter` exposes the five camera-owned weather objects through `IWeatherWorldPresentation`; Canvas adapters provide `IWeatherPresentation` and gameplay ports; GobalLight, Lightning and Global Volume remain in `WorldLighting` |
| CustomScence + CreatePanel/CustomMap/CustomLevel | CustomContent | `ICustomMapRepository`, `ICustomLevelRepository`, editor-only authoring API |

## Safe migration sequence

1. Extract pure services and DTO validators first; keep legacy MonoBehaviours as compatibility facades.
2. Replace `GameManager` view references and `Managers` view/network references with ports/events. Validate all current serialized references before scene edits.
3. Split `Canvas` root controller by domain presenters. Resolve the ambiguous fields above using component IDs; do not use `GameObject.Find` or name-based rebinding.
4. Extract self-contained UI prefabs only after all UnityEvents, TMP internal references, animations and runtime `GetComponent`/`SendMessage` consumers are inventoried.
5. Create `Frontend` and `Gameplay` scenes additively; move one bounded subtree at a time, preserve GUID/fileID where possible, and record any unavoidable remap.
6. Validate prefab/scene import, zero Missing Scripts, serialized references, UnityEvents, AnimationEvents, Animator transitions, EditMode and PlayMode for each batch. Keep `level0` as fallback until all game modes pass.

No scene or prefab is moved by this matrix itself. The exact source/target evidence must be rechecked after every code or hierarchy change; then regenerate reports and the script map before the next batch.

## Applied migration batch 1: FrontendCatalog

On 2026-12-13, the first bounded migration was applied using `Assets/Editor/FrontendCatalogSceneMigration.cs`:

- Source: `Assets/Scenes/level0.unity`.
- Additive target: `Assets/Scenes/FrontendCatalog.unity`.
- Moved root ownership groups: `AcvmentScence`, `AlmanacScence`, `AwardScene`, `StoreScence`.
- The pre-move root graph and exact UnityEvent index were required by the migrator. They showed no cross-root serialized edges involving these four roots and no external persistent UnityEvent listener targeting them. The migrator refuses to move if either report is absent/stale or an external edge is found.
- 901 persistent GameObject/component records were mapped; persistent local fileIDs, MonoScript GUIDs and owner relationships were checked after save/close/reopen. Three transient non-persistent `MeshFilter` instances were explicitly excluded and their count was checked across reload.
- 1,099 non-null serialized object references inside the moved roots were checked in memory and again after disk reload. No prefab or script asset was moved.
- `AuditReports/UnityEditor/FrontendCatalog-migration-map.csv` contains the per-object old/new GlobalObjectId and persistent GUID/fileID mapping; `FrontendCatalog-migration-summary.md` records the counts. `Tools/test_frontend_catalog_migration.py` protects the resulting scene ownership and mapping.
- `FrontendCatalogSceneBootstrap` loads the new scene additively when `level0` loads. `GameManager` waits for the catalog before profile/settings startup and fails closed if the additive load reports an error.
- Unity Editor batch audit: 656 components inspected in the four moved roots, 0 Missing Scripts, Build Settings enabled, migration failures 0. Python suite at migration time: 124/124 PASS; after the graph-refresh generator/tests it is 125/125 PASS. Play Mode and visual behavior remain unverified.

This batch is only the first reusable frontend boundary. It does not extract the shared `Canvas` root, `Managers`, `GameManager`, MultiplayerSession, world/camera services or the ambiguous Canvas subtrees. Those groups still require instance-level component bindings and explicit ports before migration. The exact graph and root/subtree reports have since been regenerated after this batch; run `Tools/generate_scene_dependency_reports.py` after every new `SceneOwnershipReferenceAudit.Run` to keep reports 45–47 synchronized with report 42.

## Applied migration batch 2: NormalSprite catalog

On 2026-12-14, the 75 serialized content references on `Managers/NormalSprite` were moved into `Assets/Data/NormalSpriteCatalog.asset`. The component remains on `Managers` with its original script GUID, local fileID and singleton API; 38 public member names are retained as read-only getters. The Editor migration saved/reopened `level0`, verified all 75 target GUID/local-fileID pairs, then saved/reopened again to prove that only the catalog reference remains serialized on the component. The root `Managers` itself was not moved. This extraction is not yet covered by Play Mode/visual tests of the 69 code consumers.

## Applied migration batch 3: battle roster presentation port

On 2026-12-14, `LVManager` stopped owning a direct serialized `BattlePlayerList` reference. It consumes `IBattlePlayerRosterPresentation`; batch 34 removes the intermediate static registry and has UIManager cache the Canvas adapter. `BattlePlayerListPresentationAdapter` on the always-active `Canvas` root owns the exact reference to the inactive `Canvas/Battle/PlayerList` object and preserves activation-before-load behavior. The unused `LVManager.FlagMeterui` field was removed (no code reads); existing `FlagMeter.Instance` calls remain. The Editor migration preserved LVManager fileID `5454`, BattlePlayerList fileID `5914` and Canvas root fileID `914`, and assigned adapter component fileID `196579828`. Current cross-root graph: 21 pairs/73 edges (two former LVManager-to-Canvas edges removed); current Managers bindings: 21. This port still needs Play Mode and real PvP host/client verification.

## Applied migration batch 4: StatsRecorder

On 2026-12-14, statistics mutation was extracted from the inactive StatisticsPage component into the static `StatsRecorder` service. It writes directly to the active profile's `StatsAcvSave`, initializes list capacity, preserves saturating arithmetic and achievement thresholds, and leaves `StatsManager` as the UI presenter/compatibility facade. All 22 gameplay write callsites now use `StatsRecorder`; `GameManager` also initializes capacity without waiting for the view. Both `SkyManager.statsManager` and `GameManager.StatsManager` were removed from the scene while preserving SkyManager fileID `5456`, GameManager fileID `1776070181` and StatsManager fileID `5721`. The current graph is 21 cross-root pairs/71 edges; Managers has 20 serialized bindings and GameManager has 5. Migration and Unity audit pass, but profile-switch/stat persistence and achievement thresholds still require Play Mode tests.

## Applied migration batch 5: weather presentation/state ports

On 2026-12-14, the concrete `SkyManager.timetable` and `Timetable.skyManager` cycle was removed. `SkyManager` now implements `IWeatherStateProvider` and registers through `WeatherStateRegistry`; `Timetable` reads the weather state contract instead of holding a concrete world-manager reference. `SkyManager` consumes `IWeatherPresentation` through the serialized `MonoBehaviour` port, implemented by `WeatherPresentationAdapter` on the always-active `Canvas` root; the adapter owns the existing inactive `Canvas/Battle/Timetable` reference. `LV.cs` now calls `SkyManager.UpdateWeatherReport()` rather than reaching through the concrete Timetable field. Existing SkyManager fileID `5456`, Timetable `6193`, Canvas root `914` and all previous adapter IDs are preserved; new weather adapter fileID is `196579829`. Current graph: 21 cross-root pairs/70 edges; `Managers` remains at 20 serialized bindings. The adapter and registry compile and the Editor migration save/reopen passed; Python suite 154/154 PASS and `git diff --check` PASS. Weather visuals, activation ordering and scene-transition behavior still require Play Mode validation.

## Applied migration batch 7: Canvas-owned SkyManager gameplay ports and global effect state query

On 2026-12-14, the two concrete targets formerly serialized on `SkyManager` (`GobalEffManager` and `PvPSelector`) were moved under one `SkyManagerGameplayPortsAdapter` on the `Canvas` root. `SkyManager` now owns only one `gameplayPortsComponent` reference and consumes `IGlobalEffectPresentation` plus `IPvpTeamResolver`; the adapter owns the exact component references to `GobalEffManager` fileID `5086` and `PvPSelector` fileID `6292`. SkyManager `5456`, Canvas root `914`, both targets and the existing weather adapter `196579829` are unchanged; the new adapter is fileID `196579830`. Its `IsReady` guard preserves the previous missing-PvP-selector behavior. The Editor migration saves/reopens `level0` and verifies all four GlobalObjectIds.

The separate read-only `IGlobalEffectState` contract and `GlobalEffectStateRegistry` now let six plant/zombie gameplay queries read active effects without `GobalEffManager.Instance`; the manager still owns `CurrEffects` and remains the UI presenter/state provider, so effect-state ownership is not yet fully extracted. It registers on enable and unregisters on disable/destroy, matching the `Canvas/Battle` lifecycle. The unused `PlantBase.ResetSpeedRate` query whose result was discarded was removed. Current graph: 21 cross-root pairs/69 edges; Managers has 19 exact bindings (SkyManager 18 + NormalSprite catalog 1), GameManager has 5. The new exact report is `55-sky-manager-gameplay-port-bindings.csv`. Unity migration and ProjectAuditRunner pass; Play Mode PvP/effect timing and scene-transition behavior remain pending.

## Applied migration batch 8: BackPanel focus overlay port

On 2026-12-14, `UIManager` stopped serializing the `UIBackground` GameObject and `UIBackgroundImage` field. Its runtime-only `focusOverlayOwner` now resolves the unique `IUIFocusOverlay` through the inactive-inclusive Canvas hierarchy scan. `UIFocusOverlayAdapter` component `196579831` now lives on the existing inactive `Canvas/BackPanel` GameObject `1243`, and its `overlayRoot` is a self-reference; no concrete adapter pointer is serialized on UIManager. `UIManager.OpenAndFocusUI(bool)` and `CloseUI()` remain public facades, and `Adventure` remains their only external caller. The previous image field was null and stays null on the adapter. BackPanel RectTransform `4676`, CanvasRenderer `3666`, Image `4677`, parent Canvas transform `4458`, sprite GUID, color alpha, raycast, inactive state and sibling order were verified after scene close/reopen. No Animator or persistent UnityEvent exists on BackPanel. Exact report 56 and Editor migration map/summary record the port. The `<CanvasRoot> -> BackPanel` row is no longer a cross-subtree edge; the adapter's self-binding is internal to BackPanel. Play Mode transition/alpha/raycast verification remains pending.

## Applied migration batch 9: multiplayer connection forms and session service

On 2026-12-14, connection-form presentation, network-service access and client feedback were separated from the `MultiplayerUI` UnityEvent facade. `MultiplayerConnectionFormsAdapter` on the existing Canvas root (component `196579834`) now owns the four original form roots and all nine original `TMP_InputField` references. `MultiplayerSessionService` on Canvas (component `196579833`) owns LAN/Relay start, join, leave, public-IP lookup and cancellation calls into the existing `GameManager`, `OnlineNetworkServer`, `OnlineNetworkClient`, NGO and Unity Services. `MultiplayerConnectionFeedbackAdapter` on Canvas (component `196579835`) bridges the existing `UIManager.LogPanel` to the multiplayer UI through `IMultiplayerConnectionFeedback`; `OnlineNetworkClient` now raises connection/message/confirm events and no longer references `UIManager` or `MultiplayerUI`. `MultiplayerUI` (component `196579827`) consumes `IMultiplayerConnectionForms`, `IMultiplayerSessionService`, `IMultiplayerConnectionFeedback` and the existing `IMultiplayerCodePresentation`; it retains the eight persistent Button UnityEvent targets and public entrypoint names.

The four original form roots, every descendant GameObject/component, all TMP internal references, and their activeSelf state were compared before and after scene save/reopen. Nine TMP inputs remain distinct and retain their exact original component fileIDs. The former duplicate-name ambiguity between LAN and Relay password inputs is resolved with explicit component bindings. Four status TMP fields remain null because no status text objects exist in those form hierarchies; no visual elements, layout or hierarchy were invented. Default port `7777`, form reset behavior, field reads, status sink behavior and host-address non-overwrite behavior are covered in Preview Scene tests.

The form adapter's explicit serialized owners are `localHostRoot`, `localHostAddressInput`, `localHostPortInput`, `localHostPasswordInput`, `localJoinRoot`, `localJoinAddressInput`, `localJoinPortInput`, `localJoinPasswordInput`, `relayHostRoot`, `relayHostPasswordInput`, `relayJoinRoot`, `relayJoinCodeInput` and `relayJoinPasswordInput`. The separate LAN/Relay password properties no longer rely on same-name discovery.

Relay UI operations now reject duplicate clicks, invalidate pending work on navigation/disable, and ignore stale completions. `OnlineNetworkClient.JoinRelayGame` checks an operation generation after each asynchronous Unity Services/Relay allocation await; cancellation shuts down a client started by an obsolete operation and prevents a late allocation from starting a new one. The session service returns explicit results for LAN/Relay starts and joins. The failed code-presentation path closes the new host rather than leaving an inaccessible session.

The session contract is complete with `ConnectionEstablished`, `ConnectionMessageRequested` and `ConnectionConfirmRequested`. `OnlineNetworkClient` raises them from its real success, server-rejection/disconnect and timeout paths; `MultiplayerSessionService` forwards the exact payloads. Preview Scene integration invokes the actual connection-established, server-rejection and timeout producers and verifies exactly-once forwarding. The service guards subscriptions by active state and client identity, removes handlers on disable, clears its cached destroyed-client reference, and the client releases its managed event invocation lists in `OnDestroy`. Disabling the service aborts pending public-IP HTTP, Relay host allocation and client-only join handshakes; post-await guards close a host or cancel a client if the service became inactive before completion, without shutting down established sessions.

Public-IP lookup now belongs entirely to `MultiplayerSessionService`: it owns the `UnityWebRequest`, generation invalidation and `Abort()` path. `MultiplayerUI` only coordinates the coroutine and calls the service cancellation contract when navigation invalidates the view. A disabled service fails before starting HTTP. The four null status TMP bindings remain deliberate; error feedback uses the existing LogPanel and no new visual objects were introduced.

The Editor migration compared all form subtree GlobalObjectIds and the eight persistent Button UnityEvents before/after save/reopen. `ProjectAuditRunner` now validates the serialized form/service references, Button/Image/TMP code-presentation binding, exact component IDs and Preview Scene integration cases. The exact ownership report is `58-multiplayer-connection-forms-bindings.csv`; the Unity map/summary are `MultiplayerConnectionArchitecture-migration-map.csv` and `MultiplayerConnectionArchitecture-migration-summary.md`. The Canvas script-owned subtree field graph is now 26 pairs/52 edges because the previously name-ambiguous password fields are represented by their exact, separate component references. No prefab contained `MultiplayerUI`; no prefab or hierarchy was moved.

Unity Editor 2022.3.62f3 full-project validation and Preview Scene smoke tests pass; the scene SHA-256 remained unchanged during the read-only audit. The Preview Scene explicitly toggles service enabled state and invokes the lifecycle callbacks because edit-mode preview does not execute ordinary Play Mode lifecycle; it also invokes the client destruction cleanup directly. These tests do not substitute for runtime Play Mode ordering. The full Python suite passes 205/205. No live Relay service, LAN session, standalone Player build or gameplay connection was run. Actual Play Mode connection/disconnection, profile state and visual status feedback remain unverified; the current scene has no status text targets.

## Applied migration batch 10: split the four connection-form presenters

On 2026-12-21, the 13 original root/input bindings were moved from `MultiplayerConnectionFormsAdapter` to four passive presenters on the same active Canvas GameObject `914`. No form root, child, Transform, GameObject, prefab, or persistent UnityEvent target was added or moved. The four component fileIDs are `196579900` (LocalHost), `196579901` (LocalJoin), `196579902` (RelayHost), and `196579903` (RelayJoin).

| Presenter | Existing root fileID | Existing input component fileIDs |
|---|---:|---|
| `LocalHostConnectionFormPresenter` | `160702175` | Address `2118488488`, port `1339219824`, password `1570423566` |
| `LocalJoinConnectionFormPresenter` | `1451` | Address `1994178970`, port `1855897975`, password `112486459` |
| `RelayHostConnectionFormPresenter` | `1910760105` | Password `1100387161` |
| `RelayJoinConnectionFormPresenter` | `1450873265` | Code `1303685558`, password `705957819` |

`MultiplayerConnectionFormsAdapter` remains on Canvas as component `196579834`, but is now only the compatibility facade/navigation coordinator. It references the four presenters and preserves `IMultiplayerConnectionForms`, `defaultPort=7777`, initialization order, hide-all order, form-specific reset behavior, LAN port parsing and null-safe fallback behavior. The presenters remain enabled while their form roots are inactive; none declares lifecycle callbacks, starts coroutines, registers listeners, or accesses network/session services. All four optional status TMP references remain null, as the original hierarchies contain no status text objects. `MultiplayerUI` (`196579827`), `MultiplayerSessionService` (`196579833`), `MultiplayerConnectionFeedbackAdapter` (`196579835`) and all eight persistent Button UnityEvents are unchanged.

The baseline identity sets are pinned by the Python contract: **1,062 GameObjects and 1,062 Transform/RectTransform components**, with identical sorted fileID hashes before and after the split. The component index now contains 3,658 component rows (four more than before); the 13 root/input edges are owned by the four presenters, not duplicated on the coordinator. The exact binding report is `58-multiplayer-connection-forms-bindings.csv`; Unity Editor migration map/summary record the four Canvas GlobalObjectIds.

Validation on 2026-12-21: Unity 2022.3.62f3 `SceneOwnershipReferenceAudit` and `MultiplayerConnectionArchitectureMigration.ValidateCurrentProject` PASS; Unity EditMode Test Runner **1/1 PASS**, including a no-presenter fallback PreviewScene; Python suite **963/963 PASS**; `compileall Tools` and `git diff --check` PASS. The exact graph reports one existing missing SWF reference; no new missing presenter bindings. Live LAN/Relay sessions, visual feedback and full Play Mode navigation were not run.

## Superseded intermediate implementation

The direct `SkyManager` fields for `GobalEffManager` and `PvPSelector` described in the intermediate batch 6 were consolidated into the Canvas-owned `SkyManagerGameplayPortsAdapter` in batch 7. Use batch 7 and report 55 as the authoritative current design; do not reintroduce the direct serialized fields.

## Applied migration batch 19: MoregameScene joins FrontendCatalog

On 2026-12-17, the existing additive scene migration was extended to move the complete `MoregameScene` root from `level0` into `FrontendCatalog`. The moved hierarchy contains 10 GameObjects and 30 components, with 56 non-null serialized references, all internal to that root, and no persistent UnityEvents targeting or originating outside it. The migrator now requires five roots and validates 941 persistent GlobalObjectIds plus 1,155 serialized object references after a disk reload.

The `SelectMap` component and both `MapStoneBase` objects move together, preserving local fileIDs `4890`, `21`, `5289` and `5821`. `GameManagerMapSeriesSelectionMigration` now searches both scenes, requires exactly one `SelectMap` under `MoregameScene` in `FrontendCatalog`, and rejects a leftover copy in `level0`. `MoreGameBackButton` still calls `CameraControl`, `AudioManager` and `GameManager`; those owners remain available because `level0` is loaded concurrently by the existing additive bootstrap. Moving or unloading the camera owner later requires a frontend presentation contract.

Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` passes with Tundra compilation and all integrated Editor validations. The exact graph is regenerated: 12,913 rows, 9,174 scene-object edges, 51 root groups, 19 cross-root pairs/59 edges and 38 Canvas groups. The scene split is currently additive; Play Mode navigation, map selection and scene unload behavior remain unverified.

## Applied migration batch 20: Mailbox_table joins FrontendCatalog

On 2026-12-17, the `Mailbox_table` root moved from `level0` into FrontendCatalog. It contains 12 GameObjects and 44 serialized components; all 55 non-null serialized references (27 scene-object references and 28 asset references) remain internal to the root or point to assets. The root has no cross-root serialized edges and no persistent UnityEvents. `MailboxTable.REnderer` still points to `BackMain`, and all four `EdgeJump` components retain their renderer bindings.

`MailboxTable` continues to call `CameraControl` and `StartSceneManager` by singleton from code. Both remain in level0 during this additive stage; `EventSystem.current` remains supplied by Boot. Unloading those owners later requires explicit frontend contracts and runtime verification. The migration map now contains 997 persistent identities and verifies 1,210 serialized references after disk reload.

Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` passes with Tundra compilation and all integrated Editor validations. FrontendCatalog now has six roots/270 GameObjects; level0 has 23 roots/1,351 GameObjects. The exact scene graph remains 12,913 rows, 9,174 scene-object edges, 51 root groups, 19 cross-root pairs/59 edges and 38 Canvas groups. Play Mode and Player build remain pending.

## Applied migration batch 21: StartScenes joins FrontendCatalog

On 2026-12-17, the complete `StartScenes` root moved to FrontendCatalog with 63 GameObjects and 169 serialized component records. The root had no persistent UnityEvents. Its former outgoing Canvas edge was an unused `ChangeUser.ChooseSaveObject` field, which was removed from the script and scene YAML. Its incoming Canvas edge was `LevelSelector.AdventureText`; ownership moved to a private serialized `StartSceneManager.adventureText` field pointing to the same TextMesh local fileID `2303`, and `LevelSelector` now calls `SetAdventureLevelText`.

`StartSceneManager.OnDestroy` clears its static `Instance` only when it still owns the registry slot. `FrontendCatalogSceneBootstrap` already loads this scene before `GameManager` loads profile/settings, so `StartSceneManager` is available before menu/profile actions. Runtime code still uses `GameManager`, `AudioManager`, `CameraControl` and `ChooseSave`; those owners remain available through Boot, CoreServices, level0 and Canvas during this additive stage. Boot continues to supply `EventSystem.current`.


## Applied migration batch 22: CustomScence joins FrontendCatalog

On 2026-12-17, the `CustomScence` root moved to FrontendCatalog with 26 GameObjects and 59 component-index records. Its former two serialized links to `Canvas/CustomMap` and `Canvas/CustomLevel` were removed from the scene component. `CustomScence.mapPanel` and `.levelPanel` are now compatibility properties backed by `CustomContentPanelRegistry`.

`CustomContentPanelsAdapter` is attached to the Canvas root. It resolves exactly one `CustomMapPanel` and one `CustomLevelPanel` under that root, registers itself in `Awake`, and unregisters only if it still owns the registry slot in `OnDestroy`. The Editor migration binds the adapter to the Canvas hierarchy and validates the two targets, the moved root, and registry replacement/cleanup. Existing consumers (`CustomLevelPanel`, `CustomSaveOption`, `CreatePanel`) keep the same property access; the custom map/level panels remain in Canvas during this additive phase.

The migration map now contains 1,314 persistent identities and verifies 1,656 serialized references after disk reload. Exact graph: 12,912 rows, 9,172 scene-object edges, 48 root groups, 16 cross-root pairs/55 edges and 37 Canvas groups. FrontendCatalog has eight roots/359 GameObjects; level0 has 21 roots/1,262 GameObjects. ProjectAuditRunner validates the custom panel adapter; Play Mode and Player build remain pending.

## Applied migration batch 23: Multiplayer moves to its own additive scene

On 2026-12-17, the `MultiplayerScene` root (89 GameObjects) and the `GameObject` root containing `GuestPlayerManager` (one GameObject) moved from `level0` into `Assets/Scenes/Multiplayer.unity`. The new scene is enabled in Build Settings and is loaded additively with FrontendCatalog; `GameManager` waits until both scenes are loaded before continuing profile startup.

The 16 serialized Canvas-to-MultiplayerScene links were removed from `BattlePlayerList` and `PlayerShow`. `MultiplayerScenePresentationAdapter` on the moved root resolves the four Shovel animators, four Hammer animators, and the original Gridselector1/PlayerName pair. `MultiplayerScenePresentationRegistry` registers/unregisters the provider by identity and resets at subsystem registration. The public `BattlePlayerList` and `PlayerShow` accessors remain available as runtime properties. `GuestPlayerManager` moved with its eight cursor visual/text references, so those references remain internal to Multiplayer.

`SeedChooser` and `SkyManager` now resolve `SpectatorList` through `SpectatorList.Instance`; their serialized cross-scene fields were removed. `SpectatorList.OnDestroy` clears the singleton only when it still owns the slot. `SkyManagerGameplayPortsMigration` now verifies the runtime provider in Multiplayer and the remaining serialized gameplay/network/PvP ports in level0.

Unity 2022.3.62f3 `MultiplayerSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed; the Editor audit inspected four scenes, reported zero Missing Scripts and zero frontend migration failures, and completed with exit code 0. The regenerated graph has 12,896 rows, 9,155 scene-object edges, 3,737 asset references, 46 root groups, 14 cross-root pairs/37 edges and 36 Canvas groups. There are **zero serialized references crossing scene boundaries**. Composition is Boot 3/12 GameObjects, FrontendCatalog 8/359, level0 19/1,172 and Multiplayer 2/90 (32 roots/1,633 GameObjects total). Play Mode and Player build remain pending.

## Applied migration batch 24: GobalLight pasa a WorldLighting

On 2026-12-17, the active `GobalLight` root (GameObject fileID `1484`, Transform `2055`, GobalLight component `6312`, Light2D component `718916993`) moved from `level0` into `Assets/Scenes/WorldLighting.unity`. Its active state and internal `GobalLight.gobalLight` → `Light2D` reference were preserved. The new scene is enabled in Build Settings.

`MapBase` no longer serializes a concrete `GobalLight` field. `LightOpenClose` now reads `IGlobalLightContext` through `GlobalLightContextRegistry`, so map-light behavior uses the same scene capability as `SkyManager`, `LVManager`, `GameManager` and `SetPanel`. All existing MapBase prefab fields were null and had no assignments; the direct type dependency is now removed.

`FrontendCatalogSceneBootstrap` loads FrontendCatalog, Multiplayer and WorldLighting additively. `GameManager` waits until all three are loaded before profile/settings startup. `WorldLightingSceneMigration` validates root ownership, the Light2D binding, MapBase's capability use, Build Settings and bootstrap readiness; `ProjectAuditRunner` invokes that gate.

Unity 2022.3.62f3 `WorldLightingSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed. The five-scene graph has 12,896 rows, 9,155 scene-object edges, 3,737 asset references, 46 root groups, 14 cross-root pairs/37 edges and 36 Canvas groups. It contains zero serialized references crossing scene boundaries. Composition is Boot 3/12, FrontendCatalog 8/359, level0 18/1,171, Multiplayer 2/90 and WorldLighting 1/1 (32 roots/1,633 GameObjects total). `Global Volume` and `Lightning` remained in level0 at this batch; Lightning still had a Managers binding and the main camera had postprocessing disabled.

Play Mode and Player build remain pending. The next gameplay scene boundary still needs an ownership pass over Canvas, Managers and Main Camera; the global light now has its own additive owner.

## Applied migration batch 25: Lightning pasa a WorldLighting

The inactive `Lightning` root (GameObject fileID `382`, Transform `1699`, Lightning component `5228`, Light2D `580820954`) moved from `level0` into `WorldLighting.unity`. Its six-GameObject subtree, enabled component, inactive root state and references to `MainLightning`, `SubLightning`, `MainSpotLight` and `AllLight` were preserved.

`WorldLightingPresentationAdapter` on active `GobalLight` owns the same-scene reference to Lightning. `WorldLightingPresentationRegistry` registers and unregisters the provider by identity and resets at subsystem registration. `SkyManager.lightning` is now a read-only compatibility property; the serialized field is gone. The `Managers -> Lightning` edge was replaced by `GobalLight -> Lightning` inside WorldLighting.

The exact graph remains at 46 root groups and 14 cross-root pairs/37 edges: 12 pairs/28 edges in level0, one pair/eight edges in Multiplayer and one pair/one edge in WorldLighting. Managers now has 18 serialized bindings. Play Mode and Player build remain pending.

## Applied migration batch 26: Global Volume pasa a WorldLighting

The active `Global Volume` root (GameObject fileID `1188`, Transform `1958`, Volume component `1401087722`) moved from `level0` to `WorldLighting.unity`. The global flag, weight `1`, priority `0` and shared profile GUID `47f94f6665a7ec24ba0af7e94a6bb15f` were preserved. It has no serialized references to other scene objects, code consumers or UnityEvents.

WorldLighting now contains three roots/eight GameObjects: GobalLight, Lightning and Global Volume. `level0` has 16 roots/1,164 GameObjects. The five-scene graph has 12,898 rows, 9,156 scene-object edges, 3,738 asset references, three built-in/non-persistent references and one missing scene reference; it still has 46 root groups, 14 cross-root pairs/37 edges, 36 Canvas groups and zero references crossing scene boundaries.

Main Camera retains its own Volume component and `m_RenderPostProcessing=0`; the moved global volume remains available if postprocessing is enabled later. `WorldLightingSceneMigration` validates the active global volume and its profile/weight/priority. Unity audit, Python suite and compileall results are recorded in `AuditReports/49-current-scene-dependency-refresh.md`; Play Mode and Player build remain pending.

## Applied migration batch 27: SwfManager y BootLoader se consolidan en Boot

The `SwfManager` root (GameObject fileID `1370`, Transform `2019`, component `6198`) moved from `level0` to `Boot`. It has no incoming serialized references or UnityEvents. Its `Awake` now establishes one singleton and calls `DontDestroyOnLoad` in Play Mode; `OnDestroy` clears by identity, `SubsystemRegistration` resets the static reference, and the existing lazy `GetInstance(true)` fallback remains. `SwfClip` and `SwfClipController` register/unregister as they are enabled/disabled, so clips loaded after Boot continue to work.

The `BootLoader` component moved from child `Canvas/loader` to the root `Canvas`, preserving its `level0` target, Slider/Text references, progress speed and final delay. `DontDestroyOnLoad(gameObject)` now applies to a root and persists the loading Canvas through the Single scene transition; the Canvas is destroyed after `GameManager.IsStartupReady`.

The exact graph remains at 46 root groups and 14 cross-root pairs/37 edges, with zero references crossing scene boundaries. Composition is Boot 4/13, FrontendCatalog 8/359, level0 15/1,163, Multiplayer 2/90 and WorldLighting 3/8 (32 roots/1,633 GameObjects). ProjectAuditRunner verifies the SWF singleton lifecycle, self-registration, Boot scene order and root BootLoader ownership. Play Mode and Player build remain pending.

## Applied migration batch 28: NetworkManager y Unity Services pasan a Multiplayer

The `ServerOnlineManager` root (GameObject fileID `2117112843`, Transform `2117112845`) moved from `level0` into `Multiplayer.unity`. It retains the `NetworkManager` component `2117112848`, `UnityTransport` component `2117112847` and `UnityServicesInitializer` component `2117112849`; the NetworkManager's serialized `NetworkConfig.NetworkTransport` binding still points to that same UnityTransport, and its `DefaultNetworkPrefabs` asset reference is unchanged.

The root is active and has no incoming serialized references or UnityEvents. `NetworkManager.OnEnable` establishes `NetworkManager.Singleton` and persists the root with `DontDestroyOnLoad`; `UnityServicesInitializer.Awake` sets its singleton, persists the same root and starts the existing asynchronous Services initialization. `FrontendCatalogSceneBootstrap` already loads Multiplayer additively and waits for the scene before GameManager startup proceeds, so the network runtime is initialized before the multiplayer UI becomes ready. `OnlineNetworkServer` and `OnlineNetworkClient` remain in level0 with their existing UI/session ownership.

The refreshed exact graph contains 12,898 rows, 9,156 scene-object edges, 3,738 asset references, three built-in/non-persistent references and one existing missing SWF clip reference. It has 46 root groups, 14 cross-root pairs/37 edges, 36 Canvas groups, zero serialized cross-scene references and zero Missing Scripts. Composition: Boot 4/13, FrontendCatalog 8/359, level0 14/1,162, Multiplayer 3/91 and WorldLighting 3/8 (32 roots/1,633 GameObjects). `MultiplayerSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` pass under Unity 2022.3.62f3. Play Mode and Player build remain pending.

## Applied migration batch 29: ServerOnlineHost y ServerOnlineClient se incorporan a Multiplayer

The `ServerOnlineHost` root (GameObject `1604552142`, NetworkObject `1604552143`, OnlineNetworkServer `1604552144`) and `ServerOnlineClient` root (GameObject `1183225678`, OnlineNetworkClient `1183225679`) moved from `level0` to `Multiplayer.unity`, alongside the already extracted NetworkManager/UnityTransport/UnityServices runtime.

Their three incoming serialized references were removed through live singleton-backed compatibility properties: `SeedChooser.socketClient` resolves `OnlineNetworkClient.Instance`, `Timetable.socketServer` resolves `OnlineNetworkServer.Instance`, and `SkyManager.NetworkCommands` resolves the server through the existing `ISkyManagerNetworkCommands` contract. The former `networkCommandsComponent` field and the serialized socket client/server fields are gone. Both network components clear their singleton by identity in `OnDestroy`, so the properties stop resolving when Multiplayer is unloaded. Their existing UI and gameplay consumers keep their call sites.

The exact graph now has 12,895 rows, 9,153 scene-object edges, 3,738 asset references, three built-in/non-persistent references and one existing missing SWF clip reference. It has 43 root groups, 11 cross-root pairs/34 edges, 34 Canvas groups, zero serialized cross-scene references and zero Missing Scripts. Composition: Boot 4/13, FrontendCatalog 8/359, level0 12/1,160, Multiplayer 5/93 and WorldLighting 3/8 (32 roots/1,633 GameObjects). The 17 direct Managers bindings include 14 on SkyManager; the old SkyManager→OnlineNetworkServer edge is removed. Play Mode and Player build remain pending.

## Applied migration batch 30: AudioManager pasa a CoreServices

The `AudioManager` root (GameObject fileID `1328`, Transform `2008`, AudioManager component `6149`, root AudioSource `2272`) moved from `level0` into `CoreServices.unity` with its four child AudioSources and their serialized references intact. The new scene is enabled in Build Settings.

`UIManager.audioManager` and `SkyManager.weatherAudioCommandsComponent` were removed as serialized fields. `UIManager` resolves `AudioManager.Instance`; `SkyManager.WeatherAudio` resolves it through `ISkyWeatherAudioCommands`. `AudioManager` now clears its singleton by identity in `OnDestroy` and resets it at SubsystemRegistration; its existing `DontDestroyOnLoad` behavior remains.

`FrontendCatalogSceneBootstrap` loads CoreServices first, then starts FrontendCatalog, Multiplayer and WorldLighting after CoreServices completes; `IsReady` requires all four additive scenes. This ensures AudioManager has initialized before the other additive scenes execute their Awake/OnEnable callbacks, and the existing GameManager startup gate waits for the full set.

The exact graph at batch 30 had 12,893 rows, 9,151 scene-object edges, 3,738 asset references, three built-in/non-persistent references and one existing missing SWF clip reference. It had 41 root groups, 9 cross-root pairs/32 edges, 33 Canvas groups, zero serialized cross-scene references and zero Missing Scripts. Composition: Boot 4/13, CoreServices 1/5, FrontendCatalog 8/359, level0 11/1,155, Multiplayer 5/93 and WorldLighting 3/8 (32 roots/1,633 GameObjects). Managers had 16 direct serialized bindings; SkyManager had 13. `CoreServicesSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` passed under Unity 2022.3.62f3. Play Mode and Player build remain pending.

## Applied migration batch 31: MapManager pasa a WorldRuntime

The `MapManager` root (one GameObject and one MapManager component) moved from `level0` to `WorldRuntime.unity`. Its static singleton now clears by identity in `OnDestroy` and resets at SubsystemRegistration. `SkyManager.mapManager` became a live `MapManager.Instance` property, removing the only incoming serialized scene reference to the root.

`FrontendCatalogSceneBootstrap` now loads CoreServices, then WorldRuntime, then FrontendCatalog, Multiplayer and WorldLighting. `IsReady` requires all five additive scenes. This ordering makes MapManager available before frontend panels and before the GameManager startup gate allows profile/gameplay initialization. `GlobalEffectStateServiceMigration` was updated to validate the runtime MapManager property rather than a removed serialized field.

The exact graph has 12,892 rows, 9,150 scene-object edges, 3,738 asset references, three built-in/non-persistent references and one existing missing SWF clip reference. It has 40 root groups, 8 cross-root pairs/31 edges, 33 Canvas groups, zero serialized cross-scene references and zero Missing Scripts. Composition: Boot 4/13, CoreServices 1/5, WorldRuntime 1/1, FrontendCatalog 8/359, level0 10/1,154, Multiplayer 5/93 and WorldLighting 3/8 (32 roots/1,633 GameObjects). `WorldRuntimeSceneMigration.RunBatch` and `ProjectAuditRunner.RunBatch` pass under Unity 2022.3.62f3. Play Mode and Player build remain pending.

## Canvas command boundary — LVStartEF (2026-12-18)

`UIManager` no longer serializes the `LVStartEF` component. It resolves and caches `ILVStartEffectPresentation` from the always-active Canvas hierarchy; the passive `LVStartEffectPresentationAdapter` owns the original LVEF component `5758` (GameObject `911`) while preserving its Animator/controller, animation callbacks, hierarchy and visual state. The static registry was removed in batch 33. Exact binding is recorded in report 68; reports 47/50/52 are intentionally not represented as refreshed until Unity regenerates the exact scene graph.
## Remaining cross-subtree edges reviewed — snapshot 2026-12-20 (pre-batch 32)

The last Unity-backed matrix before the FrameDisplay extraction contained **19 directed pairs / 19 candidate edges** (Canvas inventory 416 rows). That count is now historical: batch 32 removed the `SetPanelViewAdapter.frameDisObj` serialized edge. The one known edge was reconciled from graph 42 and inventory 40; the current property-level inventory has 18 directed pairs / 18 candidate edges (415 rows). The remaining edges are not simple stale ownership and should not be moved mechanically. A fresh full-scene Editor graph remains pending:

| Source owner | Remaining target edge(s) | Why the source must remain on its current owner |
|---|---|---|
| `LVStartEffectPresentationAdapter` on active Canvas | `Canvas/Battle/LVEF` (5758) | `LVStartEF.Awake()` deactivates its own GameObject. Moving the adapter under LVEF would deactivate the provider along with the effect. It therefore stays on the active Canvas; UIManager resolves and caches it during Awake without a static registry or adapter lifecycle callbacks. |
| `BattlePlayerListPresentationAdapter` on active Canvas | `Canvas/Battle/PlayerList` (5914) | The target PlayerList GO is intentionally inactive at startup. The adapter must stay on the active Canvas so UIManager can cache it and its `LoadAllSeedBank` command can activate PlayerList before loading. |
| `MultiplayerCodePresentationAdapter` on active Canvas | `Canvas/CodeButton` (205016629) | `OnEnable` calls `Hide()`, which deactivates CodeButton. Putting the adapter on CodeButton would immediately disable itself. It remains on active Canvas; UIManager caches it before consumers request the Relay code capability. |
| Four passive connection-form presenters on active Canvas | 13 bindings across LocalHost, LocalJoin, RelayHost and RelayJoin roots/inputs | The coordinator has already been reduced to four presenter references. Each passive presenter stays enabled on Canvas while its own form root is inactive; moving presenters under inactive roots would change the validated ownership/lifecycle contract. |
| `BattleEntryPresentationAdapter` component `1776070185` on inactive `Canvas/Battle` | Shovel `4912` (same Battle subtree), Glove `5019` (`Canvas/Inicio/Glove`) and CreatePanel `5274` (`Canvas/CreatePanel`) | The adapter also owns Battle-root activation/scale and LastStand visibility. `OpenBattleUI` deliberately calls `Shovel.LvStart()`, `Glove.LvStart()` and `CreatePanel.BattleUIOpen()` in that order. UIManager resolves the adapter through inactive descendants; moving it would split root ownership from the entry command sequence. Keep the cross-subsystem commands until a separately tested capability boundary exists. |

**Decision:** no further mechanical owner moves are safe. The four-form coordinator has been split into its four validated passive presenters (batch 31); batch 32 detached SetPanel from FrameDisplay; and batches 33–35 removed the LVStartEF, BattlePlayerList and MultiplayerCode static registries while retaining their adapters on the active Canvas. Their bindings remain intentionally cross-subtree because the effect self-deactivates, PlayerList starts inactive, and the Relay adapter hides CodeButton on enable. BattleEntry remains deliberate cross-subsystem orchestration. The current Canvas root is an intentional always-active host for these presenters/adapters, not an accidental collection of serialized UIManager fields.

## Applied migration batch 32: FrameDisplay visibility detached from SetPanel (2026-12-22)

`SetPanelViewAdapter` no longer serializes `frameDisObj` or exposes `FrameDisObj` through `ISetPanelView`. The scene reference from SetPanel component `6204` on GameObject `1375` to FrameDisplay GameObject `954` was removed from `GameplayUI.unity`; neither object was reparented and their fileIDs, components, RectTransforms, anchors, sibling order and active states were preserved.

The new `IFrameDisplayVisibility` contract is implemented by the existing `FpsDisplayViewAdapter` component `196580120` on FrameDisplay `954`. `UIManager.Awake` resolves that provider with `GetComponentsInChildren<MonoBehaviour>(true)`, so the lookup includes inactive descendants and does not depend on `SetPanel.Awake`. `SetPanel.SaveInit` and `FrameDisplayBtn` delegate visibility to `UIManager.SetFrameDisplayVisible`; FPS calculation and text presentation remain on their original components.

Validation: Python static audit indexed 804 C# scripts, found zero missing script meta GUIDs and zero duplicate GUIDs. The FPS visibility contract test passed 6/6; the refreshed script-map tests passed 11/11. Commits: `4c91b7b5` (runtime/scene extraction) and `9f8d8ada` (script map and count assertions).

The GitHub Unity Editor workflow was skipped because repository secret `UNITY_LICENSE` is not configured. Consequently the Editor migration/scene round-trip, Play Mode and Player build have **not** been validated for batch 32. The static audit initially exposed that graph 42 was still the pre-batch-32 snapshot: it retained the deleted `SetPanelViewAdapter.frameDisObj` edge. That single known YAML delta has now been reconciled in graph 42 and dependent reports 40/41/45/47. This is a targeted reconciliation of one verified field deletion, **not** a fresh `ProjectAuditRunner` run; all other whole-scene counts remain based on the previous Unity Editor snapshot until the Editor audit is available.

## Applied migration batch 31: four multiplayer connection-form presenters (2026-12-21)

The four-presenter redesign is implemented in commit `8808b935`; it is no longer a proposal. The change moved the thirteen root/input bindings from one coordinator into four passive view presenters without adding or moving any GameObject or Transform. `MultiplayerConnectionFormsAdapter` remains the compatibility facade and navigation coordinator; `MultiplayerUI` remains the persistent UnityEvent target; `MultiplayerSessionService` remains the network/session owner.

### Applied scene baseline

- Scene: `GameplayUI.unity`; active Canvas GameObject fileID `914`.
- `MultiplayerUI` component fileID `196579827` serializes its direct reference to `MultiplayerConnectionFormsAdapter` component fileID `196579834`, GUID `9d09936ba1a142bdb90ac55a2ed1f241`.
- Four presenter components live on the same active Canvas GameObject `914`: LocalHost `196579900`, LocalJoin `196579901`, RelayHost `196579902`, RelayJoin `196579903`. Together they own the 13 original bindings across four independently activated, inactive direct Canvas children. Nine `TMP_InputField` components remain distinct:

| Form | Existing root fileID | Existing input fileIDs |
|---|---:|---|
| LocalHost | `160702175` | `2118488488`, `1339219824`, `1570423566` |
| LocalJoin | `1451` | `1994178970`, `1855897975`, `112486459` |
| RelayHost | `1910760105` | `1100387161` |
| RelayJoin | `1450873265` | `1303685558`, `705957819` |

Four optional status references are null; the default port is `7777`.

### Applied composition

1. Keep `MultiplayerConnectionFormsAdapter` class/GUID and component fileID `196579834` on active Canvas GameObject `914`, implementing `IMultiplayerConnectionForms`. It serializes only the four presenter references and `defaultPort=7777`.
2. Keep all four passive presenter components on active Canvas `914`; each owns only its original form root and input fields. No new GameObjects or Transforms were created, and the existing roots/inputs, hierarchy, anchors, RectTransforms and asset references retain their original IDs.
3. Keep `MultiplayerUI` fileID `196579827` as the UI facade and `MultiplayerSessionService` fileID `196579833` as the owner of network operations/cancellation. No second session coordinator or registry was added. The presenters have no lifecycle callbacks or network dependencies.
4. Initialize through `MultiplayerUI.Awake → InitializeFields → Forms.Initialize()`. The coordinator preserves `IMultiplayerConnectionForms`, `defaultPort`, `HideAll`/`Show`, and delegates reads, port validation and address handling to the selected presenter.

### Validated behavior and event compatibility

- Preserve `Initialize`: clear all nine fields, set LAN ports to `7777`, hide all four roots.
- Preserve `Show`: hide all roots first; LocalHost fills a blank port only; LocalJoin resets address/port/password; RelayHost clears status; RelayJoin resets code/password. `Hide` deactivates only the selected form root.
- Preserve port behavior: blank LAN port defaults to `7777`; invalid and out-of-range values remain rejected. Public-IP discovery fills only an empty host address.
- Preserve all eight persistent button UnityEvents exactly (source/order/target/method/mode/call state/arguments): LocalJoin `388361120 JoinGame` / `1029397678 CloseJoinCanvas`; RelayJoin `1977520011 JoinRelayGame` / `1286702588 CloseRelayJoinCanvas`; LocalHost `431953534 CreateGame` / `1874130445 CloseHostCanvas`; RelayHost `1257705016 CreateRelayGame` / `1247638896 CloseRelayHostCanvas`.
- `MultiplayerConnectionArchitectureMigration.ValidateCurrentProject` verifies exact component/root/input IDs, active Canvas presenters, inactive roots, nine unique inputs, unchanged subtrees/layout/assets, the eight persistent UnityEvents and the before/after scene identity snapshot.
- PreviewScene coverage includes reset/show/hide ordering, port default/range handling, blank-address non-overwrite, relay password preservation, status behavior, presenter passivity, missing-presenter fallbacks, session cancellation and network-event forwarding. `Assets/Editor/MultiplayerConnectionFormsPresenterTests.cs` wraps the presenter contract for Unity Test Runner.
- Recorded validation from the implementation commit: Unity 2022.3.62f3 `MultiplayerConnectionArchitectureMigration.ValidateCurrentProject` PASS; EditMode Test Runner 1/1 PASS; focused Python presenter contract 8/8 PASS; full Python suite 963/963 PASS. No live Relay service or full gameplay Play Mode connection was executed by this Editor audit.

The anti-replay request/sequence design remains a separate network-wire decision and must not be mixed into this scene migration.

## Targeted Canvas graph reconciliation after batch 32 (2026-12-22)

The first static workflow after commit `4c91b7b5` still reported `SetPanelViewAdapter.frameDisObj`, because `AuditReports/42-scene-reference-graph.csv` was last generated at `8808b935`, before the only subsequent `GameplayUI.unity` change. The current scene YAML and source adapter no longer contain that field. The static workflow derives 45/46/47 from graph 42; it does not regenerate graph 42 through Unity Editor, so a green workflow alone could not make this edge current.

Reconciled the one known delta without changing scene content: removed the obsolete `SetPanelViewAdapter`/`frameDisObj` row from graph 42 and edge report 45, removed its curated inventory row from report 40, and regenerated the dependent SetPanel summary values in reports 41 and 47. Current reconciled values: SetPanel has 10 field references, 10 same-subtree references, zero other-subtree references; its exact Canvas graph row has 57 edges and only the `SetPanel` target subtree. The other Canvas/root groups are unchanged.

`Tools/refresh_canvas_field_inventory.py` now classifies `SetPanelViewAdapter.frameDisObj` as removed rather than preserving it as a migration binding. Regression tests assert that the deleted property is absent from the current scene graph, curated inventory and summary. This reconciliation is narrowly grounded in the single YAML deletion from `4c91b7b5`; it does not replace a fresh Unity Editor graph generation or runtime validation.

## Applied migration batch 33: LVStartEF provider cached by UIManager (2026-12-22)

`UIManager.Awake` now resolves exactly one `ILVStartEffectPresentation` from its Canvas hierarchy with `GetComponentsInChildren<MonoBehaviour>(true)` and caches it for the four unchanged public commands. `LVStartEffectPresentationAdapter` remains on active Canvas GameObject `914` and continues to serialize the original `LVStartEF` component `5758` on GameObject `911`. Its `OnEnable`/`OnDisable` callbacks and `LVStartEffectPresentationRegistry` static singleton have been removed; the unused registry source and meta file were deleted.

This is deliberately not a reparenting: `LVStartEF.Awake` calls `gameObject.SetActive(false)`, so attaching the adapter to LVEF would disable the provider itself. The original LVEF GameObject, Animator `2286`, controller, hierarchy, animation callbacks, visual state and all serialized scene IDs remain untouched. Static source contract passes 8/8. Unity Editor save/reopen and runtime animation validation remain pending; no Player build is claimed.

## Applied migration batch 34: BattlePlayerList provider cached by UIManager (2026-12-22)

The `BattlePlayerRosterPresentationRegistry` singleton was removed. `UIManager.Awake` now resolves exactly one `IBattlePlayerRosterPresentation` from the Canvas hierarchy and exposes the cached provider to `LVManager.LoadBattlePlayerList` and both `Shovel` animation callsites. `BattlePlayerListPresentationAdapter` remains on active Canvas root GameObject `914`; its target PlayerList GameObject `1069` remains inactive at startup and is still activated by `LoadAllSeedBank` before population. The adapter no longer has `OnEnable`/`OnDisable` registration callbacks.

The EditMode migration validator explicitly invokes the private UIManager resolver before checking the cache, because opening a scene asset does not execute runtime Awake. `SceneRuntimeReadinessSmokeTest` now asserts that the provider is cached after additive scene startup. No scene YAML, hierarchy, PlayerList visual state, animation behavior or component fileIDs were changed. Focused contracts pass and the full Python suite passes 985/985; GitHub and Unity runtime validation remain pending.

## Applied migration batch 35: Relay Code provider cached by UIManager (2026-12-22)

The `MultiplayerCodePresentationRegistry` singleton was removed. `UIManager.Awake` resolves exactly one active `IMultiplayerCodePresentation` from the Canvas hierarchy and exposes it through `MultiplayerCodePresentation`; `MultiplayerUI.CodePresentation` now reads that cached provider. `MultiplayerCodePresentationAdapter.OnEnable` still calls `Hide()` to preserve the original startup behavior, but no longer registers or unregisters. It stays on the active Canvas root because `Hide()` deactivates CodeButton, so moving the adapter onto CodeButton would disable its own component.

The Editor migration and connection-architecture validators now invoke the UIManager resolver explicitly in EditMode and assert that the exact adapter is cached. `SceneRuntimeReadinessSmokeTest` checks the cached provider after additive scene startup. No scene YAML, CodeButton hierarchy, TMP text, sprite, Button event, or component fileID changes were made. Full Python suite passes 985/985; GitHub validation and Unity runtime validation remain pending.
