# Blueprint de refactorización: reemplazos, límites y orden de integración

## Alcance y estado

Este documento cierra la preparación estática para el PR #4. No realiza todavía la refactorización de gameplay: no mueve clases, no cambia prefabs/escenas, no altera protocolos ni serialización. El propósito es que la implementación pueda hacerse por lotes pequeños, con destino concreto, contratos protegidos y pruebas de aceptación definidas. La validación Unity/Play Mode sigue separada y no se simula.

## Línea base estática consolidada

La auditoría del head analizado indexó 472 archivos C# (471 del proyecto más ProjectAuditRunner), 3.054 registros estáticos de llamadas, 416 clips, 155 controllers, 250 prefabs, 58 shaders, 155 materiales, 4.060 GameObjects de prefabs, 1.633 GameObjects de escenas y 14.367 componentes. Se mapearon 427 AnimationEvents; todos tienen al menos un candidato de método C#. Se mapearon 187 UnityEvents: 167 encuentran método en el script destino, 19 pertenecen a DebugUI externo de URP y uno no resuelve: ConfirmPassword en level0.unity. Hay 17.304 referencias GUID, cero GUID duplicados, 1.962 GUID no resueltos dentro de Assets (84 GUID únicos), y 1.709 referencias de MonoBehaviour no resueltas en Assets (41 GUID únicos; posible PackageCache). Los 6 estados Animator sin Motion son estados por defecto llamados New State y quedan como revisión manual, no como errores confirmados.

El índice estático es heurístico: no equivale a compilador semántico ni resuelve por sí solo herencia, sobrecargas, reflexión, Addressables, instanciación dinámica, PackageCache o callbacks runtime.

## Mapa de responsabilidad de los principales componentes

| Componente actual | Responsabilidad que debe conservar | Reemplazo / extracción concreta | Orden |
|---|---|---|---:|
| GameManager.cs | API global, inicio y señal IsStartupReady/StartupProgress, configuración y acceso a perfil | StartupCoordinator + ProfileRepository + SettingsService + StatsService + ContentSelectionService; GameManager queda como fachada temporal compatible | 1 |
| AudioManager.cs | AudioConf, persistencia DontDestroyOnLoad y API de reproducción | AudioService + AudioSettingsAdapter; mantener AudioManager como fachada y no duplicar el singleton | 1 |
| PoolManager.cs | Identidad de prefab, colas, prevención de doble retorno y activación/desactivación | PoolRegistry + PooledObjectLifecycle; un único punto ApplyTo para objetos nuevos y recuperados | 1 |
| PlantManager.cs | Registro de instancias, selección de tipos, reset y retorno a pool | PlantRegistry + PlantFactory + PlantLifecycleService; PlantManager conserva métodos públicos como adaptadores | 2 |
| ZombieManager.cs | Spawn, tipos, registro, pooling, sincronización y consultas de zombis | ZombieRegistry + ZombieFactory + ZombieSpawnService + ZombieNetworkAdapter; no separar sin revisar todas las variantes | 3 |
| MapManager.cs | Registro de mapas, grids, obstáculos, charcos, hielo y portales | MapRegistry + GridQueryService + WorldHazardRegistry; API de coordenadas actual se conserva hasta validar callers | 2 |
| LVManager.cs | Estado de sesión, secuencia de oleadas, inicio/pausa/reinicio/fin y UI de batalla | LevelSessionState + WaveDirector + LevelFlowCoordinator + BattleHudPresenter; mantener orden de coroutines y eventos | 4 |
| PlantBase.cs | Contrato heredado de variantes, salud, colocación, daño, estados y muerte | PlantState/PlantHealth + PlantPlacementService + PlantStatusController + PlantAnimationPresenter + PlantNetworkAdapter; PlantBase sigue como facade/base de compatibilidad | 5 |
| ZombieBase.cs | Contrato heredado de variantes, movimiento, combate, estados, agua, daño, muerte | ZombieMovementController + ZombieCombatController + ZombieStatusController + ZombieAnimationPresenter + ZombieNetworkAdapter; conservar overrides y protected API | 5 |
| SeedBank.cs | Selección de cartas, cooldown, coste, validación, confirmación y sincronización | SeedSelectionModel + PlantPlacementCoordinator + SeedBankView/Presenter; SeedBank no debe quedar solo como UI hasta aislar reglas | 4 |
| OnlineNetworkServer.cs | Autoridad, autenticación, rate limits, validación, protocolo y sesión | ServerMessageRouter + PlayerAuthenticator + RateLimitService + AuthoritativePlant/ZombieHandlers + ReconnectService; servidor conserva fachada y orden de protocolo | 6 |
| OnlineNetworkClient.cs | Transporte, Relay, callbacks, parseo, dispatch y sincronización | NetworkTransportClient + ClientMessageRouter + EntityReplicationAdapter + ChatClientAdapter; conservar DTO y orden de serialización | 6 |
| LV.cs | Datos/procedimientos de niveles LV#### y sus IDs/orden | No reescribir como manager. Extraer datos inmutables por serie en assets tipados solo tras exportar/verificar todos los 125 métodos LV#### y asegurar equivalencia | 8 |
| UIManager.cs / CreatePanel.cs / SetPanel.cs | Vistas, navegación y comandos UI | Views + Presenters + NavigationController; reglas de juego salen a servicios; referencias serializadas migran con FormerlySerializedAs | 7 |

