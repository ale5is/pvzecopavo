# Auditoría de ownership por instancia y referencias de escena

Fecha: 13-12-2026
Repositorio: `ale5is/pvzecopavo`
Rama: `refactor/architecture-audit`
HEAD de referencia: `054aad1091980b102c75b7eadd98b0dcb5581fcf`

## Propósito

Convertir el inventario de escenas en un mapa utilizable para reconstruir el proyecto en escenas nuevas. Este pase añade rutas completas y correlación por `GameObject fileID`; no mueve objetos, no cambia prefabs ni altera scripts de runtime. Los destinos indicados son candidatos de ownership, no autorización para mover un subárbol sin comprobar sus dependencias y ciclo de vida.

## Evidencia generada

Los siguientes CSV se generaron a partir de `Assets/Scenes/level0.unity`, `AuditReports/19-scene-object-script-map.csv` y `AuditReports/07-missing-references.csv`:

| Informe | Cobertura | Uso |
|---|---|---|
| `31-scene-component-path-index.csv` | 4.933 filas de componentes, 1.621 GameObjects únicos, ruta jerárquica y `GameObject fileID` | Localizar cada componente en su objeto y subárbol real |
| `32-scene-serialized-reference-index.csv` | 17.987 registros de referencia/evento, unidos por ruta al `GameObject fileID` cuando la ruta es única | Rastrear referencias serializadas hasta el objeto propietario |
| `33-scene-root-ownership-review.csv` | 29 raíces con objetos, componentes, scripts y estados activo propio/activo en jerarquía | Comparar el peso y la activación de cada raíz |
| `34-canvas-subtree-ownership-review.csv` | 134 grupos de hijos directos de `Canvas`, con componentes, scripts, referencias y destino candidato | Separar la UI por función sin mover `Canvas` completo |
| `42-scene-reference-graph.csv` | 12.960 referencias reales con `GlobalObjectId`, fileID, ruta fuente y destino | Grafo exacto de referencias entre objetos de las dos escenas y assets |
| `43-scene-component-fileid-index.csv` | 4.969 componentes y 1.633 GameObjects de las dos escenas | Índice exacto de componentes y fileIDs |
| `44-scene-unityevent-exact-index.csv` | 166 UnityEvents persistentes de escena con target y método | Verificar listeners y receptores reales |
| `45-scene-object-reference-edges.csv` | 9.157 edges a objetos de escena, separados por tipo estructural/funcional | Grafo dirigido entre objetos/componentes |
| `46-scene-root-dependency-summary.csv` | 40 pares de raíces fuente/destino, 21 cruzan raíces | Dependencias de alto nivel |
| `47-canvas-subtree-exact-dependency-summary.csv` | 39 pares subárbol Canvas/destino, 12 cruzan a otra raíz | Contratos que necesita cada panel |
| `48-missing-swf-reference-audit.csv` | Dos referencias ausentes `FTRuntime.SwfClip._clip`, con GUID y fileID de origen/destino | Bloqueos de contenido SWF por recuperar |

Los índices `31`/`32` son el primer pase por nombre/ruta y conservan su utilidad para consultar subárboles. Para cerrar sus ambigüedades ejecuté `Assets/Editor/SceneOwnershipReferenceAudit.cs`, que usa `GlobalObjectId` sobre los objetos reales cargados por Unity. El grafo exacto contiene **12.960 referencias**: 9.157 a objetos de escena, 3.799 a assets, tres referencias a meshes built-in/no persistentes y una referencia ausente. El índice `43` cubre las dos escenas con **1.633 GameObjects y 4.969 componentes**, sin Missing Scripts. Por tanto, las 51 rutas fuente y los destinos duplicados de los informes heurísticos ya no requieren asignación por nombre: `42` contiene los IDs y paths reales.

El grafo de escenas detecta una referencia ausente en `New/Zombie_boss.fla._Stage_`, componente `FTRuntime.SwfClip`, propiedad `_clip`; el inventario global de prefabs detecta otra en `Zombie_digger/Digger_rising_dirt`. Los dos detalles están en `48-missing-swf-reference-audit.csv`:

| Origen | GameObject fileID | Componente fileID | GUID del clip ausente | Clip local fileID |
|---|---:|---:|---|---:|
| `Assets/Scenes/level0.unity` — `New/Zombie_boss.fla._Stage_` | `616` | `5478` | `e30b2d486f58dfc4f80a90d78687a533` | `11400000` |
| `Assets/GameObject/Zombie_digger.prefab` — `Zombie_digger/Digger_rising_dirt` | `1969106005120503` | `114356319167443197` | `86d6e12196d2cea418c30c84446ebf2b` | `11400000` |

Ambos usan el script GUID `57c37112d112a1b20c0a1300a1afd851` (`FTRuntime.SwfClip`). No se encontró `.meta` para ninguno de los GUID de clip ni archivos `.fla`, `.swf` o `.bytes` dentro de `Assets`; no se inventan clips ni se reemplazan por placeholders silenciosamente. Las tres referencias `builtin-or-nonpersistent` restantes son meshes `TextMeshPro Mesh` de `AlmanacScence/CardPage/Almanac_Loader/Text1`, `Text2` y `Text3`; no son assets perdidos.

