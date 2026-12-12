# Blueprint de reconstrucción de escenas y arquitectura modular

## Objetivo del trabajo

Este documento define el destino arquitectónico de la reconstrucción, pero **no mueve ni modifica todavía escenas, prefabs o scripts de gameplay**. La implementación se habilita cuando los mapas de métodos, dependencias, referencias serializadas, escenas, prefabs, Animator y eventos estén generados y revisados.

El objetivo es poder modificar una pantalla, sistema o modo de juego sin tener que editar un GameManager monolítico ni una escena que contenga simultáneamente menú, gameplay, UI, multiplayer y herramientas.

## Línea base observada en la rama auditada

- Unity 2022.3.62f3.
- Build Settings: `Assets/Scenes/Boot.unity` y `Assets/Scenes/level0.unity`, ambas habilitadas.
- `Boot.unity`: 3 raíces: EventSystem, Canvas (loader) y Main Camera; 12 GameObjects en el índice de escena.
- `level0.unity`: 29 raíces y 1.621 GameObjects en el índice estático. La escena concentra menú, gameplay, UI, red, contenido y servicios.
- En `level0`, la raíz `Managers` contiene PlayerManager, PlantManager, ZombieManager, LVManager, LV, SkyManager, NormalSprite, LvItemManager y LV2.
- Otras raíces relevantes: GameManager/ChooseSave, Canvas/UIManager/MultiplayerUI, ServerOnlineManager/UnityServicesInitializer, ServerOnlineHost/OnlineNetworkServer, ServerOnlineClient/OnlineNetworkClient, AudioManager, MapManager, StartScenes/StartSceneManager, GobalLight, SwfManager, CustomScence, AcvmentScence, AlmanacScence, StoreScence, MultiplayerScene y AwardScene.
- `BootLoader` marca su GameObject como DontDestroyOnLoad, carga `level0` y espera a que `GameManager.Instance` exista y `IsStartupReady` sea true. El contrato de progreso 0–100 y la espera de inicialización forman parte del comportamiento que hay que preservar.
- `GameManager` está actualmente en `level0`, persiste con DontDestroyOnLoad y combina bootstrap, perfiles, saves, settings, estadísticas y contenido personalizado. No se puede mover antes de resolver su ciclo de vida con BootLoader y todos sus consumidores.

Los conteos del parser estático y del Editor tienen diferencias por su forma de recorrer YAML/objetos; usar los informes originales como evidencia, no combinar cifras de recorridos distintos como si fueran idénticas.

## Arquitectura de destino propuesta

### Capas de código

| Capa | Responsabilidad | No debe contener |
|---|---|---|
| Core | composición de servicios, ciclo de vida de aplicación, configuración y eventos globales | reglas de combate o referencias a objetos visuales de escena |
| Domain | reglas puras de plantas, zombis, mapas, oleadas, cartas, economía y estados | MonoBehaviour de UI, acceso directo a Canvas o transporte |
| Application | casos de uso: iniciar nivel, confirmar planta, avanzar oleada, reiniciar, guardar, entrar/salir online | implementación visual o detalles de serialización |
| Infrastructure | Unity lifecycle adapters, persistencia JSON, pooling, NGO/Relay, audio, carga de contenido | decisiones de presentación |
| Presentation | vistas, presenters, input, animación visual, HUD y navegación | autoridad de red, reglas de juego y escritura directa de saves |
| Content | catálogos y datos inmutables de plantas, zombis, mapas, niveles y configuración | estado mutable de una partida activa |

Las reglas de dominio se extraen de las clases grandes sin cambiar sus APIs públicas/protegidas de golpe. Las fachadas temporales conservan compatibilidad con escenas, prefabs, AnimationEvents, UnityEvents y scripts heredados.

### Escenas nuevas propuestas

La división final se confirmará con el mapa de referencias y el inventario de objetos. El objetivo inicial es:

1. **Boot** — pantalla de carga y arranque. Conserva progreso, manejo de error y carga asíncrona. No aloja reglas de juego.
2. **CoreServices** — composición persistente de perfil, settings, audio, save, estadísticas, contenido y sesión. Una sola instancia de cada servicio; no se duplica al recargar escenas.
3. **Frontend** — menú principal, selección de usuario, selección de modo/mapa/nivel y navegación principal.
4. **GameplayWorld** — Managers de partida, mapa activo, grids, plantas, zombis, proyectiles, clima, caminos, obstáculos y cámara de gameplay.
5. **GameplayHUD** — SeedBank, selección/confirmación de cartas, recursos, controles de oleadas, estado de partida, paneles de pausa/fin y HUD. Se carga junto al mundo y se enlaza por interfaces/eventos, no por búsquedas globales.
6. **MultiplayerSession** — configuración de NGO/UnityTransport/Relay, host/cliente, autenticación, protocolo, autoridad, reconexión y chat. No se separa la autoridad del estado de gameplay; se separa el transporte y los adaptadores.
7. **CustomContent** — editor de mapas/niveles y paneles de contenido personalizado, separado del runtime de batalla.
8. **MetaScreens** — tienda, almanaque, logros, recompensas y pantallas auxiliares; pueden ser subescenas aditivas del Frontend cuando la referencia lo permita.

No se propone convertir cada panel en una escena independiente. Las escenas deben representar límites de ciclo de vida y módulos funcionales, no fragmentar por cada botón o ventana.

## Composición y contratos entre escenas

- `CoreServices` se crea una sola vez y sobrevive a cambios de escena; no se debe mantener una segunda copia de GameManager/AudioManager.
- `Frontend` solicita casos de uso a Application; no modifica directamente estructuras internas de UserSave.
- `GameplayWorld` posee el estado de la partida. Al cerrarse, todos los objetos pooled, coroutines, callbacks y registros espaciales deben limpiarse.
- `GameplayHUD` se conecta a un contrato de sesión/HUD y no accede a cada manager concreto.
- `MultiplayerSession` transporta mensajes y valida identidad; el servidor sigue siendo autoridad para spawn, cartas, recursos, cooldowns, herramientas, ítems y estado de jugadores.
- `CustomContent` guarda mediante el repositorio de contenido; no modifica el mundo activo salvo que el usuario elija cargar el mapa/nivel.
- Los datos de catálogo pueden ser ScriptableObjects inmutables. El estado de una partida, perfil o sesión nunca se guarda como ScriptableObject mutable compartido.

## Contratos que deben quedar congelados antes de mover componentes

1. Nombres, namespaces, tipos, campos JSON y comportamiento de `UserSave`, `SettingSave` y `LvSeries`; cualquier cambio exige migración versionada y fixtures de saves reales.
2. Valores numéricos y nombres de enums serializados o enviados por red.
3. Tipos y orden de mensajes online, DTOs, named message, RPCs y compatibilidad host/cliente.
4. APIs heredadas de PlantBase/ZombieBase, overrides y secuencia Init/Awake/OnEnable/InitForPlace/Dead/WaitDead.
5. IDs de niveles, métodos LV####, series, nombres de assets, GUID de .meta y fileIDs de referencias.
6. AnimationEvents, Animator parameters/states, UnityEvents, SendMessage/Invoke, reflexión y strings de dispatch.
7. Contrato BootLoader → GameManager: progreso, IsStartupReady, timeout, error y destrucción del loader.
8. Pooling: identidad de prefab, reset de estado por vida, devolución única y limpieza de callbacks/coroutines.
9. Input legacy/Input System: una sola ejecución por interacción, conservando mouse, touch, UI y colliders.
10. Rendering: cámara, sorting, luces, URP, materiales, shaders, transparencia, stencil y orden de efectos.

## Orden de trabajo necesario para llegar al nuevo proyecto de escenas

| Lote | Resultado obligatorio | Condición para avanzar |
|---|---|---|
| A | índice completo de scripts y métodos con dependencias por tipo, llamadas, singleton, component lookup, dispatch, coroutine, Animator, red y persistencia | todos los .cs inventariados y referencias revisables |
| B | mapa objeto→componente→script para cada escena y prefab; raíz, padre, jerarquía, GUID y fileID | 250/250 prefabs y 2/2 escenas recorridos por Unity |
| C | mapa de eventos: AnimationEvent→candidatos/receptor, UnityEvent→objeto/componente/método, Animator→state/motion/transition/parameter | cada evento clasificado; no borrar por falta de referencia C# |
| D | mapa de contenido y render: mapas, sprites, audio, clips, materiales, shaders, perfiles URP y referencias GUID | dependencias resueltas o marcadas con evidencia |
| E | contratos y flujos end-to-end: arranque, perfil, frontend, modo, carga de nivel, placement, spawn, oleadas, muerte, fin, save, multiplayer, reconexión y custom content | cada flujo tiene entrada, responsables, salidas, persistencia y efectos |
| F | diseño final de escenas, composición, interfaces y asmdefs | cada objeto actual tiene destino y dueño de ciclo de vida |
| G | implementación por lotes con fachadas compatibles y pruebas de equivalencia | importación, EditMode/PlayMode y regresión por lote |

