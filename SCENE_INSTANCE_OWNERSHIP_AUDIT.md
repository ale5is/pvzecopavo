# Auditoría de ownership por instancia y referencias de escena

Fecha: 13-12-2026
Repositorio: `ale5is/pvzecopavo`
Rama: `refactor/architecture-audit`
HEAD de referencia: `054aad1091980b102c75b7eadd98b0dcb5581fcf`

> **Estado histórico:** las métricas y el inventario de 29 raíces de las secciones iniciales describen el checkout anterior a la migración `FrontendCatalog`. La composición y los índices exactos vigentes están en el addendum final y en `AuditReports/49-current-scene-dependency-refresh.md`.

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
- `Managers` → `Canvas`: dos; → `Main Camera`: cinco; → `GameManager`: uno. Las referencias serializadas a `ServerOnlineHost`, `MapManager` y `AudioManager` se eliminaron al trasladar esos owners a Multiplayer, WorldRuntime y CoreServices. `Lightning` se resuelve por `WorldLightingPresentationRegistry`; `GobalLight` por `GlobalLightContextRegistry` y Multiplayer por su registry de presentación.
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

`AuditReports/38-managers-component-reference-audit.csv` registra **97 referencias serializadas de campos** de los nueve componentes de la raíz `Managers`, excluyendo `m_GameObject` y `m_Script`. La correlación por nombre y tipo encontró 18 destinos únicos por tipo, siete por nombre único, 71 referencias a assets externos y un nombre ambiguo (`Shovel`). Orden serializado vigente según el índice exacto regenerado (component fileIDs):

1. `PlayerManager` (`5451`)
2. `PlantManager` (`5452`)
3. `ZombieManager` (`5453`)
4. `LV` (`5455`)
5. `LV2` (`5459`)
6. `LVManager` (`5454`)
7. `SkyManager` (`5456`)
8. `NormalSprite` (`5457`)
9. `LvItemManager` (`5458`)

Los `Awake()` revisados asignan principalmente su `Instance`; `PlantManager` también prepara su catálogo de `PlantType`, y `LVManager` comprueba que `BattlePlayerList` esté asignado. `ZombieManager.Start()` prepara tipos de zombi y `SkyManager.Start()` inicializa el estado/partículas del clima. Aun cuando el trabajo de `Awake` sea pequeño, no se debe cambiar la raíz completa ni perder las referencias del Inspector.

- `PlayerManager` mezcla economía/recurso de jugador con replicación de red y presentación de contadores (`SeedBank`/`Coinbank`); destino: `PlayerState` + `ResourceEconomyService` y adaptador de replicación, dejando las vistas fuera.
- `PlantManager` y `ZombieManager` son registros/operadores de entidades; destino: `PlantRegistry` y `ZombieRegistry` dentro de `GameplayWorld`, conservando orden de alta/baja y pooling.
- `LVManager` gobierna oleadas/estado de partida pero referencia `Canvas/Battle/PlayerList` (`BattlePlayerList`) y `Canvas/Battle/FlagMeter`; reemplazar esas referencias por puertos de presentación antes de separar HUD y mundo.
- `LV` contiene definición/configuración y lógica de nivel en un script muy grande; no moverlo entero a `ScriptableObject`. Separar primero `LevelDefinition`/datos serializados de `LevelRuntimeController` conservando IDs, enum values, eventos y listas.
- `SkyManager` es el acoplamiento más ancho: referencia `GameManager`, `AudioManager`, `LV`, `LVManager`, `LvItemManager`, `PlantManager`, `MapManager`, efectos, `OnlineNetworkServer`, `PvPSelector`, `StatsManager`, `Timetable` y objetos de clima. GlobalLight se resuelve por `GlobalLightContextRegistry`, Lightning por `WorldLightingPresentationRegistry` y espectadores por `SpectatorList.Instance`. Dividir simulación de clima, presentación/partículas, audio y sincronización de red; no mover el monolito sin puertos.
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
| `Global Volume` | 1 | 0 | `WorldLighting/Global Volume` (extraída el 17-12-2026) |
| `GobalLight` | 1 | 1 | `WorldLighting/GlobalLight2D` (extraída el 17-12-2026) |
| `Hammer` | 4 | 1 | `GameplayWorld/CombatPresentation` |
| `Lightning` | 6 | 1 | `WorldLighting/WeatherVFX` (raíz inactiva; extraída el 17-12-2026) |
| `Mailbox_table` | 12 | 2 | `Frontend/Mailbox` |
| `Main Camera` | 47 | 4 | Dividir CameraRig, GameplayHUD/CardSelection y WeatherVFX |
| `Managers` | 1 | 9 | Dividir GameplayWorld managers y catálogo de contenido |
| `MapManager` | 1 | 1 | `WorldRuntime/MapGrid` (extraído el 17-12-2026) |
| `MoregameScene` | 10 | 3 | `Frontend/ModeAndMapSelection` |
| `MultiplayerScene` | 89 | 10 | `Multiplayer/MultiplayerLobby` (extraída el 17-12-2026) |
| `New` | 35 | 3 | Boss/SWF legacy e Icecone; preservar hasta recuperar clips fuente |
| `ServerOnlineClient` | 1 | 1 | `MultiplayerSession/ClientRuntime` |
| `ServerOnlineHost` | 1 | 1 | `MultiplayerSession/HostRuntime` |
| `ServerOnlineManager` | 1 | 3 | `Multiplayer/NetworkRuntime` (extraído el 17-12-2026) |
| `StartScenes` | 63 | 16 | `Frontend/MainMenu` |
| `StoreScence` | 112 | 4 | `Frontend/Store` |
| `SwfManager` | 1 | 1 | `Boot/PersistentSwfRuntime` (extraído el 17-12-2026) |
| `TallNut_1` | 1 | 0 | Contenido estático de GameplayWorld; revisar origen/prefab antes de mover |

`CoreServices.unity` ya posee `AudioManager` y `WorldRuntime.unity` posee `MapManager`; todavía no hay una escena separada para el resto de GameplayWorld. Esta tabla es el mapa de ownership de alto nivel; las tablas de dependencias anteriores determinan qué campos deben re-enlazarse al separar cada raíz.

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
| `ServerOnlineManager` | `NetworkManager`, `UnityTransport`, `UnityServicesInitializer` | `Multiplayer` / runtime persistente de red y servicios |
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

Esto confirma que `Battle` mezcla vista, selección, tiempo/estado, red y referencias al mundo. Debe migrarse como varias vistas/presenters con interfaces de sesión y mundo, no como un panel único acoplado a singletons. `HostGameC` y `JoinGameLoc` tienen 39 campos cada uno; `LevelSelect` 35; `SetPanel` tenía 33 campos y ahora conserva 11 bindings de su controller: sus 22 referencias a `MoreOption` pertenecen a `MoreOptionPresentationAdapter` en GO653. `CreatePanel` tiene 31. Los índices conservan cada campo para poder reconstruir bindings sin adivinar.

`SetPanel` mantiene los métodos públicos usados por los 19 `Button.onClick` persistentes de `MoreOption`; no se movieron eventos ni objetos visuales. `IMoreOptionPresentation`/`MoreOptionPresentationAdapter` poseen los 22 bindings tipados del subtree. Como `MoreOption` GO653 está inicialmente inactivo y es hermano de `Canvas/SetPanel`, `SetPanel.Awake()` resuelve el provider desde `transform.root.GetComponentsInChildren<MonoBehaviour>(true)` antes de ejecutar `CreateMaximumPerformanceControl()`. `FrameDisObj` permanece en `SetPanel` porque su destino es el GO954 externo a `MoreOption`.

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

En el inventario inicial, `BootLoader` estaba adjunto a `Canvas/loader`, un hijo, y `DontDestroyOnLoad(gameObject)` no podía persistirlo. Resuelto el 17-12-2026: el componente se movió a la raíz `Canvas`, conservando sus referencias a `Slider` y `TextMeshProUGUI`. Ahora `DontDestroyOnLoad` persiste el Canvas completo durante la carga Single de `level0`; cuando `GameManager.IsStartupReady` es true, BootLoader destruye ese root y termina la pantalla de carga. La comprobación de Play Mode sigue pendiente.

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

En el momento de esta pasada inicial, los 21 cruces entre raíces y 17 cruces Canvas eran puertas de revisión obligatorias y no se había trasladado ninguna escena/prefab/script. Ese estado histórico queda supersedido por los addenda posteriores: la migración `FrontendCatalog` ya se aplicó y su grafo exacto se regeneró. Los cruces restantes siguen abiertos; los seis Animator `New State` sin motion y los dos clips SWF ausentes se preservan sin inventar animaciones/recursos.

### Matriz exacta de dependencias para reconstrucción