`AuditReports/45-scene-object-reference-edges.csv` conserva las 9.157 referencias entre GameObjects/componentes, separando edges estructurales de campos funcionales. `46-scene-root-dependency-summary.csv` y `47-canvas-subtree-exact-dependency-summary.csv` condensan el grafo funcional: **2.587 edges funcionales, 21 pares de raíces con dependencia cruzada y 12 pares de subárbol Canvas hacia otra raíz**. No hay edges serializados entre escenas distintas; el salto `Boot` → `level0` se realiza por código desde `BootLoader`.

Cruces de mayor impacto:

- `Canvas/Battle` → `MultiplayerScene`: 17 edges; → `Managers`: 7; → `Main Camera`: 4; → `GameManager`: 2; → `ServerOnlineHost` y `ServerOnlineClient`: uno cada uno.
- `GameManager` → `Canvas`: cinco edges de escena, además del prefab `SaveOption`.
- `Managers` → `Canvas`: seis; → `Main Camera`: cinco; además de `ServerOnlineHost`, `MultiplayerScene`, `GobalLight`, `MapManager`, `Lightning`, `GameManager` y `AudioManager`.
- `GameObject` (`GuestPlayerManager`) → `MultiplayerScene`: ocho edges.

Los informes `40`/`41` son el inventario auxiliar por nombre de campos de Canvas; para resolver targets y fileIDs debe preferirse `42`/`45`/`47`.

## Hallazgos de composición y ciclo de vida

### `Canvas` no es una unidad migrable

`Canvas` concentra **1.062 GameObjects, 3.467 filas de componentes y 44 scripts distintos**. De ellos, 1.037 tienen `activeSelf = true`, pero solo 396 están activos en la jerarquía al cargar la escena. El estado activo del objeto por sí solo no determina si `Awake`, `OnEnable` o `Start` ya se ejecutaron.

Los grupos de mayor tamaño y sus destinos candidatos son:

| Subárbol | GameObjects | Componentes | Scripts | Activos en jerarquía | Destino candidato |
|---|---:|---:|---:|---:|---|
| `Battle` | 399 | 1.348 | 20 | 0 | `GameplayHUD` |
| `CreatePanel` | 184 | 582 | 1 | 184 | `GameplayTools` / herramientas creativas |
| `MoreOption` | 81 | 243 | 1 | 0 | Overlay compartido de opciones/estadísticas |
| `Menu` | 81 | 187 | 3 | 72 | `Frontend` |
| `SomeItem` | 53 | 121 | 1 | 53 | Contenido visual del catálogo / Frontend |
| `LevelSelect` | 49 | 160 | 2 | 48 | `Frontend` / selección de nivel |
| `PvPSelector` | 49 | 159 | 1 | 49 | `Frontend` / selección de modo multijugador |
| `CustomLevel` | 49 | 156 | 1 | 39 | `CustomContent` / editor de niveles |
| `startBackRight` | 47 | 121 | 12 | 47 | `Frontend` / navegación principal |
| `CustomMap` | 39 | 126 | 1 | 39 | `CustomContent` / editor de mapas |
| `SetPanel` | 28 | 86 | 1 | 0 | `GameplayHUD` / pausa |

`Battle`, `MoreOption` y `SetPanel` están inactivos en la jerarquía inicial. `UIManager.InitializeBattleUIOnSceneStart()` activa `BattleUI` durante dos frames y luego lo desactiva para ejecutar la inicialización de sus hijos. Esa activación temporal es un contrato de bootstrap, no un detalle visual. Al reconstruir la escena debe sustituirse por inicialización explícita de servicios/presenters antes de eliminar el warmup.

`StatsManager` vive dentro de `Canvas/MoreOption/StatisticsPage`; su `Awake` asigna `StatsManager.Instance`, pero `MoreOption` no está activo al inicio y queda fuera del warmup de `Battle`. No se debe convertir la vista de estadísticas en el owner del servicio de estadísticas. La arquitectura destino debe inicializar un `StatsService` desde `CoreServices` y mantener `StatisticsPageView` como vista.

`Canvas/ReConnect` es la instancia activa que inicializa `ReConnect.Instance`. `Canvas/HostPassword` contiene otra instancia de `ReConnect`, pero su padre está inactivo; no confundir ambas ni permitir que el formulario legacy sobrescriba el singleton si se activa. En el YAML actual no aparece un listener persistente `UIManager.ConfirmPassword` ni ese método en `UIManager.cs`; no inventar ni reasignar un callback. Verificar el botón solo si el formulario legacy vuelve a habilitarse.

`FadeEffPanel` también está inactivo y fuera del warmup. El camino de map fade está deshabilitado por el valor serializado actual; si se habilita, debe inicializarse o comprobarse explícitamente antes de invocarlo.

### UnityEvents y AnimationEvents

Los informes `14-animation-event-method-candidates.csv` y `15-unityevent-target-resolution.csv` muestran:

- **427 AnimationEvents**; los 427 tienen un único script candidato por nombre de método en el análisis estático. Esto permite localizar el receptor, pero todavía no demuestra firma compatible ni ejecución en runtime.
- **166 UnityEvents persistentes en las escenas**; los 166 targets y métodos se encontraron en `44-scene-unityevent-exact-index.csv`.
- El informe global `15` incluye además eventos de prefabs: 186 en total, 167 con método encontrado. Los 19 targets no resueltos pertenecen a componentes de DebugUI del paquete de Unity Render Pipelines (`Assets/GameObject/DebugUI...`), no a métodos propios ausentes del catálogo de `Assets/Scripts`.
- La búsqueda actual no confirma un callback roto de código propio en escenas. Mantener los listeners serializados y volver a validarlos después de mover los objetos; no reconstruir UnityEvents solo por nombres de botones.

