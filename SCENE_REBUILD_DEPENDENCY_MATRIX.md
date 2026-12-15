# Scene rebuild dependency matrix

Generated from the current exact Unity scene-reference graph for `Assets/Scenes/Boot.unity`, `Assets/Scenes/level0.unity` and `Assets/Scenes/FrontendCatalog.unity` (15-12-2026, refreshed after the Canvas-owned profile-selection presenter and map-series context extraction). This matrix is a migration gate, not a move script. Source evidence: `AuditReports/40-canvas-script-field-dependency-audit.csv`, `41-canvas-cross-subtree-dependency-summary.csv`, `42-scene-reference-graph.csv`, `43-scene-component-fileid-index.csv`, `44-scene-unityevent-exact-index.csv`, `45-scene-object-reference-edges.csv`, `46-scene-root-dependency-summary.csv` and `47-canvas-subtree-exact-dependency-summary.csv`.

## Root-to-root dependencies

The refreshed exact graph contains **51 root-to-root groups** across the three loaded scenes. Of these, **19 directed cross-root pairs and 59 serialized edges** remain in `level0.unity`; no serialized object-reference edges cross scene boundaries between Boot, level0 and FrontendCatalog. Self-edges and same-root groups are excluded from the cross-root table below. The four roots moved to FrontendCatalog have only internal edges in the current graph; the battle roster port removed two former Managers-to-Canvas bindings, the StatsRecorder migration removed one Managers-to-Canvas and one GameManager-to-Canvas binding, the weather port removed the direct Timetable-to-SkyManager cycle, the gameplay ports adapter consolidated two Managers-to-Canvas bindings into one, moving ChooseSave from the persistent GameManager root to Canvas removed its persistent-root-to-view ownership edges, and the global-light capability removed the final direct Managers-to-GobalLight binding.

| Source root | Target root | Edges | Required boundary before migration |
|---|---|---:|---|
| Canvas | AudioManager | 1 | Audio port/service; no scene-root reference |
| Canvas | GameManager | 3 | Application/session facade; UI must consume profile/session state via ports |
| Canvas | Main Camera | 4 | Camera presentation/input port; avoid direct camera owner refs from UI root |
| Canvas | Managers | 7 | Gameplay-session API; do not make UI depend on the manager aggregate |
| Canvas | MultiplayerScene | 17 | Multiplayer presentation/session contract, separate from battle HUD |
| Canvas | ServerOnlineClient | 1 | Network-client session facade, not a direct UI component reference |
| Canvas | ServerOnlineHost | 1 | Network-host session facade, not a direct UI component reference |
| Canvas | StartScenes | 1 | Navigation/scene-transition port |
| CustomScence | Canvas | 2 | Custom-content editor presenter contract |
| GameObject | MultiplayerScene | 8 | Identify exact runtime owner and replace cross-root serialized link with session API |
| Managers | AudioManager | 1 | Audio service interface |
| Managers | Canvas | 2 | One weather adapter and one combined global-effect/PvP adapter remain; continue moving view ownership to Canvas |
| Managers | GameManager | 1 | Application/profile port |
| Managers | Lightning | 1 | Weather/effect service |
| Managers | Main Camera | 5 | Camera/world-view port |
| Managers | MapManager | 1 | World-map/grid interface |
| Managers | MultiplayerScene | 1 | Multiplayer-session authority boundary |
| Managers | ServerOnlineHost | 1 | Host-session API |
| StartScenes | Canvas | 1 | Frontend navigation/view contract |

`Managers` is the highest-value decomposition target: it is coupled to eight other roots, including both presentation and session/network roots. `Canvas` is also a composition root with direct links to gameplay, camera, audio, application and network owners. Neither root should be moved wholesale.

## Canvas subtree crossings

