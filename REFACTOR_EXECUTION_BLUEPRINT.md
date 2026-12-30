# Blueprint de refactorización: reemplazos, límites y orden de integración

## Alcance y estado

Este documento cierra la preparación estática para el PR #4. No realiza todavía la refactorización de gameplay: no mueve clases, no cambia prefabs/escenas, no altera protocolos ni serialización. El propósito es que la implementación pueda hacerse por lotes pequeños, con destino concreto, contratos protegidos y pruebas de aceptación definidas. La validación Unity/Play Mode sigue separada y no se simula.

## Línea base estática consolidada

La auditoría del head analizado indexó 472 archivos C# (471 del proyecto más ProjectAuditRunner), 3.054 registros estáticos de llamadas, 416 clips, 155 controllers, 250 prefabs, 58 shaders, 155 materiales, 4.060 GameObjects de prefabs, 1.633 GameObjects de escenas y 14.367 componentes. Se mapearon 427 AnimationEvents; todos tienen al menos un candidato de método C#. Se mapearon 187 UnityEvents: 167 encuentran método en el script destino, 19 pertenecen a DebugUI externo de URP y uno no resuelve: ConfirmPassword en level0.unity. Hay 17.304 referencias GUID, cero GUID duplicados, 1.962 GUID no resueltos dentro de Assets (84 GUID únicos), y 1.709 referencias de MonoBehaviour no resueltas en Assets (41 GUID únicos; posible PackageCache). Los 6 estados Animator sin Motion son estados por defecto llamados New State y quedan como revisión manual, no como errores confirmados.

El índice estático es heurístico: no equivale a compilador semántico ni resuelve por sí solo herencia, sobrecargas, reflexión, Addressables, instanciación dinámica, PackageCache o callbacks runtime.

## Mapa de responsabilidad de los principales componentes