### Raíces que mezclan responsabilidades

- `Managers` es un solo GameObject con nueve scripts: `PlayerManager`, `PlantManager`, `ZombieManager`, `LV`, `LV2`, `LVManager`, `SkyManager`, `NormalSprite` y `LvItemManager`. Deben tener owners separados por sistema/ciclo de vida; no se debe trasladar la raíz como bloque ni asumir que el orden de `Awake` es irrelevante.
- `Main Camera` contiene `CameraControl` junto con `SeedBank`, `ConveyorBelt` y `SlotMachine`. La cámara pertenece a `GameplayWorld`; los tres últimos son UI/HUD y deben extraerse manteniendo referencias, orden y estado de selección.
- `GameManager` y `ChooseSave` comparten la raíz `GameManager`. `GameManager` persiste con `DontDestroyOnLoad` y actualmente hace de fachada para perfil, settings, estadísticas, progreso y contenido personalizado. Debe permanecer como fachada compatible durante la extracción de repositorios/servicios.
- `AudioManager` persiste con `DontDestroyOnLoad`; su owner debe ser único en `CoreServices` y no duplicarse al cargar Frontend o Gameplay.
- `UnityServicesInitializer` persiste con `DontDestroyOnLoad` desde `ServerOnlineManager`. Es parte de la sesión/infraestructura multijugador, no de la UI de lobby.
- `BootLoader` persiste solo durante la transición inicial, carga `level0`, espera `GameManager.IsStartupReady` y se destruye al terminar. Debe seguir siendo bootstrap/transición, no un servicio persistente de sesión.
- `SceneInputCompat` tiene un creador `RuntimeInitializeOnLoadMethod` y código para persistir, pero `UseManualDispatch` está en `false`; actualmente se deshabilita y no debe considerarse un dispatcher de input activo.
- `GuestPlayerManager` solo persiste cuando se cumple su condición `dontDestroyOnLoad`; su creación y destrucción deben asignarse al owner de la sesión invitada.

### Singletons y lifetime estático

`AuditReports/35-singleton-lifecycle-review.csv` inventaría **61 candidatos singleton** con sus adjuntos en escenas/prefabs, asignación de instancia, métodos `OnDestroy`, llamadas `DontDestroyOnLoad` y factories de runtime. La búsqueda estática detecta cinco scripts con llamada `DontDestroyOnLoad`, un `RuntimeInitializeOnLoadMethod`, nueve métodos `OnDestroy` y nueve asignaciones de limpieza de referencia estática. Son indicadores para revisión; el CSV no afirma que cada `OnDestroy` limpie exactamente el campo singleton ni que todo singleton deba persistir.

- Persistencia efectiva de servicios: `GameManager`, `AudioManager` y `UnityServicesInitializer`; `GuestPlayerManager` la condiciona a `dontDestroyOnLoad` y a que sea raíz. No crear copias al cargar escenas.
- `SceneInputCompat` es una factory de runtime con `DontDestroyOnLoad`, pero `UseManualDispatch = false` hace que el método de creación salga sin crear el objeto. No es un servicio de input activo en este estado.
- `PoolManager` no es `MonoBehaviour`: es un singleton C# lazy, sin adjunto de escena/prefab. Crea el GameObject `PoolObj` al devolver objetos al pool. `LVManager` llama `ClearPool()` durante el reset de partida; la nueva arquitectura debe añadir un límite explícito de sesión/escena para vaciarlo al descargar GameplayWorld, sin convertirlo automáticamente en un servicio global persistente.
- Los demás singletons son mayormente scene/prefab-bound. Los que no limpian el campo estático en `OnDestroy` deben revisarse con el ciclo real de carga/descarga; no se deben trasladar todos a `CoreServices` por el mero hecho de exponer `Instance`.

### Inventario de scripts y destino arquitectónico candidato

`AuditReports/36-script-migration-ownership-review.csv` cruza el catálogo de scripts con adjuntos de escena/prefab, tamaño, métodos aproximados, riesgos y dirección de refactor. El catálogo tiene **474 entradas: 470 scripts bajo `Assets/Scripts` y cuatro herramientas bajo `Assets/Editor`**. Hay 115 scripts con componentes en escenas y 206 con componentes en prefabs (las categorías se solapan); 159 no aparecen adjuntos directamente a escena ni prefab. Esos 159 no se consideran código muerto: hay que revisar instanciación por código, `Resources`, reflexión, callbacks y referencias indirectas.

