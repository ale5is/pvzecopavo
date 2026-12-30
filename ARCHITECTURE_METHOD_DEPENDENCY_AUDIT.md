# Auditoría dirigida de responsabilidades y dependencias

Fecha: 2026-12-12  
Rama: `refactor/architecture-audit`  
Snapshot de scripts runtime inspeccionado: `9a9f7b516df113146f6f5b21cf215d945f2e8fe2` (la rama actual llega a `66e2fc8fac0827f6c2bd670b222900ca575fa9f8`; los commits posteriores solo cambiaron auditoría/documentación/Editor runner, no scripts runtime).  
Alcance: lectura directa ampliada de 31 componentes/sistemas runtime y contraste con los mapas estáticos 16–28. No se modificó código de gameplay.

## 1. Criterio y límites

Esta revisión contrasta nombres de métodos, puntos de entrada Unity, singletons referenciados y búsquedas de componentes en el código fuente. Es más precisa que inferir responsabilidad por tamaño, pero todavía no es un grafo semántico completo: no resuelve sobrecargas, interfaces, virtual dispatch, delegates, eventos serializados, reflexión ni creación dinámica. Los CSV de auditoría siguen siendo índices de navegación, no prueba de ejecución.

Los conteos de métodos que siguen usan el índice de declaraciones del informe 17; las sobrecargas se cuentan por separado. En `OnlineNetworkServer.cs`, el parser cuenta 108 declaraciones de archivo, pero atribuye aproximadamente el tipo a la clase interna `MessageRateWindow`; el conteo de archivo es útil, la atribución de tipo no. Los conjuntos de singletons son símbolos `Tipo.Instance` encontrados textualmente, no llamadas necesariamente ejecutadas.

## 2. Inventario por componente

