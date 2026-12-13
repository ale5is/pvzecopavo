# Referencia funcional de flujos y conexiones del proyecto PvZ

## Para qué sirve este documento

Esta referencia conecta los hallazgos de código con los mapas generados por el auditor. El objetivo es que la reconstrucción de escenas y módulos se haga con dependencias visibles y no por intuición. Los informes CSV son el índice exhaustivo consultable por ruta, método, objeto, GUID y fileID; este documento resume los flujos centrales comprobados directamente en código.

## Evidencia y cobertura del último escaneo

Ejecución estática: [run 49039567034](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034), conclusión success, head del escaneo ad4522727003e57ac0890ec816418d319ea32e4f. Artefacto: [pvz-static-full-project-audit](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034/artifacts/16644727009), ID 16644727009, SHA-256 690bd143d2689de3cd7e11862c5cbdfcd5f602febf79fc7ba264029e0146a264.

Informes nuevos:
- 17-script-method-reference-map.csv: 3.611 declaraciones de método aproximadas en 472 scripts. Registra firma, clase contenedora aproximada, línea, dependencias singleton, búsquedas de componentes, llamadas de tipo, dispatch por string, coroutines, red, Animator y persistencia.
- 18-script-dependency-edges.csv: 4.874 aristas heurísticas entre scripts: 1.326 referencias singleton, 177 búsquedas de componentes, 176 llamadas estáticas y 3.195 menciones de tipo. 304 scripts origen y 383 scripts destino participan en estas aristas.
- 19-scene-object-script-map.csv: 4.966 filas de objeto/componente para las dos escenas, con raíz, padre, profundidad, componente y script.
- 20-prefab-script-usage.csv: 983 componentes MonoBehaviour indexados en 226 prefabs, con GUID y ruta cuando se resuelve dentro de Assets.
- 21-script-scene-prefab-crossref.csv: matriz de los 472 scripts con conteo y lista de escenas/prefabs donde están adjuntos.
- 28-script-migration-catalog.csv: catálogo unificado de 472 scripts que cruza área/riesgos/dirección propuesta con todas las escenas y prefabs donde se adjuntan; validado 472/472 contra los informes 16 y 21.

Cobertura de escenas en el mapa:
- Boot: 12 GameObjects, 3 raíces, 1 script propio adjunto (BootLoader).
- level0: 1.621 GameObjects, 29 raíces y 114 scripts propios adjuntos.
- El índice de cruce encuentra 115 scripts usados directamente en escenas y 206 usados en prefabs. Muchos scripts son instanciados por código, eventos, recursos o herencia y no aparecen adjuntos a una escena; eso no los convierte en código muerto.

**Límite:** las 3.611 firmas y 4.883 aristas son análisis estático por patrones. No resuelven de forma completa dispatch virtual, overloads, interfaces, delegates, reflection, SendMessage, llamadas de Unity serializadas ni creación dinámica. Los archivos 17–21 sirven para localizar relaciones, no para borrar código automáticamente.

## Flujos funcionales comprobados en fuentes

### 1. Arranque y carga de perfil

**Ruta actual**
1. Build Settings inicia Assets/Scenes/Boot.unity.
2. BootLoader.Start marca su GameObject con DontDestroyOnLoad, carga level0 de forma asíncrona y muestra progreso de escena.
3. Al terminar la carga, BootLoader espera hasta 10 segundos a que aparezca GameManager.Instance.
4. Después espera a GameManager.IsStartupReady y traduce StartupProgress al tramo final de la barra; al completar destruye su propio GameObject.
5. GameManager.InitializeStartup carga settings, intenta el último perfil, busca un perfil disponible, crea estado vacío si no hay perfil, selecciona la serie de niveles y carga estadísticas/logros. Publica IsStartupReady y el progreso para BootLoader y la UI de selección.

**Dependencias que deben migrarse juntas**
- BootLoader ↔ GameManager.Instance / IsStartupReady / StartupProgress.
- GameManager ↔ UserSave / SettingSave / StatsAndAcvSave / LvSeries.
- GameManager ↔ ChooseSave / PlayerManager / StartSceneManager / UIManager / AudioManager / StatsManager / AcvmentManager.
- Perfil activo ↔ rutas de guardado y contenido personalizado.

