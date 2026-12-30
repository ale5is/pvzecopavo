# Mapa de escenas y composición recomendada

## Escenas actuales verificadas
Build Settings contiene ocho escenas activadas:
1. Assets/Scenes/Boot.unity
2. Assets/Scenes/level0.unity
3. Assets/Scenes/FrontendCatalog.unity
4. Assets/Scenes/Multiplayer.unity
5. Assets/Scenes/WorldLighting.unity
6. Assets/Scenes/CoreServices.unity
7. Assets/Scenes/WorldRuntime.unity
8. Assets/Scenes/GameplayWorld.unity

### CoreServices.unity
Contiene `AudioManager` y sus cuatro AudioSource hijos. `FrontendCatalogSceneBootstrap` carga CoreServices primero y luego WorldRuntime, GameplayWorld, FrontendCatalog, Multiplayer y WorldLighting antes de abrir el gate de startup de GameManager. `AudioManager` conserva `DontDestroyOnLoad` para mantener el servicio durante las transiciones.

### WorldRuntime.unity
Contiene `MapManager` y `CobCannonTarget`. `FrontendCatalogSceneBootstrap` carga WorldRuntime después de CoreServices y antes de GameplayWorld, FrontendCatalog, Multiplayer y WorldLighting; el gate de startup espera todas las escenas requeridas antes de permitir gameplay.

### GameplayWorld.unity
Contiene `BlockSprite`, un SpriteRenderer independiente sin scripts, colliders, UnityEvents ni referencias serializadas entrantes. Se movió desde level0 preservando GameObject `920`, Transform `1868`, SpriteRenderer `2706`, sprite, posición y escala. El bootstrap la carga después de WorldRuntime y antes de FrontendCatalog; `GameManager` no abre el gate de startup hasta que esta escena esté lista.

### Boot.unity
Conteo YAML verificado: 14 GameObjects y 5 raíces: EventSystem, Canvas, Main Camera, SwfManager y GameManager. `BootLoader` está en el root Canvas; así `DontDestroyOnLoad(gameObject)` persiste el owner de carga durante la transición a level0. El Canvas se destruye después de `GameManager.Instance.IsStartupReady`. `SwfManager` y `GameManager` se inicializan en Boot y conservan sus instancias durante la transición Single a level0. El Canvas raíz conserva la escala `(0,0,0)` que ya tenía en el level0 original; la visibilidad del loading UI queda pendiente de comprobación visual en Play Mode.

Responsabilidad que debe conservar: carga, bootstrap mínimo, progreso, errores y transición.
No debe contener gameplay, plantas, zombis, tienda, menús ni estado de nivel.

Jerarquía objetivo:
Boot
- BootCamera
- BootCanvas
  - LoadingView
- EventSystem
- BootstrapRoot
  - BootstrapCoordinator
  - StartupServices (solo servicios persistentes necesarios)
  - LoadingController

La jerarquía objetivo es una propuesta, no la estructura actual. `SwfManager`, `GameManager` y `BootLoader` ya pertenecen al arranque persistente de Boot. `GameManager` sigue siendo la fachada de perfil/sesión mientras se extraen sus servicios de aplicación.

### level0.unity
El conteo de 1.621 GameObjects y 29 raíces que aparece en la tabla siguiente es la fotografía histórica previa a las extracciones. El estado actual, verificado el 17-12-2026, es Boot 5 raíces/14 GameObjects, CoreServices 1 raíz/5 GameObjects, WorldRuntime 2 raíces/2 GameObjects, GameplayWorld 1 raíz/1 GameObject, `level0` 7 raíces/1.151 GameObjects, FrontendCatalog ocho raíces/359 GameObjects, Multiplayer cinco raíces/93 GameObjects y WorldLighting tres raíces/8 GameObjects.

La fotografía histórica muestra que la escena mezclaba frontend, tienda, selección de nivel, HUD, multiplayer, mundo, audio, iluminación, gestores y contenido visual. Las 29 raíces originales eran:

| Raíz actual | Responsabilidad visible por nombre/contenido | Destino propuesto |
|---|---|---|
| MoregameScene | navegación y selección de mapas/modos | Frontend / MoreGames |
| Main Camera | cámara, efectos ambientales y elementos de escena | CameraRig de la escena activa |
| Lightning | rayo, partículas y luces de tormenta | WorldLighting (extraída el 17-12-2026) |
| Managers | gestores de gameplay; requiere inspección de componentes | CompositionRoot de Gameplay |
| CustomScence | interfaz de contenido personalizado | Frontend / CustomContent |
| AcvmentScence | logros | Frontend / Achievements |
| AlmanacScence | almanaque y páginas de catálogo | Frontend / Almanac |
| BlockSprite | sprite estático de mundo, sin callers ni referencias entrantes | GameplayWorld (extraído el 17-12-2026) |
| MultiplayerScene | lobby y controles multiplayer | Multiplayer (extraída el 17-12-2026) |
| StoreScence | tienda | Frontend / Store |
| CobCannonTarget | objetivo de apuntado de Cob Cannon | WorldRuntime / Targeting (extraída el 17-12-2026) |
| TallNut_1 | instancia de contenido gameplay | Gameplay / Actors |
| Global Volume | volumen global y perfil de postprocesado | WorldLighting (extraída el 17-12-2026) |
| New | conjunto de piezas visuales de jefe | Gameplay / Boss |
| Hammer | objeto/efecto de martillo | Gameplay / Effects |
| AudioManager | audio persistente | CoreServices / Audio (extraído el 17-12-2026) |
| StartScenes | fondo y decoración de inicio | Frontend / MainMenu |
| MapManager | gestión de mapas | WorldRuntime / MapRuntime (extraído el 17-12-2026) |
| SwfManager | integración/gestión de recursos SWF | Boot / persistent SWF runtime |
| AwardScene | recompensas/selección de premios | Frontend / Rewards |
| Mailbox_table | correo/ayuda y botones relacionados | Frontend / Mailbox |
| GobalLight | iluminación global | WorldLighting (extraída el 17-12-2026) |
| Lightning | rayo, partículas y luces de tormenta | WorldLighting (extraída el 17-12-2026) |
| Canvas | múltiples pantallas, HUD y paneles | Frontend + GameplayHUD, después de separar |
| debug | depuración | DevelopmentOnly |
| ServerOnlineClient | runtime de cliente online | Multiplayer / ClientRuntime (extraído el 17-12-2026) |
| ServerOnlineHost | runtime de host online | Multiplayer / HostRuntime (extraído el 17-12-2026) |
| GameManager | coordinación global, perfiles y persistencia | Boot / persistent application lifetime (extraído el 17-12-2026) |
| GameObject | raíz que contenía GuestPlayerManager | Multiplayer (extraída el 17-12-2026) |
| ServerOnlineManager | NetworkManager, UnityTransport y Unity Services | Multiplayer / persistent network runtime (extraído el 17-12-2026) |

La tabla clasifica por nombre y contenido visible de los objetos raíz. No afirma que todos los componentes de cada raíz pertenezcan exclusivamente a ese destino. Antes de moverlos hay que mapear componentes, hijos, referencias serializadas, activación/desactivación y ownership.

### Observación importante sobre la jerarquía
El inventario original de `level0` tenía 29 raíces. El estado actual es Boot 5/14, CoreServices 1/5, WorldRuntime 2/2, GameplayWorld 1/1, `level0` 7/1.151, FrontendCatalog 8/359, Multiplayer 5/93 y WorldLighting 3/8 (32 raíces/1.633 GameObjects). Algunos grupos siguen siendo grandes (por ejemplo Canvas y Main Camera). La división no debe hacerse solo por nombre: primero hay que reconstruir el árbol Transform completo y asociar cada MonoBehaviour a su GameObject. Los objetos raíz sin hijos, como varios managers, requieren inspección de sus componentes y referencias entrantes.

## Inventario automatizado completado; asignación de ownership pendiente

El mapa inicial de raíces era una clasificación preliminar por nombre. `ProjectAuditRunner` recorrió las siete escenas y produjo `05-scene-hierarchy.csv` y `07-missing-references.csv`; el cruce con `19-scene-object-script-map.csv` registra los 1.633 GameObjects y sus componentes/scripts. La cobertura del árbol Transform está completada.

