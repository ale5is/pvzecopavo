# Mapa de escenas y composición recomendada

## Escenas actuales verificadas
Build Settings contiene dos escenas activadas:
1. Assets/Scenes/Boot.unity
2. Assets/Scenes/level0.unity

### Boot.unity
Conteo YAML verificado: 12 GameObjects y 3 raíces: EventSystem, Canvas (con loader) y Main Camera. El Canvas contiene el objeto loader. BootLoader carga level0 de forma asíncrona y espera a GameManager.Instance.IsStartupReady antes de cerrar la carga.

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

La jerarquía objetivo es una propuesta, no la estructura actual. No mover objetos actuales hasta mapear DontDestroyOnLoad y quién crea GameManager.

### level0.unity
Conteo YAML verificado en la revisión: 1.621 GameObjects, 1.621 Transform/RectTransform y 29 raíces. La cifra anterior de aproximadamente 3.165 GameObjects era incorrecta y queda reemplazada por este conteo.

La escena mezcla frontend, tienda, selección de nivel, HUD, multiplayer, mundo, audio, iluminación, gestores y contenido visual. Las 29 raíces actuales son:

| Raíz actual | Responsabilidad visible por nombre/contenido | Destino propuesto |
|---|---|---|
| MoregameScene | navegación y selección de mapas/modos | Frontend / MoreGames |
| Main Camera | cámara, efectos ambientales y elementos de escena | CameraRig de la escena activa |
| Lightning | efectos de iluminación | Presentation / Environment |
| Managers | gestores de gameplay; requiere inspección de componentes | CompositionRoot de Gameplay |
| CustomScence | interfaz de contenido personalizado | Frontend / CustomContent |
| AcvmentScence | logros | Frontend / Achievements |
| AlmanacScence | almanaque y páginas de catálogo | Frontend / Almanac |
| BlockSprite | recurso visual; función por confirmar | Content / Presentation |
| MultiplayerScene | lobby y controles multiplayer | Frontend / MultiplayerLobby |
| StoreScence | tienda | Frontend / Store |
| CobCannonTarget | objetivo de gameplay | Gameplay / Actors |
| TallNut_1 | instancia de contenido gameplay | Gameplay / Actors |
| Global Volume | volumen de postprocesado | Presentation / Environment |
| New | conjunto de piezas visuales de jefe | Gameplay / Boss |
| Hammer | objeto/efecto de martillo | Gameplay / Effects |
| AudioManager | audio persistente | Services / Audio |
| StartScenes | fondo y decoración de inicio | Frontend / MainMenu |
| MapManager | gestión de mapas | Gameplay / World |
| SwfManager | integración/gestión de recursos SWF | Presentation / LegacyAdapters |
| AwardScene | recompensas/selección de premios | Frontend / Rewards |
| Mailbox_table | correo/ayuda y botones relacionados | Frontend / Mailbox |
| GobalLight | iluminación global | Presentation / Environment |
| Canvas | múltiples pantallas, HUD y paneles | Frontend + GameplayHUD, después de separar |
| debug | depuración | DevelopmentOnly |
| ServerOnlineClient | runtime de cliente online | Networking / ClientRuntime |
| ServerOnlineHost | runtime de host online | Networking / HostRuntime |
| GameManager | coordinación global, perfiles y persistencia | Bootstrap + Persistence + Session |
| GameObject | objeto genérico, necesita identificar componentes | Pendiente de inspección |
| ServerOnlineManager | coordinación de red | Networking / Session |

La tabla clasifica por nombre y contenido visible de los objetos raíz. No afirma que todos los componentes de cada raíz pertenezcan exclusivamente a ese destino. Antes de moverlos hay que mapear componentes, hijos, referencias serializadas, activación/desactivación y ownership.

### Observación importante sobre la jerarquía
La escena tiene 29 raíces, pero algunas contienen grupos grandes (por ejemplo Canvas, Main Camera, MoregameScene, MultiplayerScene y StoreScence). La división no debe hacerse solo por nombre: primero hay que reconstruir el árbol Transform completo y asociar cada MonoBehaviour a su GameObject. Los objetos raíz sin hijos, como varios managers, requieren inspección de sus componentes y referencias entrantes.

