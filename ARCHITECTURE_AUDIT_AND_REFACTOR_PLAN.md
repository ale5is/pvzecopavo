# Auditoría arquitectónica y plan de refactorización

## Estado
- Rama: refactor/architecture-audit.
- Base: repair/sun-coin-shader-animation-audit.
- main intacta. Sin compilación ni ejecución Unity.
- Esta primera entrega documenta hechos y estrategia; no declara código muerto ni borra scripts.

## Inventario confirmado
- 471 archivos C# (runtime, editor, framework y metadatos).
- 416 clips .anim; 155 controladores Animator; 250 prefabs.
- 58 shaders; 15 materiales bajo Assets/Material.
- 2 escenas en Build Settings: Assets/Scenes/Boot.unity y Assets/Scenes/level0.unity.
- Paquetes: Input System 1.14.2, Netcode for GameObjects 1.12.2, URP 14.0.12, Lobby 1.3.0, Relay 1.2.0, TMP 3.0.9, uGUI 1.0.0 y Unity Test Framework 1.1.33.

## Hallazgos concretos de código

| Archivo | Líneas | Métodos detectados | Responsabilidades observadas |
|---|---:|---:|---|
| 00_Core/GameManager.cs | 2.218 | 45 | Arranque, perfiles, guardado, ajustes, estadísticas, niveles y contenido personalizado. |
| 00_Core/ZombieManager.cs | 2.392 | 55 | Ciclo de vida, selección/creación, consultas, sincronización y oleadas de zombis. |
| 01_Gameplay/Plants/PlantBase.cs | 2.135 | 99 | Estado, colocación, animación, daño, estados alterados, red, efectos y eventos. |
| 01_Gameplay/Zombies/ZombieBase.cs | 3.019 | 119 | Movimiento, combate, animación, agua, daño, estados, red, muerte y pooling. |
| 01_Gameplay/World/LVManager.cs | extenso | — | Inicio de partida, oleadas, descansos, estados y comunicación con UI/red. |
| 05_UI/SeedBank.cs | extenso | — | Selección, navegación, recursos, cartas, entrada y actualización visual. |

Los tamaños y cantidad de métodos son indicadores de riesgo, no prueba de código innecesario. Los singletons y las referencias cruzadas entre gameplay, UI, guardado y red aumentan el acoplamiento. No deben eliminarse en bloque: primero se debe mapear quién los consume, orden de inicialización, persistencia y referencias serializadas.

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