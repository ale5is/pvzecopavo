# Evaluación de optimización y factorización de arquitectura

## Objetivo

Tras completar la auditoría estática y la trazabilidad dirigida disponible, evaluar qué partes conviene rediseñar para que el proyecto sea más fácil de mantener, ampliar y optimizar, sin cambiar las reglas del juego ni romper escenas, prefabs, AnimationEvents, guardados o multijugador.

Esta evaluación usa la rama \`refactor/architecture-audit\` y la inspección directa de los scripts. Es una propuesta de arquitectura; no declara mejoras de rendimiento medidas ni implementa todavía extracciones.

## Diagnóstico ejecutivo

La deuda principal no es que todos los scripts sean grandes, sino que algunos coordinadores acumulan demasiadas razones para cambiar y mezclan reglas, ciclo de vida Unity, persistencia, presentación, creación de objetos y red.

Tamaños observados en el código de la rama:

| Componente | Tamaño aprox. | Diagnóstico inicial |
|---|---:|---|
| GameManager | 65,7 KB | Fachada global que mezcla arranque, perfil, settings, estadísticas, selección y archivos personalizados. |
| LVManager | 87,5 KB | Orquestador de partida, preparación de UI, estado de nivel, oleadas y transiciones. |
| SeedBank | 71,4 KB | UI de cartas + selección + validación + colocación de plantas/zombis + cooldown + sincronización. |
| ZombieManager | 79,4 KB | Fábrica/spawn + registros + consultas espaciales + oleadas/efectos + integración de red. |
| ZombieBase | 72,0 KB | Ciclo de vida, movimiento, combate, estados, animación, pooling y sincronización en una jerarquía heredada. |
| PlantBase | 50,0 KB | Ciclo de vida y estado de plantas junto con combate, animación, terreno y efectos. |
| OnlineNetworkServer | 72,7 KB | Transporte/mensajes + validación + autoridad de juego + handlers de comandos. |
| OnlineNetworkClient | 47,3 KB | Conexión/Relay + protocolo + recepción/despacho + estado de cliente. |
| MapManager | 40,1 KB | Creación/registro de mapas y consultas/objetos del mundo. |
| AudioManager | 21,6 KB | Mezcla de buses y reproducción/efectos/ambiente; candidato de extracción de políticas, no necesariamente prioritario. |
| UIManager | 11,3 KB | Coordinación de vistas; revisar referencias, pero no es el primer cuello de botella por tamaño. |
| PlantManager | 14,4 KB | Registro y operaciones de ciclo de vida; mantener pequeño y cohesivo. |
| PoolManager | 3,7 KB | API pequeña; requiere reforzar contratos de reset y ownership, no dividir por dividir. |

Los tamaños son indicadores de complejidad potencial, no una métrica de rendimiento. No se debe optimizar por líneas de código solamente.

## Arquitectura destino recomendada

Separar por responsabilidad y dirección de dependencias, no crear una clase por método:

1. **Domain**: reglas puras y estados de juego (costes, validación de colocación, selección de objetivo, reglas de oleadas, estados/efectos). Sin referencias a UnityEngine cuando sea razonable.
2. **Application**: casos de uso que coordinan acciones (StartLevel, PlacePlant, SpawnZombie, AdvanceWave, SaveProfile, JoinSession). Reciben interfaces y no buscan singletons.
3. **Infrastructure**: archivos/JSON, cifrado, Unity Netcode/Relay, carga de contenido, pools y adaptadores de recursos.
4. **Presentation**: MonoBehaviours de UI, cámara, animación, audio y efectos. Presentan estado y envían intenciones; no deciden autoridad ni reglas.
5. **Composition/Bootstrap**: crea servicios, inyecta dependencias y controla el ciclo de vida de escenas.
6. **Content**: ScriptableObjects de definiciones/configuración de plantas, zombis, mapas, oleadas y modos; separar datos de comportamiento.

Regla: Domain no depende de Presentation, UI no llama directamente a managers globales, y clientes de red no modifican estado autoritativo. Evitar introducir un contenedor DI complejo si una composición explícita de Unity es suficiente.

## Factores a extraer y reemplazos propuestos

### A. GameManager → fachada temporal + servicios de perfil

- \`StartupCoordinator\`: orden de inicialización y progreso de arranque.
- \`ProfileService\`: perfil activo y selección de usuario.
- \`SaveRepository\`: lectura/escritura atómica, backup y recuperación.
- \`SettingsRepository\`: configuración y defaults.
- \`StatsRepository\` / \`AchievementService\`: estadísticas y logros.
- \`CustomContentRepository\`: mapas y niveles personalizados.
- \`LevelSeriesService\`: serie, desbloqueos y progreso de niveles.

**Compatibilidad:** mantener \`GameManager.Instance\` como fachada/adaptador mientras se migran los consumidores. Preservar nombres y tipos serializados, cifrado, rutas, fallback, orden de guardado y migración de versiones.

### B. LVManager → coordinador de sesión de juego

- \`LevelStartUseCase\`: precondiciones, bloqueo de doble inicio y preparación.
- \`LevelSessionState\`: estado y fase de la partida.
- \`WaveDirector\`: orden, tiempos, pesos y transiciones de oleadas.
- \`SpawnCoordinator\`: solicitudes de spawn, sin implementar autoridad duplicada.
- \`BattleHudPresenter\`: eventos visuales de inicio/oleada/fin.
- \`LevelEndCoordinator\`: victoria/derrota, limpieza y transición.

**Compatibilidad:** LVManager permanece como fachada temporal y conserva UnityEvents, AnimationEvents y llamadas públicas usadas por assets. Las reglas de servidor siguen en servidor.

### C. SeedBank → presentación + selección de cartas

- \`SeedBankPresenter\`: slots, animaciones, drag/drop, cooldown visual y feedback.
- \`CardSelectionService\`: selección, reemplazo, orden y persistencia de cartas.
- \`CardCooldownPresenter/Service\`: estado y presentación de cooldown, manteniendo la autoridad en el servidor.
- \`PlantPlacementValidator\` y \`PlantPlacementUseCase\`: destinos candidatos fuera de SeedBank, solo después de identificar el punto real que confirma y crea la entidad.
- \`ZombiePlacementUseCase\`: destino candidato separado; rastrear primero sus emisores y validadores reales.

**Corrección de alcance:** SeedBank es principalmente presentación/selección/gestión de cartas y coordinación de solicitudes. La validación y ejecución final de placement también viven en otros componentes; no atribuir toda la colocación a SeedBank. El mapa de callers y autoridad debe localizar el método que confirma creación/cobro/replicación antes de extraerlo. No separar Imitater ni reemplazos de planta hasta conservar identidad, coste, grid, OnlineId y orden de replicación. El cobro debe seguir siendo transaccional: no cobrar si falla la creación.

### D. ZombieManager / ZombieBase → registro, factory y controladores

- \`ZombieFactory\`: resolver prefab/tipo y crear o recuperar instancia.
- \`ZombieRegistry\`: alta/baja y consultas por línea/estado.
- \`ZombieTargetingService\`: selección de objetivos y consultas espaciales.
- \`ZombieSpawnDirector\`: pesos, grupos y solicitudes de oleada.
- \`ZombieMovementController\`, \`ZombieCombatController\`, \`ZombieStatusController\`.
- \`ZombieAnimationPresenter\`: Animator/SWF/AnimationEvents.
- \`ZombieNetworkAdapter\`: replicación y autoridad.
- \`PooledZombieLifecycle\`: reset explícito por variante.

**Compatibilidad:** mantener \`ZombieBase\` como componente Unity y fachada de compatibilidad al inicio. No mover comportamiento común fuera de la jerarquía hasta catalogar overrides y campos que cada subclase espera. No usar reflexión genérica para resetear campos.

### E. PlantBase / PlantManager → estado, comportamiento y registro

- \`PlantRegistry\`: indexación y ciclo de vida de instancias.
- \`PlantPlacementService\`: validación y registro en Grid/Map.
- \`PlantCombatController\`: ataque/objetivo/proyectiles.
- \`PlantStatusController\`: sueño, efectos, velocidad y daño.
- \`PlantAnimationPresenter\`: Animator, sprites y eventos.
- \`PlantDefinition\` ScriptableObject: costes, prefab, etiquetas y parámetros configurables.

**Compatibilidad:** PlantBase conserva los métodos y campos serializados públicos/protegidos que consumen subclases, prefabs o AnimationEvents hasta que el mapa de referencias demuestre que se pueden migrar.

### F. Red → protocolo separado de autoridad

- \`NetworkConnectionService\`: Netcode, Relay y estado de conexión.
- \`MessageCodec\` + DTO versionados: serialización y límites de paquetes.
- \`ServerCommandRouter\`: dispatch por tipo de mensaje.
- \`ServerCommandValidator\`: identidad, fase, tamaño, permisos y rate limit.
- \`PlantCommandHandler\`, \`ZombieCommandHandler\`, \`ResourceCommandHandler\`, etc.
- \`ClientReplicationAdapter\`: aplica eventos autorizados del servidor.
- \`ChatService\`: chat separado de comandos de juego.

**Compatibilidad:** conservar IDs/tipos de mensaje y formato actual mientras host/cliente antiguos deban interoperar. No permitir que un handler de cliente ejecute lógica autoritativa. Añadir pruebas de host local, cliente remoto, desconexión, reconexión, paquetes inválidos y spam.

### G. MapManager / PoolManager / AudioManager

- MapManager: separar \`MapFactory\`, \`MapRegistry\`, \`GridQueryService\` y \`MapEnvironmentRegistry\`; conservar orden de inicialización de MapBase y registros de obstáculos/portales/agua/hielo.
- PoolManager: conservar una API simple; añadir contratos por prefab, reset al devolver/obtener, prevención de doble push y diagnóstico de objetos pendientes. No hacer pools por tipo si no hay perfil que lo justifique.
- AudioManager: separar configuración/buses de la API de reproducción solo si las llamadas actuales lo permiten; mantener un facade estable para BGM, ambiente y efectos.

## Escenas y composición

Estructura lógica sugerida (no significa que todas deban ser escenas físicas):

- \`Boot\`: solo bootstrap, carga y pantalla de progreso.
- \`CoreServices\`: perfil, settings, audio y servicios persistentes.
- \`Frontend\`: menú, selección de perfil/mapa y navegación.
- \`GameplayWorld\`: mapa, entidades, managers de dominio y cámara de mundo.
- \`GameplayHUD\`: HUD de batalla, cartas, recursos, indicadores y overlays.
- \`MultiplayerSession\`: conexión, host/cliente y UI de sesión; el servicio puede vivir sin una escena física.
- \`MetaScreens\`: tienda, almanaque, logros y resultados.
- \`CustomContent\`: editor/selector de mapas y niveles personalizados.

Primero establecer composición y ownership. Solo convertir en escenas aditivas las partes que realmente necesitan carga/descarga independiente. Evitar escenas separadas para cada panel pequeño.

## Mejoras de rendimiento: hipótesis que requieren medición

Candidatos a medir, no optimizaciones ya demostradas:

- Búsquedas repetidas \`Find/GetComponent/Instance\` en Update, loops de zombis/plantas y consultas por línea; cachear solo cuando el ciclo de vida garantice validez.
- Consultas repetidas de zombis por línea/distancia; evaluar índices por línea/celda y actualizaciones incrementales frente a escaneos completos.
- Coroutines/Invoke y asignaciones temporales por frame; usar Unity Profiler/GC Alloc antes de reemplazar.
- Instanciación/destrucción y presión del pool; medir picos de oleada, tamaño retenido y coste de reset.
- Serialización y tamaño/frecuencia de mensajes; medir payload, frecuencia y CPU en host/cliente.
- UI Layout/rebuilds, animaciones y efectos; medir CPU/GPU en dispositivos objetivo.

No introducir Jobs/Burst/ECS ni pooling masivo por moda: primero capturar baseline de CPU, GPU, memoria, GC Alloc y tiempos de frame en escenas y oleadas reproducibles.

## Orden de refactor recomendado

1. **Capa de caracterización**: pruebas/fixtures de guardado, colocación, oleadas, estados de entidad, pooling y protocolo.
2. **Bootstrap + Composition Root**: eliminar inicializaciones por orden implícito sin romper escenas.
3. **Persistencia**: extraer repositorios de GameManager y validar saves viejos/nuevos.
4. **Red**: aislar protocolo/handlers con autoridad intacta.
5. **Colocación**: extraer validación/transacciones de SeedBank.
6. **Mundo**: MapRegistry, PlantRegistry, ZombieRegistry y factories.
7. **Ciclo de vida de entidades**: controladores por responsabilidad, empezando por una variante representativa.
8. **LVManager**: extraer WaveDirector y coordinadores con equivalencia de estado.
9. **Presentación y escenas**: separar HUD/Frontend solo después de estabilizar servicios y referencias.
10. **Optimización medida**: aplicar cambios de rendimiento únicamente a hotspots demostrados.

## Gates de aceptación por lote

- Compila en Unity 2022.3.62f3 sin errores ni warnings nuevos no justificados.
- No aparecen Missing Script ni referencias serializadas rotas.
- GUID/fileID y bindings de prefabs/escenas se conservan o migran con prueba.
- Saves anteriores cargan sin pérdida; backup y rollback funcionan.
- Colocación conserva costes, cooldown, Imitater, modos especiales y OnlineId.
- Oleadas producen el mismo orden y autoridad host/servidor.
- AnimationEvents, Animator, SWF y audio continúan conectados.
- Host/cliente pasan pruebas de conexión, mensajes inválidos y reconexión.
- No hay regresión medible de CPU/GPU/memoria/GC; cualquier optimización declara escenario y medición.

## Decisión

La arquitectura sí se puede mejorar de forma sustancial. La mayor rentabilidad inicial está en GameManager, SeedBank, LVManager, ZombieManager y la frontera de red. No conviene reescribir todo de una vez: se recomienda fachada de compatibilidad + extracción por casos de uso + pruebas de equivalencia. Esto permite reorganizar escenas después sin acoplar la migración de datos, gameplay y presentación en un único cambio de alto riesgo.

**Estado:** evaluación/documentación solamente. No se modificaron scripts de gameplay, escenas, prefabs, protocolos ni guardados; no se ejecutó una build de juego.


## Addendum de precisión de alcance (12-12-2026)

La auditoría dirigida de métodos corrigió la atribución de responsabilidades de SeedBank: no es dueño único de toda la validación/ejecución de placement. La nueva arquitectura debe separar selección/presentación de cartas y rastrear por separado el componente que confirma la creación real, cobro, registro en grid y replicación. El destino PlantPlacementUseCase es una extracción propuesta, no una clase que pueda trasladarse mecánicamente desde SeedBank.

La evaluación de rendimiento sigue siendo hipotética. El informe estático localizó 87 candidatos de operaciones potencialmente costosas en callbacks de frame; ninguno se declara cuello de botella sin Unity Profiler y escenarios reproducibles. Primero capturar CPU/GPU, memoria, GC Alloc y frame time en oleadas representativas; luego optimizar solo los hotspots medidos.


## Auditoría estática de candidatos de coste por frame (12-12-2026)

El informe `25-frame-callback-cost-candidates.csv` contiene 87 ubicaciones heurísticas en callbacks `Update`/`FixedUpdate`/`LateUpdate`:

| Categoría detectada | Candidatos |
|---|---:|
| Construcción/asignación que el scanner marca como posible allocation | 49 |
| Búsqueda de componentes | 13 |
| Consulta espacial | 10 |
| Instantiate/Destroy | 10 |
| Programación de coroutines | 5 |

Scripts con más ubicaciones: `BulletPult.cs` (19), `SlotMachine.cs` (10), `BulletBase.cs` (7), `Basketball.cs` (7), `LawnMower.cs` (5), `Glove.cs` (4) y `ConveyorBelt.cs` (4).

**No son 49 allocations GC confirmadas ni 87 problemas de rendimiento.** El detector también marca construcciones de structs como `new Vector3`, que no equivalen a heap allocation administrada, y no mide frecuencia, cantidad de entidades ni tiempo CPU. El primer pase de profiling debe cubrir disparos de catapulta/efectos, movimiento de proyectiles, oleadas con muchos zombis, cinta de cartas y slot machine; registrar GC Alloc/frame, CPU ms, instancias/destrucciones y coste de consultas. Solo después decidir caching, object pooling, buffers o índices espaciales.


## High-confidence cleanup and stability candidates from the directed method audit

1. **Dead field:** `MapManager.pointList` is private, declared once and never read/written elsewhere in the class. Remove only after a repository-wide name/reflection check.
2. **Debug CPU burn:** `ChatInput.TestCommand` starts a `Thread` with a tight `while(get)` loop over a shared non-volatile bool. It can consume a core and may not observe cancellation. Remove from release or replace with a cancellable diagnostic worker; do not migrate it into gameplay services.
3. **Lazy view singleton:** seven gameplay calls use `StatsManager.Instance` without guards while the only component is on an inactive Statistics page, and nine guarded increment paths silently drop counts while it is null. This is both a crash and data-loss risk; move counter ownership into an active `StatsService` and route writes through one API.
4. **Unbounded pool growth:** `PoolManager` retains returned objects per prefab without an observed maximum/trim policy. Preserve its LIFO/reentrancy contract first; add per-prefab telemetry and only then a configurable cap/trim policy, because destroying pooled objects may change performance spikes.
5. **Reflection dispatch:** 125 private `LVxxxxx` methods are looked up by name, with fallback to `LV10001`; Android uses IL2CPP. Replace with an explicit LevelCatalog to avoid AOT stripping and silent fallback.
6. **High-coupling monoliths:** `GameManager` (65 KB/2,154 lines), `CreatePanel` (83 methods/16 singleton dependencies), `ChatInput` (29/17), `PlantBase` (99/14) and `ZombieBase` (118/14) are extraction targets. Their primary benefit is deterministic ownership/testability; do not claim frame-time gains until profiled.

These are evidence-backed candidates, not permission to delete or rewrite them during the audit phase. Performance changes require profiler captures on the same scene/device/config before and after migration.

## 8. Hotspots candidatos extraídos del informe 25 (sin profiling)

El escaneo estático reciente enumera 87 candidatos dentro de callbacks por frame: 47 asignaciones/creaciones administradas (`managed-allocation`) en Update, 13 búsquedas de componentes, 10 consultas espaciales, 10 operaciones Instantiate/Destroy y 5 programaciones de coroutine en Update; además, dos candidatos de asignación en FixedUpdate. Son patrones de código detectados, no mediciones de GC ni evidencia de que todos ocurran en cada frame.

Archivos con más coincidencias: `BulletPult.cs` (19), `SlotMachine.cs` (10), `BulletBase.cs` (7), `Basketball.cs` (7), `LawnMower.cs` (5), `Glove.cs` (4), `SteelWheel.cs` (4), `ConveyorBelt.cs` (4), `PlantCard.cs` (3), `FallHail.cs` (3), `MapCloud.cs` (3), `HeadDropEF.cs` (3) y `TrackBullet.cs` (3).

**Orden de profiling recomendado:** (1) BulletPult y sus proyectiles con oleada/targets reproducibles; (2) SlotMachine y conveyor con interacción repetida; (3) LawnMower/SteelWheel y física de obstáculos; (4) búsquedas espaciales/componentes en BulletBase/Basketball/Glove. Registrar CPU main thread, GC Alloc/frame, Instantiate/Destroy, cantidad de entidades activas y tiempos de consulta. Solo después decidir cache, pooling, listas reutilizables o cambios de algoritmo. No introducir Jobs/Burst ni alterar física por el conteo estático.
**Corrección de precisión del scanner:** la primera versión del informe 25 clasificaba `new Vector2`, `new Vector3`, `new Quaternion` y `new RaycastHit` como managed allocation, aunque son value types y no implican por sí solos una asignación al heap administrado. Se corrigió `Tools/audit_static.py` para excluir esos constructores. Los conteos de 87 candidatos y los rankings de esta sección quedan marcados como provisionales/supersedidos; reemplazarlos solo cuando el nuevo run estático complete y se inspeccione el CSV actualizado. Las búsquedas de componentes, consultas espaciales, Instantiate/Destroy y coroutines permanecen como categorías separadas.
### Resultado corregido del run estático 49043713196

Tras excluir constructores de value types, el informe 25 baja de 87 a **38 candidatos**: 13 búsquedas de componentes, 10 operaciones Instantiate/Destroy, 10 consultas espaciales y 5 programaciones de coroutine; no quedan coincidencias de la categoría estrecha managed-allocation. Los archivos con más candidatos son `BulletPult.cs` (10), `Basketball.cs` (5), `LawnMower.cs` (4), `Glove.cs` (3), `TrackBullet.cs` (3), y `FallHail.cs`, `BulletBase.cs`, `SteelWheel.cs`, `MapCloud.cs`, `ZombieBase.cs` (2 cada uno).

Esto corrige el ranking anterior: `SlotMachine` deja de figurar entre los principales hotspots. El patrón managed-allocation es deliberadamente estrecho (colecciones, StringBuilder, WaitFor y arrays) y no detecta todas las formas de GC; ausencia de coincidencias no prueba ausencia de asignaciones. Mantener el profiling como gate antes de optimizar.
### Callbacks y líneas exactas para el primer profiling

| Script | Líneas detectadas | Qué medir/inspeccionar |
|---|---|---|
| `BulletPult.Update` | 185/209 spatial query; 216/221/236/323/328 GetComponent; 201/324/329 Destroy | grid lookups, `GetAroundGrid`, componentes Umbrellaleaf, renderer sorting order, frecuencia de destrucción y vida de proyectil |
| `Basketball.Update` | 77/155 Destroy; 92/97/112 GetComponent | detección Umbrellaleaf/zombis, colisiones y vida del proyectil |
| `LawnMower.Update` | 162 GetGridByWorldPos; 177/183/187 StartCoroutine | frecuencia de consulta por grid y evitar iniciar coroutines repetidas al cruzar umbrales |
| `Glove.Update` | 210/214/218 GetComponent<Image> | cachear `Image` si la referencia es estable; comprobar que no cambia por modo/skin |
| `TrackBullet.Update` | 122/130 Destroy; 128 GetCurrMap | consulta de mapa y destrucción en trayectoria |

Las líneas son referencias de la versión auditada; después de mover métodos cambiarán. No aplicar cache/pooling a ciegas: `GetComponent` en una rama condicional no necesariamente es hotspot, y las consultas de grid pueden ser parte del comportamiento correcto.