# Auditoría dirigida de responsabilidades y dependencias

Fecha: 2026-12-12  
Rama: `refactor/architecture-audit`  
Base de código inspeccionada: `9a9f7b516df113146f6f5b21cf215d945f2e8fe2`  
Alcance: lectura directa de seis componentes runtime y contraste con los mapas estáticos. No se modificó código de gameplay.

## 1. Criterio y límites

Esta revisión contrasta nombres de métodos, puntos de entrada Unity, singletons referenciados y búsquedas de componentes en el código fuente. Es más precisa que inferir responsabilidad por tamaño, pero todavía no es un grafo semántico completo: no resuelve sobrecargas, interfaces, virtual dispatch, delegates, eventos serializados, reflexión ni creación dinámica. Los CSV de auditoría siguen siendo índices de navegación, no prueba de ejecución.

Los conteos de métodos que siguen son declaraciones reconocidas por el análisis de fuente; las sobrecargas se cuentan por separado cuando el patrón las reconoce. Los conjuntos de singletons son los símbolos `Tipo.Instance` encontrados textualmente, no llamadas necesariamente ejecutadas.

## 2. Inventario por componente

| Componente | Archivo | Bytes aprox. | Métodos reconocidos | Callbacks Unity observados |
|---|---|---:|---:|---|
| GameManager | `Assets/Scripts/00_Core/GameManager.cs` | 65.674 | 40 | Awake, Start, OnApplicationQuit |
| LVManager | `Assets/Scripts/01_Gameplay/World/LVManager.cs` | 87.480 | 39 | Awake |
| SeedBank | `Assets/Scripts/05_UI/SeedBank.cs` | 71.377 | 31 | Awake, Start, Update |
| ZombieManager | `Assets/Scripts/00_Core/ZombieManager.cs` | 79.413 | 55 | Awake, Start |
| OnlineNetworkServer | `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs` | 72.670 | 25 | Awake, Start, OnApplicationQuit, OnDestroy |
| OnlineNetworkClient | `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs` | 47.273 | 20 | Awake, Update, OnDestroy |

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

**Estado:** auditoría dirigida de seis componentes completada a nivel de fuente y dependencias singleton textuales. No es auditoría funcional completa ni se ha implementado refactorización. No se compiló el juego y no se alteraron escenas, prefabs, protocolo o saves.