| Componente actual | Responsabilidad que debe conservar | Reemplazo / extracción concreta | Orden |
|---|---|---|---:|
| GameManager.cs | API global, orden de bootstrap, perfil, save/progreso, settings, estadísticas, custom maps/levels, cifrado y estado de sesión | GameBootstrap + ProfileRepository + SaveFileStore + ProgressionService + SettingsRepository + StatsService + CustomContentRepository + SaveCodec + SessionContext; GameManager queda como fachada temporal compatible | 1 |
| AudioManager.cs | AudioConf, persistencia DontDestroyOnLoad y API de reproducción | AudioService + AudioSettingsAdapter; mantener AudioManager como fachada y no duplicar el singleton | 1 |
| PoolManager.cs | Identidad de prefab, colas, prevención de doble retorno y activación/desactivación | PoolRegistry + PooledObjectLifecycle; un único punto ApplyTo para objetos nuevos y recuperados | 1 |
| PlantManager.cs | Registro de instancias, selección de tipos, reset y retorno a pool | PlantRegistry + PlantFactory + PlantLifecycleService; PlantManager conserva métodos públicos como adaptadores | 2 |
| PlayerManager.cs | Sol/luna, recursos de equipo, dinero, monedas y listeners; no identidad del jugador | ResourceBank + CurrencyWallet + ResourceHudPresenter; PlayerSession conserva identidad/ownership | 2 |
| ZombieManager.cs | Spawn, tipos, registro, pooling, sincronización y consultas de zombis | ZombieRegistry + ZombieFactory + ZombieSpawnService + ZombieNetworkAdapter; no separar sin revisar todas las variantes | 3 |
| MapManager.cs | Registro de mapas, grids, obstáculos, charcos, hielo y portales | MapRegistry + GridQueryService + WorldHazardRegistry; API de coordenadas actual se conserva hasta validar callers | 2 |
| CameraControl.cs | Input y movimiento de cámara, intro, viaje de mapa, shake y focus de logros | CameraRig + CameraInputController + CameraMotionService + MapTravelController + AchievementCameraPresenter | 3 |
| LVManager.cs | Estado de sesión, secuencia de oleadas, inicio/pausa/reinicio/fin y UI de batalla | LevelSessionState + WaveDirector + LevelFlowCoordinator + BattleHudPresenter; mantener orden de coroutines y eventos | 4 |
| PlantBase.cs | Contrato heredado de variantes, salud, colocación, daño, estados y muerte | PlantState/PlantHealth + PlantPlacementService + PlantStatusController + PlantAnimationPresenter + PlantNetworkAdapter; PlantBase sigue como facade/base de compatibilidad | 5 |
| ZombieBase.cs | Contrato heredado de variantes, movimiento, combate, estados, agua, daño, muerte | ZombieMovementController + ZombieCombatController + ZombieStatusController + ZombieAnimationPresenter + ZombieNetworkAdapter; conservar overrides y protected API | 5 |
| SeedBank.cs | Selección de cartas, cooldown, coste, validación, confirmación y sincronización | SeedSelectionModel + PlantPlacementCoordinator + SeedBankView/Presenter; SeedBank no debe quedar solo como UI hasta aislar reglas | 4 |
| OnlineNetworkServer.cs | Autoridad, autenticación, rate limits, validación, protocolo y sesión | ServerMessageRouter (extraido) + PlayerAuthenticator (extraido) + RateLimitService (extraido) + AuthoritativePlant/ZombieHandlers + ReconnectService (extraido); servidor conserva fachada y orden de protocolo | 6 |
| OnlineNetworkClient.cs | Transporte, Relay, callbacks, parseo, dispatch y sincronización | NetworkTransportClient + ClientMessageRouter + EntityReplicationAdapter + ChatClientAdapter; conservar DTO y orden de serialización | 6 |
| ChatInput.cs | Input de chat, parser/dispatch de comandos, permisos, transporte y presentación | ChatInputView + ChatCommandParser + ChatCommandRouter + ChatTransportAdapter + handlers por dominio; mantener autorización host/client | 6 |
| LV.cs | 125 métodos de nivel, reflexión por ID, subniveles y callbacks | LevelCatalog + LevelDefinition/LevelSubDefinition + LevelRuntime + LevelActionRegistry; mantener 125/125 IDs y reemplazar reflexión/fallback silencioso | 8 |
| StatsManager.cs | Contadores/progreso y UI ScrollView mezclados | StatsService activo + StatisticsPageView; no depender de abrir la página para registrar eventos | 2 |
| UIManager.cs | Bootstrap y coordinación HUD, incluidos dos frames de warmup de BattleUI | UIBootstrap + HudCoordinator + BattleHudPresenter + ConnectionUiAdapter; preservar Start/OnEnable hasta reemplazar explícitamente | 7 |
| CreatePanel.cs / SetPanel.cs | Editor creativo, páginas, selección/placement, tiempo/clima, tiles, inspector y custom save | CreativeModeRoot + TimeWeatherEditor + MapTilePainter + EntityPlacementTool + EntityInspector + CustomContentSaveController + SettingsPresenter; reglas salen a servicios | 7 |
| SkyManager.cs | Reloj, clima, viento, rayos, luz y spawn/recolección de soles | WorldClockService + WeatherService + LightningController + SunSpawn/CollectionService + SkyVisualPresenter | 3 |
| Grid.cs / MapBase.cs | Estado por celda, hazards, coordenadas, temperatura, clima y overrides por mapa | GridState/MapGridCell + MapEnvironmentService + MapSpawnPolicy + GridSelectorPresenter; conservar SynGrid/SynMap | 3 |
| LvItemManager.cs | Vases, IZbrains, melt/hail y recompensas/loot | VaseRegistry + IZombieBrainRegistry + WorldHazardSpawner + RewardDropService + ItemNetworkAdapter | 4 |
| MultiplayerUI.cs | Formularios host/join local y Relay, validación y estado de conexión | MultiplayerMenuView + ConnectionFormValidator + LocalNetworkConnector + RelayConnector + ConnectionStatusPresenter | 6 |
| CustomScence.cs | Navegación de paneles de mapa/nivel custom | CustomContentMenuPresenter + CustomContentNavigation | 7 |
| GameConf.asset | Referencias a prefabs de mapas, plantas, zombis, efectos e ítems | MapCatalog + PlantCatalog + ZombieCatalog + WorldItemCatalog + EffectCatalog + UiAssetCatalog; GameConf facade temporal | 2 |
| AudioManager.cs | BGM, crossfade, clima, viento, efectos y volumen | AudioService + MusicStateController + WeatherAudioController + AudioEffectPool + AudioCueCatalog | 3 |
| SetPanel.cs | Pausa, settings, gráficos, opciones gameplay, quick chat y navegación de páginas | PauseMenuPresenter + SettingsPresenter + GraphicsSettingsService + GameplayOptionsPresenter + QuickChatPresenter + PanelNavigation | 7 |
| SeedChooser.cs | Selección de mazo, páginas, prepare/start y sync de cartas | DeckSelectionService + SeedSelectionView + DeckNetworkAdapter + BattleReadyCoordinator | 6 |
| AcvmentManager.cs | Catálogo, progreso, unlock y presentación de logros | AchievementCatalog + AchievementService + AchievementPresenter + AchievementNetworkAdapter | 2 |
| StoreGoods.cs | UI de producto y compra directa con save/moneda/logros | StoreItemView + StoreCatalog + StorePurchaseService | 2 |
| Timetable.cs | Agenda de tiempo/clima, UI y sync | WeatherScheduleService + TimetableView + TimetableNetworkAdapter | 3 |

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