Lo que todavía no está completado es la decisión semántica por instancia: dueño de ciclo de vida, referencias entrantes/salientes, activación condicional, listeners, creación dinámica y escena destino. La tabla por raíces de este documento es un mapa de trabajo, no autorización para mover grupos completos. Para cada subárbol de Canvas/Main Camera/Managers y cada raíz de contenido se debe consultar el CSV por fileID y cerrar el ownership antes de migrar.

## Mapa lógico propuesto
Boot
└── Frontend
    ├── MainMenu
    ├── ProfileSelection
    ├── Almanac
    ├── Store
    ├── LevelSelection
    ├── CustomContent
    ├── Achievements
    └── MultiplayerEntry

Multiplayer (aditiva)
├── MultiplayerLobby
├── SpectatorPresentation
└── GuestPlayerManager y cursores

Gameplay
├── WorldRoot (mapa, grid, clima, obstáculos)
├── GameplayActors (plantas, zombis, proyectiles)
├── GameplaySystems (oleadas, reglas, economía, pooling)
├── GameplayHUD (seed bank, sol/luna, ola, pausa)
├── MultiplayerRuntime (solo cuando corresponda)
└── ResultsOverlay

## Escenas físicas recomendadas (destino y estado actual)

| Escena | Debe contener | Debe quedar fuera |
|---|---|---|
| Boot | carga, bootstrap, progreso | gameplay y pantallas |
| FrontendCatalog | menú, perfiles, opciones, tienda, almanaque, selección, logros, recompensas y contenido personalizado | grid, plantas, zombis, oleadas y lobby multiplayer |
| Multiplayer | lobby, SpectatorList, animaciones/selectores compartidos, GuestPlayerManager, NetworkManager/UnityTransport y UnityServicesInitializer | mundo, simulación de entidades y managers de gameplay |
| Gameplay | tablero, mundo, plantas, zombis, proyectiles, oleadas y HUD de batalla | tienda, almanaque y menús |
| Results (opcional/aditiva) | victoria/derrota y resumen | autoridad de simulación y managers de gameplay |
| CustomContent (opcional/aditiva) | editor de mapas/niveles | estado de partida normal |

No crear una escena por panel. Los paneles simples deben ser prefabs/vistas. Reservar escenas aditivas para UI/sistemas que deban convivir sin reiniciar el mundo.

## Propiedad de servicios
Candidatos a persistir entre Frontend y Gameplay: configuración de usuario, repositorio de guardado, audio global y coordinador de transición. Cada uno debe tener un propietario único. No persistir automáticamente PlantManager, ZombieManager, LVManager, grid, HUD o estado de partida al cambiar de nivel; definirlo por flujo/modo.

## Orden de migración
1. ~~Reconstruir el árbol Transform completo~~ — completado: 1.633 GameObjects, 32 raíces, 4.981 filas de componentes/scripts.
2. Identificar activación/desactivación y bootstrap por grupo — parcialmente completado; warmup de Canvas/Battle documentado, falta clasificar todos los subárboles.
3. Cerrar DontDestroyOnLoad, singletons, listeners y referencias por fileID — parcialmente completado; los managers críticos y reconnect/Stats están documentados, falta el cruce completo de los 472 scripts.
4. Convertir pantallas en prefabs autocontenidos con contratos claros — pendiente, después de los pasos 2–3.
5. Extraer Frontend, Multiplayer y servicios globales sin cambiar rutas ni comportamiento — FrontendCatalog ya contiene ocho raíces; Multiplayer contiene el lobby y la presentación compartida; WorldLighting contiene el Light2D global, el volumen global y el efecto Lightning mediante un adapter registrado. Los servicios de cámara/audio desacoplados siguen pendientes.
6. Extraer Gameplay y validar aventura, minijuegos, puzzle, PvP, online, mapas custom y reinicios — pendiente, requiere pruebas Play Mode.
7. Build Settings ya incluye FrontendCatalog, Multiplayer y WorldLighting como escenas aditivas. La validación final de Play Mode y Player build sigue pendiente.

El inventario de 29 raíces describe el estado inicial. Desde entonces se crearon FrontendCatalog, Multiplayer y WorldLighting y se migraron sus raíces, conservando GUIDs de scripts y local fileIDs.


## Fotografía histórica de jerarquías antes de las extracciones (2026-12-12)