## Reglas de implementación para evitar roturas

1. No cambiar nombres, namespaces ni tipos de UserSave, SettingSave, LvSeries ni campos JSON existentes sin migración versionada y prueba de lectura de saves reales.
2. No cambiar valores numéricos ni nombres de enums serializados/usados por protocolo; añadir valores solo al final y con compatibilidad explícita.
3. Mantener GameManager.Instance, IsStartupReady, StartupProgress y orden Awake/Start hasta que BootLoader y todas las escenas usen el nuevo contrato.
4. Mantener las APIs públicas/protegidas de PlantBase y ZombieBase durante la extracción. Las variantes heredadas deben seguir llamando el mismo ciclo base y conservar el orden Init/Awake/OnEnable/InitForPlace/Dead/WaitDead.
5. Mantener GUID de .meta y referencias fileID de escena/prefab. Para renombrar campos serializados usar FormerlySerializedAs y validar la migración con Unity Editor.
6. No borrar métodos solo porque no aparezcan en referencias C#: AnimationEvents, UnityEvents, SendMessage, Invoke, reflexión, strings, RPC y prefabs son consumidores válidos.
7. No convertir estado mutable de partida en ScriptableObject. ScriptableObject solo para configuración/datos inmutables de catálogo.
8. No cambiar la búsqueda de Grid/mapa globalmente para corregir un punto de entrada. Introducir validación de posición en el handler autoritativo online y mantener el contrato local.
9. No modificar protocolos/DTO de red sin versión/compatibilidad y pruebas host + cliente remoto + reconexión.
10. No dividir level0 en escenas hasta inventariar dependencias de Canvas, Managers, DontDestroyOnLoad, UnityEvents y referencias cross-scene.

## Hallazgos con decisión técnica preparada

### R-01 Entrada Both y SceneInputCompat
Decisión: una sola ruta efectiva por evento y plataforma. Medir primero si el evento legacy nativo y el SendMessage manual se duplican. Si hay duplicación, SceneInputCompat debe detectar el backend activo y no reenviar eventos ya emitidos por Unity; no quitar soporte táctil como solución rápida. Casos: mouse, touch, collider 2D/3D, UI superpuesta, pointer down/up/enter/exit.

### R-02 PerformanceMode y efectos nuevos
Decisión: crear un registro único de efectos cosméticos que aplique el mismo tratamiento desde ApplyToScene y PoolManager.ApplyTo. Incluir ArmDropEF, EquipDropEF, HeadDropEF y ZombieHeadParticle. Probar modo activado antes del spawn, durante el spawn, objeto pooled y callback tardío. No detener animaciones que gobiernan gameplay.

### R-03 LitBaseShader
Decisión: no etiquetar como reparación visual la eliminación de lerp(..., 0). _MaskTex y _NormalMap se muestrean pero sus valores no afectan al fragmento en la versión revisada. Confirmar la intención del shader y los materiales antes de reintroducir contribuciones; comparar capturas en perfiles URP y validar Opaque Texture/alpha/stencil.

### R-04 PlantBase.PlaceOn / PlantConfirm
Decisión: convertir confirmación en transacción: validar mapa, grid, prefab, SeedBank, recursos y reglas; preparar instancia; solo después registrar, publicar SpawnPlant y consumir coste. Si falla una dependencia, no dejar objeto colocado ni cobrar. No cambiar coordenadas para compensar grid inválida.