## Regla de trazabilidad por script

Cada script debe tener una ficha con:
- ruta, namespace, tipos declarados y rol real;
- cada método: propósito, quién lo invoca, qué invoca, mutaciones, eventos y side effects;
- referencias a singleton, GetComponent/Find, prefab, escena, ScriptableObject, recursos y GUID;
- campos serializados y todos los objetos que los asignan;
- AnimationEvents/UnityEvents/Animator/SendMessage/Invoke que lo llaman;
- consumidores de red, persistencia, pooling, grid y estado global;
- escena/prefabs donde está adjunto y objetos instanciados que lo usan;
- estado de evidencia: confirmado en código, referencia estática, confirmado por Unity, o pendiente de Play Mode;
- destino nuevo propuesto y adaptador/compatibilidad que se mantiene.

Una dependencia no se considera inexistente porque no aparezca como llamada directa: Unity puede invocarla por serialización, herencia, reflexión, eventos, recursos, strings o creación dinámica.

## Hallazgos de integridad que bloquean el movimiento

La última ejecución Unity del Editor identificó 200 componentes Missing Script en prefabs inspeccionados, cuatro referencias de objeto perdidas, tres prefabs que no pudieron abrirse y un UnityEvent que no resuelve `UIManager.ConfirmPassword`. Hay 195 Missing Script agrupados en prefabs DebugUI y cinco en Star, Zombie_jackson, RhombusPortal y SquarePortal. También falta clasificar la referencia SWF del jefe. No se debe mover ni eliminar ninguno de estos componentes hasta recuperar GUID, clase, asignación y uso.

## Estado

- Esta es una propuesta de destino, no una escena nueva ya creada.
- El auditor CI ya genera los informes estáticos 01–28, y el runner Unity Editor produjo los informes estructurales de jerarquía y referencias para 2/2 escenas y 247/250 prefabs. El inventario por método/dependencias es estático; los tres prefabs multi-root aún requieren una ruta de inspección segura y no se deben declarar cubiertos.
- No se modificaron escenas, prefabs, gameplay ni protocolos.
- No se ejecutó compilación del juego.
- PR #4 permanece Draft y `main` no se toca.


### Actualización de preparación de integridad (12-12-2026)

Los 195 Missing Script DebugUI ya tienen un mapa de GUID/clase exacto y validado estáticamente (195/195, cero sin mapear; run 49038159560). Los cinco componentes gameplay también tienen GUID Light2D histórico identificado. Esto prepara una reparación acotada, pero no equivale a haber modificado o validado los prefabs en Unity. La inspección YAML de EFObj, Heronsbill y Zombie_digger muestra un Transform raíz cada uno. La causa del segundo root del Editor está identificada en `FTRuntime.SwfClip/SwfClipController` (`ExecuteInEditMode` → `OnEnable` → `SwfManager.GetInstance(true)` → `new GameObject("SwfManager")`). `ProjectAuditRunner` incorpora un singleton temporal inactivo en una escena auxiliar para evitar esa raíz adicional sin tocar assets/runtime; el run 49029333543, attempt 2, falló antes del recorrido porque Batch Mode no permite crear una escena aditiva sobre una escena untitled/unsaved; el runner ya usa `NewSceneMode.Single` en ese caso. Attempt 3 debe confirmar 250/250 antes de cerrar el hallazgo. El inventario de escenas ya está generado para las 2/2 escenas; no queda pendiente su extracción, sino su clasificación arquitectónica y la validación de referencias cruzadas.


El informe `28-script-migration-catalog.csv` reúne los 472 scripts en una fila por ruta y cruza su dirección de refactor con cada escena/prefab donde está adjunto. Se validó 472/472 contra las matrices 16 y 21; se debe usar como índice de trabajo para asignar owner y destino a cada script antes de dividir escenas.