La extracción YAML de escenas confirma:
- Boot.unity: 12 GameObjects y 3 raíces: EventSystem, Canvas y Main Camera.
- level0.unity: 1.621 GameObjects y 29 raíces: MoregameScene, Main Camera, Lightning, Managers, CustomScence, AcvmentScence, AlmanacScence, Canvas, BlockSprite, MultiplayerScene, StoreScence, CobCannonTarget, TallNut_1, Global Volume, New, Hammer, AudioManager, StartScenes, MapManager, SwfManager, AwardScene, Mailbox_table, GobalLight, debug, ServerOnlineClient, ServerOnlineHost, GameManager, GameObject y ServerOnlineManager.
- Total: 1.633 GameObjects y 32 raíces.

Este recuento confirma el inventario inicial, no el estado actual. Los objetos raíz no son automáticamente límites arquitectónicos correctos. Varios son managers o subescenas visuales que pueden depender de singletons, UnityEvents y carga aditiva. Las extracciones aplicadas se registran en `CONTINUATION_STATUS.md` y `AuditReports/49-current-scene-dependency-refresh.md`.


## Inventario de jerarquía y componentes por raíz (Unity Editor + cruce estático)

La tabla siguiente se calculó desde el índice actualizado de escenas y da el tamaño real de cada raíz tras extraer FrontendCatalog, Multiplayer, WorldLighting, CoreServices, WorldRuntime, GameplayWorld y los owners persistentes hacia Boot. `MB` es la cantidad de registros MonoBehaviour en el CSV; no equivale necesariamente a clases únicas. La última columna es el destino arquitectónico candidato, no autorización para mover la raíz completa.

| Escena | Raíz | GameObjects | Registros MB | Scripts únicos | Destino candidato |
|---|---|---:|---:|---:|---|
| Boot | Canvas | 10 | 10 | 1 | Boot / Loading UI |
| Boot | EventSystem | 1 | 2 | 0 | Input Infrastructure |
| Boot | GameManager | 1 | 1 | 1 | Boot / persistent profile and session facade |
| Boot | Main Camera | 1 | 0 | 0 | Boot Presentation |
| FrontendCatalog | AcvmentScence | 8 | 2 | 2 | Meta / Achievements |
| FrontendCatalog | AlmanacScence | 115 | 16 | 5 | Meta / Almanac |
| CoreServices | AudioManager | 5 | 6 | 1 | CoreServices / persistent AudioService |
| FrontendCatalog | AwardScene | 13 | 1 | 1 | Meta / Results & Rewards |
| GameplayWorld | BlockSprite | 1 | 0 | 0 | GameplayWorld / isolated world sprite |
| level0 | Canvas | 1.062 | 1.416 | 44 | Split by Frontend, GameplayHUD, Multiplayer UI and Meta screens; never move as one root |
| WorldRuntime | CobCannonTarget | 1 | 1 | 1 | WorldRuntime / Cob Cannon targeting |
| FrontendCatalog | CustomScence | 26 | 4 | 2 | Frontend / Custom Content |
| Multiplayer | GameObject | 1 | 1 | 1 | Multiplayer / GuestPlayerManager persistente |
| Multiplayer | ServerOnlineManager | 1 | 3 | 1 | Multiplayer / NetworkManager, UnityTransport y Unity Services persistentes |
| level0 | Hammer | 4 | 1 | 1 | Hold: prove activation path and add material-clone cleanup before extraction |
| FrontendCatalog | Mailbox_table | 12 | 5 | 2 | Frontend / Mailbox |
| level0 | Main Camera | 47 | 7 | 4 | GameplayWorld / Camera; split HUD helpers (SeedBank, ConveyorBelt, SlotMachine) by ownership |
| level0 | Managers | 1 | 10 | 10 | GameplayWorld / Game Systems; extract CoreServices only after lifecycle map |
| WorldRuntime | MapManager | 1 | 1 | 1 | WorldRuntime / Map & Grid |
| FrontendCatalog | MoregameScene | 10 | 4 | 3 | Frontend / Map Selection |
| Multiplayer | MultiplayerScene | 89 | 149 | 11 | Multiplayer / lobby y presentación compartida |
| WorldLighting | GobalLight | 1 | 2 | 1 | WorldLighting / global Light2D provider |
| WorldLighting | Lightning | 6 | 5 | 1 | WorldLighting / thunder effect and particle lights |
| WorldLighting | Global Volume | 1 | 1 | 0 | WorldLighting / global post-processing volume |
| level0 | New | 35 | 3 | 3 | Hold: inactive mixed staging, broken SWF reference, inspect children individually |
| Multiplayer | ServerOnlineClient | 1 | 1 | 1 | MultiplayerSession / Client Runtime |
| Multiplayer | ServerOnlineHost | 1 | 2 | 1 | MultiplayerSession / Host Runtime |
| Multiplayer | ServerOnlineManager | 1 | 3 | 1 | MultiplayerSession / persistent NetworkManager, UnityTransport and Unity Services |
| FrontendCatalog | StartScenes | 63 | 18 | 16 | Frontend / Main Navigation |
| FrontendCatalog | StoreScence | 112 | 23 | 4 | Meta / Store |
| Boot | SwfManager | 1 | 1 | 1 | Boot / persistent SWF runtime |
| level0 | TallNut_1 | 1 | 0 | 0 | Hold: SpriteRenderer has no sprite; likely incomplete/orphaned |
| level0 | debug | 1 | 1 | 1 | DevelopmentOnly / keep out of GameplayWorld |