La auditoría estructural de Unity Editor se ejecutó el 13-12-2026 con Unity 2022.3.62f3 y `ProjectAuditRunner.RunBatch` (run [49029333543, attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543), artefacto 16646082732). Recorrió 250/250 prefabs y 2/2 escenas con guard SWF temporal, en modo read-only; no ejecutó Play Mode ni build de juego. El runner actual incluye un gate estricto y reset de estado posteriores al attempt 3; se requiere nueva ejecución manual para validar esos cambios. La validación funcional real de input, rendering, física, pooling, save/load, multiplayer, reconexión, shaders, rendimiento y Android/Windows sigue requiriendo pruebas de Editor/Play Mode y dispositivos/plataformas.


## Addendum: bloqueo de integridad de assets detectado en Unity (12-12-2026)

El run [49029333543](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543) ejecutó correctamente Unity 2022.3.62f3 con `ProjectAuditRunner.RunBatch`; el artefacto `pvz-unity-editor-audit` (ID 16640288412) contiene el detalle. La ejecución fue de solo lectura. Antes de comenzar las extracciones arquitectónicas, la secuencia debe incorporar este saneamiento de integridad.

### Lote 0A — Missing Script y referencias perdidas

| Asset | Hallazgo confirmado / candidato | Acción preparada |
|---|---|---|
| `Star.prefab` | 1 Missing Script Light2D y campo `light2` sin referencia | GUID de Light2D identificado: `073797afb82c5a1438f328866b10b3f0`; restaurar script y asignación conservando fileID/valores |
| `Zombie_jackson.prefab` | 2 Missing Script Light2D; `SpotLight` y `CircleLight` sin referencia | Mismo GUID de paquete identificado; restaurar ambos componentes y referencias, validar iluminación |
| `RhombusPortal.prefab` | 1 Missing Script Light2D | Mismo GUID identificado; restaurar y validar |
| `SquarePortal.prefab` | 1 Missing Script Light2D | Mismo GUID identificado; restaurar y validar |
| 19 prefabs DebugUI | 195 Missing Script en total | Mapa exacto 195/195 de GUID/clase en `Tools/debugui-script-guid-map.json`, validado por CI; aplicar solo `m_Script`, conservar fileID, valores, layout y eventos |
| `level0.unity` / `New/Zombie_boss.fla._Stage_` | `FTRuntime.SwfClip._clip` perdido | Recuperar el asset original por GUID/fileID/historial; no sustituir por un clip parecido |
| `Zombie_digger.prefab` | 1 Missing Script Light2D; `DiggerZombie.HatLight` sin referencia; `Digger_rising_dirt.FTRuntime.SwfClip._clip` perdido | Confirmado por Unity al abrir el prefab: restaurar el GUID Light2D y conservar fileID; recuperar el clip SWF original por GUID/historial, sin asignar uno parecido |
| `EFObj.prefab` / `Heronsbill.prefab` | Se abren correctamente en el recorrido 250/250; no aparecen en las seis referencias perdidas confirmadas | No crear ni reasignar referencias por conjetura; conservar sus nulls serializados hasta verificar el flujo SWF que los consume |

### Lote 0B — Prefabs que no se podían abrir

**Resolución confirmada:** Unity Editor run [49029333543, attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543) terminó success y recorrió 250/250 prefabs, incluidas `EFObj`, `Heronsbill` y `Zombie_digger`. El YAML de esos tres muestra una raíz. La causa de la raíz extra estaba en `FTRuntime.SwfClip`/`SwfClipController` (`ExecuteInEditMode` → `OnEnable()` → `SwfManager.GetInstance(true)` → `new GameObject("SwfManager")` si no existe singleton).

`ProjectAuditRunner` instala un singleton SWF temporal, inactivo y no persistente en una escena auxiliar, lo restaura y destruye en `finally`, sin modificar runtime ni jerarquías. El primer intento falló por la restricción de Batch Mode con escena untitled/unsaved y `NewSceneMode.Additive`; el guard usa `NewSceneMode.Single` para ese caso y el attempt 3 confirmó que la solución funciona. Se añadió después un gate estricto que hace fallar el job si el recorrido no es 100%; ese gate aún requiere nueva ejecución con licencia.