**Regla de reconstrucción:** CoreServices debe existir antes de mostrar Frontend, o el nuevo Bootstrap debe preservar el mismo contrato de espera. No dejar un BootLoader esperando un manager que solo se crea en una escena que ya no se carga.

### 2. Frontend, selección de mapa y navegación

- StartSceneManager actualiza disponibilidad visual de Store y Almanac según el perfil, y coordina animaciones del fondo y cambio de usuario.
- SelectMap selecciona MapStoneBase, actualiza sprite/bloqueo y consulta GameManager.LoadLvInfo; luego pide a LevelSelector cargar el último nivel.
- CustomScence es una fachada de navegación que abre/cierra el panel de mapas personalizados y el panel de niveles personalizados.
- Los objetos de Frontend no son una escena separada hoy: están mezclados en level0 con Managers, red y gameplay.

**Destino:** Frontend + subpantallas aditivas de Store/Almanac/Logros/CustomContent. Las vistas solicitan acciones a Application; no deben ser propietarias de datos de perfil ni de reglas de batalla.

### 3. Crear y arrancar una partida

**Ruta de orquestación**
1. LVManager.StartGame rechaza inicio duplicado o una partida ya activa, comprueba GameManager y datos de cliente, bloquea el estado de inicio, detiene coroutines anteriores y cierra selectores/paneles.
2. Prepara el BattleUI y lanza StartGameRoutine.
3. LVManager.StartLv verifica los servicios esenciales (GameManager, LV, SpectatorList, MapManager, CameraControl; luego UIManager, FlagMeter y SeedBank) y espera que BattleUI esté listo.
4. MapManager.CreateMap resuelve prefabs por MapType, instancia MapBase, registra mapas y llama BaseInitMap solo en los mapas creados en esa invocación.
5. LVManager continúa inicializando sesión, modo, jugadores, cartas, estado de nivel y flujo de oleadas.
6. LVManager.RunLv inicia el tiempo/estado de la oleada. En cliente remoto no ejecuta el spawn autoritativo; el servidor controla la progresión.
7. LVManager.NextWave obtiene pesos por mapa, determina Big Wave, notifica a la red desde servidor, dispara efectos y crea zombis fijos/aleatorios mediante ZombieManager.

**Dependencias de mundo**
- LVManager ↔ LV / GameManager / MapManager / CameraControl / UIManager / FlagMeter / SeedBank / SpectatorList / PlayerManager.
- MapManager ↔ MapBase / Grid / PlantManager / ZombieManager / LV / LvItemManager.
- ZombieManager ↔ MapManager / LV / GameManager / PoolManager / OnlineNetworkServer / PvPSelector / LVManager / SeedBank.
- HUD ↔ LVManager y estado de sesión; no debe convertirse en dueño de oleadas ni autoridad.

### 3.1. Cambio de mapa durante una partida

**Ruta actual**
1. `GoOtherMap.Update` escucha las teclas 2/3 mientras el chat no está abierto; `LoadInit` construye `MapIds` y muestra los botones según la cantidad de mapas.
2. `GoOtherYard` o `GoOtherYard2` llama a `CameraControl.GoOtherYard` para cambiar el destino, actualiza sprites/orden de `MapIds` y reinicia el estado visual del mapa.
3. Registra `StatsEnum.ChangeMapNum`, restablece el audio y ejecuta el fundido solo si `SetPanel.isOpenMapFade` está habilitado.
4. En online actualiza el icono de mapa del jugador en `BattlePlayerList`; en cliente construye `PlayerMap` y lo envía al host; en host actualiza el estado autoritativo mediante `OnlineNetworkServer.ChangeMap`.

**Riesgos concretos**
- `GoOtherYard` registra estadísticas por `GameManager.Instance.StatsManager`, referencia serializada que existe aunque StatisticsPage esté inactiva.
- `GoOtherYard2` usa `StatsManager.Instance` sin null guard. `StatsManager` vive en `Canvas/MoreOption/StatisticsPage`, fuera del warmup de `Canvas/Battle`; si el usuario no abrió Statistics, su `Awake` puede no haberse ejecutado. Probar el cambio al tercer mapa desde una partida nueva sin abrir esa página.
- `FadeEffPanel` está inactivo y fuera del warmup; el flag `isOpenMapFade` está serializado en false y no tiene setter de código encontrado. Si se habilita, `GoOtherMap` invoca `FadeEffPanel.Instance.FadeIn()` sin guard. Mantener la opción deshabilitada hasta inicializar el servicio o proteger la llamada.
- La migración debe conservar el orden de mapas, posición de cámara, actualización del sprite del jugador, payload `PlayerMap`, autoridad host/cliente y contador de cambios.