### Lectura de la tabla y restricciones

- Las 32 raíces contienen 1.633 GameObjects (Boot 14; CoreServices 5; WorldRuntime 2; GameplayWorld 1; FrontendCatalog 359; level0 1.151; Multiplayer 93; WorldLighting 8). `Canvas` concentra 1.062 GameObjects y 44 scripts distintos: debe dividirse por grupos funcionales/hijos y referencias, no moverse como una escena/prefab monolítico.
- Se extrajeron 22 de las 29 raíces originales de level0 (**75,9% del trabajo de extracción por raíz**); quedan siete: Canvas, Main Camera, Managers, New, TallNut_1, Hammer y debug. Este porcentaje mide ownership de raíces, no paridad runtime ni finalización del juego.
- `Managers` concentra diez scripts en un solo GameObject; la nueva composición debe asignar un propietario único a cada servicio y evitar duplicar managers al cargar escenas.
- `Main Camera` mezcla cámara y helpers de HUD; el destino debe separar cámara de mundo y UI sin cambiar el orden de ejecución ni el ownership de los componentes.
- `Hammer` no tiene refs externas ni UnityEvents, pero `UniqueMaterialController` clona materiales y no los libera en `OnDestroy`; sus llamadas de animación localizadas pertenecen a otros Hammer de Multiplayer, así que falta demostrar quién activa este root.
- `TallNut_1` no tiene callers ni referencias y su SpriteRenderer no tiene sprite asignado; tratarlo como objeto incompleto hasta confirmar su intención. `debug` está inactivo y contiene `GuestInputDebug`, por lo que pertenece a tooling de desarrollo.
- `New` contiene 35 GameObjects y 76 componentes con descendientes inactivos y un clip SWF ausente (`e30b2d486f58dfc4f80a90d78687a533`); reparar y clasificar sus subárboles antes de extraerlo. `BlockSprite` ya está aislado en GameplayWorld.
- Los números son inventario estático de componentes serializados y nombres de scripts, no evidencia de runtime ni de dependencias resueltas. Los CSV de objetos, componentes y referencias siguen siendo la fuente exacta por fileID.

### Dependencia de reconexión dentro de Canvas

La instancia funcional de `ReConnect` está en `Canvas/ReConnect`, activa desde el arranque; su `Awake` inicializa `ReConnect.Instance` para los flujos de red. `Canvas/HostPassword` es otra instancia `ReConnect` pero está inactiva y contiene un formulario legado con `InputField` y botón `Confirm`; este último apunta a `UIManager.ConfirmPassword`, método inexistente. No confundir ni mover la instancia activa con el formulario inactivo. `Canvas/HostPassword` solo se podrá retirar después de demostrar en Play Mode que ningún flujo de host/join lo activa.

### Bootstrap y singletons en jerarquías inactivas