| Área actual | Scripts | Destino candidato |
|---|---:|---|
| Multiplayer | 81 | `MultiplayerSession` + presentación/UI separada |
| Plant gameplay | 68 | `GameplayWorld/Plants` |
| Zombie gameplay | 64 | `GameplayWorld/Zombies` |
| World/level content | 49 | `GameplayWorld` / mapa, oleadas y clima |
| Combat/effects | 46 | `GameplayWorld` / combate, efectos y pooling |
| Domain types/contracts | 37 | `SharedContracts` / contratos serializados y de red congelados |
| UI/presentation | 36 | Separar `Frontend`, `GameplayHUD` y overlays compartidos |
| Core/global services | 31 | `CoreServices` detrás de fachadas de compatibilidad |
| Frontend/start scene | 24 | `Frontend` |
| Runtime framework | 22 | `RuntimeFoundation` / adaptadores de assets y runtime |
| Persistence models | 9 | `Persistence` / contratos versionados |
| Editor tooling | 4 | `EditorOnly` |
| Build/framework metadata | 3 | Infraestructura de build/editor |

El destino por área es un primer corte, no una decisión clase por clase. En particular, Multiplayer debe separarse entre transporte/autoridad, DTO/protocolo, sesión y presentación; UI/presentation entre Frontend y GameplayHUD; Core entre servicios y fachadas; y los 37 contratos deben conservar valores numéricos de enums, nombres serializados y compatibilidad de wire format.

### Descomposición del GameObject `Managers`

`AuditReports/38-managers-component-reference-audit.csv` registra **97 referencias serializadas de campos** de los nueve componentes de la raíz `Managers`, excluyendo `m_GameObject` y `m_Script`. La correlación por nombre y tipo encontró 18 destinos únicos por tipo, siete por nombre único, 71 referencias a assets externos y un nombre ambiguo (`Shovel`). Orden serializado actual de componentes:

1. `PlayerManager`
2. `PlantManager`
3. `ZombieManager`
4. `LVManager`
5. `LV`
6. `SkyManager`
7. `NormalSprite`
8. `LvItemManager`
9. `LV2`

Los `Awake()` revisados asignan principalmente su `Instance`; `PlantManager` también prepara su catálogo de `PlantType`, y `LVManager` comprueba que `BattlePlayerList` esté asignado. `ZombieManager.Start()` prepara tipos de zombi y `SkyManager.Start()` inicializa el estado/partículas del clima. Aun cuando el trabajo de `Awake` sea pequeño, no se debe cambiar la raíz completa ni perder las referencias del Inspector.

- `PlayerManager` mezcla economía/recurso de jugador con replicación de red y presentación de contadores (`SeedBank`/`Coinbank`); destino: `PlayerState` + `ResourceEconomyService` y adaptador de replicación, dejando las vistas fuera.
- `PlantManager` y `ZombieManager` son registros/operadores de entidades; destino: `PlantRegistry` y `ZombieRegistry` dentro de `GameplayWorld`, conservando orden de alta/baja y pooling.
- `LVManager` gobierna oleadas/estado de partida pero referencia `Canvas/Battle/PlayerList` (`BattlePlayerList`) y `Canvas/Battle/FlagMeter`; reemplazar esas referencias por puertos de presentación antes de separar HUD y mundo.
- `LV` contiene definición/configuración y lógica de nivel en un script muy grande; no moverlo entero a `ScriptableObject`. Separar primero `LevelDefinition`/datos serializados de `LevelRuntimeController` conservando IDs, enum values, eventos y listas.
- `SkyManager` es el acoplamiento más ancho: referencia `GameManager`, `AudioManager`, `LV`, `LVManager`, `LvItemManager`, `PlantManager`, `MapManager`, `GobalLight`, efectos, `OnlineNetworkServer`, `PvPSelector`, `SpectatorList`, `StatsManager`, `Timetable` y objetos de clima. Dividir simulación de clima, presentación/partículas, audio y sincronización de red; no mover el monolito sin puertos.
- `NormalSprite` es un catálogo de contenido, no un manager de gameplay: tiene 75 campos/referencias de sprites y un prefab `SpriteDisplay`; destino: catálogos por dominio/Frontend/GameplayHUD, manteniendo GUID y asignaciones.
- `LvItemManager` administra jarrones y cerebros zombis; permanece en `GameplayWorld` con lifecycle/reset explícito.
- `LV2` contiene datos/recetas de subniveles para un modo; extraer datos versionados después de verificar quién instancia/consulta ese componente.

### Inventario completo de las 29 raíces de `level0`

Todas las siguientes entradas son **GameObjects raíz de `level0.unity`**, no escenas independientes. Los conteos proceden de `33-scene-root-ownership-review.csv`.