**Destino:** `WorldMapTravelService` (selección de destino, validación y actualización autoritativa), `MapTravelPresenter` (botones/sprites) y `CameraRig` (movimiento/encuadre). No dejar el movimiento de cámara como autoridad del estado de red.

### 4. Selección y colocación de plantas

**Ruta principal**
1. SeedBank mantiene selección, cartas, cooldown, coste, validación y confirmación.
2. CheckPlant y sus validadores buscan una Grid y aplican reglas de modo/terreno/equipo.
3. PlantConfirm comprueba planta, grid y managers esenciales.
4. Si se trata de Imitater (SPcode == 2), crea el componente de reemplazo, copia información y conserva identidad online antes de retirar la instancia temporal.
5. Solo después de crear correctamente la instancia final publica el spawn autoritativo si corresponde.
6. La confirmación registra la planta en el mundo/grid/manager y aplica el coste/actualización de recursos según el flujo correspondiente.

**Riesgos que deben cubrirse**
- Confirmación como transacción: ninguna planta parcial, coste cobrado o mensaje online si falló la creación/reemplazo.
- La Grid debe pertenecer a un MapBase activo.
- En PvP se debe validar PvPSelector antes de efectos laterales.
- Mantener identidad OnlineId y orden de replicación.
- Preservar plantas portadoras/protectoras, imitadores, terreno, agua/hielo, macetas, tumbas, cráteres y reglas de modos especiales.

**Destino:** PlantPlacementService/UseCase + PlantRegistry/Factory + PlantState; SeedBank queda como Presenter/adaptador hasta migrar todas sus referencias.

### 5. Zombis: spawn, movimiento, combate y muerte

- SeedBank.ZombieConfirm valida zombis, grid y managers, obtiene el coste si no fue pasado, asigna jugador y delega la creación/registro en ZombieManager.UpdateZombie.
- En PvP consulta el equipo y ajusta el comportamiento; luego actualiza el recurso del jugador.
- ZombieManager resuelve prefab/tipo/peso, crea o recupera instancia, posiciona/actualiza el zombi y conserva registros y consultas por línea/distancia.
- ZombieBase gobierna init, movimiento, agua, escalera, ataque, daño, estados alterados, eventos de animación, sincronización y muerte.
- ZombieBase.Dead detiene coroutines, deshabilita collider, avisa al manager, puede soltar moneda y espera el delay de muerte.
- ZombieBase.ReturnToPool devuelve al pool por prefab configurado; si el prefab o PoolManager no existe, desactiva y destruye la instancia.

**Destino:** ZombieFactory + ZombieRegistry + Movement/Combat/Status controllers + AnimationPresenter + NetworkAdapter. No separar las variantes heredadas hasta documentar overrides y campos mutables por subclase.

### 6. Red: host, cliente, mensajes y autoridad

**Cliente**
- OnlineNetworkClient.JoinGame verifica perfil/estado, configura UnityTransport, prepara conexión, registra callbacks y llama NetworkManager.StartClient.
- SendMsg serializa tipo1/tipo2/contenido. Si el proceso es host (manager.IsServer) invoca directamente OnlineNetworkServer.ReceiveClientMessage; si es cliente remoto, envía Named Message al ServerClientId.
- ReceiveMessage acepta mensajes únicamente si el emisor es ServerClientId, limita el tamaño UTF-8 y despacha a ProcessMessage.

**Servidor**
- OnlineNetworkServer.ReceiveClientMessage requiere IsServer, server abierto y manager válido; rechaza clientIds que ya no estén conectados.
- HandleClientMessage aplica asociación de jugador y rate limits antes del procesamiento.
- ProcessGameMessage despacha por tipo a handlers de planta, herramientas, soles, mapas, selección y otros comandos; cada handler debe validar payload, identidad, fase de partida y reglas de mundo.
- El servidor sigue siendo autoridad de plantas, zombis, recursos, cooldown, herramientas, ítems, chat y estado de sesión.