The property-level field audit resolves **26 unique directed subtree pairs and 52 candidate edges** (including `<CanvasRoot>` as the source owner). This audit concerns the unchanged `level0/Canvas` hierarchy; the refreshed exact scene graph also regenerates the complete Canvas-to-root index, including Boot's loader. The 26/52 figure is the script-owned cross-subtree field subset, not the total number of serialized hierarchy edges. Use the instance-level CSVs for migration decisions.

| Source subtree | Target subtree | Candidate edges | Migration concern |
|---|---|---:|---|
| `<CanvasRoot>` | BackPanel | 1 | `IUIFocusOverlay` adapter owns activation/sibling order; BackPanel remains an inactive Canvas child |
| `<CanvasRoot>` | Battle | 8 | Root UI manager directly owns battle controls |
| `<CanvasRoot>` | Chatbox | 2 | Chat presentation/session contract |
| `<CanvasRoot>` | CodeButton | 1 | Relay join-code presentation |
| `<CanvasRoot>` | ConfirmPanel | 1 | Shared dialog presenter |
| `<CanvasRoot>` | CreatePanel | 1 | Custom-content editor presenter |
| `<CanvasRoot>` | HostGameC | 1 | LAN host form root, owned by `MultiplayerConnectionFormsAdapter` |
| `<CanvasRoot>` | HostGameC/HostGame/HostIPInputField(TMP) | 1 | Exact LAN host address input binding |
| `<CanvasRoot>` | HostGameC/HostGame/HostPassInputField(TMP) | 1 | Exact LAN host password input binding |
| `<CanvasRoot>` | HostGameC/HostGame/HostPortInputField(TMP) | 1 | Exact LAN host port input binding |
| `<CanvasRoot>` | HostGameOnline | 1 | Relay host form root, owned by `MultiplayerConnectionFormsAdapter` |
| `<CanvasRoot>` | HostGameOnline/HostGame/HostPassInputField(TMP) | 1 | Exact Relay host password input binding |
| `<CanvasRoot>` | Inicio | 1 | Main menu/gameplay input binding |
| `<CanvasRoot>` | JoinGameLoc | 1 | LAN join form root, owned by `MultiplayerConnectionFormsAdapter` |
| `<CanvasRoot>` | JoinGameLoc/JoinGame/JoinIPInputField(TMP) | 1 | Exact LAN join address input binding |
| `<CanvasRoot>` | JoinGameLoc/JoinGame/JoinPassInputField(TMP) | 1 | Exact LAN join password input binding |
| `<CanvasRoot>` | JoinGameLoc/JoinGame/JoinPortInputField(TMP) | 1 | Exact LAN join port input binding |
| `<CanvasRoot>` | JoinGameOnline | 1 | Relay join form root, owned by `MultiplayerConnectionFormsAdapter` |
| `<CanvasRoot>` | JoinGameOnline/JoinGame/JoinCodeInputField(TMP) | 1 | Exact Relay join-code input binding |
| `<CanvasRoot>` | JoinGameOnline/JoinGame/JoinPassInputField(TMP) | 1 | Exact Relay join password input binding |
| `<CanvasRoot>` | MoreOption | 1 | Settings presenter |
| `<CanvasRoot>` | OpenChatBtn | 1 | Chat open/close action |
| `<CanvasRoot>` | OutChatView | 1 | Chat output presenter |
| `<CanvasRoot>` | SetPanel | 1 | Pause/settings presenter |
| `<CanvasRoot>` | logPanel | 1 | Shared notification/dialog presenter |
| SetPanel | MoreOption | 19 | Settings panel is coupled to pause/continue UI; extract settings state/actions |

## Ambiguous field bindings that block safe moves

These are not safe to resolve by object name alone:

- Resolved in applied migration batch 9: LAN and Relay host password fields now have separate exact component references in `MultiplayerConnectionFormsAdapter` (`1570423566` and `1100387161`).
- Resolved in applied migration batch 9: LAN and Relay join password fields now have separate exact component references in `MultiplayerConnectionFormsAdapter` (`112486459` and `705957819`).
- `Battle/SeedChooser/StartButton.StartText` and `Battle/ZombieChooser/StartButton.StartText` each match six candidate text objects.
- `Battle/PlayerList/PlayerShow` fields `State`, `MapSprite`, `nameText` and `GridSeletorName` match multiple player-show objects and, for names, multiplayer selector objects.
- `CreatePanel` fields `SelectedGridText`, `SelectedGridText2`, `EntityNameText`, `MapNameInput` and `MapBriefInput` match multiple editor panels/fields.
- `SetPanel.ContinueText` matches a broad set of unrelated labels; `ContinueText2`, `LightningBt`, `FrameDisplayBt` and `QuickChat1` also cross subtree boundaries.
- `LevelSelector.Title`, `AdventureText` and `LevelDisPlay` fields have broad same-name candidates.
- TMP_InputField internal `m_TextComponent`/`m_Placeholder` fields naturally repeat names; they must be resolved by component fileID/instance, not global name search.

The ambiguity rows are recorded in `40-canvas-script-field-dependency-audit.csv` with source component, property path, target candidate paths/fileIDs and match status. Before moving any of these groups, add an explicit instance-level binding inventory and verify component fileIDs against `43-scene-component-fileid-index.csv` and `44-scene-unityevent-exact-index.csv`.

## Target ownership and extraction contracts

Los bindings exactos por componente de `Managers` y la raíz persistente `GameManager`, incluidos sus fileIDs actuales y los contratos que deben sustituirlos, están en `SCENE_REBUILD_COMPONENT_BINDINGS.md` y los CSV 50–52. El puerto de clima se registra en `54-weather-presentation-port-bindings.csv`; el adaptador combinado de efectos globales/PvP está en `55-sky-manager-gameplay-port-bindings.csv`; el overlay se registra en `56-ui-focus-overlay-port-bindings.csv`; y los formularios multiplayer en `58-multiplayer-connection-forms-bindings.csv` más el mapa de migración de Unity. No usar los nombres de componentes de la matriz como reemplazo del binding exacto.

El primer límite de contenido de `Managers` ya se extrajo: `NormalSprite` conserva su componente y API de lectura, pero los recursos viven en `NormalSpriteCatalog`. El grafo exacto registra un solo binding `NormalSprite.catalog`; los 75 asset references se verifican en el mapa de migración del catálogo. El acceso de `LVManager` al roster también se movió a `IBattlePlayerRosterPresentation`; el único binding al `BattlePlayerList` ahora está en el adaptador del root `Canvas` (informe 53). El ciclo concreto `SkyManager`↔`Timetable` se sustituyó por `IWeatherPresentation`/`IWeatherStateProvider`; el adaptador de clima vive en `Canvas` (informe 54). `SkyManager` ahora conserva un solo binding de gameplay hacia `SkyManagerGameplayPortsAdapter`, que es owner de los targets concretos `GobalEffManager` y `PvPSelector` (informe 55). `UIManager` ya no conserva la referencia a BackPanel; `UIFocusOverlayAdapter` la posee y expone `IUIFocusOverlay`, sin cambiar los métodos públicos que llama `Adventure` (informe 56). `MultiplayerUI` ya no serializa raíces ni TMP_InputFields ni accede directamente a servicios de red: consume `MultiplayerConnectionFormsAdapter` y `MultiplayerSessionService` mediante contratos (informe 58). `GameManager` dejó de depender de `SelectMap`/`MapStoneBase`: consume `IMapSeriesSelectionContext`, con el componente `SelectMap` y los dos MapStoneBase originales intactos; las 534 dependencias de los diez scripts Managers están en el reporte 52.