`SCENE_REBUILD_DEPENDENCY_MATRIX.md` desarrolla los 21 pares de raíz con 75 aristas y las referencias por subárbol Canvas. El recálculo por `40-canvas-script-field-dependency-audit.csv` da 17 pares dirigidos/48 aristas al contar `<CanvasRoot>` como owner, no 12; la matriz registra la diferencia y las ambigüedades de bindings por nombre que impiden mover grupos con seguridad.

## Addendum — grafo exacto posterior a FrontendCatalog (13-12-2026)

Este addendum supersede las afirmaciones anteriores de que todavía no se había movido ninguna escena y los conteos de composición de las dos escenas originales.

- `Pavo.EditorAudit.SceneOwnershipReferenceAudit.Run` se volvió a ejecutar en Unity 2022.3.62f3 después de la migración. Los reportes 42, 43 y 44 reflejan ahora las tres escenas actuales: `Boot`, `level0` y `FrontendCatalog`.
- Composición actual: `Boot` 3 raíces/12 GameObjects/33 componentes; `level0` 25 raíces/1.373 GameObjects/4.280 componentes; `FrontendCatalog` 4 raíces/248 GameObjects/656 componentes. Total: 32 raíces, 1.633 GameObjects y 4.969 componentes; cero Missing Scripts.
- El grafo exacto contiene 12.960 referencias: 9.157 a objetos de escena, 3.799 a assets, tres built-in/no persistentes y una referencia ausente. No hay edges serializados entre escenas.
- Los 166 UnityEvents persistentes de escena resuelven sus targets/métodos (166/166).
- `Tools/generate_scene_dependency_reports.py` reconstruye determinísticamente 45–47 desde el grafo 42: 9.157 edges, 53 grupos de raíces y 39 grupos Canvas/subárbol. El grafo de `level0` mantiene 21 pares cross-root/75 edges; los cuatro grupos migrados tienen referencias internas en `FrontendCatalog`.
- El índice de 39 grupos Canvas/subárbol incluye todos los edges estructurales/funcionales agrupados y el Canvas de Boot. No debe confundirse con el subconjunto de campos de scripts Canvas de la matriz (17 pares/48 edges), que sigue siendo válido porque no se modificó el Canvas.
- Pruebas nuevas: `Tools/test_generate_scene_dependency_reports.py` (4/4 PASS); suite completa tras añadirlas: 125/125 PASS.
- Evidencia consolidada: `AuditReports/49-current-scene-dependency-refresh.md`. Antes de elegir el próximo lote de migración, volver a ejecutar la auditoría exacta y regenerar 45–47 con el script; nunca reutilizar el resumen pre-migración como grafo actual.

La actualización del grafo no es validación Play Mode. El arranque aditivo y la navegación del catálogo siguen pendientes de prueba funcional runtime.

## Addendum — bindings exactos de Managers y GameManager

- `Tools/generate_scene_component_binding_reports.py` deriva informes 50–52 del grafo exacto 42 y del índice de dependencias de scripts 18.
- `Managers` (GameObject local fileID `597`) tiene nueve scripts con component fileIDs actuales: PlayerManager `5451`, PlantManager `5452`, ZombieManager `5453`, LV `5455`, LV2 `5459`, LVManager `5454`, SkyManager `5456`, NormalSprite `5457`, LvItemManager `5458`. Esto actualiza la lista de orden histórica de la sección 133–156.
- En el estado de ese índice inicial, los 97 bindings se repartían en LVManager 2, SkyManager 20 y NormalSprite 75. La extracción posterior del catálogo reduce los bindings directos de `Managers` a 23: LVManager 2, SkyManager 20 y NormalSprite 1 (referencia al asset). Ver addendum siguiente.
- La raíz persistente GameManager (GO `1776070180`, GameManager component `1776070181`, ChooseSave component `1776070183`) tiene seis bindings serializados a estadísticas, prefab SaveOption y vistas Frontend/ChooseSave.
- El índice previo tenía 515 registros estáticos; la extracción agrega un edge de tipo `NormalSpriteCatalog`, para 516 en el grafo actualizado. Estos números no se presentan como runtime call counts.
- Tests de bindings: 4/4 PASS; suite completa tras este bloque: 129/129 PASS. Evidencia: `AuditReports/50-manager-component-binding-inventory.csv`, `51-persistent-game-manager-binding-inventory.csv`, `52-manager-script-dependency-edges.csv` y `SCENE_REBUILD_COMPONENT_BINDINGS.md`.

## Addendum — extracción aplicada de NormalSpriteCatalog (14-12-2026)

- Se creó `Assets/Data/NormalSpriteCatalog.asset` (GUID `c931f6cb3e6eae740aa6d21bdaca7f24`, local fileID `11400000`) y `NormalSpriteCatalog : ScriptableObject` con 38 campos de contenido.
- Migración Editor ejecutada con exit code 0. Copió 75 referencias (74 Sprite y un prefab) y comparó GUID/local fileID por cada property path después de guardar y reabrir la escena; 0 cambios.
- `NormalSprite` conserva script GUID `a2017131364695492a8721a2a4ba9f6a`, component local fileID `5457` y singleton `Instance`. Sus 38 nombres públicos ahora son propiedades de solo lectura que devuelven valores del catálogo. La escena serializa únicamente `catalog`; las 75 referencias duplicadas ya no están en el componente.
- Consumidores: 69 referencias textuales a los miembros catalogados en el código; no se encontraron escrituras/asignaciones ni mutaciones directas en los scripts indexados. El API de lectura conserva los mismos nombres y los tipos de lista existentes.
- Se regeneró `SceneOwnershipReferenceAudit.Run` con Unity 2022.3.62f3 después de la migración: 3 escenas, 1.633 GameObjects, 4.969 componentes, 12.885 referencias y 166 UnityEvents persistentes; 1 referencia ausente ya existente, sin afirmar que sea causada por este batch. El grafo 42 actualizado tiene 12.886 filas incluyendo cabecera.
- Los informes 45–47 y 50–52 se reconstruyeron desde ese grafo. `Managers` baja de 97 a 23 bindings directos: LVManager 2, SkyManager 20, NormalSprite 1 (catálogo). GameManager permanece en 6.
- El índice de código 18 contiene 516 edges (antes 515), incluido el edge `NormalSprite` → `NormalSpriteCatalog`.
- Evidencia: `AuditReports/UnityEditor/NormalSpriteCatalog-migration-summary.md`, `NormalSpriteCatalog-migration-map.csv`, `AuditReports/50-manager-component-binding-inventory.csv` y `AuditReports/52-manager-script-dependency-edges.csv`.
- Validación Python del catálogo y del mapa script: añadidos cuatro checks; pendiente repetir suite completa tras actualizar los conteos. Play Mode/visual de los 69 consumidores sigue pendiente.

## Addendum — puerto de presentación del roster de batalla (14-12-2026)

- Se creó el contrato puro `IBattlePlayerRosterPresentation`, el registro de ciclo de vida `BattlePlayerRosterPresentationRegistry` y el adaptador `BattlePlayerListPresentationAdapter` en `Assets/Scripts/05_UI`.
- `LVManager` ya no serializa `BattlePlayerList` ni `FlagMeterui`. La primera dependencia se consume por el contrato/registro; el adaptador del root activo `Canvas` conserva la referencia exacta a `BattlePlayerList` en `Canvas/Battle/PlayerList` y mantiene el orden de activar el GameObject antes de invocar `LoadAllSeedBank`.
- `FlagMeterui` no tenía lecturas en código y fue eliminado; el resto de `FlagMeter.Instance` permanece intacto. El método `LoadBattlePlayerList` tiene dos callsites en los flujos existentes de cliente/servidor, ahora atendidos por el puerto.
- Migración Editor `Pavo.EditorAudit.LevelPresentationAdapterMigration.RunBatch`: exit code 0 y `LevelPresentationAdapterMigration: PASS`. Se preservaron LVManager `5454`, BattlePlayerList `5914` y Canvas root `914`; el adaptador nuevo es `196579828`. Save/reopen verificó la referencia exacta y la ausencia de los dos campos en LVManager.
- Grafo Unity refrescado mediante el ProjectAuditRunner integrado: 3 escenas, 1.633 GameObjects, 4.970 componentes, 12.886 referencias y 166 UnityEvents persistentes; 1 missing reference conocida/no atribuida.
- El grafo 42 contiene 12.887 filas (incluida la fila missing-reference). Los edges scene-object permanecen en 9.157; asset references 3.726; built-in 3; missing 1. El grafo cross-root de `level0` baja de 75 a 73 edges en los mismos 21 pares.
- `Managers` tiene ahora 21 bindings directos: LVManager 0, SkyManager 20, NormalSprite 1. `GameManager` permanece en 6. El único binding del adaptador a BattlePlayerList está en `AuditReports/53-battle-player-roster-presentation-binding.csv`.
- El índice de dependencias de código para los nueve scripts Managers queda en 517 edges; `LVManager` 115. `Assets/SCRIPT_MAP.csv` cubre 486/486 scripts, 0 GUID meta ausentes, 0 filas faltantes/obsoletas.
- Evidencia del port: `AuditReports/UnityEditor/LevelPresentationAdapter-migration-summary.md`, `LevelPresentationAdapter-migration-map.csv`, `AuditReports/53-battle-player-roster-presentation-binding.csv` y `Tools/test_battle_roster_presentation_port.py`.
- Pendiente: Play Mode de activación de Canvas/Battle, carga del roster, cambio de escena y flujos host/cliente PvP. El batch verifica compilación, binding serializado y persistencia de identidad, no ejecución real del multiplayer.
- Validación de cierre estático del bloque: ProjectAuditRunner/SceneOwnershipReferenceAudit exit code 0, suite Python 139/139 PASS y `git diff --check` PASS. Esto no equivale a Play Mode ni a una sesión PvP real.