### R-05 PvPSelector
Decisión: validar el selector antes de cualquier efecto lateral en el camino PvP online. Si falta, abortar la transacción con log controlado; no asumir que siempre existe por el modo seleccionado.

### R-06 cooldown online
Decisión: no reactivar el mensaje cliente tipo 8. El servidor calcula la disponibilidad/cooldown desde su estado autoritativo y emite actualización derivada. Pruebas para planta, zombi, imitador y cartas especiales.

### R-07 slot machine online
Decisión: resultado, saldo y transacción se generan en servidor; incluir identificador de transacción y protección de replay. Mientras no exista, exponer la función como no disponible en online en vez de aceptar resultado elegido por cliente.

### R-08 reconexión
Decisión: token de sesión aleatorio criptográficamente seguro, con caducidad, invalidación al salir y vinculación a jugador/sesión. Migración compatible con clientes existentes y no registrar el token en logs.

### R-09 autoridad host/cliente
Decisión: compartir el mismo núcleo de validación para host local y cliente remoto, variando solo el origen autenticado. Probar rate limits, cartas, herramientas, ítems, chat y reconexión en ambas rutas.

### R-12 ReplacePlant y R-13 coordenadas online
Decisión: ReplacePlant debe mantener rollback/consistencia si falla una dependencia, y el servidor debe comprobar mapa activo + límites + distancia máxima antes de convertir coordenadas a Grid. Coordenadas finitas no bastan.

### R-15 UnityEvent ConfirmPassword
El evento de level0.unity apunta al componente UIManager en Canvas y declara ConfirmPassword, que no existe en UIManager.cs. No inventar si debe confirmar contraseña, cerrar panel o validar cuenta. La acción correcta debe recuperarse del flujo de UI/password y del historial del prefab/escena antes de cambiar el target o implementar el método.

## Secuencia de ejecución preparada

| Fase | Entrega | Dependencias | Pruebas mínimas |
|---|---|---|---|
| 0 | Congelar baseline y exportar inventario de saves/protocolos | Ninguna | hashes, JSON fixture, enums y DTO snapshot |
| 1 | Entrada, PerformanceMode, pool lifecycle | PoolManager, SceneInputCompat, PerformanceMode | mouse/touch, pool reuse, spawn tras modo máximo |
| 2 | Grid/map services y placement transaccional | MapManager, Grid, PlantBase, SeedBank | cada terreno, mapa custom, PvP, grid inválida |
| 3 | Autoridad de red y handlers | DTO, client/server, Player validation | host/remote, spam, replay, reconnect, cooldown, slot |
| 4 | Session/waves/UI adapters | LVManager, LV, managers, HUD | pausa, descanso, oleadas, reinicio, victoria/derrota |
| 5 | Plant/Zombie domain extraction | todas las variantes y eventos | estados alterados, muerte, agua, portadoras, pooling |
| 6 | Persistencia/bootstrap | GameManager, BootLoader, modelos | save antiguo/nuevo, backup, startup ready |
| 7 | UI/frontend y división de escenas | eventos y referencias de Canvas | navegación completa y referencias serializadas |
| 8 | Content catalog y niveles | LV####, enums, saves | equivalencia exacta de niveles y IDs |

## Criterios de aceptación por lote

- El proyecto importa sin errores en Unity 2022.3.62f3.
- Cero Missing Script nuevos, referencias serializadas perdidas o GUID duplicados.
- Los UnityEvents y AnimationEvents conservan receptor/método válidos.
- Los datos de guardado anteriores se leen sin pérdida.
- El protocolo host/cliente permanece compatible y los mensajes inválidos se rechazan en servidor.
- Las pruebas EditMode/PlayMode pasan; pruebas manuales documentan los escenarios no automatizables.
- Solo entonces ejecutar la compilación acordada en el workflow de clickINTELINTE si el lote afecta build/plataforma; nunca compilar para sustituir una prueba de comportamiento.

## Elementos que no se deben declarar resueltos por análisis estático

La ejecución funcional real de input, rendering, física, pooling, save/load, multiplayer, reconexión, shaders, rendimiento y Android/Windows necesita Unity Editor/Play Mode y dispositivos/plataformas. El secreto UNITY_LICENSE no estaba disponible en la última ejecución consultada, por lo que el runner Editor se saltó. Esta limitación no impide cerrar la preparación estática ni autoriza a inventar resultados funcionales.