| Raíz | GameObjects | Scripts | Owner/destino candidato |
|---|---:|---:|---|
| `AcvmentScence` | 8 | 2 | `Frontend/Achievements` |
| `AlmanacScence` | 115 | 5 | `Frontend/Almanac` |
| `AudioManager` | 5 | 1 | `CoreServices/Audio` (persistente) |
| `AwardScene` | 13 | 1 | `Frontend/Rewards` |
| `BlockSprite` | 1 | 0 | `GameplayWorld/BoardPresentation` |
| `Canvas` | 1.062 | 44 | Dividir entre Frontend, GameplayHUD, SharedOverlay y GameplayTools |
| `CobCannonTarget` | 1 | 1 | `GameplayWorld/CombatEffects` |
| `CustomScence` | 26 | 2 | `CustomContent` |
| `debug` | 1 | 1 | `DevelopmentOnly` (inactivo) |
| `GameManager` | 1 | 2 | `CoreServices/ProfilePersistence` + fachada temporal de compatibilidad |
| `GameObject` | 1 | 1 | `MultiplayerSession/GuestPlayerManager` (persistencia condicional) |
| `Global Volume` | 1 | 0 | `Presentation/Rendering` |
| `GobalLight` | 1 | 1 | `GameplayWorld/EnvironmentLighting` |
| `Hammer` | 4 | 1 | `GameplayWorld/CombatPresentation` |
| `Lightning` | 6 | 1 | `GameplayWorld/WeatherVFX` (raíz inactiva) |
| `Mailbox_table` | 12 | 2 | `Frontend/Mailbox` |
| `Main Camera` | 47 | 4 | Dividir CameraRig, GameplayHUD/CardSelection y WeatherVFX |
| `Managers` | 1 | 9 | Dividir GameplayWorld managers y catálogo de contenido |
| `MapManager` | 1 | 1 | `GameplayWorld/MapGrid` |
| `MoregameScene` | 10 | 3 | `Frontend/ModeAndMapSelection` |
| `MultiplayerScene` | 89 | 10 | `Frontend/MultiplayerLobby` |
| `New` | 35 | 3 | Boss/SWF legacy e Icecone; preservar hasta recuperar clips fuente |
| `ServerOnlineClient` | 1 | 1 | `MultiplayerSession/ClientRuntime` |
| `ServerOnlineHost` | 1 | 1 | `MultiplayerSession/HostRuntime` |
| `ServerOnlineManager` | 1 | 1 | `MultiplayerSession/ServicesBootstrap` |
| `StartScenes` | 63 | 16 | `Frontend/MainMenu` |
| `StoreScence` | 112 | 4 | `Frontend/Store` |
| `SwfManager` | 1 | 1 | `Presentation/LegacySwfRuntime` |
| `TallNut_1` | 1 | 0 | Contenido estático de GameplayWorld; revisar origen/prefab antes de mover |

No hay una raíz equivalente a `CoreServices` ni escenas separadas para Frontend/GameplayWorld todavía. Esta tabla es el mapa de ownership de alto nivel; las tablas de dependencias anteriores determinan qué campos deben re-enlazarse al separar cada raíz.

### Otras raíces relevantes

| Raíz actual | Composición confirmada | Destino candidato |
|---|---|---|
| `StartScenes` | 63 GameObjects, 16 scripts | `Frontend` / menú principal |
| `MoregameScene` | 10 GameObjects, 3 scripts | `Frontend` / selección de mapas y modos |
| `AlmanacScence` | 115 GameObjects, 5 scripts | `Frontend` / almanaque |
| `StoreScence` | 112 GameObjects, 4 scripts | `Frontend` / tienda |
| `AcvmentScence` | 8 GameObjects, 2 scripts | `Frontend` / logros |
| `AwardScene` | 13 GameObjects, 1 script | `Frontend` / recompensas/resultados |
| `MultiplayerScene` | 89 GameObjects, 10 scripts | `Frontend` / lobby |
| `CustomScence` | 26 GameObjects, 2 scripts | `CustomContent` |
| `ServerOnlineManager` | `UnityServicesInitializer` | `MultiplayerSession` / bootstrap de servicios |
| `ServerOnlineHost` | `OnlineNetworkServer` | `MultiplayerSession` / host runtime |
| `ServerOnlineClient` | `OnlineNetworkClient` | `MultiplayerSession` / client runtime |
| `SwfManager` y `New` | runtime SWF y contenido de jefe | Adaptador de presentación/contenido; preservar hasta recuperar los clips fuente |

En `New/Zombie_boss.fla._Stage_` la referencia serializada `FTRuntime.SwfClip._clip` continúa rota. El objeto no se elimina por estar inactivo: el clip original debe recuperarse por GUID/historial o reconstruirse desde la fuente Flash con equivalencia verificable.

### Descomposición de `Main Camera`

`Main Camera` contiene **47 GameObjects, 113 filas de componentes y cuatro scripts**. No es una cámara pura:

- `Main Camera`: `Camera`, `AudioListener`, `CameraControl` y componente `Volume`.
- `Main Camera/SeedBankOffline`, `ConveyorBelt` y `SlotMachine`: tres sistemas de HUD/selección de cartas que deben pasar a `GameplayHUD` como prefabs o vistas de dominio.
- `Main Camera/Rain`, `Snow`, `Hail`, `NormalLightning` y `ScrollFog`: presentación de clima/efectos, dependiente de `SkyManager`; `NormalLightning` está inactivo al inicio.

`AuditReports/39-main-camera-component-reference-audit.csv` contiene las 22 referencias serializadas de los scripts de esa raíz: 11 de `SeedBank`, 10 de `SlotMachine` y una de `ConveyorBelt`. `CameraControl` no tiene campos serializados en ese objeto, pero usa `MapManager`, `Timetable`, `GobalEffManager` y `SkyManager` mediante singletons. Además, las llamadas de código muestran:

- `SeedBank` depende de `LV`, `UIManager`, `SeedChooser`, `ZombieChooser`, `MapManager`, `SkyManager`, `LVManager`, `ConveyorBelt`, `GameManager` y `OnlineNetworkServer`.
- `ConveyorBelt` depende de `LV`, `MapManager`, `LVManager`, `SeedBank` y `GameManager`.
- `SlotMachine` depende de `LV`, `SeedBank`, `ZombieManager`, `SkyManager`, `LvItemManager`, `AudioManager`, `GameManager`, `PlayerManager` y `ChatInput`.