### Lote 0C — UnityEvent legado sin destino

`level0.unity` → `Canvas/HostPassword/HostPassword/Confirm` → Button `OnClick` → `UIManager.ConfirmPassword`: el método público no existe. El panel `Canvas/HostPassword` está inactivo y contiene una segunda instancia `ReConnect` y un formulario legado. La instancia funcional real es `Canvas/ReConnect`, activa y usada por los flujos de red. No inventar handler ni borrar el panel hasta verificar que ningún flujo host/join lo activa.

### Gate antes de Fase 1

- Aplicar los 195 GUID DebugUI y los seis Light2D de gameplay confirmados con sus referencias conservadas; reimportar y validar en Unity.
- Resolver los dos `SwfClipAsset` originales perdidos (`Zombie_boss` y `Zombie_digger`) por GUID/historial; no sustituirlos por atlas ni clips parecidos. EFObj/Heronsbill abren sin referencias perdidas reportadas.
- La apertura 250/250 ya está confirmada por attempt 3; repetir el recorrido con el nuevo gate estricto para asegurar que un fallo parcial produzca job failure y CSV diagnóstico.
- Confirmar que `Canvas/HostPassword` nunca se activa en los flujos actuales antes de retirar o reparar su botón `ConfirmPassword`.
- Ejecutar pruebas Play Mode para luces 2D, SWF, animaciones, UI, placement, red, guardado y reconexión. El éxito del auditor confirma importación/inspección, no paridad funcional.
- No empezar extracción de GameManager/PlantManager/ZombieManager ni modificar gameplay antes de superar estos gates. No fusionar ni tocar main.

## Addendum: usar los mapas ampliados antes de ejecutar cualquier extracción

El run estático 49039567034 valida el catálogo unificado 28. Consultar:
- FUNCTIONAL_FLOW_REFERENCE.md para los flujos de arranque, frontend, nivel/oleadas, placement, zombis, red, saves y pooling.
- SCENE_REFACTOR_ARCHITECTURE_BLUEPRINT.md para el destino de capas y escenas propuesto.
- 17-script-method-reference-map.csv para revisar cada método indexado y sus dependencias visibles.
- 18-script-dependency-edges.csv para rastrear las relaciones entre scripts.
- 19-scene-object-script-map.csv para asignar cada GameObject de escena a raíz/destino.
- 20-prefab-script-usage.csv y 21-script-scene-prefab-crossref.csv para rastrear scripts adjuntos y su uso.
- 28-script-migration-catalog.csv para asignar destino/riesgo y referencias exactas a los 472 scripts en escenas y prefabs.

Orden obligatorio: resolver integridad de assets; revisar relaciones dinámicas/serializadas; asignar destino de cada objeto y dueño de ciclo de vida; definir contratos/fachadas; recién después mover un módulo/escena por lote. Mantener GUID y fileID o migrarlos con verificación del Editor. No fusionar ni tocar main.


### Gate de migración: reconexión y formulario legado

La instancia activa que sostiene el singleton es `Canvas/ReConnect` (activeInHierarchy=true); no desactivarla ni mover su inicialización fuera de la secuencia de red sin una sustitución probada. `Canvas/HostPassword` es una segunda instancia `ReConnect` inactiva, con un `InputField` y botón `Confirm` legado que apunta a `UIManager.ConfirmPassword` inexistente. Antes de eliminarla, verificar que ningún flujo de host/join la activa y ejecutar las pruebas de desconexión, espera, reingreso, Give Up y restauración de `Time.timeScale`. La arquitectura objetivo puede separar el coordinador activo de la vista, pero debe conservar el contrato `(0,3)` y el overlay real `Canvas/ReConnect`.

### Gate de migración: bootstrap de UI y singletons

Preservar temporalmente `UIManager.InitializeBattleUIOnSceneStart()` porque activa `Canvas/Battle` dos frames para disparar Awake/OnEnable y Start de sus hijos, inicializando sus singletons y UI. Reemplazarlo solo después de introducir un bootstrap explícito y probar cada consumidor. Revisar dos excepciones fuera de ese warmup: `StatsManager` en `Canvas/MoreOption/StatisticsPage` (GoOtherYard2 usa su singleton sin null guard) y `FadeEffPanel` en `Canvas/FadeEffPanel` (inactivo; GoOtherMap solo lo usa si map fade está habilitado). No moverlos junto con sus páginas/vistas; inicializar servicios por separado o normalizar los callers.

