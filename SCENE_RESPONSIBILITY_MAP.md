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

## Extracción automatizada pendiente

El mapa de raíces de arriba es una clasificación preliminar por nombres y contenido visible, no un inventario componente por componente. Para completar el árbol real sin alterar escenas se agregó `ProjectAuditRunner`: abre las escenas en modo aditivo, recorre cada Transform, registra GameObjects, estado activo, componentes y referencias serializadas, y cierra las escenas que abrió. Su salida esperada es `AuditReports/05-scene-hierarchy.csv` y `07-missing-references.csv`.

El artefacto de Unity Editor ya existe y fue revisado: `05-scene-hierarchy.csv` y `07-missing-references.csv` registran los objetos y referencias de las 2 escenas. El inventario YAML confirma 1.633 GameObjects (1.621 en level0 y 12 en Boot). Esto cierra el inventario de jerarquía, pero no asigna automáticamente cada instancia a una responsabilidad arquitectónica: esa clasificación y la revisión de referencias cruzadas siguen siendo parte del diseño de migración.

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
1. Reconstruir el árbol Transform completo de las 1.621 instancias de GameObject y componentes.
2. Identificar qué objetos se activan/desactivan para alternar menús y gameplay.
3. Mapear DontDestroyOnLoad, singletons, listeners y referencias entre paneles.
4. Convertir pantallas en prefabs autocontenidos con contratos claros.
5. Extraer Frontend sin cambiar rutas ni comportamiento.
6. Extraer Gameplay y validar aventura, minijuegos, puzzle, PvP, online, mapas custom y reinicios.
7. Actualizar Build Settings solo después de validar referencias.

No se ha dividido ni modificado ninguna escena en este commit. Este documento describe el destino arquitectónico, no una implementación ya realizada.


## Recuento estático de jerarquías (2026-12-12)

La extracción YAML de escenas confirma:
- Boot.unity: 12 GameObjects y 3 raíces: EventSystem, Canvas y Main Camera.
- level0.unity: 1.621 GameObjects y 29 raíces: MoregameScene, Main Camera, Lightning, Managers, CustomScence, AcvmentScence, AlmanacScence, Canvas, BlockSprite, MultiplayerScene, StoreScence, CobCannonTarget, TallNut_1, Global Volume, New, Hammer, AudioManager, StartScenes, MapManager, SwfManager, AwardScene, Mailbox_table, GobalLight, debug, ServerOnlineClient, ServerOnlineHost, GameManager, GameObject y ServerOnlineManager.
- Total: 1.633 GameObjects y 32 raíces.

Este recuento confirma el inventario, pero los objetos raíz no son automáticamente límites arquitectónicos correctos. Varios son managers o subescenas visuales que pueden depender de referencias cruzadas, singletons, UIEvents y carga aditiva. Antes de dividir escenas hay que revisar las relaciones de componentes y referencias serializadas del CSV de auditoría.