La reconstrucción debe separar `CameraRig`, `GameplayHUD/CardSelection` y `WeatherVFX`; no arrastrar las 47 instancias como un único prefab. Las tres vistas HUD necesitan contratos para estado de nivel, economía/recursos, cartas y replicación online. Las partículas/clima deben recibir un `WeatherPresentation` owner, no permanecer parentadas a la cámara por conveniencia.

### Dependencias de campos de los scripts bajo `Canvas`

`AuditReports/40-canvas-script-field-dependency-audit.csv` y `41-canvas-cross-subtree-dependency-summary.csv` cubren **447 campos serializados de componentes/scripts bajo Canvas**, distribuidos en 96 objetos fuente. La correlación por nombre/tipo clasificó 115 referencias dentro del mismo subárbol, 48 hacia otro subárbol de Canvas, 30 dependencias resueltas hacia otras raíces, 108 assets externos y 146 referencias ambiguas. Los 30 cruces resueltos son un mínimo: las 146 ambiguas requieren desambiguación por local fileID.

El subárbol `Battle` tiene 117 campos: 27 cruces resueltos hacia otros sistemas/raíces y 41 ambiguos. Ejemplos de contratos que deben invertirse antes de extraerlo:

- `SeedChooser` enlaza `GameManager`, `Managers/LV`, `Managers/LVManager`, `ServerOnlineClient`, `SpectatorList`, `SeedBankOffline` y `Main Camera/CameraControl`.
- `Timetable` enlaza `SkyManager`, `LV`, `GameManager`, `ServerOnlineHost`, `NormalSprite`, `CameraControl` y `Volume`.
- `FlagMeter` enlaza `LVManager` y `LV`; `LVManager` a su vez referencia `BattlePlayerList` y `FlagMeter`.
- `BattlePlayerList` mantiene arrays de Animator para palas/martillos y los `PlayerShow` contienen selectores de grid.

Esto confirma que `Battle` mezcla vista, selección, tiempo/estado, red y referencias al mundo. Debe migrarse como varias vistas/presenters con interfaces de sesión y mundo, no como un panel único acoplado a singletons. `HostGameC` y `JoinGameLoc` tienen 39 campos cada uno; `LevelSelect` 35; `SetPanel` 33 y `CreatePanel` 31. Los índices conservan cada campo para poder reconstruir bindings sin adivinar.

### Acoplamiento persistente entre `GameManager` y UI de `level0`

`AuditReports/37-persistent-root-scene-reference-audit.csv` identifica seis campos serializados en la raíz persistente `GameManager`:

| Componente persistente | Campo | Referencia actual | Consecuencia para la migración |
|---|---|---|---|
| `GameManager` | `StatsManager` | `Canvas/MoreOption/StatisticsPage` | Servicio persistente conserva una referencia directa a una vista inactiva de `level0` |
| `ChooseSave` | `SaveOption` | Prefab `Assets/GameObject/SaveOption.prefab` | Mantener el prefab/contenido del selector de perfiles |
| `ChooseSave` | `Content` | UI de `ChooseSaveUI` | Referencia a contenedor de UI de escena |
| `ChooseSave` | `AddUser` | UI `AddUser` | Referencia a vista/controlador de creación de perfil |
| `ChooseSave` | `EditUser` | UI `EditUser` | Referencia a vista/controlador de edición de perfil |
| `ChooseSave` | `ShowCanvas` | `Canvas/ChooseSaveUI` | Referencia a panel de escena |

`GameManager.Awake()` marca su GameObject como persistente. `ChooseSave` está en el mismo GameObject, por lo que también sobrevive aunque sea un controlador con referencias de UI. Además, `GameManager.StatsManager` apunta a un componente que vive bajo `MoreOption`, inactivo en la jerarquía inicial. Antes de descargar `level0`, separar la autoridad de perfil/estadísticas de sus vistas y permitir que Frontend registre/revoque sus bindings; no persistir referencias a `StatisticsPage`, `ChooseSaveUI`, `AddUser` ni `EditUser`.

### Riesgo de lifetime en `Boot`

En `Boot.unity`, `BootLoader` está adjunto a `Canvas/loader`, no a un GameObject raíz. Su `Start()` llama `DontDestroyOnLoad(gameObject)` y luego ejecuta `LoadSceneAsync("level0")`, espera `GameManager.IsStartupReady` y finalmente se destruye. Unity solo garantiza `DontDestroyOnLoad` para GameObjects raíz o componentes en raíces; por eso el llamado sobre `Canvas/loader` es un **riesgo estático de bootstrap** que requiere comprobarse en Play Mode/log. La solución de arquitectura es un GameObject raíz `Bootstrap` que posea `BootLoader` y referencias al progreso, o persistir conscientemente la raíz `Canvas`; no marcar como persistente un hijo aislado.

`Boot` también tiene su propio `EventSystem`; `level0` contiene otro en `Canvas/EventSystem`. En la carga single-mode actual el de Boot debería salir con la escena, pero una transición additive futura debe garantizar que solo haya un EventSystem/InputModule activo.

### Escenas reales frente a raíces que parecen escenas