`UIManager.BattleUI` apunta a `Canvas/Battle` (fileID 1153), inicialmente inactivo; `InitializeBattleUIOnSceneStart()` lo activa dos frames y lo desactiva para ejecutar Awake/OnEnable y Start de sus hijos, inicializando sus singletons. Preservar este contrato hasta reemplazarlo por un bootstrap explícito. `StatsManager` (StatisticsPage) y `FadeEffPanel` (Canvas/FadeEffPanel) quedan fuera de ese warmup: revisar su inicialización y los callers sin null guard antes de moverlos. En particular, `GoOtherMap.GoOtherYard2()` usa `StatsManager.Instance` sin guard, mientras `GoOtherYard()` usa `GameManager.Instance.StatsManager`; `FadeEffPanel` solo se invoca en el camino condicional de map fade (desactivado por defecto).

## Addendum: ownership por instancia y correlación de referencias (13-12-2026)

La pasada siguiente añadió `SCENE_INSTANCE_OWNERSHIP_AUDIT.md` y los informes `AuditReports/31-scene-component-path-index.csv` a `48-missing-swf-reference-audit.csv`. El grafo exacto de Unity registra 12.960 referencias mediante `GlobalObjectId` sobre 1.633 GameObjects y 4.969 componentes de las dos escenas; 9.157 edges apuntan a objetos de escena y 2.587 son dependencias funcionales. Se identificaron dos referencias SWF ausentes: `New/Zombie_boss.fla._Stage_._clip` y `Zombie_digger/Digger_rising_dirt._clip`. Se catalogaron 61 candidatos singleton y 474 scripts con destinos candidatos. También quedó identificado el acoplamiento del `GameManager` persistente con seis campos de UI de `level0`, el riesgo de `DontDestroyOnLoad` aplicado al hijo `Boot/Canvas/loader`, las dependencias cruzadas de los nueve componentes agrupados en `Managers` y la mezcla de cámara/HUD/clima bajo `Main Camera`. El mapa de destinos es provisional; no autoriza a mover `Canvas`, `Managers` ni otra raíz como bloque.

## Estado actual de ownership (17-12-2026)

`GameManager` y `SwfManager` ya viven en Boot; el root Canvas contiene BootLoader y persiste hasta `GameManager.IsStartupReady`. `CobCannonTarget` y `MapManager` viven en WorldRuntime, cargada antes de abrir el gate de gameplay. El estado actual de las siete escenas suma 32 raíces y 1.633 GameObjects: Boot 5/14, CoreServices 1/5, WorldRuntime 2/2, FrontendCatalog 8/359, level0 8/1.152, Multiplayer 5/93 y WorldLighting 3/8. El grafo exacto tiene cero referencias serializadas entre escenas. La reconstrucción de Gameplay todavía no está creada ni activada; Play Mode y Player build siguen pendientes.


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

`SkyManager.lv` and `SkyManager.lvManager` are now runtime properties backed by `LV.Instance` and `LVManager.Instance`, not serialized bindings. The two obsolete keys were removed from `GameplayWorld.unity`; all existing callsite null guards remain. `ManagersGameplayWorldMigration` enforces exact property types and identity-safe singleton cleanup for both owners.

Main Camera remains one scene root because its children are camera-relative. Managers retains five components because their initialization/dependency graph remains tightly coupled. PlayerManager has its own GameplayWorld root; its singleton API and serialized state are preserved, and its SeedBank context contract already validates either Awake order. The independent shared services have been extracted. Two original FTRuntime.SwfClip _clip references remain unresolved: Zombie_digger/Digger_rising_dirt (86d6e12196d2cea418c30c84446ebf2b) and New/Zombie_boss.fla._Stage_ (e30b2d486f58dfc4f80a90d78687a533). No substitute was created. Hammer activation/material cleanup and prototype behavior remain functional-validation items.

`Canvas/Battle/LVEF` remains a visual child of the existing Canvas composition. The controller is now addressed through `LVStartEffectPresentationAdapter` on Canvas root `914`, not a concrete serialized field on UIManager `5764`. The effect component/GameObject and animation callback ownership remain unchanged; UIManager's existing public command methods remain the compatibility entrypoints.

`SetPanel` remains the controller for MoreOption navigation, option behavior and its existing persistent button callbacks. The 22 serialized MoreOption view references are owned by `MoreOptionPresentationAdapter` on existing inactive root GO653 through `IMoreOptionPresentation`; SetPanel resolves it from the Canvas root before cloning the existing maximum-performance button. `FrameDisObj` GO954 remains a separate SetPanel binding. Prime integrates the scene component and Editor validator without changing the MoreOption child graph or UnityEvents.