## Inventario automatizado completado; asignación de ownership pendiente

El mapa inicial de raíces era una clasificación preliminar por nombre. `ProjectAuditRunner` ya recorrió las escenas y produjo `05-scene-hierarchy.csv` y `07-missing-references.csv`; el cruce con `19-scene-object-script-map.csv` registra los 1.633 GameObjects de las 2 escenas y sus componentes/scripts. La cobertura del árbol Transform está completada.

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
    └── MultiplayerLobby

Gameplay
├── WorldRoot (mapa, grid, clima, obstáculos)
├── GameplayActors (plantas, zombis, proyectiles)
├── GameplaySystems (oleadas, reglas, economía, pooling)
├── GameplayHUD (seed bank, sol/luna, ola, pausa)
├── MultiplayerRuntime (solo cuando corresponda)
└── ResultsOverlay

## Escenas físicas recomendadas (destino, todavía no implementado)

| Escena | Debe contener | Debe quedar fuera |
|---|---|---|
| Boot | carga, bootstrap, progreso | gameplay y pantallas |
| Frontend | menú, perfiles, opciones, tienda, almanaque, selección, logros, recompensas y lobby | grid, plantas, zombis y oleadas activas |
| Gameplay | tablero, mundo, plantas, zombis, proyectiles, oleadas y HUD de batalla | tienda, almanaque y menús |
| Results (opcional/aditiva) | victoria/derrota y resumen | autoridad de simulación y managers de gameplay |
| CustomContent (opcional/aditiva) | editor de mapas/niveles | estado de partida normal |

No crear una escena por panel. Los paneles simples deben ser prefabs/vistas. Reservar escenas aditivas para UI/sistemas que deban convivir sin reiniciar el mundo.

## Propiedad de servicios
Candidatos a persistir entre Frontend y Gameplay: configuración de usuario, repositorio de guardado, audio global y coordinador de transición. Cada uno debe tener un propietario único. No persistir automáticamente PlantManager, ZombieManager, LVManager, grid, HUD o estado de partida al cambiar de nivel; definirlo por flujo/modo.

## Orden de migración
1. ~~Reconstruir el árbol Transform completo~~ — completado: 1.633 GameObjects, 32 raíces, 4.966 filas de componentes/scripts.
2. Identificar activación/desactivación y bootstrap por grupo — parcialmente completado; warmup de Canvas/Battle documentado, falta clasificar todos los subárboles.
3. Cerrar DontDestroyOnLoad, singletons, listeners y referencias por fileID — parcialmente completado; los managers críticos y reconnect/Stats están documentados, falta el cruce completo de los 472 scripts.
4. Convertir pantallas en prefabs autocontenidos con contratos claros — pendiente, después de los pasos 2–3.
5. Extraer Frontend sin cambiar rutas ni comportamiento — pendiente, por lotes pequeños con GUID/fileID preservados.
6. Extraer Gameplay y validar aventura, minijuegos, puzzle, PvP, online, mapas custom y reinicios — pendiente, requiere pruebas Play Mode.
7. Actualizar Build Settings solo después de validar referencias y pruebas de carga — pendiente.

No se ha dividido ni modificado ninguna escena en este commit. Este documento describe el destino arquitectónico, no una implementación ya realizada.


## Recuento estático de jerarquías (2026-12-12)

La extracción YAML de escenas confirma:
- Boot.unity: 12 GameObjects y 3 raíces: EventSystem, Canvas y Main Camera.
- level0.unity: 1.621 GameObjects y 29 raíces: MoregameScene, Main Camera, Lightning, Managers, CustomScence, AcvmentScence, AlmanacScence, Canvas, BlockSprite, MultiplayerScene, StoreScence, CobCannonTarget, TallNut_1, Global Volume, New, Hammer, AudioManager, StartScenes, MapManager, SwfManager, AwardScene, Mailbox_table, GobalLight, debug, ServerOnlineClient, ServerOnlineHost, GameManager, GameObject y ServerOnlineManager.
- Total: 1.633 GameObjects y 32 raíces.