`Assets/Scenes` y `ProjectSettings/EditorBuildSettings.asset` contienen solo dos escenas habilitadas: `Boot.unity` y `level0.unity`. La única llamada de carga encontrada en scripts es `SceneManager.LoadSceneAsync(firstScene)` en `BootLoader.cs`; no existe todavía un flujo additive ni una escena separada para menú, tienda, almanaque o multijugador.

Los nombres `StartScenes`, `MoregameScene`, `AlmanacScence`, `StoreScence`, `AcvmentScence`, `AwardScene`, `MultiplayerScene` y `CustomScence` son GameObjects raíz dentro de `level0.unity`, no assets `.unity`. La nueva arquitectura debe crear escenas/prefabs reales para esos dominios; no asumir que basta con cambiar el nombre de una escena existente o mover un GameObject con nombre parecido.

## Arquitectura de destino y orden de migración

1. **Boot** conserva carga, progreso, errores y transición. No aloja managers de gameplay ni pantallas.
2. **CoreServices** adquiere owners únicos para perfil, settings, persistencia, estadísticas, audio y coordinación de transición. `GameManager` permanece temporalmente como fachada de compatibilidad.
3. **Frontend** recibe menú, perfiles, selección de nivel/modo, tienda, almanaque, logros, recompensas y lobby. Los paneles pequeños se extraen como prefabs autocontenidos, no como una escena por botón.
4. **GameplayWorld** adquiere mapa/grid, managers de partida, actores, clima, oleadas, cámara y pooling.
5. **GameplayHUD** recibe Battle, SeedBank, selección de cartas, pausa, chat y overlays de partida; se conecta a contratos de sesión y no a búsquedas globales.
6. **MultiplayerSession** posee NGO/transport/Relay, autenticación, host/cliente, reconexión y autoridad. El lobby y HUD permanecen en sus escenas de presentación. No colocar `NetworkBehaviour` bajo la raíz/hijos de `NetworkManager`.
7. **CustomContent** separa editor de mapas/niveles y sus repositorios del mundo de batalla activo.
8. Validar cada lote antes de cambiar Build Settings o retirar objetos legacy. Mantener la escena antigua como ruta de compatibilidad hasta probar todos los modos.

## Bloqueos antes de mover escenas

- Recuperar o reconstruir los dos clips SWF ausentes de `New/Zombie_boss.fla._Stage_._clip` y `Zombie_digger/Digger_rising_dirt._clip`; conservar objetos, prefab y dependencias hasta validar equivalencia visual/funcional.
- Completar la asignación de owner por instancia para los subárboles visuales aún genéricos; `34-canvas-subtree-ownership-review.csv` deja un grupo (`fu`) sin destino y el resto como candidatos provisionales.
- Cerrar activación dinámica, listeners, AnimationEvents, Animator, `SendMessage`, reflexión, instanciación por código y dependencias entre escenas/prefabs. Los mapas estáticos ayudan a localizar, pero no prueban ejecución.
- Mantener sin cambios los contratos de saves/DTO/enums, APIs de plantas/zombis, IDs de niveles, pooling, input, rendering y protocolo.
- Ejecutar Play Mode de arranque, Frontend, aventura, minijuegos, puzzle, PvP, custom maps/levels, LAN, Relay, reconexión, guardado y reinicios después de cada lote.

## Estado de esta pasada

- Se generaron los índices 31–48; el pase `42`/`43` resuelve por GlobalObjectId las ambigüedades del pase heurístico y localiza la referencia ausente de escena; `48` añade la referencia ausente del prefab.
- No se modificaron escenas, prefabs ni scripts de runtime en esta pasada.
- El blueprint de reconstrucción ya tiene una base por `GameObject fileID`, pero **la asignación semántica de ownership no está cerrada** y la migración a escenas nuevas todavía no comenzó.
- No se creó commit ni se hizo push. Se preserva el árbol de trabajo preexistente.

## Addendum: mapa actual de scripts para reconstrucción (13-12-2026)

El `Assets/SCRIPT_MAP.csv` histórico no es autoridad para migrar: provenía de un árbol previo, tenía destinos obsoletos y colisionaba por basename. Se regeneró desde el árbol actual mediante `Tools/generate_script_map.py`, usando como entradas el catálogo de migración, ownership, campos serializados, llamadas/candidatos API, dependencias de código, referencias de componentes de escena y uso en prefabs.

Resultado reproducible:
- 478 archivos C# actuales, cada uno con una fila única.
- 478 GUID `.meta` presentes y únicos; cero metas/GUID ausentes.
- Cero filas obsoletas y cero scripts actuales fuera del catálogo de auditoría.
- La colisión `SwampStone.cs` queda representada como dos rutas/GUID distintos: `Assets/Scripts/01_Gameplay/World/SwampStone.cs` y `Assets/Scripts/02_StartScene/SwampStone.cs`. No se fusionan ni se escoge destino por basename.
- El mapa contiene namespace, tipos/base types, área/destino candidato, riesgo, adjuntos, IDs de GameObject/componente en escena/prefab, campos serializados candidatos, firmas/métodos, callers textuales candidatos y dependencias entrantes/salientes.
- Las referencias serializadas cuyo informe fuente solo identifica el GameObject se etiquetan como candidatas a nivel de GameObject; no se presentan como binding exacto a un MonoBehaviour cuando el fileID del componente no está resuelto.

