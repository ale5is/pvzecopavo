# PvZ full project audit

Generated UTC: 2026-12-29T23:50:09.3403939Z
Unity: 2022.3.62f3
Read-only: yes. No project assets are modified.

## Inventory
- MonoScripts: 1071
- AnimationClips: 416
- AnimatorControllers: 155
- Prefabs: 250
- Materials: 167
- Shaders: 56
- Scenes: 18

## Script static index
- C# files indexed: 1071
- Static index includes declarations, Unity lifecycle callbacks, reflection, dynamic dispatch and serialization attributes.

- Animation clips inspected for AnimationEvents: 416

- Animator controller layers, states, blend-tree motions, transitions and conditions indexed: 155

- SWF prefab-load guard: inactive temporary singleton installed to prevent Edit Mode callbacks from creating extra prefab roots.
- Prefabs traversed with component and serialized-reference inspection: 250

- Scenes opened and traversed: 18

## FrontendCatalog additive scene migration
- Two service roots remain in FrontendCatalog; StartScenes and Mailbox_table share FrontendStart, while CustomScence, AlmanacScence, StoreScence and AwardScene each have dedicated scenes: PASS.
- Components inspected across FrontendCatalog and five dedicated frontend scenes: 960; Missing Scripts: 0.
- FrontendCatalog is enabled in Build Settings: PASS.
- FrontendStart is enabled in Build Settings: PASS.
- FrontendAlmanac and FrontendStore are enabled for lazy additive loading: PASS.
- FrontendCustom is enabled for lazy additive loading: PASS.
- FrontendAward is enabled for lazy victory presentation: PASS.
- 1,315 persistent fileIDs, 3 transient MeshFilters and 1,657 serialized references verified across disk reload: PASS.
- Runtime additive loader and GameManager startup gate: PASS.
- FrontendCatalog migration failures: 0.

- Materials mapped to shader assets, render queue and enabled keywords: 167

- Shader source files indexed for GrabPass/URP opaque texture/stencil/blend/ZWrite patterns: 56

## TextMesh Pro Resources
- TMP Settings resolves its default font, emoji sprite asset and style sheet: PASS.
- TMP font asset Assets/Font/SmileySans-Oblique SDF.asset material resolves to Assets/TextMesh Pro/Shaders/TMP_SDF.shader: PASS.
- TMP font asset Assets/Resources/fonts & materials/LiberationSans SDF - Fallback.asset material resolves to Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader: PASS.
- TMP font asset Assets/Resources/fonts & materials/LiberationSans SDF.asset material resolves to Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader: PASS.
- TMP font asset Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset material resolves to Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader: PASS.
- TMP font asset Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset material resolves to Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader: PASS.
- TMP sprite asset Assets/Resources/sprite assets/EmojiOne.asset material resolves to Assets/TextMesh Pro/Shaders/TMP_Sprite.shader: PASS.
- TMP sprite asset Assets/TextMesh Pro/Resources/Sprite Assets/EmojiOne.asset material resolves to Assets/TextMesh Pro/Shaders/TMP_Sprite.shader: PASS.
- TMP shader TextMeshPro/Mobile/Distance Field imports and declares GLES2 target 2.0: PASS.
- TMP shader TextMeshPro/Sprite imports and declares GLES2 target 2.0: PASS.
- Current TMP_Settings, 5 TMP_FontAsset(s) and 2 TMP_SpriteAsset(s) load: PASS.

## Build Settings scenes
- [enabled] Assets/Scenes/Boot.unity
- [enabled] Assets/Scenes/level0.unity
- [enabled] Assets/Scenes/FrontendCatalog.unity
- [enabled] Assets/Scenes/Multiplayer.unity
- [enabled] Assets/Scenes/WorldLighting.unity
- [enabled] Assets/Scenes/CoreServices.unity
- [enabled] Assets/Scenes/WorldRuntime.unity
- [enabled] Assets/Scenes/GameplayWorld.unity
- [enabled] Assets/Scenes/GameplayEffects.unity
- [enabled] Assets/Scenes/CameraPresentation.unity
- [enabled] Assets/Scenes/GameplayUI.unity
- [enabled] Assets/Scenes/FrontendStart.unity
- [enabled] Assets/Scenes/FrontendAlmanac.unity
- [enabled] Assets/Scenes/FrontendStore.unity
- [enabled] Assets/Scenes/FrontendCustom.unity
- [enabled] Assets/Scenes/FrontendAward.unity