**Destino:** MultiplayerSession con TransportAdapter, Protocol/DTO, Authentication/Session, RateLimiter, ServerAuthorityHandlers, Replication y Chat. Mantener números de mensaje y DTO hasta que exista protocolo versionado y pruebas host/cliente/reconexión.

### 7. Guardado y contenido personalizado

- GameManager contiene lectura/escritura de perfil, normalización de datos, settings, estadísticas, selección de serie y carga/guardado de mapas y niveles personalizados.
- El guardado actual escribe JSON cifrado y utiliza escritura temporal/backup y recuperación; los nombres de campos serializados son contratos.
- Los archivos de contenido personalizado se descubren desde rutas administradas, incluyendo config, backup y extensiones legacy; no se deben mover ni renombrar sin migración.

**Destino:** ProfileRepository + SaveSchemaMigrator + SettingsRepository + StatsRepository + CustomMapRepository + CustomLevelRepository. GameManager permanece como fachada de compatibilidad hasta migrar todos los consumidores.

### 8. Pooling y reinicialización

- PoolManager mantiene objetos por prefab y ofrece GetObj/PushObj/ClearPool.
- PlantBase y ZombieBase tienen ciclos de inicialización/reinicio específicos que limpian estados de la vida anterior.
- Las devoluciones al pool pueden interactuar con OnDisable, coroutines, invokes, AnimationEvents, callbacks de red y efectos.

**Destino:** PoolRegistry + PooledObjectLifecycle + reset explícito por tipo. No centralizar un reset genérico que desconozca los campos propios de cada variante.

## Mapa actual de raíces de level0 y destino inicial

| Raíz actual | Contenido/función visible | Destino propuesto |
|---|---|---|
| Managers | PlayerManager, PlantManager, ZombieManager, LVManager, LV, SkyManager, NormalSprite, LvItemManager, LV2 | GameplayWorld + Application |
| GameManager | GameManager + ChooseSave | CoreServices (GameManager fachada temporal) |
| Canvas | UIManager, MultiplayerUI y jerarquía de vistas | Frontend / GameplayHUD / Multiplayer UI, según objeto |
| ServerOnlineManager | NetworkManager, UnityTransport, UnityServicesInitializer | MultiplayerSession |
| ServerOnlineHost | NetworkObject + OnlineNetworkServer | MultiplayerSession/Server |
| ServerOnlineClient | OnlineNetworkClient | MultiplayerSession/Client |
| AudioManager | AudioSource + AudioManager | CoreServices/Audio |
| MapManager | MapManager | GameplayWorld/Map |
| StartScenes | StartSceneManager y navegación | Frontend |
| CustomScence | paneles editor mapas/niveles | CustomContent |
| AlmanacScence | almanaque | MetaScreens/Almanac |
| StoreScence | tienda | MetaScreens/Store |
| AcvmentScence | logros | MetaScreens/Achievements |
| AwardScene | recompensas/resultado | MetaScreens/Results |
| MultiplayerScene | UI/escena visual multijugador | Frontend/Multiplayer UI |
| GobalLight | iluminación global de gameplay | GameplayWorld/Lighting |
| SwfManager | runtime SWF | Infrastructure/Rendering |
| Main Camera | CameraControl y componentes de cámara | GameplayWorld/Camera, con cámara UI separada si la jerarquía lo requiere |

El informe 19-scene-object-script-map.csv contiene los objetos hijos exactos y su profundidad. Esta tabla no sustituye la revisión de cada hijo ni autoriza a mover raíces enteras sin analizar referencias cruzadas.

## Decisión de implementación

No crear aún escenas nuevas ni mover objetos. Primero:
1. clasificar las 200 incidencias Missing Script, las referencias perdidas y los 3 prefabs que Unity no pudo abrir;
2. revisar los 4.874 edges y separar dependencia real de mención textual;
3. convertir cada flujo anterior en pruebas de equivalencia;
4. asignar cada objeto/asset a su escena destino;
5. introducir fachadas/adaptadores y mover un módulo por vez.

Cuando cada referencia tenga origen, destino, dueño de ciclo de vida y prueba, recién entonces se construye la nueva estructura de escenas.


## Recuperación de los Missing Script de gameplay: Light2D identificado

