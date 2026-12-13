# Scene rebuild dependency matrix

Generated from the current scene-reference indexes for `Assets/Scenes/Boot.unity` and `Assets/Scenes/level0.unity` (13-12-2026). This matrix is a migration gate, not a move script. Source evidence: `AuditReports/40-canvas-script-field-dependency-audit.csv`, `41-canvas-cross-subtree-dependency-summary.csv`, `45-scene-object-reference-edges.csv`, `46-scene-root-dependency-summary.csv` and `47-canvas-subtree-exact-dependency-summary.csv`.

## Root-to-root dependencies

The current graph contains **21 directed cross-root pairs and 75 serialized edges**. Every listed edge is within `level0.unity`; the static graph found zero cross-scene edges between Boot and level0. Self-edges are excluded from this table.

| Source root | Target root | Edges | Required boundary before migration |
|---|---|---:|---|
| Canvas | AudioManager | 1 | Audio port/service; no scene-root reference |
| Canvas | GameManager | 7 | Application/session facade; UI must consume profile/session state via ports |
| Canvas | Main Camera | 5 | Camera presentation/input port; avoid direct camera owner refs from UI root |
| Canvas | Managers | 8 | Gameplay-session API; do not make UI depend on the manager aggregate |
| Canvas | MultiplayerScene | 17 | Multiplayer presentation/session contract, separate from battle HUD |
| Canvas | ServerOnlineClient | 1 | Network-client session facade, not a direct UI component reference |
| Canvas | ServerOnlineHost | 1 | Network-host session facade, not a direct UI component reference |
| Canvas | StartScenes | 1 | Navigation/scene-transition port |
| CustomScence | Canvas | 2 | Custom-content editor presenter contract |
| GameManager | Canvas | 5 | Remove direct view ownership from persistent profile/application service |
| GameObject | MultiplayerScene | 8 | Identify exact runtime owner and replace cross-root serialized link with session API |
| Managers | AudioManager | 1 | Audio service interface |
| Managers | Canvas | 6 | Remove manager-to-view coupling; publish state/events |
| Managers | GameManager | 1 | Application/profile port |
| Managers | GobalLight | 1 | World-lighting service |
| Managers | Lightning | 1 | Weather/effect service |
| Managers | Main Camera | 5 | Camera/world-view port |
| Managers | MapManager | 1 | World-map/grid interface |
| Managers | MultiplayerScene | 1 | Multiplayer-session authority boundary |
| Managers | ServerOnlineHost | 1 | Host-session API |
| StartScenes | Canvas | 1 | Frontend navigation/view contract |

`Managers` is the highest-value decomposition target: it is coupled to eight other roots, including both presentation and session/network roots. `Canvas` is also a composition root with direct links to gameplay, camera, audio, application and network owners. Neither root should be moved wholesale.

## Canvas subtree crossings

The property-level field audit currently resolves **17 unique directed subtree pairs and 48 candidate edges** (including `<CanvasRoot>` as the source owner). This is a more precise current count than the earlier coarse 12-crossing summary; use the rows below and the source CSV for migration decisions.

| Source subtree | Target subtree | Candidate edges | Migration concern |
|---|---|---:|---|
| `<CanvasRoot>` | BackPanel | 1 | Global background/presentation lifetime |
| `<CanvasRoot>` | Battle | 8 | Root UI manager directly owns battle controls |
| `<CanvasRoot>` | Chatbox | 2 | Chat presentation/session contract |
| `<CanvasRoot>` | CodeButton | 1 | Relay join-code presentation |
| `<CanvasRoot>` | ConfirmPanel | 1 | Shared dialog presenter |
| `<CanvasRoot>` | CreatePanel | 1 | Custom-content editor presenter |
| `<CanvasRoot>` | HostGameC | 3 | LAN host form and input binding |
| `<CanvasRoot>` | HostGameOnline | 1 | Relay host form and input binding |
| `<CanvasRoot>` | Inicio | 1 | Main menu/gameplay input binding |
| `<CanvasRoot>` | JoinGameLoc | 3 | LAN join form and input binding |
| `<CanvasRoot>` | JoinGameOnline | 2 | Relay join form and input binding |
| `<CanvasRoot>` | MoreOption | 1 | Settings presenter |
| `<CanvasRoot>` | OpenChatBtn | 1 | Chat open/close action |
| `<CanvasRoot>` | OutChatView | 1 | Chat output presenter |
| `<CanvasRoot>` | SetPanel | 1 | Pause/settings presenter |
| `<CanvasRoot>` | logPanel | 1 | Shared notification/dialog presenter |
| SetPanel | MoreOption | 19 | Settings panel is coupled to pause/continue UI; extract settings state/actions |

## Ambiguous field bindings that block safe moves

These are not safe to resolve by object name alone:

- `MultiplayerUI.hostPasswordInput` and `relayHostPasswordInput` both match LAN and Relay `HostPassInputField(TMP)` objects.
- `MultiplayerUI.joinPasswordInput` and `relayJoinPasswordInput` both match LAN and Relay `JoinPassInputField(TMP)` objects.
- `Battle/SeedChooser/StartButton.StartText` and `Battle/ZombieChooser/StartButton.StartText` each match six candidate text objects.
- `Battle/PlayerList/PlayerShow` fields `State`, `MapSprite`, `nameText` and `GridSeletorName` match multiple player-show objects and, for names, multiplayer selector objects.
- `CreatePanel` fields `SelectedGridText`, `SelectedGridText2`, `EntityNameText`, `MapNameInput` and `MapBriefInput` match multiple editor panels/fields.
- `SetPanel.ContinueText` matches a broad set of unrelated labels; `ContinueText2`, `LightningBt`, `FrameDisplayBt` and `QuickChat1` also cross subtree boundaries.
- `LevelSelector.Title`, `AdventureText` and `LevelDisPlay` fields have broad same-name candidates.
- TMP_InputField internal `m_TextComponent`/`m_Placeholder` fields naturally repeat names; they must be resolved by component fileID/instance, not global name search.

The ambiguity rows are recorded in `40-canvas-script-field-dependency-audit.csv` with source component, property path, target candidate paths/fileIDs and match status. Before moving any of these groups, add an explicit instance-level binding inventory and verify component fileIDs against `43-scene-component-fileid-index.csv` and `44-scene-unityevent-exact-index.csv`.

## Target ownership and extraction contracts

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
- Unity Editor batch audit: 656 components inspected in the four moved roots, 0 Missing Scripts, Build Settings enabled, migration failures 0. Python suite: 124/124 PASS. Play Mode and visual behavior remain unverified.

This batch is only the first reusable frontend boundary. It does not extract the shared `Canvas` root, `Managers`, `GameManager`, MultiplayerSession, world/camera services or the ambiguous Canvas subtrees. Those groups still require instance-level component bindings and explicit ports before migration. The root graph above is the pre-migration baseline; regenerate it after any subsequent scene/code changes before choosing another batch.