## Addendum — servicio de estadísticas independiente de la vista (14-12-2026)

- Se extrajo `StatsRecorder` como servicio estático sobre `GameManager.Instance.StatsAcvSave`; centraliza capacidad, suma saturada, clear y los dos umbrales de logros. `StatsManager` conserva la UI y delega en el servicio para compatibilidad.
- Se migraron 22 callsites de escritura y se eliminó toda dependencia de `StatsManager.Instance.AddStatsNum` y `GameManager.Instance.StatsManager` en `Assets/Scripts`. `GameManager` inicializa capacidad directamente; ni `SkyManager` ni el GameManager persistente serializan `StatsManager`.
- `SkyManager` component GlobalObjectId/fileID `5456` y `StatsManager` UI component `5721` se preservaron. El binding `SkyManager.statsManager` desapareció de `level0`; la vista sigue en escena para sus funciones UI.
- Migrador `Pavo.EditorAudit.StatsRecorderMigration.RunBatch`: exit code 0 y `StatsRecorderMigration: PASS`; guardado/reapertura y verificación de identidad. Mapas en `AuditReports/UnityEditor/StatsRecorder-migration-map.csv` y resumen correspondiente.
- Auditoría Unity posterior: 3 escenas, 1.633 GameObjects, 4.970 componentes, 12.884 referencias y 166 UnityEvents; 1 referencia missing conocida/no atribuida. Grafo 42: 12.885 filas (incluye missing), 9.155 scene-object edges, 3.726 asset refs, 3 built-in y 1 missing.
- Cross-root `level0`: 21 pares/71 edges. `Managers`: 20 bindings (LVManager 0, SkyManager 19, NormalSprite 1); GameManager conserva 5 bindings de ChooseSave. Índice de dependencias de los nueve scripts Managers: 517 edges.
- Inventario estático: 488 scripts, 6.615 metas, 0 GUID duplicados, 0 meta GUID ausentes, 0 filas SCRIPT_MAP faltantes/obsoletas. Play Mode de persistencia, cambio de perfil y logros sigue pendiente.
- Cierre de validación estática: suite Python 147/147 PASS, `git diff --check` PASS y ProjectAuditRunner/SceneOwnershipReferenceAudit exit code 0.

## Addendum — puertos de clima SkyManager/Timetable (14-12-2026)

- Se eliminó el ciclo concreto `SkyManager.timetable` ↔ `Timetable.skyManager`. `SkyManager` implementa `IWeatherStateProvider` y `Timetable` consulta `WeatherStateRegistry`; `SkyManager` consume `IWeatherPresentation` mediante `WeatherPresentationAdapter` en el root activo `Canvas`.
- El adapter conserva el binding al componente `Timetable` inactivo; `LV.cs` usa `SkyManager.UpdateWeatherReport()` y no llega a la implementación concreta.
- GlobalObjectIds preservados: SkyManager fileID `5456`, Timetable `6193`, Canvas root `914`; nuevo adapter `196579829`. La escena también conserva los IDs de los adapters NormalSprite/roster y StatsRecorder.
- Migración Editor y ProjectAuditRunner: exit code 0. Grafo actual: 12.887 filas incluyendo missing, 12.886 referencias, 9.156 scene-object edges, 3.726 asset refs, 4.971 componentes, 1.633 GameObjects, 166 UnityEvents y 1 missing reference conocida/no atribuida. Cross-root: 21 pares/70 edges.
- Inventario actual: 493 scripts, 6.620 metas, 0 GUID duplicados/meta ausentes, 520 dependencias estáticas entre los nueve scripts Managers. Managers 20 bindings; GameManager 5.
- Evidencia: `AuditReports/UnityEditor/WeatherPresentationPort-migration-map.csv`, `WeatherPresentationPort-migration-summary.md` y `AuditReports/54-weather-presentation-port-bindings.csv`. Play Mode de iconos/indicadores, panel inactivo, cambios de escena y sincronización real aún pendiente.
- Cierre de validación estática: suite Python 154/154 PASS, `git diff --check` PASS y ProjectAuditRunner/SceneOwnershipReferenceAudit exit code 0.

## Addendum — adapter de gameplay SkyManager y registry de efectos (14-12-2026)

- `SkyManager` (fileID `5456`) ahora conserva un único binding `gameplayPortsComponent` al adaptador `Canvas/SkyManagerGameplayPortsAdapter` (fileID `196579830`). El adaptador es owner de `GobalEffManager` `5086` y `PvPSelector` `6292`; ambos targets conservan sus GlobalObjectIds. El adapter meteorológico `196579829` permanece separado.
- La extracción reduce `Managers` de 20 a 19 bindings exactos (SkyManager 18, NormalSprite catalog 1) y el grafo de `level0` de 70 a 69 edges cross-root (21 pares). Canvas mantiene 17 pares/48 campos de scripts en la matriz; esta cifra no incluye los edges estructurales ni los refs internos que aparecen en report 47.
- `IGlobalEffectState`/`GlobalEffectStateRegistry` desacoplan seis consultas de plantas/zombis del singleton UI `GobalEffManager.Instance`; el estado `CurrEffects` todavía vive en `GobalEffManager`, por lo que la responsabilidad de estado no se declara extraída completamente. Registro en OnEnable, unregister en OnDisable/OnDestroy y reset por SubsystemRegistration.
- ProjectAuditRunner: 3 escenas, 1.633 GameObjects, 4.972 componentes, 12.890 filas de grafo (incluye missing), 9.158 scene-object edges, 166 UnityEvents y una referencia missing conocida/no atribuida. Inventario estático: 499 scripts, 6.626 metas, 0 GUID duplicados/meta ausentes.
- Evidencia: `AuditReports/UnityEditor/SkyManagerGameplayPorts-migration-map.csv`, `SkyManagerGameplayPorts-migration-summary.md`, `AuditReports/55-sky-manager-gameplay-port-bindings.csv`, `AuditReports/49-current-scene-dependency-refresh.md`.
- Validación funcional pendiente: Play Mode de iconos/efectos, PvP team checks, desactivación/re-activación del Canvas y scene transitions; no se ejecutó sesión host/cliente real.
- Validación de cierre estático: `ProjectAuditRunner.RunBatch` exit code 0, suite Python **168/168 PASS** y `git diff --check` PASS.

## Addendum — contrato de overlay BackPanel (14-12-2026)

- `UIManager` fileID `5764` delega `OpenAndFocusUI(bool)`/`CloseUI()` mediante `IUIFocusOverlay`; el único caller externo sigue siendo `Adventure`. El adaptador `UIFocusOverlayAdapter` en Canvas es fileID `196579831` y posee BackPanel GO `1243`; `UIManager` ya no serializa los campos `UIBackground`/`UIBackgroundImage`.
- GlobalObjectIds conservados: Canvas `914`, UIManager `5764`, BackPanel `1243`, RectTransform `4676`, CanvasRenderer `3666`, Image `4677`. Parent Canvas transform `4458`, inactive, sibling 0, localScale `(0,1,1)`, BlockSprite GUID `46eff2bfa5ff457479bd977946ae1287`, alpha `0.4509804`, raycast true. El antiguo `UIBackgroundImage` null permanece null.
- BackPanel no contiene Animator ni listeners persistentes; sus tres componentes son RectTransform, CanvasRenderer e Image. El migrador Editor guarda/reabre y verifica todos los GlobalObjectIds; ejecutado dos veces, incluyendo verificación tras eliminar campos antiguos.
- ProjectAuditRunner: 3 escenas, 1.633 GameObjects, 4.973 componentes, 12.893 filas de grafo (incluye missing), 9.160 scene-object edges, 3.729 asset refs y 166 UnityEvents; una referencia missing conocida/no atribuida. Cross-root 21/69.
- El índice Canvas script-field report 40 ya reemplaza `UIManager.UIBackground` por `UIFocusOverlayAdapter.overlayRoot`; `Tools/refresh_canvas_field_inventory.py` lo reconstruye de forma idempotente desde el grafo exacto 42.
- Inventario: 502 scripts, 6.629 metas, 0 GUID duplicados/meta ausentes, 17.338 GUID refs y 38 frame-cost candidates no medidos. Reporte exacto `AuditReports/56-ui-focus-overlay-port-bindings.csv`.
- Play Mode de apertura/cierre, alpha, raycast y transición Adventure permanece pendiente; no se movió BackPanel fuera de Canvas ni se modificó su transform.
- Validación de cierre estático: suite Python **176/176 PASS**, `ProjectAuditRunner.RunBatch` exit code 0, migrador `UIFocusOverlayMigration.RunBatch` PASS e `git diff --check` PASS.