La comparación directa de YAML de los prefabs actuales con la revisión histórica beta (commit 023951e654a84e665f465b66338d05c6011eaf2e), y con prefabs que conservan luces válidas, identifica el mismo caso en los cinco componentes Missing Script de gameplay:

- GUID actual no resuelto: c88ab7b37c4f350242674d2efd621c19.
- El bloque serializado contiene los campos propios de URP Light2D (m_LightType, m_BlendStyleIndex, m_FalloffIntensity, m_Color, m_Intensity, m_ApplyToSortingLayers, m_Vertices, etc.).
- GUID de Light2D que aparece en la versión histórica y en componentes actuales válidos: 073797afb82c5a1438f328866b10b3f0.
- Prefabs: Star (1), Zombie_jackson (2), RhombusPortal (1), SquarePortal (1).
- La referencia histórica conserva el mismo fileID de componente en cada prefab; solo cambia el GUID del script.

Esto explica tres referencias perdidas que el Editor encontró:
- Star.cs declara public Light2D light2 y la inicializa/activa en Init.
- JacksonZombie.cs declara public Light2D SpotLight y CircleLight y las cambia de color en StartSpotlight.
- Los fileID referenciados por esos campos corresponden a los componentes Light2D cuyo GUID actual es c88ab....

**Reemplazo preparado para el lote de integridad:** restaurar el GUID del script de esos cinco componentes a 073797afb82c5a1438f328866b10b3f0 manteniendo sus fileIDs y todos los campos serializados, y luego abrir los cuatro prefabs en Unity para confirmar que el Editor los reconoce como Light2D y que los tres campos serializados vuelven a resolver. No se aplicó todavía ningún cambio al prefab. La equivalencia de GUID/estructura está respaldada por la revisión histórica y los prefabs de referencia; la validación final debe ser Unity Editor y prueba visual.

El cuarto missing-object-reference es independiente: level0.unity → New/Zombie_boss.fla._Stage_ → FTRuntime.SwfClip._clip apunta al GUID de asset e30b2d486f58dfc4f80a90d78687a533, que no se encuentra dentro de Assets. El objeto está inactivo, pero no se debe borrar por eso. El componente SwfClip usa la secuencia spawn; el asset de clip debe recuperarse por GUID/historial o reconstruirse desde la fuente Flash original con equivalencia visual. La referencia ya estaba ausente en la revisión beta 023951e; no hay evidencia actual para inventar un reemplazo.


### Sexto componente Light2D y discrepancia de carga de prefabs

El inventario YAML completo encuentra **seis** componentes con GUID c88ab... (no cinco): Star (1), Zombie_jackson (2), RhombusPortal (1), SquarePortal (1) y Zombie_digger (1). El auditor de Unity confirmó cinco Missing Script en los cuatro primeros prefabs; Zombie_digger es uno de los tres prefabs que no pudo abrir, por lo que su componente Light 2D es un candidato adicional aún no confirmado por PrefabUtility. La versión histórica de Zombie_digger también usaba el GUID válido 073797... para Light2D.

Unity Editor registró que EFObj, Heronsbill y Zombie_digger no se pueden cargar porque detecta dos GameObjects raíz. El índice YAML actual/histórico identifica un único Transform raíz visible en cada archivo. La causa de código está identificada: `FTRuntime.SwfClip` y `SwfClipController` están marcados `ExecuteInEditMode`; sus `OnEnable()` llaman `SwfManager.GetInstance(true)`, que crea `new GameObject("SwfManager")` si no existe singleton en la escena aislada. `ProjectAuditRunner` instala ahora un singleton SWF temporal inactivo en una escena auxiliar para evitar esa segunda raíz sin modificar los prefabs/runtime. El run 49029333543, attempt 2, falló antes del recorrido por `InvalidOperationException` al intentar crear una escena aditiva sobre la escena untitled/unsaved de Batch Mode. El runner se corrigió para usar `NewSceneMode.Single` en ese caso y conservar aditivo cuando la escena previa tiene path. La validación de 250/250 sigue pendiente de attempt 3.

El alcance confirmado de Missing Script en los 247 prefabs que sí abrió Unity es 200 (195 DebugUI + 5 Light2D); el inventario estático añade el sexto Light2D potencial en Zombie_digger, dentro de un prefab no inspeccionado. No sumar ese sexto como Missing Script confirmado hasta que Unity pueda cargar el prefab.