| Current owner | Destination responsibility | Contract to introduce before moving |
|---|---|---|
| GameManager | CoreServices / application | `IProfileSession`, `ISettingsStore`, `IProgressStore`, `IStatisticsService`; no UI references in persistent service |
| Managers + MapManager + LV/LVManager | GameplayWorld | `ILevelSession`, `IWorldMap`, `IGridQuery`, `IWaveDirector`, `IActorRegistry` |
| Canvas + its subtrees | Frontend and GameplayHUD | Presenter/view-model ports; actions/events rather than serialized references to managers/camera/network components |
| MultiplayerScene + ServerOnlineHost/Client | MultiplayerSession | `IMultiplayerSession`, `INetworkAuthority`, transport/session lifecycle and protocol DTOs |
| AudioManager | CoreServices | `IAudioService` commands/events; no UI-owned audio object lifecycle |
| Main Camera + GobalLight + Lightning | GameplayWorld presentation | `ICameraRig`, `IWorldLighting`, `IWeatherPresentation` |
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

On 2026-12-14, `LVManager` stopped owning a direct serialized `BattlePlayerList` reference. It now consumes `IBattlePlayerRosterPresentation` through `BattlePlayerRosterPresentationRegistry`; `BattlePlayerListPresentationAdapter` on the always-active `Canvas` root owns the exact reference to the inactive `Canvas/Battle/PlayerList` object and preserves activation-before-load behavior. The unused `LVManager.FlagMeterui` field was removed (no code reads); existing `FlagMeter.Instance` calls remain. The Editor migration preserved LVManager fileID `5454`, BattlePlayerList fileID `5914` and Canvas root fileID `914`, and assigned adapter component fileID `196579828`. Current cross-root graph: 21 pairs/73 edges (two former LVManager-to-Canvas edges removed); current Managers bindings: 21. This port still needs Play Mode and real PvP host/client verification.

## Applied migration batch 4: StatsRecorder

On 2026-12-14, statistics mutation was extracted from the inactive StatisticsPage component into the static `StatsRecorder` service. It writes directly to the active profile's `StatsAcvSave`, initializes list capacity, preserves saturating arithmetic and achievement thresholds, and leaves `StatsManager` as the UI presenter/compatibility facade. All 22 gameplay write callsites now use `StatsRecorder`; `GameManager` also initializes capacity without waiting for the view. Both `SkyManager.statsManager` and `GameManager.StatsManager` were removed from the scene while preserving SkyManager fileID `5456`, GameManager fileID `1776070181` and StatsManager fileID `5721`. The current graph is 21 cross-root pairs/71 edges; Managers has 20 serialized bindings and GameManager has 5. Migration and Unity audit pass, but profile-switch/stat persistence and achievement thresholds still require Play Mode tests.

## Applied migration batch 5: weather presentation/state ports

On 2026-12-14, the concrete `SkyManager.timetable` and `Timetable.skyManager` cycle was removed. `SkyManager` now implements `IWeatherStateProvider` and registers through `WeatherStateRegistry`; `Timetable` reads the weather state contract instead of holding a concrete world-manager reference. `SkyManager` consumes `IWeatherPresentation` through the serialized `MonoBehaviour` port, implemented by `WeatherPresentationAdapter` on the always-active `Canvas` root; the adapter owns the existing inactive `Canvas/Battle/Timetable` reference. `LV.cs` now calls `SkyManager.UpdateWeatherReport()` rather than reaching through the concrete Timetable field. Existing SkyManager fileID `5456`, Timetable `6193`, Canvas root `914` and all previous adapter IDs are preserved; new weather adapter fileID is `196579829`. Current graph: 21 cross-root pairs/70 edges; `Managers` remains at 20 serialized bindings. The adapter and registry compile and the Editor migration save/reopen passed; Python suite 154/154 PASS and `git diff --check` PASS. Weather visuals, activation ordering and scene-transition behavior still require Play Mode validation.

## Applied migration batch 7: Canvas-owned SkyManager gameplay ports and global effect state query