## Addendum — multiplayer connection form/session ownership (14-12-2026)

- `Canvas` remains the composition root; no connection GameObject, Transform, RectTransform or prefab was moved. Four new components on the existing Canvas own narrow responsibilities: `MultiplayerCodePresentationAdapter` `196579832`, `MultiplayerSessionService` `196579833`, `MultiplayerConnectionFormsAdapter` `196579834` and `MultiplayerConnectionFeedbackAdapter` `196579835`. `MultiplayerUI` `196579827` remains the persistent UnityEvent facade/orchestrator.
- `MultiplayerConnectionFormsAdapter` owns the original four direct Canvas form roots (`HostGameC` `160702175`, `JoinGameLoc` `1451`, `HostGameOnline` `1910760105`, `JoinGameOnline` `1450873265`) and nine TMP_InputFields. `MultiplayerSessionService` owns LAN/Relay network-service access and validation; `MultiplayerUI` no longer references concrete network services or TMP/UIManager. `OnlineNetworkClient` raises events without a UI dependency; the session service forwards them to the presentation boundary.
- The eight persistent Button UnityEvents are validated by exact source component fileID, owning form root, listener index, target `MultiplayerUI` and method. Their original source IDs and mappings are listed in `SCENE_REBUILD_COMPONENT_BINDINGS.md` and the migration map; the before/after migration audit also compares serialized RectTransform, Button, Image, TMP, sprite and nested UnityEvent data for all four form trees and the existing CodeButton subtree.
- The four legacy status TMP fields are intentionally null: the form-tree TMP inventory found no dedicated status/error/message text object. Error feedback uses the existing UIManager `5764` → LogPanel `6016` → Text `2092101504`/Confirm Button `1554633400` chain. Progress/success status text is not shown until a designed inline status view exists; no layout or visual elements were invented.
- Prefab traversal found no prefab containing any of the four form roots and no prefab referencing the new connection adapters; the current forms are scene-owned, so no prefab conversion was justified. No prefab asset was modified.
- `OnlineNetworkClient` Relay awaits and client handshakes are generation-guarded; navigation/disable/destroy cancels pending work and unregisters callbacks. Session-service event subscriptions are idempotent and removed on disable/destroy. Destroying a connected client-only component closes the client but does not shut down a host/server role.
- Editor evidence: `MultiplayerConnectionArchitectureMigration.RunBatch` save/reopen and exact-state/UnityEvent validation PASS; Preview Scene tests cover form data/reset/visibility, duplicate clicks, navigation cancellation, service failures, failed code presentation, event forwarding, LogPanel confirmation and disable/destroy/re-subscription. The second migration pass preserved the exact scene SHA-256; level0's final diff is 96 lines (75 insertions/21 deletions), with no mass YAML normalization.
- Full Unity 2022.3.62f3 ProjectAuditRunner: 3/3 scenes, 250/250 prefabs, 0 missing scripts, 186 persistent UnityEvents with 0 unmatched methods, 427 AnimationEvents with 0 unmatched method candidates. Two unrelated FTRuntime SWF `_clip` references remain (one in `Zombie_digger`, one in `level0/New/Zombie_boss.fla._Stage_`). Python suite: 205/205 PASS; static audit: 0 duplicate GUIDs; `git diff --check` PASS.
- No standalone Player build or Play Mode/real Relay session was executed. Real LAN/Relay peer behavior, timeout/reconnect UX and visual presentation remain pending Play Mode validation.
- `MultiplayerSessionService` also owns public-IP HTTP cancellation: it invalidates the request generation and aborts the active `UnityWebRequest` on navigation/service disable. Its disable path cancels pending Relay host/client-only handshakes before removing the three `OnlineNetworkClient` event subscriptions; established sessions remain intact. Preview Scene validation exercises the actual connection-established, server-rejection and timeout event producers, not only the forwarding delegates.

## Addendum — estado actual de GameManager/Canvas y map-series selection (15-12-2026)

- Las descripciones anteriores que sitúan `ChooseSave` dentro del root persistente `GameManager` son históricas y quedan supersedidas: el componente `1776070183` vive ahora en el root `Canvas` `914`, con sus cinco bindings y cuatro UnityEvents originales preservados. El inventario exacto de bindings del GameManager persistente está vacío.
- `GameManager` tampoco depende ya de los componentes de presentación `SelectMap`/`MapStoneBase`. Usa `IMapSeriesSelectionContext` a través de `MapSeriesSelectionRegistry`; `SelectMap` mantiene su componente `4890`, GameObject `21`, y los dos refs de `Stones` `5289`/`5821` sin cambios.
- `Booty` y `LVManager` consultan los recuentos de serie por el facade `GameManager.TryGetSelectedSeriesCounts`. El registro se limpia por identidad al destruir la vista y se reinicia en `SubsystemRegistration`.
- Inventario actual: 591 scripts, 6.718 `.meta`, cero GUID duplicados/faltantes y cero filas faltantes/obsoletas de SCRIPT_MAP. Grafo de escena: 12.914 referencias exactas, 9.175 scene-object edges, 52 grupos raíz, 20 pares cross-root/60 edges y 38 grupos Canvas. Reporte de dependencias de los diez scripts Managers: 534 edges.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: `Tundra build success`; las validaciones de ChooseSave, map-series y LevelProgressStore pasaron. Suite Python 475/475 PASS. Perfil/serie/escena todavía requieren Play Mode; el Editor valida contrato y wiring, no el comportamiento visual/runtime.

## Addendum — cancelación de placement SeedBank para Shovel/ReConnect (15-12-2026)

- `Shovel` y `ReConnect` ya no obtienen `SeedBank` desde el singleton; usan `SeedBankCardPlacementCancellationRegistry` con el contrato estrecho `ISeedBankCardPlacementCancellationContext`.
- `SeedBank` registra y limpia el provider por identidad. Mantiene los bind/unbind directos a consumidores que ya despertaron para cubrir el orden inverso; los consumidores que despiertan más tarde consultan el registry. El panel HostPassword contiene una segunda instancia ReConnect inactiva, que se valida por separado.
- Se preservan SeedBank `5673`/GO `821`, Shovel `4912`/GO `44`, ReConnect activo `6263`/GO `1438` y ReConnect inactivo `5271`/GO `429`. Ningún objeto, campo serializado o prefab cambió.
- `ProjectAuditRunner` valida las cuatro identidades y el registry con contextos fake; Unity 2022.3.62f3 Tundra build success y migration PASS. Suite Python 479/479 PASS. El uso real de pala/reconexión y destrucción de escena sigue pendiente de Play Mode.

## Addendum — resource anchors y Glove-specific context de SeedBank (15-12-2026)

- `Sun` ya no consulta `SeedBank.Instance`; resuelve `ISeedBankResourceAnchorContext` mediante `SeedBankResourceAnchorRegistry` al inicializar y al recoger Sun/Moon. `SeedBank` sigue siendo owner de `SunPos`/`MoonPos`; no se cambió ningún objeto ni campo serializado.
- `Glove` ya no consulta `SeedBank.Instance`; usa `GloveSeedBankContextRegistry` con `IGloveSeedBankContext`, que mantiene sus dos operaciones de validación de destino además de cancelación. `SeedBank` registra/desregistra por identidad y conserva el bind inverso para el otro orden de Awake.
- Las migraciones Editor validan replacement/unregister por identidad, ambos Transform anchors y los dos órdenes de Awake de Glove. Unity 2022.3.62f3 Tundra build success; Python 481/481 PASS. Play Mode de recolección Sun/Moon, uso de Glove y transiciones de escena sigue pendiente.
- La búsqueda superficial de ese momento dejó 17 usos visibles, pero omitió consumidores en directorios anidados; el addendum recursivo posterior identifica los 13 callsites adicionales y los migra por capacidad.

## Addendum — PlantManager usa un contrato compuesto SeedBank (15-12-2026)