### Gate de migración: StatsService separado de StatisticsPage

No alojar el único owner de estadísticas dentro de `Canvas/MoreOption/StatisticsPage`. La vista inicia inactiva y su `Awake` es el único setter de `StatsManager.Instance`, mientras siete llamadas de gameplay en cinco scripts lo usan sin guardas y nueve rutas protegidas omiten el incremento cuando el singleton es null. Extraer `StatsService` al bootstrap persistente, conservar los datos/orden de guardado actuales y dejar `StatisticsPageView` como consumidor visual. En el mismo lote, reemplazar las siete llamadas por `GameManager.TryAddStat`/referencia de servicio segura y enrutar las nueve rutas protegidas al mismo servicio para que no pierdan datos; no duplicar el conteo en host y cliente. Probar los cinco escenarios detallados en el informe de cierre antes de aceptar.

### Gate de migración: LevelCatalog sin reflexión

`LV.cs` contiene 125 métodos privados de nivel en los rangos 10001–10055, 11001–11035, 12001–12010 y 20001–20025. `LoadLocalLevel` los busca por nombre mediante `GetMethod("LV" + id, BindingFlags.NonPublic | BindingFlags.Instance)` y cae a LV10001 si falta. El proyecto configura Android IL2CPP (`scriptingBackend.Android: 1`), no tiene `link.xml` y no marca esos métodos con `[Preserve]`; el stripping efectivo debe confirmarse en Player Settings. La migración debe reemplazar reflexión por `LevelCatalog` explícito (125/125 IDs) y `LevelDefinition`/`SubLevelDefinition` serializables, con `LevelActionId` para callbacks. Probar al menos un ID de cada rango en Android IL2CPP; nunca aceptar fallback silencioso a LV10001.

### Gate de plataforma: GLES2 no está habilitado en la configuración actual

`ProjectSettings.asset` conserva Android Graphics API en modo automático con IDs 21 (Vulkan) y 11 (OpenGLES3); no incluye ID 8 (OpenGLES2). El informe de shaders es una auditoría de compatibilidad futura, no evidencia de que el player actual arranque en GLES2. Si GLES2 forma parte del target, habilitarlo explícitamente tras corregir los blockers y validar en hardware GLES2 real.

### Inventario exacto del catálogo LV para reemplazar reflexión

Se contó directamente `LV.cs` en la rama base: **125 métodos únicos** con IDs continuos por grupo: `LV10001–LV10055` (55), `LV11001–LV11035` (35), `LV12001–LV12010` (10) y `LV20001–LV20025` (25). La suma es 125/125, sin IDs duplicados.

El dispatcher actual tiene tres reglas especiales que el catálogo debe mantener: `LVId == 1` llama `LVPvP()`; `LV10001` llama `LVTest()` en debug y `LV10001()` en normal; `LV10002` llama `LVTest2()` en debug y `LV10002()` en normal. Los demás IDs buscan por reflexión `LV{ID}` con `BindingFlags.NonPublic | Instance`; si falta el método o falla `Invoke`, hace `ResetData()` y cae a `LV10001()`. El nuevo catálogo debe resolver explícitamente todos los 125 IDs y devolver error tipado para IDs desconocidos, no aceptar fallback silencioso. El dispatcher también inicializa `CurrLvInfo` mediante `GameManager.GetLvSave(LVId)` para IDs mayores a 10000; conservar exactamente esa asignación y rastrear cómo la consumen las definiciones antes de separar niveles custom.

**Prueba de paridad:** ejecutar cada ID de catálogo en modo `onlyInfo=true` para comparar `LvName`, mapas, listas de zombis, `BoolTypes`, seed bank y valores de modo; después probar una muestra de cada rango en normal/debug y Android IL2CPP. Mantener el orden de configuración y `ResetData()` antes de invocar la definición.
### Gate de migración: DTO JsonUtility y protocolo wire-compatible

El informe 26 identifica 25 clases de `Assets/Scripts/03_Multiplayer/Messages/` sin `[Serializable]`; 23 aparecen en `JsonUtility.FromJson<T>` de los routers, `SlotMchBag` se serializa para enviar pero el servidor rechaza el mensaje, y `WaitReconnectBag` no aparece en los dos routers inspeccionados (legacy/consumidor externo pendiente). Añadir `[System.Serializable]` a las 25 sin cambiar nombres/campos/tipos/defaults/IDs de mensaje. Probar ToJson→FromJson con valores no default en las 25 y transporte host/cliente. `SynGrid` tiene además tres callsites de envío: ladder izquierda/derecha (`SynCode[0]=2`, `[1]=1|2`) y nieve (`[0]=1`, `[1]=lvl`); conservar array de cuatro valores y el remapeo PvP. El próximo run de Unity Editor incluirá smoke tests JsonUtility para SynGrid, PlayerMap, FallHailSpawn, MeltSpawn, VaseSpawn y TimetableSyn; los demás 19 siguen requiriendo la suite completa antes de aceptar la migración.

