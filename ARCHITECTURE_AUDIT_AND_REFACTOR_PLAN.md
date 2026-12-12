# Auditoría arquitectónica y plan de refactorización

## Estado
- Rama: refactor/architecture-audit.
- Base: repair/sun-coin-shader-animation-audit.
- main intacta. Sin compilación ni ejecución Unity.
- Esta entrega documenta hechos y estrategia; no declara código muerto ni borra scripts.

## Inventario confirmado
- 471 archivos C# (470 runtime y 1 bajo Editor, según el árbol actual).
- 416 clips .anim; 155 controladores Animator; 250 prefabs.
- 58 shaders; 15 materiales bajo Assets/Material.
- 2 escenas en Build Settings: Assets/Scenes/Boot.unity y Assets/Scenes/level0.unity.
- Paquetes: Input System 1.14.2, Netcode for GameObjects 1.12.2, URP 14.0.12, Lobby 1.3.0, Relay 1.2.0, TMP 3.0.9, uGUI 1.0.0 y Unity Test Framework 1.1.33.

## Hallazgos concretos de código

| Archivo | Líneas | Responsabilidades observadas |
|---|---:|---|
| 00_Core/GameManager.cs | 2.218 | Arranque, perfiles, guardado, ajustes, estadísticas, niveles y contenido personalizado. |
| 00_Core/ZombieManager.cs | 2.392 | Creación/selección de zombis, pooling, sincronización, oleadas y consultas espaciales. |
| 00_Core/PlantManager.cs | 518 | Registro/ciclo de plantas, tipos, reinicio, pooling y selección de prefabs. |
| 01_Gameplay/Plants/PlantBase.cs | 2.135 | Estado, colocación, animación, daño, estados alterados, red, efectos y eventos. |
| 01_Gameplay/Zombies/ZombieBase.cs | 3.019 | Movimiento, combate, animación, agua, daño, estados, red, muerte y pooling. |
| 01_Gameplay/World/LVManager.cs | 3.177 | Máquina de estados de partida, inicio, oleadas, descansos, reinicios y fin de partida. |
| 01_Gameplay/World/MapManager.cs | — | Registro de mapas, obstáculos, charcos, caminos de hielo y portales. |
| 05_UI/SeedBank.cs | 2.538 | Selección, navegación, recursos, cartas, entrada y actualización visual. |

Los tamaños y cantidad de métodos son indicadores de riesgo, no prueba de código innecesario. La revisión estática confirma que PlantBase y ZombieBase concentran reglas de dominio, presentación, estados temporales, efectos, pooling y sincronización. GameManager mezcla persistencia, selección de perfiles, estadísticas, ajustes y contenido personalizado. ZombieManager mezcla fábrica de prefabs, spawn, red y consultas espaciales. La extracción debe respetar APIs heredadas y callbacks de las clases derivadas.

## Ciclo de vida y dependencias confirmadas

- GameManager valida duplicados en Awake, persiste con DontDestroyOnLoad y ejecuta InitializeStartup desde Start. BootLoader espera a GameManager.Instance y luego a IsStartupReady; este contrato de progreso/ready no se puede romper al extraer Bootstrap o Persistence.
- AudioManager también protege su singleton y persiste con DontDestroyOnLoad. Su configuración depende de GameManager.AudioConf.
- PlantManager, ZombieManager, LVManager, MapManager y SeedBank asignan Instance directamente en Awake sin la misma protección contra duplicados. No se debe unificar a ciegas: primero hay que comprobar si existen instancias por modo, escenas aditivas o reinicios.
- PlantManager y ZombieManager viven como componentes del GameObject raíz Managers en level0. LVManager también está en ese objeto. MapManager y AudioManager son raíces separadas. GameManager es otra raíz separada.
- BootLoader está en el Canvas de Boot, marca DontDestroyOnLoad y se destruye al completar la carga/espera de GameManager.
- SeedBank busca el hijo "SunNumText" por nombre mediante Transform.Find; esa relación de jerarquía es un contrato implícito y debe convertirse en referencia serializada o componente de vista sin romper prefabs.
- LVManager mantiene referencias serializadas a BattlePlayerList y FlagMeter y coordina eventos de ZombieManager. UI y simulación están acopladas.
- PlantBase y ZombieBase contienen métodos públicos/protegidos que pueden ser invocados desde clases derivadas, AnimationEvents, UnityEvents, mensajes de red y prefabs. No considerar un método muerto solo porque no tenga referencias C# directas.

### Composición real de level0
El YAML de la escena contiene 1.621 GameObjects y 29 raíces. El GameObject Managers contiene PlantManager, ZombieManager y LVManager, además de otros componentes aún por identificar. Canvas contiene 30 hijos raíz y combina pantallas frontend, paneles multiplayer y elementos de HUD. Main Camera contiene 11 hijos y varios efectos. MultiplayerScene y StoreScence son grupos de UI separados, pero continúan dentro de la misma escena física. GameManager, AudioManager, MapManager y los objetos de red son raíces separadas.

El detalle de raíces y la clasificación preliminar están en SCENE_RESPONSIBILITY_MAP.md. Los destinos allí son propuestas; no son una migración ya aplicada.

## Arquitectura destino