- `PlantManager` ya no consulta `SeedBank.Instance`; resuelve `IPlantManagerSeedBankContext` mediante `PlantManagerSeedBankContextRegistry`. El contrato compone exclusivamente las operaciones de transformación de plantas y cooldown, manteniendo sus interfaces específicas.
- `SeedBank` registra/desregistra el provider por identidad y conserva el binding inverso a `PlantManager` para ambos órdenes de Awake. La migración Editor comprueba los dos campos runtime-only, la selección del owner y el unbind al destruir SeedBank.
- No se modificaron objetos ni campos serializados de `level0`. `SeedBank.Instance` baja a 14 apariciones en código; los restantes consumers son CreatePanel, ChatInput, ZombieChooser, UIPlantCardNC, GameManager, UIManager, PlayerManager y SeedChooser.
- Unity 2022.3.62f3 Tundra build success (6.81 s), PlantManagerSeedBankContextMigration PASS, suite Python 481/481 PASS. El warning CS0219 en `ZombieManager.cs:1629` es previo y no impide compilar. Play Mode de placement, Mint cooldown e Imitater sigue pendiente.

## Addendum — registries para comandos, card chooser, persistencia, settings y PlayerManager (15-12-2026)

- `ChatInput` y `CreatePanel` resuelven `ISeedBankCommandContext` desde `SeedBankCommandContextRegistry`; `UIPlantCardNC`, `ZombieChooser` y el fallback no serializado de `SeedChooser` usan `SeedBankCardChooserContextRegistry`. El campo serializado `SeedChooser.seedBank` se conserva y sigue teniendo prioridad.
- `GameManager` consume `ISeedBankPersistenceContext` desde `SeedBankPersistenceContextRegistry`; `UIManager` conecta `SetPanel` con `SeedBankSettingsContextRegistry`.
- `PlayerManager` resuelve `IPlayerManagerSeedBankContext`, que compone el inventario de cartas y la presentación de recursos opcional. El adapter visual sigue siendo independiente y puede no existir.
- SeedBank conserva los bind/unbind inversos para consumidores que despiertan antes del provider; los registries son identity-safe y se limpian en `SubsystemRegistration`. Las migraciones Editor validan ambos órdenes y destrucción para cada grupo.
- No se alteraron campos serializados ni la jerarquía de `level0`. La búsqueda superficial indicó cero referencias, pero el addendum recursivo posterior corrige ese recuento y documenta los 13 callsites omitidos.
- Unity 2022.3.62f3 Tundra build success, todas las migraciones Editor del grupo PASS, Python 481/481 PASS; 603 scripts y 6.730 `.meta`, cero GUID duplicados/faltantes. Play Mode de comandos, card selection, persistencia, settings y HUD de recursos pendiente.

## Addendum — cierre recursivo de SeedBank en LV, vases y multiplayer (15-12-2026)

- La cifra anterior de cero usos de `SeedBank.Instance` era incompleta: el glob de PowerShell omitía directorios anidados. El escaneo recursivo de 560 archivos C# encontró 13 usos en seis consumidores y ya fueron migrados.
- `LVManager` usa `LevelSeedBankContextRegistry` + `SeedBankCardChooserContextRegistry`; `LV.SpSeedBankMove` delega al context de nivel. `LvItemManager`, `GuestPlayerManager`, `OnlineNetworkClient` y `OnlineNetworkServer` usan registries específicos de vase, guest y red.
- SeedBank conserva las vinculaciones inversas y los métodos de gameplay/autoridad; cada registry limpia por identidad. Los nuevos OnDestroy limpian referencias del consumer sin cambiar datos serializados.
- Unity 2022.3.62f3 Tundra build success (6.41 s), cinco migraciones Editor PASS, Python 484/484 PASS. Escaneo recursivo final: 0 referencias a `SeedBank.Instance`; 607 scripts indexados y 6.734 `.meta`, sin GUID duplicados/faltantes. Play Mode sigue pendiente.

## Addendum — extracción de GlobalLight a capacidad de escena (15-12-2026)

- `IGlobalLightContext` concentra las operaciones de iluminación que necesitan `SkyManager`, `LVManager`, `GameManager` y `SetPanel`; `GlobalLightContextRegistry` registra/desregistra el provider por identidad y se reinicia en `SubsystemRegistration`.
- `GobalLight` implementa el contrato y conserva su API/objeto de escena. Los consumidores resuelven el registry y `SkyManager` ya no conserva el componente concreto. Se eliminó solo el binding serializado `SkyManager.gobalLight`; `GobalLight` y su `Light2D` no se movieron ni alteraron.
- `GlobalLightContextMigration` verifica ausencia del binding, registro, reemplazo, destrucción de provider obsoleto y limpieza del singleton; queda integrado en `ProjectAuditRunner.RunBatch`.
- Grafo actualizado: 51 grupos de raíz, 19 pares cross-root/59 edges y 38 grupos Canvas; desaparece el edge directo `Managers -> GobalLight`. `Managers` conserva 20 bindings exactos y los diez scripts Managers suman 534 dependencias estáticas.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: todas las migraciones PASS, incluida GlobalLight; exit code 0 y cero errores C#. Suite Python actualizada: 499 tests; el primer pase encontró cuatro expectativas de recuentos anteriores en los tests del grafo/ownership, corregidas para reflejar el edge retirado. El nuevo test de contrato/registry pasó 7/7.
- Play Mode y Player build no ejecutados: falta verificar visualmente iluminación/lluvia/nieve/granizo/tormenta en partida. Los tests Editor validan wiring y lifecycle, no gameplay visual.

## Addendum — MoregameScene pasa a FrontendCatalog (17-12-2026)

- `MoregameScene` se trasladó completa a `Assets/Scenes/FrontendCatalog.unity`. La auditoría exacta previa al movimiento encontró 10 GameObjects, 30 componentes, 56 referencias serializadas internas, cero edges cross-root y cero UnityEvents persistentes externos.
- El migrador verificó 941 identidades persistentes y 1.155 referencias no nulas tras guardar y reabrir ambas escenas; `SelectMap` conserva component local fileID `4890`, GameObject `21` y las piedras `5289`/`5821`. El nuevo gate Editor confirma que `SelectMap` vive únicamente bajo `MoregameScene` en FrontendCatalog.
- Las dependencias de código `MoreGameBackButton` → `CameraControl`/`AudioManager`/`GameManager` permanecen satisfechas porque `level0` sigue cargada durante esta fase aditiva. Antes de descargar level0 al entrar a Gameplay, CameraControl deberá tener un contrato de presentación accesible desde Frontend.
- Grafo regenerado: 12.913 filas, 9.174 scene-object edges, 51 grupos de raíz, 19 pares cross-root/59 edges, 38 grupos Canvas. FrontendCatalog contiene cinco raíces y 258 GameObjects; level0 contiene 24 raíces y 1.363 GameObjects. Los dos SWF `_clip` ausentes ya estaban presentes en el audit anterior y siguen fuera del subárbol migrado.
- Unity 2022.3.62f3 ProjectAuditRunner: exit 0, Tundra build success, todas las migraciones PASS; Python 499/499 PASS. Play Mode y Player build pendientes.

## Addendum — Mailbox_table pasa a FrontendCatalog (17-12-2026)

- `Mailbox_table` se trasladó a FrontendCatalog con 12 GameObjects, 44 componentes serializados y 55 referencias no nulas (27 referencias a objetos de escena, 28 a assets). Todas las referencias permanecen dentro del subárbol o apuntan a assets; no existen edges cross-root ni UnityEvents persistentes externos.
- Se preservaron `MailboxTable` y los cuatro `EdgeJump`, incluido el campo `REnderer` que apunta a `BackMain`. El script sigue usando `CameraControl` y `StartSceneManager` por código; ambos propietarios continúan en level0 mientras las dos escenas se cargan juntas. `EventSystem.current` sigue dependiendo de Boot.
- FrontendCatalog contiene ahora seis raíces y 270 GameObjects; level0 contiene 23 raíces y 1.351 GameObjects. El migrador verificó 997 identidades persistentes y 1.210 referencias serializadas tras la recarga. ProjectAuditRunner exit 0; Python 499/499 PASS. Play Mode sigue pendiente.

## Addendum — StartScenes pasa a FrontendCatalog (17-12-2026)

- `StartScenes` se trasladó con 63 GameObjects y 169 registros de componentes; conserva 338 referencias serializadas internas y cero UnityEvents persistentes externos. El migrador verificó 1.229 identidades y 1.548 referencias tras la recarga de disco.
- La referencia Canvas → StartScenes (`LevelSelector.AdventureText`) se convirtió en un campo interno de `StartSceneManager` al mover el TextMesh local fileID `2303`; `LevelSelector` llama `SetAdventureLevelText`. La referencia StartScenes → Canvas (`ChangeUser.ChooseSaveObject`) se eliminó porque el campo no se utilizaba. No quedan edges serializados entre esas raíces.
- `StartSceneManager` limpia su singleton en `OnDestroy` con comprobación de identidad. `FrontendCatalogSceneBootstrap` carga la escena antes del perfil; llamadas runtime a GameManager/AudioManager/CameraControl/ChooseSave y `EventSystem.current` siguen usando propietarios en level0/Boot mientras las escenas permanecen juntas.
- FrontendCatalog contiene siete raíces/333 GameObjects; level0 conserva 22 raíces/1.288 GameObjects. El grafo tiene 49 grupos de raíz, 17 pares cross-root/57 edges y 37 grupos Canvas. Unity ProjectAuditRunner exit 0; Play Mode y Player build pendientes.