Este recuento confirma el inventario, pero los objetos raíz no son automáticamente límites arquitectónicos correctos. Varios son managers o subescenas visuales que pueden depender de referencias cruzadas, singletons, UIEvents y carga aditiva. Antes de dividir escenas hay que revisar las relaciones de componentes y referencias serializadas del CSV de auditoría.


## Inventario de jerarquía y componentes por raíz (Unity Editor + cruce estático)

La tabla siguiente se calculó desde `19-scene-object-script-map.csv` (4.966 filas de componentes) y da el tamaño real de cada raíz. `MB` es la cantidad de registros MonoBehaviour en el CSV; no equivale necesariamente a clases únicas. La última columna es el destino arquitectónico candidato, no autorización para mover la raíz completa.

| Escena | Raíz | GameObjects | Registros MB | Scripts únicos | Destino candidato |
|---|---|---:|---:|---:|---|
| Boot | Canvas | 10 | 10 | 1 | Boot / Loading UI |
| Boot | EventSystem | 1 | 2 | 0 | Input Infrastructure |
| Boot | Main Camera | 1 | 0 | 0 | Boot Presentation |
| level0 | AcvmentScence | 8 | 2 | 2 | Meta / Achievements |
| level0 | AlmanacScence | 115 | 16 | 5 | Meta / Almanac |
| level0 | AudioManager | 5 | 1 | 1 | CoreServices / Audio |
| level0 | AwardScene | 13 | 1 | 1 | Meta / Results & Rewards |
| level0 | BlockSprite | 1 | 0 | 0 | GameplayWorld / Board; inspect consumers |
| level0 | Canvas | 1.062 | 1.416 | 44 | Split by Frontend, GameplayHUD, Multiplayer UI and Meta screens; never move as one root |
| level0 | CobCannonTarget | 1 | 1 | 1 | GameplayWorld / Targeting |
| level0 | CustomScence | 26 | 4 | 2 | CustomContent |
| level0 | GameManager | 1 | 2 | 2 | CoreServices / Profile, Save and Session facades |
| level0 | GameObject | 1 | 1 | 1 | MultiplayerSession / Guest Player |
| level0 | Global Volume | 1 | 1 | 0 | Rendering / Post-processing |
| level0 | GobalLight | 1 | 2 | 1 | GameplayWorld / Lighting |
| level0 | Hammer | 4 | 1 | 1 | GameplayWorld / Tool Presentation |
| level0 | Lightning | 6 | 5 | 1 | GameplayWorld / Environment Effects |
| level0 | Mailbox_table | 12 | 5 | 2 | Frontend / Mailbox |
| level0 | Main Camera | 47 | 7 | 4 | GameplayWorld / Camera; split HUD helpers (SeedBank, ConveyorBelt, SlotMachine) by ownership |
| level0 | Managers | 1 | 9 | 9 | GameplayWorld / Game Systems; extract CoreServices only after lifecycle map |
| level0 | MapManager | 1 | 1 | 1 | GameplayWorld / Map & Grid |
| level0 | MoregameScene | 10 | 4 | 3 | Frontend / Map Selection |
| level0 | MultiplayerScene | 89 | 13 | 10 | Frontend / Multiplayer Lobby |
| level0 | New | 35 | 3 | 3 | Infrastructure / SWF + level-specific objects; inspect each child |
| level0 | ServerOnlineClient | 1 | 1 | 1 | MultiplayerSession / Client Runtime |
| level0 | ServerOnlineHost | 1 | 2 | 1 | MultiplayerSession / Host Runtime |
| level0 | ServerOnlineManager | 1 | 3 | 1 | MultiplayerSession / Services & Bootstrap |
| level0 | StartScenes | 63 | 18 | 16 | Frontend / Main Navigation |
| level0 | StoreScence | 112 | 23 | 4 | Meta / Store |
| level0 | SwfManager | 1 | 1 | 1 | Infrastructure / SWF Runtime |
| level0 | TallNut_1 | 1 | 0 | 0 | GameplayWorld / Scene Entity; inspect references |
| level0 | debug | 1 | 1 | 1 | DevelopmentOnly |