`Tools/test_generate_script_map.py` valida cobertura del árbol, GUIDs únicos, presencia de columnas de evidencia y conservación de la colisión. Suite Python completa: 120/120 PASS.

El validador puro `LoadLVBagValidator` se separó de `LVManager` y se ubica en `Assets/Scripts/03_Multiplayer/Validation`; las fronteras de red y gameplay llaman directamente al servicio. `LVManager.TryValidateLoadLVBag` queda como fachada de compatibilidad. Unity Editor conserva su evidencia independiente en `AuditReports/UnityEditor/`, sin pisar los CSV estáticos.

La migración de almacenamiento también se extrajo de `GameManager` a `LegacyWindowsStorageMigrator`, un servicio filesystem-only. Seis pruebas de Editor ejercitaron copia, conflicto repetido, recuperación tras fallo, temporal huérfano, lock y junction real (6 PASS, 0 skips), manteniendo el GameManager como orquestador de startup.

La seguridad de transporte se avanzó con la actualización de UTP 1.5.0 a 2.1.0: `LanTransportSecurity` configura DTLS directo con certificado/clave del host y pinning del certificado público en clientes; Relay activa `UseEncryption` además de `dtls`. Cuatro pruebas Editor verifican fail-closed y wiring (4 PASS). La generación de certificados PowerShell 7 y el handshake real host/cliente aún requieren ejecución externa.

### Matriz mínima antes de cada movimiento

El CSV es un índice de navegación, no una orden de movimiento. Antes de trasladar una instancia/script a una escena nueva, el lote debe resolver explícitamente:

1. Owner de ciclo de vida (Bootstrap persistente, CoreServices persistente, Frontend por escena, GameplayWorld por sesión, GameplayHUD por escena/sesión, MultiplayerSession por red).
2. Identidad estable de cada instancia: escena/prefab, ruta jerárquica, GameObject fileID/GlobalObjectId, component fileID, script GUID y orden de componente.
3. Entradas/salidas: campos serializados, UnityEvents, AnimationEvents, Animator parameters/states, llamadas/callers, `SendMessage`, reflection, Resources/Addressables, pooling y red.
4. Contratos que deben sobrevivir: JSON/save DTOs, enums, IDs de niveles, nombres de GameObjects consultados, rutas Resources, orden Awake/OnEnable/Start, ownership de red, y referencias de prefabs/escenas.
5. Puertos que sustituyen dependencias accidentales: Profile/Persistence, LevelSession, WorldMap/Grid, PlayerState/Economy, MultiplayerSession/Authority, Input, Audio y Presentation. Una vista recibe estado/acciones mediante interfaces y no obtiene managers globales por búsqueda.
6. Gate del lote: GUIDs y fileIDs preservados o remapeados de forma explícita, cero Missing Scripts, referencias serializadas resueltas, UnityEvents/AnimationEvents resueltos, prefab/scene import correctos, EditMode/PlayMode y comparación de comportamiento visual/funcional.

### Orden de reconstrucción recomendado

1. `Bootstrap` como raíz real persistente; corregir/validar primero el lifetime de `BootLoader` (hoy está bajo `Canvas/loader`) y la unicidad de EventSystem.
2. `CoreServices`: separar autoridad de perfil/guardado/settings/estadísticas/audio de las vistas de `level0`; el `GameManager` actual persiste y mantiene referencias a `ChooseSaveUI`, `AddUser`, `EditUser` y `StatisticsPage`, que deben convertirse en bindings de Frontend.
3. `Frontend`: menú, perfiles, tienda, almanaque, logros, recompensas, selección de nivel y lobby como grupos/prefabs de dominio, no una escena por botón.
4. `GameplayWorld`: managers, LV/LVManager, mapa/grid, actores, clima y pooling. Extraer LevelDefinition de LV antes de mover su gran catálogo de niveles.
5. `GameplayHUD`: Battle, SeedBank, cartas, pausa, chat y overlays conectados por puertos de sesión/mundo. No migrar `Battle` como bloque único: cruza managers, cámara, red y selección.
6. `MultiplayerSession`: transporte, autoridad, DTO/protocolo y reconexión, independiente del lobby/HUD. Mantener el handler host local como ruta separada de pruebas.
7. `CustomContent` y `EditorOnly`: repositorios/editores de niveles separados del mundo activo.

Los 21 cruces entre raíces y 17 cruces Canvas siguen siendo puertas de revisión obligatorias; no se han declarado cerrados por tener un mapa. Tampoco se ha trasladado aún ninguna escena/prefab/script: faltan decisiones de ownership por instancia, contratos de extracción y pruebas de regresión de todos los modos. Los seis Animator `New State` sin motion y los dos clips SWF ausentes se preservan sin inventar animaciones/recursos.

### Matriz exacta de dependencias para reconstrucción

`SCENE_REBUILD_DEPENDENCY_MATRIX.md` desarrolla los 21 pares de raíz con 75 aristas y las referencias por subárbol Canvas. El recálculo por `40-canvas-script-field-dependency-audit.csv` da 17 pares dirigidos/48 aristas al contar `<CanvasRoot>` como owner, no 12; la matriz registra la diferencia y las ambigüedades de bindings por nombre que impiden mover grupos con seguridad.