## Addendum — CustomScence pasa a FrontendCatalog (17-12-2026)

- `CustomScence` se trasladó con 26 GameObjects y 59 registros de componentes; sus 108 referencias serializadas son internas y no tiene UnityEvents persistentes externos. El migrador verificó 1.314 identidades y 1.656 referencias tras recargar la escena desde disco.
- Los campos serializados `mapPanel` y `levelPanel` se reemplazaron por propiedades respaldadas por `CustomContentPanelRegistry`. `CustomContentPanelsAdapter` en Canvas descubre exactamente un `CustomMapPanel` y un `CustomLevelPanel`, registra/desregistra su provider por identidad y no agrega enlaces serializados. `CustomContentPanelsMigration` valida el adapter, la ubicación de `CustomScence` y el ciclo de vida del registry.
- `CustomScence` conserva las propiedades públicas consumidas por `CustomLevelPanel`, `CustomSaveOption` y `CreatePanel`, y limpia su singleton en `OnDestroy`. Los paneles siguen en Canvas; descargarlos con level0 requiere migrar esos subárboles o cambiar su contrato.
- FrontendCatalog contiene ocho raíces/359 GameObjects; level0 conserva 21 raíces/1.262 GameObjects. El grafo tiene 48 grupos de raíz, 16 pares cross-root/55 edges y 37 grupos Canvas. ProjectAuditRunner exit 0; Play Mode y Player build pendientes.

## Addendum — GobalLight pasa a WorldLighting (17-12-2026)

- La raíz activa `GobalLight` se trasladó desde `level0` a `Assets/Scenes/WorldLighting.unity`. Se preservaron GameObject `1484`, Transform `2055`, GobalLight `6312`, Light2D `718916993`, el estado activo y la referencia interna al Light2D. La nueva escena está habilitada en Build Settings.
- `MapBase` ya no conserva un campo serializado `GobalLight`. `LightOpenClose` consume `IGlobalLightContext` desde `GlobalLightContextRegistry`; los cinco campos anteriores en prefabs estaban null y no existían asignaciones por código.
- `FrontendCatalogSceneBootstrap` espera FrontendCatalog, Multiplayer y WorldLighting; `GameManager` no continúa con el perfil hasta que las tres estén cargadas. `WorldLightingSceneMigration` verifica el propietario, binding Light2D, capability de MapBase, bootstrap y Build Settings.
- Grafo exacto: cinco escenas, 12.896 filas, 9.155 scene-object edges, 3.737 referencias a assets, 46 grupos de raíces, 14 pares cross-root/37 edges, 36 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 3/12; FrontendCatalog 8/359; level0 18/1.171; Multiplayer 2/90; WorldLighting 1/1. Total 32/1.633.
- Unity 2022.3.62f3 `WorldLightingSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cinco escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. `Global Volume` y `Lightning` permanecen en level0; Lightning conserva su binding desde Managers.
- Play Mode y Player build pendientes: falta comprobar ciclo día/noche, luces de mapa, clima y carga/descarga aditiva. No declarar equivalencia visual hasta ejecutar esas rutas.

## Addendum — Lightning se integra en WorldLighting (17-12-2026)

- Se trasladó el root inactivo `Lightning` desde `level0` a `Assets/Scenes/WorldLighting.unity`. Se preservaron GameObject `382`, Transform `1699`, componente Lightning `5228`, Light2D `580820954`, seis GameObjects, estado inactivo y referencias internas a `MainLightning` (`2381`), `SubLightning` (`2387`), `MainSpotLight` (`418`) y `AllLight` (`79`).
- `WorldLightingPresentationAdapter` vive en el root activo `GobalLight` y conserva la referencia a Lightning dentro de la misma escena. `WorldLightingPresentationRegistry` registra y elimina el provider por identidad y se limpia al iniciar un nuevo subsistema.
- `SkyManager.lightning` ahora es una propiedad de solo lectura del registry; el campo público serializado desapareció. `Time` resuelve el provider una vez por ciclo de strike y `ClientLightningThis` no accede a un provider ausente.
- El binding `Managers -> Lightning` se reemplazó por `WorldLighting/GobalLight -> Lightning`. El grafo conserva 14 pares cross-root/37 edges: 12 pares/28 edges en level0, uno/8 en Multiplayer y uno/1 en WorldLighting. Cero referencias serializadas cruzan escenas.
- Composición actual: Boot 3/12; FrontendCatalog 8/359; level0 17/1.165; Multiplayer 2/90; WorldLighting 2/7. Total: 32 raíces/1.633 GameObjects. Managers conserva 18 bindings serializados.
- Unity 2022.3.62f3 `WorldLightingSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cinco escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Suite Python y compileall pendientes de la pasada final.
- Play Mode y Player build pendientes: probar strikes de host/cliente, partículas, luces, reinicio, descarga y reentrada. La equivalencia de runtime no está demostrada todavía.

## Addendum — Global Volume se integra en WorldLighting (17-12-2026)

- Se movió la raíz activa `Global Volume` desde `level0` a `Assets/Scenes/WorldLighting.unity`, preservando GameObject fileID `1188`, Transform `1958`, Volume component `1401087722`, `isGlobal=true`, weight `1`, priority `0` y shared profile GUID `47f94f6665a7ec24ba0af7e94a6bb15f`.
- No tenía referencias a otros objetos de escena, scripts consumidores ni UnityEvents. La cámara principal conserva su propio componente Volume y `m_RenderPostProcessing=0`; el volumen global separado sigue disponible en WorldLighting si se habilita postprocesado.
- `WorldLightingSceneMigration.ValidateCurrentProject` comprueba la raíz, el componente global, perfil, peso, prioridad y que el root ya no exista en level0.
- La composición actual es Boot 3/12; FrontendCatalog 8/359; level0 16/1.164; Multiplayer 2/90; WorldLighting 3/8. Total: 32 raíces/1.633 GameObjects. El grafo conserva 46 grupos de raíces, 14 pares cross-root/37 edges y cero referencias serializadas entre escenas.
- Unity 2022.3.62f3 `WorldLightingSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; suite Python **514/514 PASS** con ResourceWarning tratado como error y `compileall Tools` PASS. Play Mode y Player build siguen pendientes.

## Addendum — SwfManager y BootLoader pasan a ownership persistente de Boot (17-12-2026)

- Se trasladó el root `SwfManager` desde `level0` a `Boot`, preservando GameObject fileID `1370`, Transform `2019` y componente `6198`. El root no tenía referencias serializadas entrantes ni UnityEvents.
- `SwfManager.Awake` establece el singleton, llama `DontDestroyOnLoad` solo en Play Mode y descarta duplicados. `OnDestroy` limpia `_instance` por identidad y `ResetInstance` lo reinicia en SubsystemRegistration. `GetInstance(allow_create:true)` conserva el fallback para ejecutar `level0` directamente en Editor; `SwfClip` y `SwfClipController` siguen registrándose al habilitarse.
- `BootLoader` se movió desde `Canvas/loader` a la raíz `Canvas`, copiando `firstScene`, referencias de progreso, velocidad y delay. El Canvas raíz ahora puede persistir válidamente con `DontDestroyOnLoad` durante la carga Single de level0 y se destruye cuando `GameManager.IsStartupReady`.
- Grafo: cinco escenas, 12.898 filas, 9.156 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia ausente conocida, 46 grupos de raíz, 14 pares cross-root/37 edges, 36 grupos Canvas y cero referencias serializadas entre escenas. `SwfManager` no tiene referencias entrantes.
- Composición: Boot 4/13; FrontendCatalog 8/359; level0 15/1.163; Multiplayer 2/90; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects. ProjectAuditRunner validó las cinco escenas y el gate de Boot.
- Unity 2022.3.62f3 `SwfManagerBootSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS. Suite Python **520/520 PASS** y compileall PASS. Play Mode y Player build siguen pendientes.

## Addendum — NetworkManager y Unity Services pasan a Multiplayer (17-12-2026)