- Bootstrap: composición, validación de dependencias, carga y transición.
- Core/Domain: reglas puras de economía, daño, estados, oleadas y selección.
- Gameplay/Plants: ciclo de vida, colocación, salud/daño, estados y habilidades.
- Gameplay/Zombies: locomoción, combate, salud, estados y equipamiento.
- Gameplay/World: grid, mapas, clima, obstáculos, oleadas y spawn.
- Combat: proyectiles, impactos, efectos y pooling.
- Presentation: animación, sprites, sorting, cámara, audio y feedback.
- UI: vistas, presenters y navegación; sin reglas de combate ni persistencia.
- Networking: transporte, autoridad, mensajes y adaptadores; sin controlar widgets.
- Persistence: perfiles, ajustes, estadísticas, mapas y niveles; migraciones.
- Content: catálogos tipados ScriptableObject y validadores.
- Editor: inspectores, drawers, asistentes de migración y validación.

Usar ScriptableObjects para datos editables de plantas, zombis, proyectiles, oleadas, mapas, economía, dificultad y modos. No usarlos como contenedores de estado mutable de una partida. Crear validadores para IDs duplicados, referencias nulas y configuraciones incompletas. Los componentes de escena deben quedar pequeños y con referencias explícitas.

## CI y límites de validación

- El workflow pvz-validation-builds.yml solo tiene trigger push en repair/full-project-audit (con paths Assets, Packages, ProjectSettings y el propio workflow) y workflow_dispatch; no tiene trigger pull_request.
- Por eso, los commits de refactor/architecture-audit no disparan automáticamente esa compilación por push. No hay runs asociados al head actual del PR #4.
- Las ejecuciones recientes de ese workflow en repair/full-project-audit pertenecen al PR #1, no al PR #4. No deben presentarse como validación de esta rama.
- El workflow compila Windows x64 y Android en matriz; no se ejecutó durante esta auditoría. La preferencia de esta etapa es no compilar hasta cerrar el análisis y tener autorización.

## Plan por fases

1. Mapa de dependencias: singletons, llamadas cruzadas, eventos, AnimationEvents, reflection, strings, nombres de hijos, GUID/fileID, serialización y mensajes de red.
2. Línea base de comportamiento: partida local, PvP, online, pausa, reinicio, cambio de mapa, guardado/carga, victoria/derrota.
3. Datos configurables: extraer catálogos sin cambiar valores, IDs ni comportamiento.
4. Servicios de bajo riesgo: persistencia, audio, pooling y configuración con APIs compatibles.
5. UI: separar vistas y navegación de reglas de dominio.
6. Gameplay: extraer responsabilidades de PlantBase y ZombieBase, conservando clases derivadas y callbacks.
7. Managers: reducir GameManager, PlantManager, ZombieManager y LVManager a coordinación.
8. Escenas: separar Frontend y Gameplay cuando el grafo de dependencias esté probado.
9. Validación: EditMode/PlayMode, validación de assets, pruebas funcionales y comparación visual; builds solo con autorización.

Cada fase debe ser reversible, pequeña y con comportamiento preservado. No hacer una reescritura monolítica.

## Riesgos antes de mover o borrar
- Campos serializados de Unity pueden perder datos si se renombran/cambia tipo.
- AnimationEvents invocan métodos por nombre aunque no exista referencia C#.
- Prefabs/escenas dependen de GUID y fileID; preservar .meta y referencias.
- Animator, clips, shaders y Reanim/FlashTools tienen contratos propios.
- Mensajes de red y orden/campos pueden ser protocolo compartido.
- UserSave, SettingSave, LvSeries y otros modelos necesitan migración compatible.
- Pooling requiere reset completo de estado.
- Clases derivadas pueden depender de campos protegidos y orden de llamadas base.

## Pendiente para cerrar la auditoría
- Matriz de los 471 scripts: propósito, dependencias, estado mutable, ciclo de vida, riesgo y destino.
- Jerarquía exacta de GameObjects y componentes por escena.
- Campos serializados y referencias cruzadas.
- Llamadas y mensajes de red.
- AnimationEvents y métodos callback.
- Detección de código no referenciado incluyendo reflection, UnityEvents, strings y assets.
- Tests de regresión y criterios de aceptación por modo.

No se declara código muerto ni se elimina nada hasta completar estas comprobaciones.


## Auditoría comparativa con main

La comparación estática de la rama base `repair/sun-coin-shader-animation-audit` contra `main` muestra 1.033 commits adelante, 0 detrás y 197 archivos modificados. El head del PR #4 está 1.043 commits adelante de main (10 commits de PR sobre la base). Los riesgos observados en entrada, modo de máximo rendimiento, placement y shader están detallados en `STATIC_REGRESSION_RISK_MATRIX.md`; no se han corregido aún en código ni se consideran validados funcionalmente. La auditoría debe revisar esos cambios heredados antes de extraer componentes o fusionar.


## Nueva evidencia: contratos Unity serializados

La revisión de `level0.unity` encontró 167 llamadas UnityEvent con método nombrado (146 nombres únicos, 157 pares tipo/método) repartidas en 17 tipos de componentes. Se cotejaron con sus scripts: 166 coincidencias directas y una llamada sospechosa `UIManager.ConfirmPassword` en el botón `Confirm`, sin método declarado en `UIManager.cs`. No se cambia hasta verificar el objeto y su evento en Unity. Se inspeccionaron 12 clips representativos y todos tenían `m_Events` vacío; falta barrer los 416 clips y asociarlos a controllers. También se inspeccionaron 10 prefabs representativos sin UnityEvents persistentes en el YAML consultado. Detalle y límites en `STATIC_REGRESSION_RISK_MATRIX.md`.

Esta fase no tocó código ni assets. No se ejecutó compilación ni pruebas de Editor/Play Mode. La auditoría de callbacks sigue abierta.