### Gate de catálogo: cobertura completa de enums y prefabs

`PlantType`: 65 valores, 64 mapeados a prefab; `Nope` es sentinel. `ZombieType`: 91 valores, 86 mapeados tanto a prefab como a componente. `MapType`: 9 valores, 8 mapeados; `Nope` es sentinel y `Basement` comparte `GameConf.BackSwamp`; `Nope`, `DiscoZombie`, `BackupZombie`, `BloverZombie` y `CornpultZombie` no tienen mapping de spawn. Los cuatro últimos conservan nombre/HP pero no se encontraron en niveles/base classes de zombis inspeccionadas; son legacy/no-spawnable provisional. Antes de mover a `PlantCatalog`/`ZombieCatalog`, exportar tabla enum→prefab→component→alias→spawnable para cada valor, conservar el integer subyacente y documentar explícitamente sentinels/legacy. El validador debe fallar ante cualquier enum nuevo sin clasificación.

### Identificadores de los SwfClipAsset perdidos (no confundir con atlas)

| Referencia | fileID | GUID perdido | Evidencia / regla |
|---|---:|---|---|
| `level0.unity` → `New/Zombie_boss.fla._Stage_` → `SwfClip._clip` | 11400000 | `e30b2d486f58dfc4f80a90d78687a533` | El asset clip no está en el árbol actual; recuperar `.asset` + `.meta` original |
| `Zombie_digger.prefab` → `Digger_rising_dirt` → `SwfClip._clip` | 11400000 | `86d6e12196d2cea418c30c84446ebf2b` | El asset clip no está en el árbol actual; recuperar `.asset` + `.meta` original |

`Assets/Sprite/Digger_rising_dirt.fla._Atlas_.asset` existe con GUID `7cb741e3713262847b04fbbd1a828376`, pero es un atlas y no el SwfClipAsset requerido. No asignarlo como reemplazo. Validar nombre de secuencia, cantidad/orden de frames, labels y materiales al recuperar el clip correcto.
### FileID exacto de los seis componentes Light2D

Todos los seis componentes tienen el mismo script roto (`fileID 796348501`, GUID `c88ab7b37c4f350242674d2efd621c19`) y deben apuntar a URP 14.0.12 (`fileID 11500000`, GUID `073797afb82c5a1438f328866b10b3f0`). Conservar el fileID del componente y todos sus valores `m_LightType`, intensidad, color, falloff, sorting layers y cookie:

| Prefab | Component fileID | Campo consumidor | Referencia YAML del campo |
|---|---:|---|---:|
| `Star.prefab` | `114044625135789424` | `Star.light2` | `114044625135789424` |
| `Zombie_jackson.prefab` | `114009931292380359` | `JacksonZombie.SpotLight` | `114009931292380359` |
| `Zombie_jackson.prefab` | `114799762105739359` | `JacksonZombie.CircleLight` | `114799762105739359` |
| `Zombie_digger.prefab` | `114808113985169905` | `DiggerZombie.HatLight` | `114808113985169905` |
| `RhombusPortal.prefab` | `114336590748365959` | Sin campo de gameplay; presentación | — |
| `SquarePortal.prefab` | `114336590748365959` | Sin campo de gameplay; presentación | — |

Las referencias de campo conservan el component fileID en YAML; Unity las marca perdidas porque el script GUID no resuelve al tipo Light2D. Al restaurar el GUID correcto, comprobar que las cuatro referencias consumidoras vuelven a enlazarse sin editar sus valores. Los dos portales conservan la luz como presentación.
### Estado de reproducción de los clips perdidos

- `Zombie_digger/Digger_rising_dirt`: GameObject activo; `SwfClip._sequence = Default`, `_currentFrame = 12`; el `SwfClipController` tiene `_autoPlay = 1`, `_rateScale = 1.5`, `_loopMode = 1`. El clip faltante afecta la animación de tierra al excavar, no es un recurso decorativo opcional.
- `level0.unity/New/Zombie_boss.fla._Stage_`: GameObject inactivo al inicio; `SwfClip._sequence = spawn`, `_currentFrame = 0`; su controlador tiene `_autoPlay = 1`, `_rateScale = 1.5`, `_loopMode = 1`. El clip se requiere cuando se activa la presentación/spawn del jefe.