- `ServerOnlineManager` se trasladó desde `level0` a `Multiplayer.unity`, preservando GameObject fileID `2117112843`, Transform `2117112845`, NetworkManager `2117112848`, UnityTransport `2117112847` y UnityServicesInitializer `2117112849`.
- El binding serializado `NetworkConfig.NetworkTransport` sigue apuntando al UnityTransport del mismo root; la referencia a `DefaultNetworkPrefabs` no cambió. El root está activo y no tiene referencias serializadas entrantes ni UnityEvents.
- `NetworkManager.OnEnable` registra `NetworkManager.Singleton` y persiste el root; `UnityServicesInitializer.Awake` registra su singleton, persiste el mismo root e inicia el proceso asíncrono de Unity Services. La escena Multiplayer ya forma parte del conjunto requerido por `FrontendCatalogSceneBootstrap`, que abre el gate de startup después de su carga.
- `OnlineNetworkServer` y `OnlineNetworkClient` siguen en level0 junto con sus dependencias actuales de presentación. No se movieron en este lote.
- Grafo regenerado: cinco escenas, 12.898 filas, 9.156 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 46 grupos de raíces, 14 pares cross-root/37 edges, 36 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; FrontendCatalog 8/359; level0 14/1.162; Multiplayer 3/91; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `MultiplayerSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cinco escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Play Mode y Player build siguen pendientes.

## Addendum — ServerOnlineHost y ServerOnlineClient pasan a Multiplayer (17-12-2026)

- `ServerOnlineHost` (GameObject `1604552142`, NetworkObject `1604552143`, OnlineNetworkServer `1604552144`) y `ServerOnlineClient` (GameObject `1183225678`, OnlineNetworkClient `1183225679`) se movieron de `level0` a `Multiplayer.unity`, junto a `ServerOnlineManager`.
- Se eliminaron los tres vínculos serializados entrantes: `SeedChooser.socketClient` y `Timetable.socketServer` ahora son propiedades basadas en los singletons de cliente/servidor; `SkyManager.NetworkCommands` devuelve `OnlineNetworkServer.Instance` a través de `ISkyManagerNetworkCommands`. Los campos serializados antiguos fueron retirados.
- `OnlineNetworkServer.OnDestroy` y `OnlineNetworkClient.OnDestroy` limpian sus singletons solo cuando siguen siendo sus propietarios, por lo que los consumidores dejan de resolver la instancia cuando la escena Multiplayer se descarga.
- El grafo tiene 12.895 filas, 9.153 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 43 grupos de raíces, 11 pares cross-root/34 edges, 34 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; FrontendCatalog 8/359; level0 12/1.160; Multiplayer 5/93; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `MultiplayerSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cinco escenas inspeccionadas y cero Missing Scripts. Suite Python **520/520 PASS** y `compileall Tools` PASS. Play Mode y Player build siguen pendientes.

## Addendum — AudioManager pasa a CoreServices (17-12-2026)

- `AudioManager` se trasladó desde `level0` a `CoreServices.unity`, preservando GameObject fileID `1328`, Transform `2008`, AudioManager component `6149`, root AudioSource `2272` y sus cuatro referencias serializadas a AudioSource hijos. CoreServices está activada en Build Settings.
- `UIManager.audioManager` y `SkyManager.weatherAudioCommandsComponent` dejaron de ser campos serializados. `UIManager` resuelve `AudioManager.Instance`; `SkyManager.WeatherAudio` expone el mismo proveedor mediante `ISkyWeatherAudioCommands`.
- `AudioManager.OnDestroy` limpia `Instance` por identidad y `ResetInstance` corre en SubsystemRegistration. Se mantiene `DontDestroyOnLoad` para que el audio sobreviva a las transiciones.
- `FrontendCatalogSceneBootstrap` carga CoreServices primero y después FrontendCatalog, Multiplayer y WorldLighting. El gate `IsReady` espera las cuatro escenas; esto permite que AudioManager ejecute Awake antes de los demás owners aditivos y antes de que GameManager continúe el startup de perfil.
- Grafo: seis escenas, 12.893 filas, 9.151 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 41 grupos de raíces, 9 pares cross-root/32 edges, 33 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; CoreServices 1/5; FrontendCatalog 8/359; level0 11/1.155; Multiplayer 5/93; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `CoreServicesSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; seis escenas inspeccionadas y cero Missing Scripts. Play Mode y Player build siguen pendientes.

## Addendum — MapManager pasa a WorldRuntime (17-12-2026)

- `MapManager` se trasladó desde `level0` a `WorldRuntime.unity`, preservando GameObject fileID `1364`, Transform `2017` y componente `6191`. WorldRuntime se añadió habilitada a Build Settings.
- `SkyManager.mapManager` dejó de ser un campo serializado y ahora resuelve `MapManager.Instance`. Se elimina el único vínculo serializado entrante a MapManager. `MapManager.OnDestroy` limpia `Instance` por identidad y `ResetInstance` corre en SubsystemRegistration.
- `FrontendCatalogSceneBootstrap` carga CoreServices primero y luego WorldRuntime; cuando ambas terminan, inicia FrontendCatalog, Multiplayer y WorldLighting. El gate `IsReady` exige las cinco escenas aditivas.
- `GlobalEffectStateServiceMigration` valida la propiedad singleton de SkyManager para obtener MapManager y ya no busca un campo serializado `mapManager`.
- Grafo: siete escenas, 12.892 filas, 9.150 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 40 grupos de raíces, 8 pares cross-root/31 edges, 33 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; CoreServices 1/5; WorldRuntime 1/1; FrontendCatalog 8/359; level0 10/1.154; Multiplayer 5/93; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `WorldRuntimeSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; siete escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Play Mode y Player build siguen pendientes.

## Addendum — GameManager pasa a Boot y CobCannonTarget a WorldRuntime (17-12-2026)

- `GameManager` se movió a `Boot.unity`, conservando GameObject `1776070180`, Transform `1776070182` y componente `1776070181`. Los cuatro consumidores `UIManager`, `SkyManager`, `SeedChooser` y `Timetable` resuelven `GameManager.Instance`; no quedan referencias serializadas externas al root persistente. El singleton limpia por identidad y se reinicia en SubsystemRegistration.
- El startup espera que CoreServices, WorldRuntime, FrontendCatalog, Multiplayer y WorldLighting estén cargadas antes de aplicar perfil y settings. Boot sigue primero en Build Settings y BootLoader destruye su Canvas cuando `GameManager.IsStartupReady` se activa.
- `CobCannonTarget` se movió a `WorldRuntime.unity`, preservando GameObject `994`, Transform `1893`, SpriteRenderer `2726`, componente `5839` y CapsuleCollider2D `2267`. El sprite, sorting order, posición, escala y collider siguen iguales. Sus cinco consumidores de código mantienen los mismos métodos singleton; el root no tiene referencias serializadas entrantes ni UnityEvents.
- `WorldRuntime` contiene ahora `MapManager` y `CobCannonTarget`. Se validó que el bootstrap cargue esa escena antes del gate de gameplay y que no existan llamadas de descarga de escenas en los scripts runtime.
- `SwfManager.GetInstance(true)` solo crea fallback en Play Mode, evitando que los callbacks ExecuteInEditMode de SWF creen un GameObject persistente y accidentalmente guardable al abrir level0 directamente en Editor.
- Grafo exacto: siete escenas, 12.888 filas, 9.146 scene-object edges, 3.738 asset references, 3 built-in/non-persistent y 1 missing-reference; 38 grupos de raíz, 6 pares cross-root/27 edges, 31 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 5/14, CoreServices 1/5, WorldRuntime 2/2, FrontendCatalog 8/359, level0 8/1.152, Multiplayer 5/93 y WorldLighting 3/8 (32 raíces/1.633 GameObjects).
- `GameManagerBootSceneMigration.RunBatch`, `CobCannonTargetWorldRuntimeMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS en Unity 2022.3.62f3. Siete escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes conocidas. Suite Python **540/540 PASS** con `ResourceWarning` como error; `compileall Tools` PASS.
- Play Mode y Player build siguen pendientes. El Canvas raíz de Boot conserva la escala cero que ya tenía en el `level0` de entrada; la visibilidad del loading UI debe verificarse antes de decidir un cambio que también afecta al HUD.

## Addendum — GameplayWorld inicial (17-12-2026)

- Se creó `GameplayWorld.unity` y se movió `BlockSprite` desde level0 preservando GameObject `920`, Transform `1868` y SpriteRenderer `2706`, además de sprite, posición y escala. La escena tiene un solo root estático, sin scripts, colliders, eventos ni referencias entrantes.
- El bootstrap carga GameplayWorld después de WorldRuntime y antes de FrontendCatalog; Build Settings la incluye y el readiness gate exige que esté cargada antes del startup de GameManager.
- El grafo sigue sin referencias serializadas entre escenas: ocho escenas, 12.888 filas, 9.146 scene-object edges, 3.738 asset references, 3 built-in/non-persistent y una referencia ausente en el grafo; 38 grupos de raíz, 6 pares cross-root/27 edges y 31 grupos Canvas. El proyecto reporta cero Missing Scripts y dos referencias SWF ausentes conocidas.
- Composición: Boot 5/14, CoreServices 1/5, WorldRuntime 2/2, GameplayWorld 1/1, FrontendCatalog 8/359, level0 7/1.151, Multiplayer 5/93 y WorldLighting 3/8 (32 raíces/1.633 GameObjects).
- `GameplayWorldSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS en Unity 2022.3.62f3. Play Mode, runtime visual parity y Player build siguen pendientes.
- Suite Python **545/545 PASS** con `ResourceWarning` como error; `compileall Tools` y `git diff --check` excluyendo YAML serializado por Unity PASS.
- Progreso de extracción: 22/29 raíces originales de level0 (75,9%); quedan Canvas, Main Camera, Managers, New, TallNut_1, Hammer y debug. Hammer necesita validar activación y liberar materiales clonados; TallNut_1 no tiene sprite; debug es tooling inactivo; New contiene un SWF ausente y subárboles inactivos.