**Reemplazo puntual preparado (no aplicado en esta auditoría):**

En `Assets/Scripts/01_Gameplay/World/GoOtherMap.cs`, dentro de `GoOtherYard2()`, sustituir:

```csharp
StatsManager.Instance.AddStatsNum(StatsEnum.ChangeMapNum);
```

por:

```csharp
if (GameManager.Instance != null && GameManager.Instance.StatsManager != null)
{
    GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ChangeMapNum);
}
```

La escena ya asigna `GameManager.StatsManager` al componente de `Canvas/MoreOption/StatisticsPage` (fileID 5721). La referencia serializada existe aunque el objeto esté inactivo; así se evita depender de que el usuario haya abierto la página para inicializar `StatsManager.Instance`. Para el fundido, sustituir el acceso directo `FadeEffPanel.Instance.FadeIn()` por una comprobación explícita de instancia mientras `FadeEffPanel` siga siendo opcional/inactivo. Aplicar estos cambios en el lote de migración y cubrir mapa 2/3 con pruebas.

### 3.2. Estadísticas: servicio de datos frente a página inactiva

`StatsManager` está adjunto a `Canvas/MoreOption/StatisticsPage`, que inicia inactiva y no se activa durante el warmup de Battle. Su `Awake` asigna el singleton `StatsManager.Instance`; `GameManager.StatsManager` sí está enlazado por serialización (fileID 5721) y puede recibir llamadas aunque la vista esté inactiva.

Siete llamadas no protegidas dependen hoy de `StatsManager.Instance`: `Shovel.Update` (línea 134), tres ramas de `SeedBank.SetGridInfo` (2143/2168/2194), `GoOtherMap.GoOtherYard2` (124), `Magnetshroom.GetIron` (97) y `GoldMagnet.GetIron` (140). Si el usuario no abrió Statistics, estas rutas pueden acceder a null. Otros consumidores (`Sun`, `Vase`, `AcvmentManager`, `LVManager`, `LawnMower`, `StoreGoods`) ya usan guardas.

**Destino de arquitectura:** separar `StatsService` (mutaciones/persistencia, siempre inicializado por CoreServices) de `StatisticsPageView` (ScrollView, filas y navegación). Como parche de migración, unificar las siete llamadas en `GameManager.TryAddStat(StatsEnum, amount)` o en la referencia serializada `GameManager.Instance.StatsManager` con guardas. Probar todos los eventos desde una partida nueva sin abrir MoreOption/Statistics y confirmar que cada contador se suma una sola vez.

**Parche exacto para las dos rutas de mapa (preparado, no aplicado):**

En `GoOtherYard()` y `GoOtherYard2()`, sustituir la escritura de estadísticas por la referencia serializada segura:

```csharp
if (GameManager.Instance != null && GameManager.Instance.StatsManager != null)
{
    GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ChangeMapNum);
}
```

En ambos métodos, mantener el flag de UI pero no depender de un singleton inactivo:

```csharp
if (UIManager.Instance != null &&
    UIManager.Instance.SetPanel != null &&
    UIManager.Instance.SetPanel.isOpenMapFade &&
    FadeEffPanel.Instance != null)
{
    FadeEffPanel.Instance.FadeIn();
}
```

Si el diseño exige que `isOpenMapFade=true` siempre produzca transición, el servicio de fade debe pasar a bootstrap explícito y la ausencia debe ser un error de inicialización visible; no crear silenciosamente el panel desde `GoOtherMap`. El guard mostrado es el comportamiento seguro para el estado actual, donde el flag está desactivado por defecto.
### Conteos reconciliados con el último artefacto (run 49043809338)

El artefacto actual confirma 3.611 filas de métodos en el informe 17, 4.883 aristas en el 18, 4.966 filas objeto/componente/script en el 19, 983 adjuntos de scripts a prefabs en el 20, 472 scripts en el cruce 21, 2.152 campos serializados candidatos en el 22, 2.237 callsites públicos/protegidos en el 23, 449 declaraciones de herencia en el 24, 38 candidatos frame en el 25, 195 mapeos DebugUI en el 27 y 472 filas del catálogo de migración 28. Estos números reemplazan los conteos aproximados anteriores cuando difieran.