Al recuperar cada SwfClipAsset, validar que incluya las secuencias exactas (`Default` y `spawn` respectivamente), labels, frame count/rate y materiales. No inferir secuencias desde los atlas.

## Implementación concreta preparada: eliminar reflexión del dispatcher LV (13-12-2026)

La lectura directa de `Assets/Scripts/01_Gameplay/World/LV.cs` en la rama base confirma que `System.Reflection` solo se usa en `LoadLocalLevel` (línea 256) para resolver `LV{ID}`. Se enumeraron **125/125** métodos privados, únicos y sin sobrecargas, con IDs completos en cuatro rangos: 10001–10055, 11001–11035, 12001–12010 y 20001–20025. La siguiente sustitución es mecánica y conserva la firma/visibilidad de todos los métodos de nivel.

### Bloque que reemplaza el dispatcher por reflexión

Dentro de `LoadLocalLevel(int LVId)`, conservar sin cambios los tres casos especiales que ya aparecen antes del bloque (ID 1 → `LVPvP()`; IDs 10001 y 10002 → debug/normal). Sustituir desde el comentario `// Resto de los niveles` hasta el cierre del `else` final por este bloque:

```csharp
		// Catálogo explícito: evita reflexión y conserva el fallback legado.
		try
		{
			switch (LVId)
			{
				case 10001: LV10001(); break;
				case 10002: LV10002(); break;
				case 10003: LV10003(); break;
				case 10004: LV10004(); break;
				case 10005: LV10005(); break;
				case 10006: LV10006(); break;
				case 10007: LV10007(); break;
				case 10008: LV10008(); break;
				case 10009: LV10009(); break;
				case 10010: LV10010(); break;
				case 10011: LV10011(); break;
				case 10012: LV10012(); break;
				case 10013: LV10013(); break;
				case 10014: LV10014(); break;
				case 10015: LV10015(); break;
				case 10016: LV10016(); break;
				case 10017: LV10017(); break;
				case 10018: LV10018(); break;
				case 10019: LV10019(); break;
				case 10020: LV10020(); break;
				case 10021: LV10021(); break;
				case 10022: LV10022(); break;
				case 10023: LV10023(); break;
				case 10024: LV10024(); break;
				case 10025: LV10025(); break;
				case 10026: LV10026(); break;
				case 10027: LV10027(); break;
				case 10028: LV10028(); break;
				case 10029: LV10029(); break;
				case 10030: LV10030(); break;
				case 10031: LV10031(); break;
				case 10032: LV10032(); break;
				case 10033: LV10033(); break;
				case 10034: LV10034(); break;
				case 10035: LV10035(); break;
				case 10036: LV10036(); break;
				case 10037: LV10037(); break;
				case 10038: LV10038(); break;
				case 10039: LV10039(); break;
				case 10040: LV10040(); break;
				case 10041: LV10041(); break;
				case 10042: LV10042(); break;
				case 10043: LV10043(); break;
				case 10044: LV10044(); break;
				case 10045: LV10045(); break;
				case 10046: LV10046(); break;
				case 10047: LV10047(); break;
				case 10048: LV10048(); break;
				case 10049: LV10049(); break;
				case 10050: LV10050(); break;
				case 10051: LV10051(); break;
				case 10052: LV10052(); break;
				case 10053: LV10053(); break;
				case 10054: LV10054(); break;
				case 10055: LV10055(); break;
				case 11001: LV11001(); break;
				case 11002: LV11002(); break;
				case 11003: LV11003(); break;
				case 11004: LV11004(); break;
				case 11005: LV11005(); break;
				case 11006: LV11006(); break;
				case 11007: LV11007(); break;
				case 11008: LV11008(); break;
				case 11009: LV11009(); break;
				case 11010: LV11010(); break;
				case 11011: LV11011(); break;
				case 11012: LV11012(); break;
				case 11013: LV11013(); break;
				case 11014: LV11014(); break;
				case 11015: LV11015(); break;
				case 11016: LV11016(); break;
				case 11017: LV11017(); break;
				case 11018: LV11018(); break;
				case 11019: LV11019(); break;
				case 11020: LV11020(); break;
				case 11021: LV11021(); break;
				case 11022: LV11022(); break;
				case 11023: LV11023(); break;
				case 11024: LV11024(); break;
				case 11025: LV11025(); break;
				case 11026: LV11026(); break;
				case 11027: LV11027(); break;
				case 11028: LV11028(); break;
				case 11029: LV11029(); break;
				case 11030: LV11030(); break;
				case 11031: LV11031(); break;
				case 11032: LV11032(); break;
				case 11033: LV11033(); break;
				case 11034: LV11034(); break;
				case 11035: LV11035(); break;
				case 12001: LV12001(); break;
				case 12002: LV12002(); break;
				case 12003: LV12003(); break;
				case 12004: LV12004(); break;
				case 12005: LV12005(); break;
				case 12006: LV12006(); break;
				case 12007: LV12007(); break;
				case 12008: LV12008(); break;
				case 12009: LV12009(); break;
				case 12010: LV12010(); break;
				case 20001: LV20001(); break;
				case 20002: LV20002(); break;
				case 20003: LV20003(); break;
				case 20004: LV20004(); break;
				case 20005: LV20005(); break;
				case 20006: LV20006(); break;
				case 20007: LV20007(); break;
				case 20008: LV20008(); break;
				case 20009: LV20009(); break;
				case 20010: LV20010(); break;
				case 20011: LV20011(); break;
				case 20012: LV20012(); break;
				case 20013: LV20013(); break;
				case 20014: LV20014(); break;
				case 20015: LV20015(); break;
				case 20016: LV20016(); break;
				case 20017: LV20017(); break;
				case 20018: LV20018(); break;
				case 20019: LV20019(); break;
				case 20020: LV20020(); break;
				case 20021: LV20021(); break;
				case 20022: LV20022(); break;
				case 20023: LV20023(); break;
				case 20024: LV20024(); break;
				case 20025: LV20025(); break;
				default:
					LV10001();
					break;
			}
		}
		catch (System.Exception exception)
		{
			Debug.LogError(
				"[LV] Failed to initialize level " + LVId +
				" through the level catalog: " + exception
			);
			ResetData();
			LV10001();
		}
```