On 2026-12-14, the two concrete targets formerly serialized on `SkyManager` (`GobalEffManager` and `PvPSelector`) were moved under one `SkyManagerGameplayPortsAdapter` on the `Canvas` root. `SkyManager` now owns only one `gameplayPortsComponent` reference and consumes `IGlobalEffectPresentation` plus `IPvpTeamResolver`; the adapter owns the exact component references to `GobalEffManager` fileID `5086` and `PvPSelector` fileID `6292`. SkyManager `5456`, Canvas root `914`, both targets and the existing weather adapter `196579829` are unchanged; the new adapter is fileID `196579830`. Its `IsReady` guard preserves the previous missing-PvP-selector behavior. The Editor migration saves/reopens `level0` and verifies all four GlobalObjectIds.

The separate read-only `IGlobalEffectState` contract and `GlobalEffectStateRegistry` now let six plant/zombie gameplay queries read active effects without `GobalEffManager.Instance`; the manager still owns `CurrEffects` and remains the UI presenter/state provider, so effect-state ownership is not yet fully extracted. It registers on enable and unregisters on disable/destroy, matching the `Canvas/Battle` lifecycle. The unused `PlantBase.ResetSpeedRate` query whose result was discarded was removed. Current graph: 21 cross-root pairs/69 edges; Managers has 19 exact bindings (SkyManager 18 + NormalSprite catalog 1), GameManager has 5. The new exact report is `55-sky-manager-gameplay-port-bindings.csv`. Unity migration and ProjectAuditRunner pass; Play Mode PvP/effect timing and scene-transition behavior remain pending.

## Applied migration batch 8: BackPanel focus overlay port

On 2026-12-14, `UIManager` stopped serializing the `UIBackground` GameObject and `UIBackgroundImage` field. Its `focusOverlayComponent` points to `UIFocusOverlayAdapter` on the `Canvas` root (component `196579831`), implementing `IUIFocusOverlay`; the adapter owns the existing `Canvas/BackPanel` GameObject `1243`. `UIManager.OpenAndFocusUI(bool)` and `CloseUI()` remain public facades, and `Adventure` remains their only external caller. The previous image field was null and stays null on the adapter. BackPanel RectTransform `4676`, CanvasRenderer `3666`, Image `4677`, parent Canvas transform `4458`, sprite GUID, color alpha, raycast, inactive state and sibling order were verified after scene save/reopen. No Animator or persistent UnityEvent exists on BackPanel. Exact report 56 and Editor migration map/summary record the port. The Canvas 17-pair/48-field subset is unchanged; the `<CanvasRoot> -> BackPanel` row in report 40 now identifies `UIFocusOverlayAdapter.overlayRoot` instead of the removed UIManager field. Play Mode transition/alpha/raycast verification remains pending.

## Applied migration batch 9: multiplayer connection forms and session service

On 2026-12-14, connection-form presentation, network-service access and client feedback were separated from the `MultiplayerUI` UnityEvent facade. `MultiplayerConnectionFormsAdapter` on the existing Canvas root (component `196579834`) now owns the four original form roots and all nine original `TMP_InputField` references. `MultiplayerSessionService` on Canvas (component `196579833`) owns LAN/Relay start, join, leave, public-IP lookup and cancellation calls into the existing `GameManager`, `OnlineNetworkServer`, `OnlineNetworkClient`, NGO and Unity Services. `MultiplayerConnectionFeedbackAdapter` on Canvas (component `196579835`) bridges the existing `UIManager.LogPanel` to the multiplayer UI through `IMultiplayerConnectionFeedback`; `OnlineNetworkClient` now raises connection/message/confirm events and no longer references `UIManager` or `MultiplayerUI`. `MultiplayerUI` (component `196579827`) consumes `IMultiplayerConnectionForms`, `IMultiplayerSessionService`, `IMultiplayerConnectionFeedback` and the existing `IMultiplayerCodePresentation`; it retains the eight persistent Button UnityEvent targets and public entrypoint names.

The four original form roots, every descendant GameObject/component, all TMP internal references, and their activeSelf state were compared before and after scene save/reopen. Nine TMP inputs remain distinct and retain their exact original component fileIDs. The former duplicate-name ambiguity between LAN and Relay password inputs is resolved with explicit component bindings. Four status TMP fields remain null because no status text objects exist in those form hierarchies; no visual elements, layout or hierarchy were invented. Default port `7777`, form reset behavior, field reads, status sink behavior and host-address non-overwrite behavior are covered in Preview Scene tests.