### Lectura de la tabla y restricciones

- Las 32 raíces contienen 1.633 GameObjects (Boot 12; level0 1.621). `Canvas` concentra 1.062 GameObjects y 44 scripts distintos: debe dividirse por grupos funcionales/hijos y referencias, no moverse como una escena/prefab monolítico.
- `Managers` concentra nueve scripts en un solo GameObject; la nueva composición debe asignar un propietario único a cada servicio y evitar duplicar managers al cargar escenas.
- `Main Camera` mezcla cámara y helpers de HUD; el destino debe separar cámara de mundo y UI sin cambiar el orden de ejecución ni el ownership de los componentes.
- Las raíces `New`, `BlockSprite`, `TallNut_1`, `Hammer` y `Lightning` requieren clasificar sus hijos/referencias antes de asignar un destino final.
- Los números son inventario estático de componentes serializados y nombres de scripts, no evidencia de runtime ni de dependencias resueltas. Los CSV de objetos, componentes y referencias siguen siendo la fuente exacta por fileID.

### Dependencia de reconexión dentro de Canvas

La instancia funcional de `ReConnect` está en `Canvas/ReConnect`, activa desde el arranque; su `Awake` inicializa `ReConnect.Instance` para los flujos de red. `Canvas/HostPassword` es otra instancia `ReConnect` pero está inactiva y contiene un formulario legado con `InputField` y botón `Confirm`; este último apunta a `UIManager.ConfirmPassword`, método inexistente. No confundir ni mover la instancia activa con el formulario inactivo. `Canvas/HostPassword` solo se podrá retirar después de demostrar en Play Mode que ningún flujo de host/join lo activa.

### Bootstrap y singletons en jerarquías inactivas

`UIManager.BattleUI` apunta a `Canvas/Battle` (fileID 1153), inicialmente inactivo; `InitializeBattleUIOnSceneStart()` lo activa dos frames y lo desactiva para ejecutar Awake/OnEnable y Start de sus hijos, inicializando sus singletons. Preservar este contrato hasta reemplazarlo por un bootstrap explícito. `StatsManager` (StatisticsPage) y `FadeEffPanel` (Canvas/FadeEffPanel) quedan fuera de ese warmup: revisar su inicialización y los callers sin null guard antes de moverlos. En particular, `GoOtherMap.GoOtherYard2()` usa `StatsManager.Instance` sin guard, mientras `GoOtherYard()` usa `GameManager.Instance.StatsManager`; `FadeEffPanel` solo se invoca en el camino condicional de map fade (desactivado por defecto).

## Addendum: ownership por instancia y correlación de referencias (13-12-2026)

La pasada siguiente añadió `SCENE_INSTANCE_OWNERSHIP_AUDIT.md` y los informes `AuditReports/31-scene-component-path-index.csv` a `48-missing-swf-reference-audit.csv`. El grafo exacto de Unity registra 12.960 referencias mediante `GlobalObjectId` sobre 1.633 GameObjects y 4.969 componentes de las dos escenas; 9.157 edges apuntan a objetos de escena y 2.587 son dependencias funcionales. Se identificaron dos referencias SWF ausentes: `New/Zombie_boss.fla._Stage_._clip` y `Zombie_digger/Digger_rising_dirt._clip`. Se catalogaron 61 candidatos singleton y 474 scripts con destinos candidatos. También quedó identificado el acoplamiento del `GameManager` persistente con seis campos de UI de `level0`, el riesgo de `DontDestroyOnLoad` aplicado al hijo `Boot/Canvas/loader`, las dependencias cruzadas de los nueve componentes agrupados en `Managers` y la mezcla de cámara/HUD/clima bajo `Main Camera`. El mapa de destinos es provisional; no autoriza a mover `Canvas`, `Managers` ni otra raíz como bloque.