| Componente | Archivo | Bytes aprox. | Métodos del informe 17 | Callbacks Unity observados |
|---|---|---:|---:|---|
| GameManager | `Assets/Scripts/00_Core/GameManager.cs` | 65.674 | 45 | Awake, Start, OnApplicationPause, OnApplicationQuit |
| LVManager | `Assets/Scripts/01_Gameplay/World/LVManager.cs` | 87.480 | 55 | Awake |
| SeedBank | `Assets/Scripts/05_UI/SeedBank.cs` | 71.377 | 53 | Awake, Start, Update |
| ZombieManager | `Assets/Scripts/00_Core/ZombieManager.cs` | 79.413 | 55 | Awake, Start |
| OnlineNetworkServer | `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs` | 72.670 | 108 | Awake, OnApplicationQuit, OnDestroy |
| OnlineNetworkClient | `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs` | 47.273 | 56 | Awake, Update, OnDestroy |
| PlantBase | `Assets/Scripts/01_Gameplay/Plants/PlantBase.cs` | — | 99 | — |
| ZombieBase | `Assets/Scripts/01_Gameplay/Zombies/ZombieBase.cs` | — | 118 | Update |
| LV | `Assets/Scripts/01_Gameplay/World/LV.cs` | — | 142 | Awake |
| PlantManager | `Assets/Scripts/00_Core/PlantManager.cs` | — | 16 | Awake |
| MapManager | `Assets/Scripts/01_Gameplay/World/MapManager.cs` | — | 60 | Awake |
| PoolManager | `Assets/Scripts/01_Gameplay/World/PoolManager.cs` | — | 3 | — (singleton C#) |
| PlayerManager | `Assets/Scripts/03_Multiplayer/PlayerManager.cs` | — | 12 | Awake |
| CameraControl | `Assets/Scripts/00_Core/CameraControl.cs` | — | 13 | Awake, Update |
| UIManager | `Assets/Scripts/00_Core/UIManager.cs` | — | 22 | Awake, Start, Update, OnDestroy |
| StatsManager | `Assets/Scripts/00_Core/StatsManager.cs` | — | 9 | Awake, Start |
| ChatInput | `Assets/Scripts/03_Multiplayer/ChatInput.cs` | — | 29 | Awake, Update |
| CreatePanel | `Assets/Scripts/05_UI/CreatePanel.cs` | — | 83 | Awake, Start, Update |
| SkyManager | `Assets/Scripts/01_Gameplay/World/SkyManager.cs` | 53.242 | 36 | Awake, Start |
| Grid | `Assets/Scripts/01_Gameplay/World/Grid.cs` | 10.763 | 6 | — |
| MapBase | `Assets/Scripts/01_Gameplay/World/MapBase.cs` | 18.452 | 29 | — |
| CustomScence | `Assets/Scripts/02_StartScene/CustomScence.cs` | 806 | 7 | Awake, Start |
| LvItemManager | `Assets/Scripts/01_Gameplay/World/LvItemManager.cs` | 9.457 | 20 | Awake |
| MultiplayerUI | `Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs` | 15.982 | 25 | Awake |
| GameConf | `Assets/Scripts/00_Core/GameConf.cs` | 11.808 | 0 | ScriptableObject (no MonoBehaviour callbacks) |
| AudioManager | `Assets/Scripts/00_Core/AudioManager.cs` | 21.596 | 19 | Awake |
| SetPanel | `Assets/Scripts/05_UI/SetPanel.cs` | 25.342 | 52 | Awake, Start |
| SeedChooser | `Assets/Scripts/05_UI/SeedChooser.cs` | 13.996 | 20 | Awake, OnEnable, OnDisable, Update |
| AcvmentManager | `Assets/Scripts/05_UI/AcvmentManager.cs` | 13.270 | 10 | Awake |
| StoreGoods | `Assets/Scripts/02_StartScene/StoreGoods.cs` | 11.314 | 6 | Start, OnMouseEnter, OnMouseExit, OnMouseDown |
| Timetable | `Assets/Scripts/01_Gameplay/World/Timetable.cs` | 8.707 | 10 | Awake, Update |

Los métodos y tamaños se vuelven a calcular desde el código de esta revisión; si una clase usa archivos parciales, herencia o callbacks heredados, esta tabla no los atribuye automáticamente.

## 3. Responsabilidad observada y destino de extracción

### 3.1 GameManager

Métodos reconocidos por grupos:
- Persistencia atómica y recuperación: `TryWriteSaveFile`, `SaveUserProfile`, `TryReadUserProfile`.
- Perfil/rutas y contenido: `IsManagedProfileDirectory`, `IsCurrentProfileDirectory`, `GetCustomContentPath`, `IsValidProfileDirectory`, `IsManagedCustomContentFile`.
- Cifrado: `Encrypt`, `Decrypt`.
- Inicio y carga: `Awake`, `Start`, `InitializeStartup`, `TryLoadLastSave`, `TryLoadFirstAvailableSave`, `PrepareEmptySaveState`.
- Estadísticas/progreso: `LoadStatsAndAchievements`, `FirstLoadLvSeries`, `SaveSAInfo`, `GetLvSave`, `LoadLvInfo`, `SaveLvInfo`, `GetLvSaves`.
- Configuración: `LoadSetting`, `SaveSetting`.
- Contenido personalizado: guardar/cargar/borrar mapas y niveles, referencias y creación de mapas/niveles.

Dependencias singleton detectadas: SelectMap, ChooseSave, StatsManager, AcvmentManager, LevelSelector, ChatInput, PlayerManager, StartSceneManager, UIManager, SeedBank, GobalLight, SkyManager, LV, LVManager y AudioManager.

**Conclusión:** no es solo un SaveManager. Es una fachada global que combina arranque, datos de perfil, settings, progresión, contenido personalizado y efectos de presentación. La primera extracción segura es persistencia detrás de interfaces, manteniendo `GameManager.Instance` y las APIs actuales como adaptador. No mover cifrado ni cambiar nombres/rutas/formato de archivos en el mismo lote.

### 3.2 LVManager

Métodos reconocidos: `TryFinalizeLevelStart`, `WaitForBattleUI`, `StartPendingLevelActions`, `FailLevelStart`, `ReStartGame`, `StopLevelCoroutines`, `ResetScence`, `ResetLv`, `ZombieGameOver`, `GameOver2`, `OverPanelEvent`, `GameWin`, `StartRunLv`, callbacks de cámara/efectos, `OnAllZombieDeadAction`, `StartLastStand`, `RunLv`, `AutoStartNextWave`, `OnZombieDeadEvent`, `CheckNextWaveBtn`, `NextWaveBtnEvent`, `AutoNextWave`, `AllTime`, `ZombieNumChange`, `SumWeight`, `SettleLv`, `GoNextSubLv`, `GoNextSubLvRoutine`, `SkipRest`, `RestZombie`, `NextWave`.

Dependencias singleton detectadas: MapManager, LV, OnlineNetworkServer, GameManager, FlagMeter, SkipRestBtn, AudioManager, CameraControl, PvPSelector, LevelSelector, UIManager, AlmanacScence, GobalLight, PlayerManager, GoOtherMap, PlantManager, Timetable, SeedBank, SpectatorList, ZombieManager, SkyManager, CreatePanel, StartSceneManager, StatsManager, PoolManager, EffectPanel, LvItemManager, BigTitle, CobCannonTarget, Shovel, NextWaveBtn, AcvmentManager, SeedChooser, ZombieChooser, AwardScence, ChatInput, PlayerList y FadeEffPanel.

**Conclusión:** es el coordinador más acoplado de los seis. Mezcla máquina de estados, coroutines, oleadas, transiciones, fin de partida, cámara, HUD, sonido, estadísticas y multiplayer. Extraer primero una representación explícita de estado de sesión y un WaveDirector que reciba dependencias; dejar las llamadas UnityEvents/cámara/efectos detrás de adaptadores. No mover simultáneamente el orden de oleadas y la autoridad del servidor.

### 3.3 SeedBank

Métodos reconocidos: selección y consulta (`HaveSelect`, `ClickSelect`, `CancelSelect`, `GetPreCard`); construcción/actualización visual (`Start`, `Update`, `UpdateSeedBankType`, `UpdateSunNum`, `UpdateMoonNum`); creación y sincronización de cartas (`GetPlantNc`, `GetZombieNc`, `SynDropCard`, `RainCardSpawner`, `ClientSpawnCard`, `RemoveDropCard`, `SpawnCardSlot`); persistencia de selección (`SaveSelectedCard`, `LoadLastCard`); cancelación y cooldown (`PlantFailClearCD`, `ClearCardSlot`, `AllCancelPlace`, `ClearCD`, `StartAllCD`, `ClearAllCD`); interacciones adicionales (`AllNoSunPlace`, `AllDropBox`, `CanUseFirstAidNut`, `StartMove`, `StartMoveBack`, `DoMove`).

Dependencias singleton detectadas: LV, UIManager, SeedChooser, ZombieChooser, MapManager, SkyManager, LVManager, ConveyorBelt, GameManager, OnlineNetworkServer, OnlineNetworkClient, PlayerManager, PoolManager, PlantManager, ZombieManager, PvPSelector, StatsManager y SlotMachine.

**Corrección de alcance:** la clase es principalmente presentación/selección/gestión de cartas y coordinación de solicitudes. La validación y ejecución final de colocación también vive en otros componentes; no debe suponerse que toda la lógica de placement está contenida aquí. Separar `SeedBankPresenter`, `CardSelectionService` y `CardCooldownService`; el caso de uso de colocación debe extraerse desde el punto real que confirma y crea la entidad, tras rastrear ese método y sus callers.

### 3.4 ZombieManager

Métodos reconocidos: consulta/registro (`OnlineGetZombie`, `GetZombieNum`, `AddZombie`, `RemoveZombie`, `GetAllZombies`, `GetAllHypZombies`, `GetZombies`, búsquedas por línea/distancia); reglas y estado global (`IsGargantuar`, `RottenGetZombieType`, `ResetAllSpeedRate`, `GameOverPause`, `ClearAllZombie`, `LvReset`, `BigHurtAllZombie`); creación/spawn (`SummonZombie`, `MapSPZombie`, `OutGround`, `OutBungiSky`, `CreateOneZombie`, `GetNewZombie`, `GetSummonZombie`, `GetZombiePrefab`, `GetZombieComponentType`, `GetZombieWeight`, `GetPosByGridVertical`); actualización/oleadas (`ShowZombie`, `UpdateZombie`, variantes de selección de línea); eventos y audio (`ZombieStartIdel`, `CheckAllZombieDeadForLV`, `AddAllZombieDeadAction`, `RemoveAllZombieDeadAction`, `Yell`, `DoYell`, `GetZombieName`).

Dependencias singleton detectadas: MapManager, LV, GameManager, PoolManager, OnlineNetworkServer, PvPSelector, LVManager, LvItemManager, SeedBank y AudioManager.

**Conclusión:** separar primero Registry y consultas, después Factory/Spawn. Las reglas de selección de tipo/oleada no deben quedar mezcladas con el registro. Mantener listas de zombis normales e hipnotizados y semántica de OnlineId. Antes de reemplazar búsquedas por índices espaciales, medir coste y definir invalidación al mover, morir, hipnotizar o devolver al pool.

### 3.5 OnlineNetworkServer / OnlineNetworkClient

Server declara ciclo de vida Netcode, registro y retirada de callbacks/handlers, inicialización de host, UI de jugadores, descubrimiento, cierre, heartbeat, chequeo de conexión y coordinación de inicio de partida. Sus dependencias singleton detectadas incluyen GameManager, UnityServicesInitializer, RelayService, LVManager, PvPSelector, SpectatorList, LV, SkyManager, PlantManager, MapManager, SeedBank, ZombieManager, Shovel, Glove, ChatInput, ReConnect, LvItemManager y PlayerManager, además de listas/UI de jugadores.

Client declara ciclo de vida, registro de handlers/callbacks, preparación de conexión, envío de información, cola temporal de información de jugadores, heartbeat, espera/éxito/cierre/reconexión y finalización de conexión. Sus dependencias singleton detectadas incluyen GameManager, UnityServicesInitializer, RelayService, OnlineNetworkServer, UIManager, LVManager, MultiplayerUI, ReConnect, PlayerList, BattlePlayerList, SeedChooser, ZombieChooser, PlayerManager, LV, PvPSelector, SpectatorList, SeedBank, FlagMeter, Timetable, PlantManager, MapManager, SkyManager, ZombieManager, LvItemManager, ChatInput y AcvmentManager.

**Conclusión:** los componentes mezclan conexión y estado de sesión con UI y coordinadores de juego. La siguiente revisión debe seguir cada tipo de mensaje desde registro → decode → validación → handler → mutación → replicación. No cambiar IDs, orden, payloads ni responsabilidad host/servidor hasta tener esa matriz completa. Extraer primero ConnectionService y MessageCodec/DTO sin cambiar el protocolo.

## 4. Acoplamiento cruzado que sí se puede afirmar

- LVManager y SeedBank dependen de varios de los mismos coordinadores globales; SeedBank además conoce tanto al cliente como al servidor de red.
- ZombieManager depende de MapManager, LV/LVManager, PoolManager, OnlineNetworkServer y SeedBank; por tanto, no es un registro aislado.
- GameManager depende de UI/selección y sistemas de juego además de persistencia. Esto confirma que su fachada global debe sobrevivir temporalmente durante la extracción.
- OnlineNetworkClient conoce OnlineNetworkServer y ambos conocen servicios globales de juego. Esta referencia mutua debe revisarse en contexto de host local; no se debe eliminar solo por parecer circular.
- El número alto de singletons es evidencia de acoplamiento estático, no prueba de ciclo de llamadas ejecutado. Para confirmar ciclos reales hace falta grafo de llamadas con resolución semántica y trazado runtime.

## 5. Orden revisado para la factorización

1. Crear pruebas/fixtures de caracterización de guardados, perfiles y settings; extraer repositorios manteniendo fachada GameManager.
2. Seguir el flujo de mensajes completo y aislar protocolo/validación sin cambiar payloads.
3. Separar selección visual de cartas de validación/ejecución de colocación.
4. Extraer ZombieRegistry y consultas con equivalencia de resultados; luego factory/spawn.
5. Extraer LevelSessionState y WaveDirector de LVManager, preservando tiempos, coroutines y callbacks.
6. Recién entonces desacoplar escenas y composición.

Cada lote debe incluir mapa de callers, miembros públicos/serializados afectados, referencias Unity, comportamiento anterior esperado y verificación de equivalencia. No renombrar ni mover componentes MonoBehaviour mientras existan referencias serializadas sin una migración verificada.

## 6. Próximo bloque de auditoría necesario

- Enumerar todos los métodos públicos/protegidos de cada componente y sus callers reales (incluidos UnityEvents, AnimationEvents y YAML).
- Mapear campos serializados, propiedades públicas y miembros heredados usados por subclases/prefabs.
- Resolver los handlers de mensajes en archivos auxiliares/partial y generar tabla por tipo de mensaje.
- Inspeccionar llamadas a Find/GetComponent/linq/allocations dentro de Update y loops; distinguir hotspots posibles de trabajo realmente por frame.
- Identificar duplicación por bloques normalizados y no por nombres parecidos.
- Construir ciclos entre dependencias de tipos con clasificación: singleton, composición, evento, llamada, serialización y herencia.

**Estado actualizado (12-12-2026):** la revisión semántica dirigida cubre 26 componentes/sistemas grandes (secciones 3.1–3.26), y los informes estáticos 17–28 indexan los 472 scripts, métodos aproximados, callsites públicos, campos serializados, herencia, callbacks por frame, modelos de datos y adjuntos a escenas/prefabs. `NETWORK_PROTOCOL_AUTHORITY_AUDIT.md` y `NETWORK_DTO_SERIALIZATION_FINDING.md` completan el mapa de handlers/direcciones/códigos y los 25 DTO sin atributo. Esto deja una base de migración trazable, pero no equivale a resolución semántica de cada método de los 472 scripts: reflexión, UnityEvents/AnimationEvents indirectos, AddComponent/Resources, listeners runtime y ciclos de llamadas necesitan comprobación contextual o Play Mode. La detección de duplicación por bloques normalizados y los ciclos reales de ejecución siguen abiertos; las métricas del informe 25 son candidatos, no Profiler timings. No se compiló el juego ni se alteraron escenas, prefabs, protocolo o saves.


**Hilo UDP de descubrimiento:** `StartDiscovery` crea un `Thread` background, escucha en UDP 47777 con `ReceiveTimeout=500` y responde discovery JSON. `StopDiscovery` marca `discoveryRunning=false`, cierra socket y hace `Join(150)` antes de limpiar la referencia. El join de 150 ms es menor que el timeout de 500 ms; el cierre debería desbloquear Receive, pero hay que probar ciclos rápidos Host→Close→Relay→Host y cierre de app para descartar un thread antiguo reteniendo el puerto. `discoverySocket` se comparte sin lock/volatile; no acceder a objetos Unity desde ese hilo. Detalle y test plan en `NETWORK_PROTOCOL_AUTHORITY_AUDIT.md`.

## 3.6 PlantBase — entidad de planta y contrato de extensibilidad

**Tamaño observado:** 99 métodos declarados, 14 dependencias singleton aproximadas. El tipo no es solo una clase de datos: hoy concentra inicialización por origen (almanac/create/place), placement y grid, sprite/Animator, cooldown, ataque/daño, salud, muerte, efectos pooled, estados (hypno/rat/frozen/ice/butter/dizzy), sueño/despertar, clima, red y hooks virtuales de subclasses.

**Hooks que no se pueden perder:** `OnInitForPlace`, `OnInitForCreate`, `OnInitForAlmanac`, `OnInitForAll`, `OnClearGrid`, `OnBurnEvent`, `OnIceEvent`, `HpUpdateEvents`, `DeadEvent`, `DeadrattleEvent`, `GoAwakeSpecial`, `GoSleepSpecial`, `GameOverSpecial`, `ResetAnimSpeedEvent`, `PlaceOverEvent`, `WeatherChangeEvent`, `SpecialPlantCheck`, `OwnerSetColor` y `OwnerSetBrightness`, además de los seis `SpecialAnimEvent`/eventos de animación que invocan clips.

**Acoplamientos:** `ServerSendSyn` y `OnlineSynPlant` mezclan entidad con transporte; `PlaceOn/ClearGrid` conocen `MapManager`/`SeedBank`; los estados de control y efectos llaman a managers/audio/pooling. Los 427 AnimationEvents se resuelven por nombres y receptores; no renombrar ni mover receivers sin inventario.

**Destino propuesto:** mantener `PlantBase` como entidad MonoBehaviour y API de compatibilidad durante la migración; extraer por composición `PlantPlacement`, `PlantHealth/PlantDamage`, `PlantStatusController`, `PlantAnimationPresenter`, `PlantNetworkAdapter` y `PlantEffectSpawner`. Los hooks virtuales deben migrarse a interfaces/eventos explícitos con una tabla de equivalencia por subclass; no convertir todas las plantas a ScriptableObjects porque conservan estado mutable por instancia.

## 3.7 ZombieBase — entidad de zombi, máquina de estados y replicación

**Tamaño observado:** 118 métodos declarados, 14 dependencias singleton aproximadas. Incluye init/almanac/create, sorting y mapa actual, `Update`→`CheckState`/`Move`, entrada/salida de ataque, agua y escaleras, ataque/daño/explosión/martillo, muerte/pooling, equipo/armas, estados (hypno/rat/frozen/ice/butter/yuck/dizzy), cambio de línea/teleport, animación, sonido, red y hooks de subclasses.

**Orden crítico:** `Update` llama el chequeo de estado y movimiento; `EatEnterCheck`/`EatOutCheck` y los estados de agua/ladder modifican el movimiento y el target. `DirectDead/Dead/DeadWait/ReturnToPool` determinan si se suelta equipamiento, cae loot, se notifica al servidor y se devuelve al pool. No fusionar estos caminos en un `ZombieState` genérico sin tabla de transiciones y pruebas por subclass.

**Destino propuesto:** conservar `ZombieBase` como entidad y extraer `ZombieMovement`, `ZombieCombat`, `ZombieStatusController`, `ZombieEquipment`, `ZombieDeathLifecycle`, `ZombieAnimationPresenter` y `ZombieNetworkAdapter`. La autoridad host debe seguir validando HP, cambios de línea, teleport, muerte y loot; el cliente no debe convertirse en autoridad por trasladar callbacks a componentes.

## 3.8 LV — catálogo de niveles y runtime de escenario

**Tamaño observado:** 142 métodos; **125 son definiciones de nivel con nombre `LV` + ID**, distribuidas en rangos `10001–10055` (55), `11001–11035` (35), `12001–12010` (10) y `20001–20025` (25). Los IDs son dispersos; no generar IDs por rango continuo ni asumir que los huecos son niveles válidos. El archivo contiene lógica/datos de nivel y coordinador runtime mezclados. `LoadLocalLevel` trata especialmente ID `1` (PvP), `10001` y `10002` (selección debug/normal); el resto se despacha por reflexión con `GetType().GetMethod("LV" + LVId, BindingFlags.NonPublic | BindingFlags.Instance)`. Si el método no existe o falla, se cae a `LV10001`, por lo que un ID mal registrado puede iniciar silenciosamente otro nivel.

**Contrato de `RunLv`:** validar `SkyManager`/`MapManager` y `LoadMapTypes`; en modo IZombie forzar `StartTime=0`; fijar hora con `SkyManager.DirectSetTime`; crear mapas con `MapManager.CreateMap`; aplicar el primer clima cuando `appearTime<=0`, mover ese clima al final de la lista; actualizar `timetable.UpdateWeatherReport`; ejecutar `MapOverAction`. Mantener exactamente este orden y la semántica de `onlyInfo/isRun`.

**Destino propuesto:** extraer 125 `LevelDefinition`/`LevelScenario` assets con ID estable, mapas, tiempo, clima, plantas iniciales, oleadas, jarrones y acciones de cierre; `LevelCatalog` valida duplicados/missing IDs; `LevelRuntime` ejecuta el escenario; `LV` queda como adaptador temporal. No renombrar métodos `LVxxxxx` hasta que el catálogo y los IDs tengan pruebas de equivalencia 125/125.

## 3.9 PlantManager — registry/factory, no placement controller

**Tamaño observado:** 16 métodos. Mantiene la lista viva `plants`, tipos aleatorios, plantas especiales de zombi, `RollNuts`, invencibilidad/no-sleep, reset, muerte, clima, game over, lookup por OnlineId, clasificación y creación. `GetPlantByType` es una tabla exhaustiva `PlantType → GameConf prefab`; `GetNewPlant` usa `PoolManager`, valida `PlantBase`, aplica `WallNut.SetType` y `Repeater.SetType`, limpia `PlacePlayer` y llama `SetPlantType`. `LoadLvStartPlant` solo corre en host, recorre mapas/StartPlants y pasa por `SeedBank.CheckPlant/PlantConfirm`.

**Destino propuesto:** `PlantRegistry` (instancias vivas/lookup), `PlantFactory` (enum→prefab y pooling) y `StartingPlantSpawner` (plantas de nivel). Mantener aliases `PlantManager` hasta que Placement y Network dejen de depender de sus listas.

## 3.10 MapManager — dueño de mapas, grids y consultas espaciales

**Tamaño observado:** 60 métodos. `MapType` tiene 9 valores: 8 tienen prefab en `GetMapPrefab`; `Nope` es sentinel. `Basement` reutiliza `GameConf.BackSwamp` de forma explícita. Responsabilidades actuales: `MapType→GameConf prefab`, create/reset de mapas, mower/brain, IZombie/VaseBreaker, portales, registro de obstáculos, lookup de mapa por posición, índice/nearest map, grid por mouse/world/map/line, columnas/filas/vecinos, búsquedas de plantas, agua/hielo, coordenadas Y/posición, tumbas/cráteres, clima/iluminación de grids y limpieza de zombis por ambiente.

**Orden crítico:** `CreateMap` instancia cada prefab, exige `MapBase`, coloca cada mapa a `y = 30 * (firstMapIndex + createdMaps.Count)`, agrega la instancia y ejecuta `BaseInitMap` solo sobre mapas nuevos. `ResetScence` limpia caminos de hielo, puddles, grids, mapas, portales y obstáculos; no borrar el registro antes de que los objetos puedan ejecutar su cleanup. `GetMapPrefab(Basement)` actualmente devuelve `GameConf.BackSwamp`; verificar contra configuración/historial antes de cambiar.

**Destino propuesto:** `MapRegistry`, `MapFactory`, `GridQueryService`, `ObstacleRegistry`, `PortalCoordinator` y `MapEnvironmentService`. Mantener un facade `MapManager` temporal; centralizar una única convención de coordenadas y no mover autoridad de estado del host al cliente.

## 3.11 PoolManager — singleton C# y contrato de reutilización

`PoolManager` es un singleton C# lazy (no MonoBehaviour) con diccionario `prefab → List<GameObject>`, `pendingPush`, `pooledInstances` y buckets bajo `PoolObj`. `GetObj` retira el último objeto válido, lo separa del bucket antes de activarlo (para que `OnEnable` no vea el padre de pool), renombra al nombre del prefab y aplica `PerformanceMode`. `PushObj` desactiva antes de registrar, bloquea reentrada con `pendingPush`, evita duplicados con `pooledInstances` y coloca bajo un bucket por prefab. `ClearPool` destruye pooled instances y limpia diccionarios/buckets.

**Contrato que se debe preservar:** key por referencia exacta de prefab, orden LIFO, detach-before-enable, deactivate-before-register, idempotencia/reentrancia de PushObj y no compartir instancias entre prefabs. La extracción debe añadir pruebas de objeto destruido fuera del pool, prefab nulo, doble push, push reentrante desde OnDisable, ClearPool repetido y cambio de escena. No reemplazar por `UnityEngine.Pool` hasta igualar estos comportamientos.


**Riesgo IL2CPP/AOT:** `ProjectSettings/ProjectSettings.asset` configura `scriptingBackend.Android: 1` (IL2CPP). En el repositorio no existe `link.xml` y `LV.cs` no tiene atributos `[Preserve]` en sus 125 métodos privados de nivel. El `GetMethod` por nombre depende de que UnityLinker conserve métodos invocados solo por reflexión; si se eliminan, el código cae silenciosamente a `LV10001`. El nivel efectivo de Managed Stripping para Android debe confirmarse desde Player Settings del Editor (la entrada Android no aparece explícita en el YAML). **No afirmar fallo IL2CPP confirmado sin ese dato**, pero exigir un test Android IL2CPP que cargue un ID de cada rango. La solución estable es un registro explícito `LevelId → LevelDefinition/Action`, que elimina reflexión y el fallback silencioso.

**Frontera de datos ya existente:** `SubLv` es una clase POCO con los campos de cartas, pesos, oleadas, zombies, plantas iniciales y jarrones; `LV.ReadSubLv(SubLv)` los copia al estado runtime. Pero `SubLv` no tiene `[Serializable]` y mezcla datos con `UnityAction StartAction`, `UnityAction BigWaveAction` y `Dictionary<int,UnityAction> TimeAction`. La migración debe conservar esta frontera, convertir los datos puros a `LevelSubDefinition` serializable/asset, y representar callbacks por `LevelActionId`/estrategias registradas (no serializar delegates ni diccionarios de UnityAction). Esto evita romper el comportamiento especial por nivel y permite editar cartas/oleadas desde Unity.

**Candidato de código muerto verificado:** `MapManager.pointList` está declarado en la línea 10 y no tiene ninguna otra referencia dentro del archivo (ni lectura ni escritura). Es privado y no serializado; puede eliminarse durante la limpieza tras confirmar búsqueda global por nombre en todos los scripts/reflection. No confundirlo con `pointList` de otras clases.

**Datos de catálogo adicionales:** `GetPlantByType` contiene aliases que comparten prefab (`ExplodeNut/HugeNut/WallNut → WallNut`, `RepeaterReverse → Repeater`); `GetNewPlant` aplica el tipo concreto al componente después de instanciar. `GetPlantName` mantiene nombres de display hardcodeados en chino. El nuevo `PlantCatalog` debe conservar aliases y separar `PlantType` estable de `DisplayNameKey`/localización; no reordenar enums serializados ni usar el nombre visible como ID.

**Orden de inicialización actual (importante para la refactorización):** `PoolManager.GetObj` separa el objeto, llama `SetActive(true)` y después `PerformanceMode.ApplyTo`. `PlantManager.GetNewPlant` asigna `SetType` para variantes, `PlacePlayer`, parent y finalmente `SetPlantType` después de esa activación. `ZombieManager.GetSummonZombie` obtiene el objeto ya activo, llama `SummonInit`, asigna `PlacePlayer`/`zombieType` y luego parent; algunos callers ejecutan `Init` después. En las carpetas Plant/Zombie no hay `Awake/OnEnable` en las entidades base/subclasses detectadas (solo `PlantAnimEvent.Start` y `ZombieAnimEvent.Start`), y los SWF OnEnable registran clips/controllers. El orden parece tolerado hoy, pero debe ser una prueba de contrato: no cambiar a activate-after-initialize sin validar `OnEnable`, `Start`, Animator, SWF, `PerformanceMode` y callbacks de red.


## 3.12 GameManager — facade monolítica de sesión, persistencia y contenido

**Tamaño observado:** 65,674 bytes, 2,154 líneas, 45 métodos reconocidos por el informe 17 y 6 dependencias singleton aproximadas. `GameManager.Instance` se inicializa en `Awake` del root activo `Managers`; no depende de una vista inactiva. Hoy concentra:

| Área mezclada | Métodos/estado representativo | Destino propuesto |
|---|---|---|
| Perfil y archivos de usuario | `SaveUserProfile`, `TryReadUserProfile`, `IsManagedProfileDirectory`, `IsCurrentProfileDirectory`, `TryWriteSaveFile`, `TryLoadSaveFile`, `TryLoadLastSave`, `TryLoadFirstAvailableSave` | `ProfileRepository`, `SaveFileStore` |
| Bootstrap y ciclo de app | `Awake`, `Start`, `InitializeStartup`, `OnApplicationPause`, `OnApplicationQuit`, `PrepareEmptySaveState` | `GameBootstrap`, `AppLifecycleCoordinator` |
| Save/progreso | `LoadSave`, `LoadSaveInternal`, `SaveUserInfo`, `SaveSAInfo`, `GetLvSave`, `LoadLvInfo`, `SaveLvInfo`, `GetLvSaves`, `AddNewPlant` | `ProgressionService`, `SaveRepository`, `Achievement/StatsService` |
| Configuración | `LoadSetting`, `SaveSetting`, `currentSetting`, `isAndroid`, `VersionCode` | `SettingsRepository`, `PlatformContext`, `BuildInfo` |
| Contenido custom | `SaveCustomMapFile`, `SaveCustomLevelFile`, `DeleteManagedCustomContentFile`, `GetCustomMapReference`, `LoadCustomMapFile`, `LoadCustomLevelFile`, `CreateNewCustomMap`, `CreateNewCustomLv` | `CustomContentRepository`, `CustomContentCatalog` |
| Cifrado/rutas | `Encrypt`, `Decrypt`, `GetCustomContentPath`, `IsManagedCustomContentFile` | `SaveCodec`, `ContentPathPolicy` |
| Sesión/red | `isOnline`, `HostName`, `isServer/isClient`, `LocalPlayerSave` | `SessionContext` (solo estado de sesión, no archivos) |

**Contratos que deben permanecer byte-a-byte compatibles:** nombres de archivo `Player.config` y `SAAInfo.config`; estructura de `UserSave`, `LvSave`, `StatsAndAcvSave`, `SettingSave`, `CustomMapSave` y `CustomLevelSave`; algoritmo/clave de `Encrypt/Decrypt`; reglas de perfil gestionado y rutas de contenido; fallback entre último save y primer save válido; escritura segura por archivo temporal; creación de valores por defecto; persistencia en pause/quit. La referencia de `StatsManager` está serializada en GameManager aunque su vista viva inactiva; mantenerla temporalmente o sustituirla por `StatsService` activo.

**Riesgos de refactor:** no ejecutar dos escrituras simultáneas al dividir `OnApplicationPause`/`OnApplicationQuit`; no cambiar `SavePath`/`lastSavePath` ni la política de perfiles sin migrador; no tratar custom maps/levels como archivos arbitrarios (el código valida categoría/ruta y referencias); no cambiar la secuencia de `InitializeStartup` porque otros singletons/UI dependen del orden de carga. `GameManager` debe quedar como facade de compatibilidad durante la migración, delegando a servicios inyectados, y eliminarse solo cuando no queden callers directos.


## 3.13 ZombieManager — factory, spawn authority, registry y spatial queries

**Tamaño observado:** 55 métodos, 10 dependencias singleton. Mantiene listas de zombis normales/hipnotizados, orden, flags de debug/invencibilidad, clasificación de tipos especiales, spawn terrestre/aéreo, spawn por oleada/mapa, sync host, reset/clear, loot/death callbacks y consultas espaciales por línea/mapa/distancia.

**Contratos críticos:** `GetZombiePrefab` y `GetZombieComponentType` son dos tablas explícitas `ZombieType → prefab` y `ZombieType → componente`; mantenerlas sincronizadas 1:1. `OutGround`/`OutBungiSky` crean la entidad, asignan posición/línea, flags y `PlacePlayer`; `ServerSendZombie` solo corre en host, crea `ZombieSpawn`, ajusta X por equipo PvP, asigna OnlineId y llama `OnlineNetworkServer.SpawnZombie`/`ServerInitInfo`. `UpdateZombie` overloads deben conservar los límites de spawn, el orden de registro e inicialización. Las consultas `GetZombieByLineMinDistance`, `GetZombiesByLine`, `GetAllZombies` y variantes filtran hipnotizados/colliders; no sustituir por una búsqueda global que cambie selección de target.

**Cobertura de catálogos verificada:** `PlantType` tiene 65 valores: 64 tienen prefab en `PlantManager.GetPlantByType`; `Nope` es el sentinel sin prefab. `ZombieType` tiene 91 valores: 86 tienen entrada en `GetZombiePrefab` y `GetZombieComponentType`; quedan sin mapping `Nope`, `DiscoZombie`, `BackupZombie`, `BloverZombie` y `CornpultZombie`. Los cuatro últimos sí tienen entradas de nombre/HP, pero no aparecen en `LV.cs`, `ZombieBase.cs`, `DancerZombie.cs`, `JacksonZombie.cs` ni `PlantZombie.cs`; tratarlos como legacy/no-spawnable provisional, preservar sus valores numéricos y no borrarlos hasta completar búsqueda global de referencias y DTOs.

**Destino propuesto:** `ZombieFactory` (type→prefab/component), `ZombieSpawnService` (reglas/autoridad), `ZombieRegistry` (listas e IDs), `ZombieSpatialQuery` (consultas), `ZombieNetworkAdapter` (paquetes host). `ZombieManager` queda como facade mientras todos los callers y eventos de oleada se migran.

## 3.14 PlayerManager — banco de recursos, no identidad de jugador

**Tamaño observado:** 12 métodos, 5 dependencias singleton. Sus campos/métodos gestionan `sunNum`, `moonNum`, recursos de equipo, `money`, lista de `Allcoin`, límites/infinite flags, creación/debug y listeners de actualización. No es el dueño del perfil/identidad: esa información vive en `GameManager.LocalPlayerSave`/network player data.

**Destino propuesto:** `ResourceBank` para sol/luna y recursos de equipo; `CurrencyWallet` para monedas; `ResourceHudPresenter` para eventos/UI; `PlayerSession` mantiene identidad/ownership. Conservar `ClientUpdateSunNum` como entrada de red y validar host/client/PvP team antes de permitir mutaciones. No duplicar suma local + server echo.

## 3.15 CameraControl — cámara, input y viaje de mapa mezclados

**Tamaño observado:** 13 métodos, 4 dependencias singleton. `Update` procesa input/scroll/drag; `DoMove` ejecuta tween/coroutine; `MoveForLVStart/MoveBackForLVStart` coordinan intro; `GoOtherYard` cambia mapa/posición y coordina `MapManager`, `SkyManager`, `Timetable`; `ShakeCamera/Shake` controla efectos y `MoveToAcvment` mueve a UI de logros.

**Destino propuesto:** `CameraRig` (posición/bounds/zoom), `CameraInputController` (mouse/touch/scroll), `CameraMotionService` (move/shake), `MapTravelController` (cambio de mapa) y `AchievementCameraPresenter`. Mantener el orden de callbacks de `MoveTo` y cancelación de coroutine; el viaje de mapa no debe ser autoridad de estado online.

## 3.16 UIManager — bootstrap global y coordinación HUD

**Tamaño observado:** 22 métodos, 1 dependencia singleton directa. Además de abrir/cerrar paneles y mostrar efectos, contiene `InitializeBattleUIOnSceneStart`, que activa `Canvas/Battle` dos frames y dispara `Awake/OnEnable/Start` de sus hijos. `ConnectSuccess`, `ReJoinGame`, `OpenAndFocusUI`, `CloseUI`, `OpenBattleUI`, `CloseBattleUI` mezclan estado de sesión y presentación.

**Destino propuesto:** `UIBootstrap` (inicialización explícita), `HudCoordinator` (qué HUD/panel está visible), `BattleHudPresenter` (componentes de batalla), `ConnectionUiAdapter` (connect/rejoin) y `OverlayCoordinator` (chat/settings/focus). No eliminar el warmup hasta que cada hijo tenga inicializador explícito y pruebas de orden; no llamar métodos `Awake` manualmente.

## 3.17 StatsManager — contador persistente y vista ScrollView

**Tamaño observado:** 9 métodos, 2 dependencias. `AddStatsNum/ClearStatsNum/LoadStatsSave` mutan progreso y logros; `LoadStats/CloseViwer/GetStatsName` construyen/destruyen filas UI con `StatsDisPreFab`, `Content`, `ScrollView`, `LoadedObj/LoadedRows`. La clase está en StatisticsPage inactiva; su `Awake` asigna el singleton, lo que explica los siete callers gameplay inseguros ya documentados.

**Callsites:** siete llamadas gameplay sin guardas pueden lanzar `NullReferenceException`; además hay nueve rutas con guardas que descartan el incremento si `StatsManager.Instance` es null (`GameManager`, `Sun`, `AcvmentManager`, `StoreGoods`, `LVManager` en restart/game-over/win, `Vase`, `LawnMower`). La página no solo puede provocar crash: puede hacer que estadísticas dependan de haberla abierto. **Destino propuesto:** `StatsService` activo y dueño de `StatsAndAcvSave`, mutaciones, capacity/achievements y persistencia; `StatisticsPageView` recibe un snapshot y renderiza filas. La vista no debe ser requisito para contar eventos.

## 3.18 ChatInput — parser, permisos, transporte y presentación en una clase

**Tamaño observado:** 29 métodos, 17 dependencias singleton. `SendContent/AddMessage` mezclan InputField, chat local/privado y `ChatTextGroup/OutChatTextGroup`; `Command` hace parseo por `Split(" ")` y dispatch por switch a 17 comandos (`test`, `sun`, `summon` deshabilitado, `time`, `cd`, `weather`, `fill`, `msg`, `kick`, `kill`, `gamerule`, `win`, `card`, `open`, `money`, `unlock`, `create`).

**Seguridad/autoridad:** `KickCommand` rechaza clientes y llama al server; `Win/Kill/Gamerule/Card` comprueban host, `CmdEnable`, estado de partida/custom mode y/o multiplayer. `TestCommand` depende de `PlayerManager.IsDebug`. Mantener estas reglas en handlers del servidor, no solo en UI. `Command` captura cualquier excepción y la convierte en error genérico; en la nueva arquitectura registrar el error técnico sin exponerlo al chat público.

**Destino propuesto:** `ChatInputView`, `ChatMessagePresenter`, `ChatCommandParser` (tokens/validación de argumentos), `ChatCommandRouter`, `ChatTransportAdapter` y handlers por dominio (`Admin`, `Gameplay`, `World`, `Player`). Añadir pruebas de permisos por comando, host/client, argumentos faltantes, espacios y mensajes privados.

**Matriz de autorización que debe migrarse sin cambios:**

| Comando | Regla actual | Observación |
|---|---|---|
| `sun`, `time`, `cd`, `weather`, `fill`, `win`, `kill`, `gamerule`, `money`, `unlock`, `create` | Rechaza cliente; exige `LocalPlayerSave.CmdEnable`; la mayoría exige partida activa y no modo custom | Mantener cada precondición específica; `money` y `unlock` tienen reglas distintas de estado |
| `card` | Rechaza cliente, exige `CmdEnable` y prohíbe multiplayer | Solo offline |
| `kick` | Solo server; no exige `CmdEnable` ni partida activa | Permiso especial de host; decidir explícitamente si se mantiene |
| `msg` | Host y cliente pueden enviar privado por su transporte correspondiente | No convertir en comando solo-host |
| `open` | Rechaza cliente y multiplayer; requiere doble confirmación; una vez activado no se puede cerrar | Cambia compatibilidad del save para juego online; conservar aviso y persistencia |
| `test` | Solo comprueba `PlayerManager.IsDebug`; no exige `CmdEnable` ni comprueba host | Tiene un subcomando que crea un `Thread` con `while(get)` busy-spin sobre un `bool` compartido no `volatile` ni protegido; puede consumir CPU y no observar la cancelación. Aislar/eliminar en build release tras verificar que no se usa para diagnóstico operativo |
| `summon` | Deshabilitado explícitamente | No reactivar por accidente al migrar el parser |

La implementación nueva debe centralizar `CommandPermissionPolicy` y validar también en el handler autoritativo del servidor, no confiar únicamente en el cliente/UI. El parser actual usa `Split(" ")` y captura cualquier excepción como error genérico; preparar tokenización/validación de argumentos, logging técnico local y pruebas de host/client por comando. El bucle busy-spin de `test` no debe migrarse a producción.

## 3.19 CreatePanel — editor de mapas/niveles y herramientas de gameplay

**Tamaño observado:** 83 métodos, 16 dependencias singleton. Es un editor de contenido/cheats dentro del HUD: páginas normal/time/map/plant/zombie/custom info/tile/decoration; cambios de hora/clima/viento; flags de invencibilidad/infinite resources; selectores de grid; selección/inspección de plantas y zombis; HP/speed/attack; ladder/tomb/crater; clear/paint tile; guardar/cerrar custom map; comandos de red.

**Guardas observadas:** `TryGetCustomMapEditor` valida `CustomScence`, mapa actual y lista; `SendEditorCommandIfServer` solo envía `CommandBag` desde servidor. `PlacePlant` usa `PlantManager.GetNewPlant` y `SeedBank.CheckPlant/PlantConfirm`; `PlaceZombie` usa `ZombieManager.UpdateZombie`. Preservar estas rutas y no permitir que un cliente modifique estado autoritativo localmente.

**Destino propuesto:** separar `CreativeModeRoot`, `CreativeToolbar`, `TimeWeatherEditor`, `MapTilePainter`, `EntityPlacementTool`, `EntityInspector`, `SelectionOverlay`, `CustomContentSaveController` y `CreativeNetworkAdapter`. La UI debe ser declarativa/configurable; las herramientas ejecutan comandos de dominio, no modifican directamente los managers desde cada botón.

**Contrato exacto de CommandBag:** `OnlineNetworkServer.SendCommandBag` serializa siete flags: `Pinv`, `Zinv`, `DLiCy`, `SnInf`, `CdCle`, `ZomStop` y `VaseXray`; `OnlineNetworkClient` los aplica a `PlantManager.PlantInvincible`, `ZombieManager.ZombieInvincible/ZombieDontMove`, `SkyManager.DayLightCycle`, `PlayerManager.SunInfinite`, `SeedBank.isNoCD` y `LvItemManager.VaseAlwaysLight`. `PlantDontSleep` y `LVManager.StopSpawn` no forman parte del DTO ni disparan `SendCommandBag` desde sus botones. Mantener esa diferencia hasta probarla: `StopSpawn` es server-authoritative (el host deja de emitir spawns); `PlantDontSleep` requiere prueba de sueño/animación/acciones en cliente porque el flag no se replica explícitamente.


## 3.20 SkyManager — reloj, clima, luz y economía de soles

**Tamaño observado:** 36 métodos, 1 dependencia singleton aproximada y múltiples managers serializados. Además de día/noche y `TimeCoroutine`, contiene transiciones de lluvia/nieve/granizo/viento, dirección del viento, rayos/truenos, temperatura/consulta de clima, sincronización de tiempo/clima, lista/IDs de soles, spawn de sol por plantas/cielo, recolección local/online y efectos sobre mapas.

**Contratos críticos:** `DirectSetTime` normaliza el tiempo, actualiza todos los mapas y envía `TimeCmd` desde host; `SetRainScale/SetSnowScale/SetHailScale/SetWindToward` contienen las transiciones y sincronización; `ClientSynWeather` aplica los datos recibidos; `ResetAll` limpia clima/soles. El protocolo `TimeCmd` y su sentinel 10000 está detallado en `NETWORK_PROTOCOL_AUTHORITY_AUDIT.md`.

**Destino propuesto:** `WorldClockService`, `WeatherService`, `LightningController`, `SunSpawnService`, `SunCollectionService` y `SkyVisualPresenter`. Separar el contador de soles (economía) del efecto visual del sol y conservar `onlineSunId`/ownership para evitar doble recolección.

## 3.21 Grid — estado por celda y contrato de serialización

`Grid` tiene seis métodos de comportamiento y muchos campos serializados por celda: `Point`, `Position`, tipo de equipo, ocupación, agua/hielo/sombra/puddle, pendiente, bloqueos de colocación de zombie, lápidas, cráteres, escaleras, snow, vases, cage y customTile. También recibe `SynGrid` para estado remoto y sincroniza ladder/grave/state.

**Contrato de red crítico:** `SocketSave.SynGrid` carece de `[Serializable]`, aunque `OnlineNetworkServer.SendGridState` lo pasa a `JsonUtility.ToJson` (3/7) y el cliente usa `JsonUtility.FromJson<SynGrid>` (3/7). `Grid.HaveLeftLadder/HaveRightLadder` lo crea con `SynCode[0]=2`, `[1]=1|2` y `isHave`; `Snow.DirctClear` también envía `[0]=1`, `[1]=lvl`. `Grid.ClientSynState` aplica nieve o ladder y revierte izquierda/derecha para el equipo opuesto en PvP. Fix preparado (no aplicado): `[System.Serializable]` en `SynGrid` y round-trip test de `GridPos`, `isHave`, cuatro `SynCode`, creación/eliminación de ladder host/cliente. No cambiar códigos ni IDs de mensaje.

**Destino propuesto:** mantener un componente liviano por celda; extraer `GridState`/`GridHazardState` solo si se preservan exactamente los campos/valores serializados y el contrato `SynGrid`. No reemplazar todos los grids por una matriz pura hasta demostrar equivalencia de coordenadas, mapas apilados, agua/hielo, PvP y mapas custom. `Grid` es el límite de dominio para placement/queries, no un presenter UI.

## 3.22 MapBase — base abstracta de entorno por mapa

**Tamaño observado:** 29 métodos, clase abstracta. Controla sprites día/atardecer/noche, luces, temperatura natural/manmade, selección de grids, clima/viento, sincronización `SynMap`, líneas de spawn, mower/graves, decoración y edición custom. Tiene hooks virtuales por tipo de mapa: `ZombieDeadEvent`, `SpawnMower`, `GetShowZombiePos`, `SpawnAllGraveStone`, `SnowInit`, `WindScaleReset`, `WindDirectionReset`, `MapCloudClear`, `OwnerSynMap`, `SpSpawnZombie`, `SetStripe` y `ChangeDecoration`.

**Destino propuesto:** conservar `MapBase` y sus overrides como fachada/base compatible; extraer `MapEnvironmentPresenter`, `MapTemperatureController`, `MapSpawnPolicy`, `GridSelectorPresenter`, `MapNetworkAdapter` y `CustomMapDecorator`. Las variantes concretas (FrontYard/BackYard/Roof/Swamp/PvP/Custom) deben tener una tabla de overrides antes de mover lógica común.

## 3.23 LvItemManager — registro y creación de objetos/loot de nivel

**Tamaño observado:** 20 métodos, 8 dependencias singleton. Gestiona `AllVase`, `IZbrains`, conteos, reset, creación/sincronización/destrucción de jarrones, spawn de melt/hail, coins/diamonds y pooling de items. Las rutas `ClientCreateVase`, `SynVase`, `SpawnMelt(MeltSpawn)` y `SpawnFallHail(FallHailSpawn)` son contratos de red; `DropCoin/SummonDiamond/SummonSilverCoin/SummonGoldCoin` tienen semántica de recompensa.

**Destino propuesto:** `VaseRegistry/VaseFactory`, `IZombieBrainRegistry`, `WorldHazardSpawner` (melt/hail), `RewardDropService` e `ItemNetworkAdapter`. No mezclar loot con spawn de hazards ni borrar el registro antes de los callbacks de destrucción.

## 3.24 CustomScence — coordinador de vistas de contenido custom

**Tamaño observado:** 7 métodos y una instancia estática. Mantiene referencias a `CustomMapPanel` y `CustomLevelPanel`, abre/cierra la raíz, mueve el selector y cambia entre paneles. No es el repositorio de archivos ni el editor de dominio: esas responsabilidades están en `GameManager`/`CreatePanel`/los paneles.

**Destino propuesto:** `CustomContentMenuPresenter` + `CustomContentNavigation`; las vistas `CustomMapPanel` y `CustomLevelPanel` gestionan formularios, mientras `CustomContentRepository` guarda/carga. Evitar un singleton de escena adicional si la navegación puede inyectarse desde `FrontendUIRoot`.

## 3.25 MultiplayerUI — formularios y transporte local/Relay mezclados

**Tamaño observado:** 25 métodos. Mantiene cuatro canvases (host/join local, host/join Relay), inputs IP/puerto/password, status labels, valida puerto, crea/une partidas locales, crea/une Relay de forma async, consulta IP pública, y rejoin/leave. `CreateRelayGameAsync` y `JoinRelayGameAsync` mezclan validación visual, llamada de servicio y presentación de errores.

**Destino propuesto:** `MultiplayerMenuView`, `ConnectionFormValidator`, `LocalNetworkConnector`, `RelayConnector` y `ConnectionStatusPresenter`. Los servicios reciben valores validados y devuelven resultados tipados; la vista no debe construir NetworkManager/Relay ni decidir autoridad. Mantener compatibilidad de contraseñas y reconexión individual; no reutilizar el panel legado `Canvas/HostPassword`.

## 3.26 GameConf — catálogo central ScriptableObject

`GameConf` es un `ScriptableObject` (`[CreateAssetMenu]`) sin métodos, con referencias serializadas a prefabs de mapas, plantas, zombis, efectos/ítems y UI. Es la fuente de prefab usada por `PlantManager`, `ZombieManager`, `MapManager` y otros factories.

**Destino propuesto:** dividir por dominio en `MapCatalog`, `PlantCatalog`, `ZombieCatalog`, `WorldItemCatalog`, `EffectCatalog` y `UiAssetCatalog`, conservando un `GameConf` facade temporal que exponga las referencias antiguas. Mantener el GUID del asset y migrar referencias de escena/prefab con validación de null; no duplicar prefabs ni cambiar aliases de tipo. La separación debe hacer que un diseñador edite un catálogo de dominio sin recorrer un asset monolítico.


## 3.27 AudioManager — música, clima y efectos en una sola fachada

**Tamaño observado:** 19 métodos, 5 dependencias singleton. Gestiona volumen BGM/SFX, crossfade y fade coroutines, música por `BgmType`, speed de BGM, sonidos de lluvia/granizo/viento, lista de `EFAudio` activos, deduplicación por nombre y cambio/reset de mapa. Mantiene varios AudioSource serializados y coroutines por canal.

**Destino propuesto:** `AudioService` (play/stop/volume), `MusicStateController` (BgmType/transiciones), `WeatherAudioController` (lluvia/viento/granizo), `AudioEffectPool` y `AudioCueCatalog`. Conservar volumen guardado y el orden de fade; evitar que cada gameplay script tenga AudioSource propio o llame directamente al mixer. Probar fade interrumpido, cambio de mapa, pausa/reanudar y dos efectos del mismo nombre.

## 3.28 SetPanel — pausa, configuración, cheats y navegación de páginas

**Tamaño observado:** 52 métodos, 13 dependencias singleton. Mezcla pausa/continuar, reiniciar/volver al menú/salir cliente, opciones de audio, rendimiento, resolución, frame rate, fullscreen, VSync, velocidad de juego, opciones de batalla (CD, rayos, sol, lluvia/niebla), quick chat, StatisticsPage y páginas de MoreOption. `SaveInit/VolumeChange/MoreOptionRead` conectan directamente con `SettingSave` y `GameManager`.

**Destino propuesto:** `PauseMenuPresenter`, `SettingsPresenter`, `GraphicsSettingsService`, `GameplayOptionsPresenter`, `QuickChatPresenter` y `PanelNavigation`. Los botones deben emitir comandos tipados; no llamar 13 managers desde una sola vista. Mantener los valores de `SettingSave`, sus defaults y la compatibilidad de campos serializados; el control Maximum Performance debe conservar la relación con `PerformanceMode`.

## 3.29 SeedChooser — selección de mazo y preparación de partida

**Tamaño observado:** 20 métodos, 8 dependencias singleton y referencias serializadas a GameManager/LV/LVManager/OnlineNetworkClient/BattlePlayerList/SpectatorList/SeedBank/CameraControl. Gestiona páginas y tarjetas, navegación animada, búsqueda por PlantType/cardId, selección/deselección, prepare online, apertura para modo Create, start de nivel y cierre de selección.

**Destino propuesto:** `DeckSelectionService` (reglas/max slots/duplicados), `SeedSelectionView` (páginas y animación), `DeckNetworkAdapter` (SelectCard/SelectPrepare) y `BattleReadyCoordinator`. Preservar el orden de cartas, `cardId`, `isBack/noAnim`, espectadores y estado PvP. No mover el input a `SeedBank` ni duplicar selección en el cliente y servidor.

## 3.30 AcvmentManager — progreso y presentación de logros

**Tamaño observado:** 10 métodos, 5 dependencias singleton. Mantiene catálogo de logros en una lista, carga/guarda `AcvSave`, desbloquea/actualiza contadores, crea objetos UI con prefab/iconos y actualiza textos/overlays; `GetAchivName/GetAchivContent` contienen presentación/localización en código.

**Destino propuesto:** `AchievementCatalog` (ID, thresholds, icon, localization keys), `AchievementService` (progreso/unlock/persistencia), `AchievementPresenter` (lista/overlay) y `AchievementNetworkAdapter` (notificación host). Mantener `Acvname` IDs y reglas de unlock; evitar dependencia circular StatsManager↔AcvmentManager.

## 3.31 StoreGoods — cada ítem de tienda ejecuta compra y presentación

**Tamaño observado:** 6 métodos por componente. `Start` resuelve precio/renderer/sold-out; `OnMouseEnter/Exit/Down` manejan hover y compra, consultando `GameManager.LocalPlayerSave`, saldo, `StoreScence`, `StatsManager` y `AcvmentManager`.

**Destino propuesto:** `StoreItemView` (hover, precio, sold-out), `StoreCatalog` (GoodsType/precio/discount/unlock) y `StorePurchaseService` (validación, débito, save y logros). La vista no debe modificar saldo directamente. Probar compra válida, saldo insuficiente, compra repetida, sold-out y carga de save anterior.

## 3.32 Timetable — presenter de tiempo/clima con réplica

**Tamaño observado:** 10 métodos. Mantiene referencias serializadas a SkyManager/LV/GameManager/OnlineNetworkServer/NormalSprite/CameraControl; `Update` calcula shake, `UpdateTime/UpdateWeather/UpdateWeatherReport/UpdateTempt` construyen texto/iconos y `ClientSyn(TimetableSyn)` aplica la agenda recibida.

**Destino propuesto:** `WeatherScheduleService` (agenda y datos), `TimetableView` (texto/iconos/animación) y `TimetableNetworkAdapter` (DTO `TimetableSyn`). La vista no debe decidir clima ni alterar hora. Conservar los dos pares `WeatherType/WeSc` y la serialización del DTO.