The form adapter's explicit serialized owners are `localHostRoot`, `localHostAddressInput`, `localHostPortInput`, `localHostPasswordInput`, `localJoinRoot`, `localJoinAddressInput`, `localJoinPortInput`, `localJoinPasswordInput`, `relayHostRoot`, `relayHostPasswordInput`, `relayJoinRoot`, `relayJoinCodeInput` and `relayJoinPasswordInput`. The separate LAN/Relay password properties no longer rely on same-name discovery.

Relay UI operations now reject duplicate clicks, invalidate pending work on navigation/disable, and ignore stale completions. `OnlineNetworkClient.JoinRelayGame` checks an operation generation after each asynchronous Unity Services/Relay allocation await; cancellation shuts down a client started by an obsolete operation and prevents a late allocation from starting a new one. The session service returns explicit results for LAN/Relay starts and joins. The failed code-presentation path closes the new host rather than leaving an inaccessible session.

The session contract is complete with `ConnectionEstablished`, `ConnectionMessageRequested` and `ConnectionConfirmRequested`. `OnlineNetworkClient` raises them from its real success, server-rejection/disconnect and timeout paths; `MultiplayerSessionService` forwards the exact payloads. Preview Scene integration invokes the actual connection-established, server-rejection and timeout producers and verifies exactly-once forwarding. The service guards subscriptions by active state and client identity, removes handlers on disable, clears its cached destroyed-client reference, and the client releases its managed event invocation lists in `OnDestroy`. Disabling the service aborts pending public-IP HTTP, Relay host allocation and client-only join handshakes; post-await guards close a host or cancel a client if the service became inactive before completion, without shutting down established sessions.

Public-IP lookup now belongs entirely to `MultiplayerSessionService`: it owns the `UnityWebRequest`, generation invalidation and `Abort()` path. `MultiplayerUI` only coordinates the coroutine and calls the service cancellation contract when navigation invalidates the view. A disabled service fails before starting HTTP. The four null status TMP bindings remain deliberate; error feedback uses the existing LogPanel and no new visual objects were introduced.

The Editor migration compared all form subtree GlobalObjectIds and the eight persistent Button UnityEvents before/after save/reopen. `ProjectAuditRunner` now validates the serialized form/service references, Button/Image/TMP code-presentation binding, exact component IDs and Preview Scene integration cases. The exact ownership report is `58-multiplayer-connection-forms-bindings.csv`; the Unity map/summary are `MultiplayerConnectionArchitecture-migration-map.csv` and `MultiplayerConnectionArchitecture-migration-summary.md`. The Canvas script-owned subtree field graph is now 26 pairs/52 edges because the previously name-ambiguous password fields are represented by their exact, separate component references. No prefab contained `MultiplayerUI`; no prefab or hierarchy was moved.

Unity Editor 2022.3.62f3 full-project validation and Preview Scene smoke tests pass; the scene SHA-256 remained unchanged during the read-only audit. The Preview Scene explicitly toggles service enabled state and invokes the lifecycle callbacks because edit-mode preview does not execute ordinary Play Mode lifecycle; it also invokes the client destruction cleanup directly. These tests do not substitute for runtime Play Mode ordering. The full Python suite passes 205/205. No live Relay service, LAN session, standalone Player build or gameplay connection was run. Actual Play Mode connection/disconnection, profile state and visual status feedback remain unverified; the current scene has no status text targets.

## Superseded intermediate implementation

The direct `SkyManager` fields for `GobalEffManager` and `PvPSelector` described in the intermediate batch 6 were consolidated into the Canvas-owned `SkyManagerGameplayPortsAdapter` in batch 7. Use batch 7 and report 55 as the authoritative current design; do not reintroduce the direct serialized fields.