Después de la sustitución, quitar únicamente `using System.Reflection;` de la cabecera: el barrido de todo el archivo encontró una sola referencia a `MethodInfo`, `BindingFlags` o `GetMethod`, precisamente el dispatcher reemplazado. No quitar `using System.Collections.Generic;`, que se usa en otras partes del archivo.

### Contratos que se preservan

- No alterar `LoadLV`: primero establece `CurrLvId`, `OnlyInfo`, `IsEasy` y `CurrLvInfo`, luego ejecuta `ResetData()`, carga la definición y solo después llama `RunLv()` cuando `!onlyInfo & isRun`.
- Mantener `CurrLvInfo = GameManager.Instance.GetLvSave(CurrLvId)` para IDs mayores a 10000; el catálogo solo elige la definición, no sustituye la carga de niveles personalizados.
- Mantener el comportamiento especial de ID 1 y la selección debug/normal de 10001 y 10002. Sus entradas del switch son defensivas; el flujo normal retorna antes de alcanzarlas.
- Mantener el fallback a `LV10001()` para IDs desconocidos y para excepciones; ante excepción, ejecutar `ResetData()` antes del fallback, igual que el código actual.
- No cambiar ninguno de los 125 métodos `LVxxxxx()`, su contenido, orden de inicialización, datos de oleadas, mapas ni referencias serializadas.

### Validación requerida antes de aceptar el reemplazo

1. Comparar el conjunto de IDs del switch contra las 125 declaraciones: debe haber 125 IDs únicos, cero ausentes y cero duplicados.
2. Ejecutar cada ID con `onlyInfo: true` y comparar `LvName`, `CurrLVType`, mapa, listas de zombis, `BoolTypes`, seed bank y demás campos de configuración antes/después.
3. Verificar expresamente ID 1, 10001 y 10002 en modo normal y debug; verificar un ID de cada rango 11000, 12000 y 20000.
4. Probar un ID desconocido y una excepción inducida en una definición: debe conservarse el fallback a 10001 y el reset.
5. Probar los IDs personalizados (>10000) cargados desde `LvSave`; no deben confundirse con los 125 niveles integrados.
6. Compilar con Unity 2022.3.62f3 y ejecutar Play Mode/Test Runner. El escaneo estático de nombres no reemplaza estas pruebas.

**Estado:** este bloque está preparado como reemplazo exacto de auditoría, no aplicado a `LV.cs`. La rama PR #4 continúa siendo de auditoría; no se cambió gameplay. La sustitución solo debe pasar a código en la fase de migración controlada, junto con las pruebas de paridad anteriores.