## URP Renderer2D configuration
- CameraPresentation gameplay camera selects Renderer2DData index 1: PASS.
- Six quality pipelines share the same secondary Renderer2DData; UniversalRenderer remains default: PASS.

## JsonUtility DTO round-trip tests
- Strict JsonUtility round-trip gate: every public field in each of the 28 network DTOs is populated with a non-default fixture and compared after deserialization.
- ReConnectInfo: PASS; payload={"isWait":true,"names":["audit-2","audit-3"]}
- PvPTeamList: PASS; payload={"red":["audit-2","audit-3"],"blue":["audit-3","audit-4"]}
- PrivateChatMsg: PASS; payload={"PlayerName":"audit-3","content":"audit-4"}
- PlayerMap: PASS; payload={"PlayerName":"audit-4","Pos":{"x":7.5,"y":12.25}}
- FallHailSpawn: PASS; payload={"type":42,"pos":{"x":8.5,"y":13.25},"scale":8.25}
- CardSpawn: PASS; payload={"OnlineId":43,"spawnType":1,"cardType":{"plantType":1,"zombieType":1},"SpaPos":{"x":11.5,"y":16.25},"TwoFloat":{"x":12.5,"y":17.25}}
- ClickedSun: PASS; payload={"OnlineSunId":44,"FlyPos":true,"pos":{"x":11.5,"y":16.25}}
- JoinTeamApply: PASS; payload={"isRed":true}
- ConnectInfo: PASS; payload={"msg":"audit-9"}
- PlayerInfo: PASS; payload={"VersionCode":"audit-10","Name":"audit-11","CmdEnable":true,"Heartbeat":true,"ReCntCode":51,"Password":"audit-15","AuthProtocolVersion":53,"ReconnectToken":"audit-17"}
- LoadLVBag: PASS; payload={"LoadType":48,"LvName":"audit-12","LvId":50,"LvSeed":51,"ReCntCode":52,"ReconnectToken":"audit-16","CardNumList":[54,55],"NameList":["audit-18","audit-19"],"dayBgm":1,"nightBgm":1,"BoolTypes":[true,true],"BankType":1,"SeedBankType":1,"LoadMapTypes":[1,1],"LvSpStates":[1,1],"ZTypesSplit":[63,64],"ZombieTypes":[1,1]}
- OnlinePlayerInfo: PASS; payload={"HostPlayer":{"VersionCode":"audit-12","Name":"audit-13","CmdEnable":true,"Heartbeat":true,"ReCntCode":53,"Password":"audit-17","AuthProtocolVersion":55,"ReconnectToken":"audit-19"},"players":[{"VersionCode":"audit-13","Name":"audit-14","CmdEnable":true,"Heartbeat":true,"ReCntCode":54,"Password":"audit-18","AuthProtocolVersion":56,"ReconnectToken":"audit-20"},{"VersionCode":"audit-14","Name":"audit-15","CmdEnable":true,"Heartbeat":true,"ReCntCode":55,"Password":"audit-19","AuthProtocolVersion":57,"ReconnectToken":"audit-21"}],"ReconnectToken":"audit-14"}
- SlotMchBag: PASS; payload={"num":50,"mapPos":{"x":16.5,"y":21.25},"card":{"otherType":52,"plantType":1,"zombieType":1}}
- SynGrid: PASS; payload={"GridPos":{"x":16.5,"y":21.25},"isHave":true,"SynCode":[53,54]}
- AddCardBag: PASS; payload={"CardTypes":[{"plantType":1,"zombieType":1},{"plantType":1,"zombieType":1}]}
- SelectCard: PASS; payload={"isBack":true,"noAnim":true,"PlayerName":"audit-18","plantType":1,"zombieType":1,"cardId":58}
- VaseSpawn: PASS; payload={"OnlineId":54,"vaseType":{"PlaceX":55,"plantType":1,"zombieType":1},"GridPos":{"x":21.5,"y":26.25}}
- PortalSpawn: PASS; payload={"OnlineId":55,"type":56,"Pos":[{"x":22.5,"y":27.25},{"x":23.5,"y":28.25}]}
- WaitReconnectBag: PASS; payload={"names":["audit-19","audit-20"]}
- TimetableSyn: PASS; payload={"type":1,"WeSc":58,"type2":1,"WeSc2":60}
- SpectList: PASS; payload={"names":["audit-21","audit-22"]}
- PvPModeSyn: PASS; payload={"Mode":1}
- FlagMeterSyn: PASS; payload={"Type":60,"SpTxt":"audit-24","FillA":26.25,"FlagPos":[27.25,28.25]}
- MeltSpawn: PASS; payload={"Type":61,"line":62,"Pos":{"x":28.5,"y":33.25}}
- GetAcvment: PASS; payload={"acv":1}
- JoinSpecApply: PASS; payload={"isJoin":true}
- SelectPrepare: PASS; payload={"PlayerName":"audit-27","isPrepare":true}
- SynBooty: PASS; payload={"isSpawn":true,"pos":{"x":31.5,"y":36.25},"info1":"audit-30","info2":"audit-31","info3":"audit-32","BootyPlant":1,"sprite":1}
- DTO tests: 28; failures: 0; serializable failures: 0.

