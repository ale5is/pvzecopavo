# Mapa de escenas y composición recomendada

## Escenas actuales verificadas
Build Settings contiene dos escenas activadas:
1. Assets/Scenes/Boot.unity
2. Assets/Scenes/level0.unity

### Boot.unity
Contiene cámara, Canvas, EventSystem, loader, Slider de progreso y elementos visuales de carga. BootLoader carga level0 de forma asíncrona y espera a GameManager.Instance.IsStartupReady antes de cerrar la carga.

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

No mover objetos actuales hasta mapear DontDestroyOnLoad y quién crea GameManager.

### level0.unity
La escena contiene aproximadamente 3.165 objetos GameObject YAML y mezcla menú, tienda, selección de nivel, HUD, multiplayer, mundo, audio, iluminación, gestores y contenido visual. Entre los nombres observados: Managers, GameManager, MapManager, AudioManager, SwfManager, SeedBank, EventSystem, Canvas, Main Camera, StartPage, SelectMap, Store, Almanac, JoinGame, HostGame y PlayerList.

La lista de nombres no es una jerarquía exacta. Antes de separar objetos hay que reconstruir los padres Transform/fileID y sus componentes. La escena actual es un contenedor muy grande con múltiples pantallas y sistemas.

## Mapa lógico propuesto
Boot
└── Frontend
    ├── MainMenu
    ├── ProfileSelection
    ├── Almanac
    ├── Store
    ├── LevelSelection
    ├── CustomContent
    └── MultiplayerLobby
        └── Gameplay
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
| Frontend | menú, perfiles, opciones, tienda, almanaque, selección y lobby | grid, plantas, zombis y oleadas activas |
| Gameplay | tablero, mundo, plantas, zombis, proyectiles, oleadas y HUD de batalla | tienda, almanaque y menús |
| Results (opcional/aditiva) | victoria/derrota y resumen | autoridad de simulación y managers de gameplay |
| CustomContent (opcional/aditiva) | editor de mapas/niveles | estado de partida normal |

No crear una escena por panel. Los paneles simples deben ser prefabs/vistas. Reservar escenas aditivas para UI/sistemas que deban convivir sin reiniciar el mundo.

## Propiedad de servicios
Candidatos a persistir entre Frontend y Gameplay: configuración de usuario, repositorio de guardado, audio global y coordinador de transición. Cada uno debe tener un propietario único. No persistir automáticamente PlantManager, ZombieManager, LVManager, grid, HUD o estado de partida al cambiar de nivel; definirlo por flujo/modo.

## Orden de migración
1. Reconstruir GameObjects raíz, jerarquías Transform y componentes de level0.
2. Identificar qué objetos se activan/desactivan para alternar menús y gameplay.
3. Mapear DontDestroyOnLoad, singletons, listeners y referencias entre paneles.
4. Convertir pantallas en prefabs autocontenidos con contratos claros.
5. Extraer Frontend sin cambiar rutas ni comportamiento.
6. Extraer Gameplay y validar aventura, minijuegos, puzzle, PvP, online, mapas custom y reinicios.
7. Actualizar Build Settings solo después de validar referencias.

No se ha dividido ni modificado ninguna escena en este commit. Este documento describe el destino arquitectónico, no una implementación ya realizada.