## Addendum — límites de ownership de Main Camera, Managers y New (17-12-2026)

- `Managers` sigue siendo una raíz activa con 11 componentes incluyendo Transform: `PlayerManager`, `PlantManager`, `ZombieManager`, `LV`, `LV2`, `LVManager`, `SkyManager`, `NormalSprite`, `LvItemManager` y `GlobalEffectStateService`. El grafo registra 14 bindings serializados directos (2 GlobalEffectStateService, 11 SkyManager, 1 NormalSprite), siete edges entrantes desde Canvas, cinco salientes hacia Main Camera y 17 internos. No es un root de CoreServices aislado: mezcla managers de gameplay y dependencias actuales del HUD/cámara.
- `Main Camera` contiene 47 GameObjects y 114 componentes. Además de Camera/AudioListener incluye `SeedBankOffline`, `ConveyorBelt`, `SlotMachine`, clima, fog y lightning. Canvas mantiene cuatro referencias serializadas hacia esta raíz (`cameraControl`, `m_Camera`, `seedBank`, `volume`); Managers mantiene cinco referencias a sus hijos de presentación meteorológica.
- `SkyManager` conserva referencias directas a `NormalLightning`, `ScrollFog`, `RainParticle`, `SnowParticle` y `HailParticle`, todos hijos de Main Camera. No moverlos a WorldLighting sin confirmar si dependen intencionalmente del transform de cámara: `WorldLightingPresentationAdapter` solo expone actualmente `Lightning` y no sustituye esos cinco campos.
- `New` no es un subárbol uniforme: 35 GameObjects/76 componentes, con solo el root activo en jerarquía. El rig `Zombie_boss` ocupa 24 GOs/48 componentes y tiene sprites, Animator Controller y clips válidos; es staging visual sin consumidor ni transiciones. Siete sprites sueltos (7 GOs/14 componentes) son arte sin owner. `Icecone`/`Ice` son 2 GOs/7 componentes, pero no son runtime-safe: el collider no es trigger aunque la lógica usa `OnTriggerEnter2D`, `Destroy()` devuelve el objeto al pool `GameConf.Pea` (prefab Pea), y no hay caller activo. El stage SWF es 1 GO/6 componentes, con MeshFilter sin mesh, Renderer deshabilitado, controller `autoPlay` y referencia `_clip` rota. `SwfClip` y `SwfClipController` usan `ExecuteInEditMode`.
- El GUID SWF `e30b2d486f58dfc4f80a90d78687a533` solo aparece en `level0.unity`; no existe asset/meta en Assets, Packages ni Library. El historial remoto no tiene commits para `Zombie_boss.fla._Stage_.asset` ni `.meta`, y la referencia ya estaba rota en el snapshot inicial `023951e654a84e665f465b66338d05c6011eaf2e`. No rebindear al atlas: no es un `SwfClipAsset`. Restaurar desde fuente/backup externo o decidir retirar ese subárbol; no crear placeholder.
- Decisión: no mover `Managers`, `Main Camera` ni `New` completos. Mantener el rig Zombie_boss y los sprites como staging hasta asignar owner/spawner/estados; Icecone requiere corregir pool/colisión y un caller real; Stage SWF necesita el asset original o decisión de producto. Las extracciones futuras deben ser por subárbol y conservar transform/camera semantics.
- Seguridad/runtime: `GameManager.InitializeStartup` crea/lee `saves/` y puede escribir perfiles/settings; `OnApplicationQuit` también persiste datos. La prueba legacy Editor `[UnityTest]` pasó 1/1 en la copia desechable `PavoAuditSandbox/CanvasReadiness`, sin copiar `saves/` ni `custom/`; `SavePath` quedó dentro del sandbox y `lastSavePath` vacío. Nunca ejecutar sobre el checkout vivo.
- Resultado Canvas: Boot y HUD de level0 informaron en Play Mode `pixelRect=640x480`, `scaleFactor=0.3333333` y `localScale/lossyScale=(0.33,0.33,0.33)`. El Graphic del loader tuvo bounds 640x480 y `ChooseSaveUI` 640.3333x363.1667. Los seis additive scenes alcanzaron `IsReady`; GameManager quedó `IsStartupReady` y persistente, y AudioManager/MapManager/CobCannonTarget existían. El `(0,0,0)` serializado no colapsa el Canvas: CanvasScaler lo corrige en runtime; se conserva sin editar. La medición es geometría a 640x480 batchmode, no una captura visual a resoluciones de usuario.
- Evidencia: `AuditReports/UnityEditor/SceneRuntimeReadinessSmokeTest.xml` y `.md`. No se ejecutó Player build.


## Current scene ownership — 2026-12-18

The original 29 roots from level0 are now all extracted (29/29). level0 is empty but remains enabled as the compatibility/entry scene. The project contains 13 scene files: 11 enabled runtime scenes and two non-runtime support scenes (PrototypeStaging and InputDebugTools). Current populated-scene inventory is 35 roots, 1,636 GameObjects and 4,986 component records.

Current independent owners:
- CoreServices: AudioManager and NormalSprite catalog facade.
- WorldRuntime: MapManager, CobCannonTarget and LvItemManager.
- GameplayWorld: BlockSprite, Managers (five tightly-coupled gameplay managers), the independent PlayerManager root and GlobalEffectStateService.
- CameraPresentation: Main Camera plus its intact camera-relative weather, SeedBank, ConveyorBelt and SlotMachine subtree.
- GameplayUI: Canvas/HUD composition root.
- GameplayEffects: Hammer.
- PrototypeStaging: New and TallNut_1 prototypes.
- InputDebugTools: debug tooling.
- FrontendCatalog, Multiplayer and WorldLighting retain their extracted domains.

The Managers service split preserves serialized catalog/effect state. SkyManager resolves LvItemManager through LvItemManager.Instance; GlobalEffectStateService has two explicit same-scene Inspector references to PlantManager and ZombieManager. The exact graph contains 39 root-dependency groups, three directed cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene object references.

### SkyManager LV ownership update — 2026-12-18

`SkyManager.lv` and `SkyManager.lvManager` are runtime properties backed by `LV.Instance` and `LVManager.Instance`, not Inspector fields. The two obsolete YAML bindings were removed from `GameplayWorld.unity` while preserving SkyManager component fileID `5456`, the LV/LVManager components, and all callsite null guards. `ManagersGameplayWorldMigration` validates exact property types, absence of serialized fields, and identity-safe singleton cleanup for both `LV` and `LVManager`. The scene graph CSVs remain a prior Unity-generated snapshot until a later authorized Editor refresh; the updated Python binding-report generator excludes those two stale edges.

Main Camera remains one scene root because its children are camera-relative. Managers retains five components because their initialization/dependency graph remains tightly coupled. PlayerManager has its own GameplayWorld root; its singleton API and serialized state are preserved, and its SeedBank context contract already validates either Awake order. The independent shared services have been extracted. Two original FTRuntime.SwfClip _clip references remain unresolved: Zombie_digger/Digger_rising_dirt (86d6e12196d2cea418c30c84446ebf2b) and New/Zombie_boss.fla._Stage_ (e30b2d486f58dfc4f80a90d78687a533). No substitute was created. Hammer activation/material cleanup and prototype behavior remain functional-validation items.

### LVStartEF Canvas presentation owner — 2026-12-18

`UIManager` component `5764` no longer owns the serialized `LVStartEF` view reference. `LVStartEffectPresentationAdapter` component `196579836` on the active Canvas root `914` owns the existing `LVStartEF` component `5758` on `Canvas/Battle/LVEF` GameObject `911`. The interface and registry expose only the four existing presentation commands; UIManager's public wrapper methods remain stable for `LVManager` and any serialized event consumers. The target GameObject, Transform `4455`, Animator `2286`, CanvasRenderer `3465`, Image `5759`, controller and animation callbacks are unchanged. No view hierarchy was moved and no visual/gameplay behavior was intentionally altered. Editor save/reopen validation is registered in ProjectAuditRunner but awaits the prime's Unity run. See `AuditReports/68-lv-start-effect-presentation.md`.