## LoadLVBag preflight validation
- valid regular level payload: PASS
- valid special-mode payload with no regular zombie splits: PASS
- null payload: PASS; LoadLVBag es null.
- non-start LoadType: PASS; LoadLVBag.LoadType no corresponde a un inicio de nivel.
- missing player list: PASS; LoadLVBag no contiene las listas de jugadores y cartas.
- negative card count: PASS; CardNumList contiene una cantidad negativa.
- incomplete BoolTypes: PASS; BoolTypes debe contener las cuatro opciones de nivel.
- empty map enum: PASS; LoadMapTypes contiene un mapa desconocido o vacío.
- negative zombie split: PASS; ZTypesSplit contiene una longitud inválida.
- unknown zombie enum: PASS; ZombieTypes contiene un tipo de zombi desconocido.
- unknown bank enum: PASS; LoadLVBag contiene un tipo de banco desconocido.
- duplicate player identity: PASS; NameList contiene identidades duplicadas.
- overlong player identity: PASS; NameList contiene un nombre vacío o demasiado largo.
- invalid reconnect token alphabet: PASS; ReconnectToken contiene caracteres no válidos.
- custom content sentinel level id: PASS
- Total cases: 15; failures: 0.

## Windows legacy storage migration service
- copy verifies saves/custom and preserves source: PASS
- conflicts are preserved and manifest is idempotent: PASS
- incomplete migration can retry to complete without losing source: PASS
- interrupted orphan temp is retained while retry uses unique temp: PASS
- exclusive lock prevents concurrent migration: PASS
- directory junction is rejected without following target: PASS
- legacy root ancestor junction is rejected before copying: PASS
- persistent root ancestor junction is rejected before creating destination: PASS
- Total service cases: 8; failures: 0; skips: 0.

## LAN and Relay legacy UDP transport configuration
- LAN client uses direct UDP without certificate prerequisites: PASS
- LAN host uses direct UDP without certificate prerequisites: PASS
- Relay host/client select UDP: PASS
- Total UDP transport configuration cases: 3; failures: 0.

## FTRuntime generated mesh lifetime test
- DestroyImmediate(asset) released the generated frame mesh: PASS.

- DTO round-trip failures (strict gate): 0; serializable DTO failures: 0.
- LoadLVBag validation failures: 0.
- Windows storage migration service failures: 0; skipped environment-dependent cases: 0.
- LAN/Relay UDP transport configuration failures: 0.
- FrontendCatalog migration failures: 0.
- FTRuntime generated-mesh cleanup failures: 0.
- Renderer2D configuration failures: 0.
- TextMesh Pro resource failures: 0.
## Validation counters
- Missing scripts in inspected prefabs/scenes: 0
- Missing serialized object references: 2
- Animation events: 427
- Animation event function names without a matching indexed C# method: 0
- Persistent UnityEvent calls: 186
- Persistent UnityEvent calls with no matching public target method: 0
- Prefabs inspected: 250
- Prefabs expected: 250
- Scenes inspected: 18
- Scenes expected: 18
- SWF prefab-load guard ready: yes

Important: a matching method name is only a static candidate. Reflection, inherited/private methods, generated code, Unity message dispatch, and runtime wiring still require manual review and Play Mode validation.
