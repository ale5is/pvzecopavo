# Auditoría arquitectónica y plan de refactorización

## Estado
- Rama: refactor/architecture-audit.
- Base: repair/sun-coin-shader-animation-audit.
- main intacta. Sin compilación ni ejecución Unity.
- Esta entrega documenta hechos y estrategia; no declara código muerto ni borra scripts.

## Inventario confirmado
- Rama de código base auditada: 471 archivos C# (470 runtime y 1 bajo Editor). La rama del PR añade además `Assets/Editor/ProjectAuditRunner.cs`, por lo que su head contiene un script de auditoría adicional; no se cuenta como gameplay.
- 416 clips .anim; 155 controladores Animator; 250 prefabs.
- 58 shaders y 155 materiales `.mat` en el proyecto completo (el subconjunto `Assets/Material` no representa todos los materiales: también hay materiales generados bajo `Assets/Resources/materials/generated` y otros directorios).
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

## Auditoría automatizada de assets y referencias

Se añadió `Assets/Editor/ProjectAuditRunner.cs`, herramienta de Editor de solo lectura accesible desde `Tools > PvZ > Run Full Project Audit (Read Only)` y mediante `-executeMethod ProjectAuditRunner.RunBatch`. Genera `AuditReports/` fuera de `Assets`, con índice de clases/métodos/callbacks y llamadas por script, strings de contratos, AnimationEvents y curvas, estados/transiciones/blend trees/overrides de Animator, jerarquías y componentes de prefabs/escenas, referencias serializadas, UnityEvents, materiales y patrones de código shader. No modifica assets.

Se añadió `.github/workflows/pvz-project-audit.yml` para ejecutar ese análisis en Unity 2022.3.62f3 y adjuntar los CSV/Markdown como artefacto, sin invocar los métodos BuildCI ni generar un APK/EXE del juego. Requiere el secreto `UNITY_LICENSE`.

**Ejecución comprobada:** run `49026620118` arrancó y completó el checkout, pero falló intencionalmente en el paso previo al Editor porque el secreto `UNITY_LICENSE` está vacío/no está configurado. La ejecución de Unity, la generación de informes y la subida de artefactos quedaron omitidas. No se puede considerar ejecutada la auditoría de assets hasta configurar ese secreto y obtener un run exitoso.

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


## Desglose completo del inventario C# y zonas de mayor acoplamiento

El árbol recursivo de la rama base se volvió a consultar y devuelve 471 archivos .cs (sin truncamiento). Distribución por área:

| Área | Scripts | Observación arquitectónica |
|---|---:|---|
| 00_Core | 31 | Singleton global, arranque, entrada, rendimiento, audio y managers. |
| 01_Gameplay/Plants | 68 | Base de plantas, 60+ implementaciones/soportes y adaptadores de animación. |
| 01_Gameplay/Zombies | 64 | Base de zombis, variantes y adaptadores de eventos. |
| 01_Gameplay/World | 49 | Mapas, grids, clima, niveles, oleadas, terreno y contenido custom. |
| 01_Gameplay/CombatEffects | 46 | Proyectiles, partículas, efectos de combate y objetos auxiliares. |
| 02_StartScene | 24 | Menús, selección, tienda, almanaque y navegación. |
| 03_Multiplayer | 81 | 48 DTO/mensajes, 9 OnlineNetcode, LAN/local, lobby, PvP, jugadores y reconexión. |
| 04_Save/Models | 9 | Modelos persistidos que requieren compatibilidad JSON. |
| 05_UI | 36 | SeedBank, cartas, paneles, navegación y presentación. |
| 06_Types | 37 | Enums y tipos de dominio usados por gameplay, red y guardado. |
| 07_Framework/FTRuntime | 22 | Runtime de animación/recursos SWF. |
| 08_Framework, 09_Framework, 99_Meta y Assets/Editor | 4 | Adaptadores, metadata y tooling de build/validación. |

### Archivos que requieren tratamiento especial
- LV.cs: 304.573 bytes, 13.156 líneas, 141 métodos y 125 métodos de definición de nivel con nombres LV####. No es simplemente un manager sobredimensionado: contiene una gran cantidad de contenido/procedimientos de niveles. No dividirlo por tamaño ni convertirlo en ScriptableObjects sin inventariar primero cada nivel, sus IDs, orden, callbacks y compatibilidad con partidas guardadas.
- LVManager.cs: 87.650 bytes; ciclo de partida, inicio, oleadas, reinicio, victoria/derrota y transiciones. Separar estado de sesión, orquestación de oleadas y presentación solo después de fijar los contratos de orden y coroutines.
- ZombieManager.cs: 80.375 bytes; fábrica/spawn, pooling, sincronización y operaciones sobre entidades. Separar fábrica, lifecycle/pool y adaptador de red manteniendo las rutas host/cliente.
- OnlineNetworkServer.cs: 72.686 bytes; transporte/recepción, identidad, autenticación, rate limiting, validación, protocolo, gameplay autoritativo, chat y reconexión. Es el límite de confianza del servidor; no mover validaciones a UI ni al cliente.
- ZombieBase.cs: 72.008 bytes; locomoción, combate, estados, animación, daño, equipamiento, agua, red y muerte.
- SeedBank.cs: 71.377 bytes; selección/UI, cooldown, validación de reglas, confirmación, consumo de recursos y sincronización.
- GameManager.cs: 65.674 bytes; perfiles, guardado, ajustes, estadísticas, configuración y ciclo de inicio.
- PlantBase.cs: 49.981 bytes; estado, colocación, daño, animación, efectos, estados alterados y contratos de herencia.
- OnlineNetworkClient.cs: 47.283 bytes; conexión, Relay, callbacks, parseo, dispatch de mensajes, sincronización de entidades, chat y reconexión.

Los tamaños se obtuvieron del árbol Git y los recuentos de LV.cs de su contenido. Son indicadores de riesgo y de volumen de contenido, no prueba de duplicación ni de código muerto.

## Resultado de revisión adicional: límite de confianza de colocación online

La ruta de servidor PlacePlant/PlaceZombie valida valores finitos, existencia de carta seleccionada/cooldown y reglas de la Grid. Sin embargo, convierte la posición recibida con MapManager.GetGridByWorldPos(Vector2), que selecciona el mapa más cercano y después la Grid más cercana sin comprobar que la posición original esté dentro del mapa ni imponer distancia máxima. La matriz R-13 documenta este riesgo y la corrección segura: validar en el servidor el mapa y la distancia antes de resolver la Grid, sin cambiar globalmente la API usada por UI y gameplay local.

### Controles positivos confirmados en el servidor
- Los mensajes de juego tienen límite de frecuencia por conexión (90 por segundo); autenticación/conexión y chat tienen ventanas separadas.
- El chat limita el tamaño del payload y la frecuencia.
- El servidor valida que el remitente siga conectado, que exista una identidad aceptada, que la versión coincida y que los nombres no estén vacíos, excedan longitud o contengan caracteres de control.
- La validación de jugador incluye contraseña, capacidad, estado de partida, configuración de comandos y código de reconexión.
- La colocación valida que la carta esté seleccionada y no esté en cooldown; el servidor crea y confirma la entidad en su lado autoritativo.

Estos controles no eliminan R-13: una coordenada finita pero fuera del tablero pasa la validación numérica y se convierte en una Grid por búsqueda de vecino más cercano.

## Estado de cierre de la auditoría estática

La revisión ha ampliado la cobertura a los contratos de guardado, la ruta autoritativa de colocación online, los principales managers, el contenido de niveles y los callbacks de animación. Aun así, no se declara terminada la auditoría integral de los assets: la matriz conserva explícitamente como pendientes el barrido de los 416 clips y sus 155 controladores, el grafo completo de GUID/fileID de los 250 prefabs, el árbol Transform/componente de las 1.621 instancias de level0, todos los consumidores de las APIs espaciales y la verificación Editor/Play Mode. No es seguro llamar a esos puntos “auditados” solo por haber contado sus archivos.

La fase de auditoría solo puede cerrarse cuando esos inventarios estén cruzados, los riesgos tengan responsable/decisión y los tests de regresión estén definidos. El cierre estático no equivale a certificación funcional: los casos que requieren Unity deben permanecer marcados como pendientes de validación, sin simular una ejecución que no se realizó.


## Resultado de la auditoría estática de assets

El workflow estático sin licencia Unity completó en run 49027843276. Artefactos CSV/Markdown: 472 scripts en el head del PR (471 del proyecto base + ProjectAuditRunner), 416 clips, 155 controllers, 250 prefabs, 58 shaders, 155 materiales, 4.060 GameObjects de prefabs y 14.367 componentes. Las escenas suman 1.633 GameObjects y 32 raíces.

Se indexaron 427 AnimationEvents; todos los nombres encuentran al menos un candidato de método C#. Se resolvieron 167 de 187 UnityEvents contra un método del script destino, 19 corresponden a componentes de DebugUI de URP externos a Assets y uno no encuentra método: ConfirmPassword del botón Confirm de level0.unity apunta al componente UIManager del Canvas, pero UIManager.cs no declara ese método.

Los seis estados New State sin Motion en seis controllers son estados por defecto; se dejan como puntos de comprobación, no como errores confirmados. Los 1.709 GUIDs de scripts que no se resuelven dentro de Assets se agrupan en 41 GUID y parecen incluir scripts de paquetes Unity/UI/TMP/URP; no se etiquetan como Missing Script sin resolución del PackageCache.

El artefacto final del run 49027949881 contiene el detalle de referencias, scripts, eventos, componentes, jerarquía, shaders y materiales. Se registraron 3.054 callsites estáticos y 524 búsquedas de componentes en 173 scripts. El inventario estático queda cubierto; no cierra validación funcional.


## Cierre ampliado de la revisión estática (12-12-2026)

Se completó el cruce estático de los artefactos que antes figuraban como pendientes. La ejecución del workflow `pvz-static-audit.yml` (run `49027949881`) validó y subió los informes: 472 scripts indexados, 3.054 callsites, 427 AnimationEvents (427 con al menos un candidato C#), 187 UnityEvents (167 método hallado en script destino, 19 externos de DebugUI/URP y 1 no resuelto), 17.304 referencias GUID, 0 GUID duplicados, 4.060 GameObjects de prefabs, 1.633 GameObjects de escenas y 14.367 componentes. Se generó también el desglose de controladores (442 referencias Motion y 6 estados New State sin Motion), materiales y shaders.

Los 1.962 GUID no resueltos dentro de Assets (84 GUID únicos) y los 1.709 GUID de scripts de componentes (41 GUID únicos) no se clasifican automáticamente como Missing: la auditoría no resuelve el PackageCache de Unity ni los assets externos. No borrar ni reasignar estas referencias por conteo.

El único UnityEvent interno que no encuentra método en su script destino es `ConfirmPassword`: `Assets/Scenes/level0.unity`, botón `Confirm`, target `UIManager` en `Canvas`. Queda registrado como R-15. Los seis estados Animator vacíos son estados por defecto `New State`; no se cambian sin comprobar el controller y el prefab receptor.

Se agregó `REFACTOR_EXECUTION_BLUEPRINT.md` con los reemplazos concretos por componente, las fachadas temporales para conservar APIs, el orden de integración, los contratos que no deben cambiar y los tests de aceptación por fase. La matriz de responsabilidades de scripts se puede reconstruir desde `AuditReports/01-script-index.csv` y `02-script-call-sites.csv` del artefacto del workflow; los conteos estáticos no se presentan como grafo semántico de ejecución.

**Estado preciso (corregido por la ejecución posterior):** la auditoría estática de scripts/assets/referencias quedó completada para el commit cubierto por su artefacto. El run anterior `49028159822` omitió Unity Editor por falta de `UNITY_LICENSE`, pero la ejecución posterior [49029333543](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543) sí ejecutó `ProjectAuditRunner.RunBatch` con Unity 2022.3.62f3 y generó los informes estructurales. Esa ejecución inicial cubrió 2/2 escenas y 247/250 prefabs; la pasada posterior attempt 3 cubrió 250/250 tras instalar el guard SWF temporal. No se ejecutaron EditMode/PlayMode, render, física, input real, save/load en runtime, pooling en ciclos reales, host/cliente, reconexión ni builds de Windows/Android. No se declara código muerto ni se integra el PR.


## Addendum: ejecución real de Unity Editor (12-12-2026)

La auditoría de Editor ya se ejecutó correctamente usando los secretos existentes en `ale5is/clickINTELINTE`, sin copiarlos ni exponerlos. Workflow [PvZ Unity Editor Audit](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543), run **49029333543**, job completado con `success`; Unity **2022.3.62f3** ejecutó `ProjectAuditRunner.RunBatch` y subió el artefacto `pvz-unity-editor-audit` (ID **16640288412**, SHA-256 `7a09fe5b9de0926b88fe14ea3abe76eba0a806f943c58937c220175748c4b380`). Fue una auditoría de solo lectura: no modificó assets y no produjo un EXE/APK del juego.

### Resultados de Editor confirmados
- Inventario Unity Editor actualizado: 472 MonoScripts, 416 AnimationClips, 155 AnimatorControllers, 250/250 prefabs, 165 objetos cargados como Material, 58 shaders y 2 escenas. El cruce confirma 155 archivos `.mat` + 10 assets de fuente/TMP expuestos como Material por AssetDatabase.
- **201 componentes Missing Script en 24 prefabs** en la pasada 250/250: 195 DebugUI y seis Light2D (Star 1, Zombie_jackson 2, RhombusPortal 1, SquarePortal 1, Zombie_digger 1). El mapa DebugUI está validado 195/195; el GUID URP 14.0.12 para los seis Light2D está identificado. La restauración no se ha aplicado.
- Los tres prefabs que inicialmente no se podían recorrer (`EFObj`, `Heronsbill`, `Zombie_digger`) se abrieron con el guard SWF temporal; la pasada final confirmó 250/250.
- Seis referencias de objeto serializadas no resuelven: `Star.light2`; `Zombie_jackson.SpotLight/CircleLight`; `Zombie_digger.HatLight`; y los clips `SwfClip._clip` de `Zombie_digger/Digger_rising_dirt` y `level0/New/Zombie_boss.fla._Stage_`.
- 170 UnityEvent persistentes fueron inspeccionados; uno no encuentra método público en el destino: `UIManager.ConfirmPassword`, botón `Confirm` en `Canvas/HostPassword/HostPassword/Confirm` de `level0.unity`. El comportamiento previsto sigue sin inferirse ni reasignarse.
- Los 427 AnimationEvents inspeccionados tienen al menos un nombre candidato C#; esto no demuestra receiver/overload válido ni ejecución real.

### Consecuencias para el plan
1. Antes de refactorizar UI, aplicar en un lote aislado los 195 GUID DebugUI ya mapeados en `Tools/debugui-script-guid-map.json`, conservando todos los fileID y campos serializados; importar en Unity y probar interacción/estilos. No asumir que son prescindibles por ser widgets de depuración.
2. Prioridad alta: restaurar el GUID URP 14.0.12 de los seis componentes Light2D manteniendo sus fileID/valores; deben volver a enlazarse `Star.light2`, `JacksonZombie.SpotLight/CircleLight` y `DiggerZombie.HatLight`. Recuperar por separado los dos `SwfClipAsset` originales (Zombie_boss y Zombie_digger); no asignar clips ni atlas parecidos.
3. Repetir manualmente el workflow Click Inteligente con el runner actual (gate estricto 250/250, reset de estado y upload `if: always()`). La causa de la raíz extra ya está resuelta por el guard SWF; no modificar jerarquías ni reparentar.
4. Recuperar el comportamiento de `ConfirmPassword` desde el flujo de contraseña, historial y referencias UI antes de tocar el UnityEvent.
5. Tras restaurar assets, ejecutar Unity Editor/Play Mode para comprobar las seis luces, los dos clips SWF, los 195 componentes DebugUI, UI, AnimationEvents, guardado, red y reconexión; luego repetir el auditor y clasificar cualquier Missing Script/referencia residual.

### Estado real
La auditoría estática y el recorrido Unity Editor 250/250 se completaron con éxito, pero el resultado **no es limpio**: 201 Missing Script, seis referencias perdidas y un UnityEvent no resuelto siguen abiertos. El auditor no ejecutó Play Mode ni pruebas funcionales de input, render, física, pooling, guardado, multijugador, reconexión o dispositivos. No se compiló un producto final de juego, no se modificó gameplay y el PR #4 sigue Draft/sin merge.

## Addendum: trazabilidad por método, escena y prefab (12-12-2026)

El auditor amplió el índice para preparar la reconstrucción de escenas:
- 3.611 declaraciones de método aproximadas en 472 scripts: AuditReports/17-script-method-reference-map.csv.
- 4.883 aristas heurísticas entre scripts (1.326 singleton, 177 component lookup, 176 static type call y 3.195 type reference): AuditReports/18-script-dependency-edges.csv.
- 4.966 filas de objetos/componentes por escena con raíz, padre, profundidad y script: AuditReports/19-scene-object-script-map.csv.
- 983 componentes MonoBehaviour en 226 prefabs: AuditReports/20-prefab-script-usage.csv.
- Matriz de cruce de los 472 scripts con instancias en escenas y prefabs: AuditReports/21-script-scene-prefab-crossref.csv.

Ejecución [49032006887](https://github.com/ale5is/pvzecopavo/actions/runs/49032006887) completada con éxito; artefacto [16641397005](https://github.com/ale5is/pvzecopavo/actions/runs/49032006887/artifacts/16641397005), SHA-256 c6a5cde9244a39ce8b75e7913ab18cf53b667da786ebab042a82190ecc4aeed9.

El mapa de escena confirma que Boot tiene 12 GameObjects/3 raíces y un script propio adjunto (BootLoader); level0 tiene 1.621 GameObjects/29 raíces y 114 scripts propios adjuntos. El índice de cruce marca 115 scripts adjuntos directamente a escenas y 206 a prefabs. La ausencia de un script en estos adjuntos no demuestra que esté sin uso: puede crearse dinámicamente o invocarse por eventos/reflexión/herencia.

Las aristas de dependencia son heurísticas de código, no un call graph semántico completo. La relación type-reference puede ser una mención de tipo sin llamada; component lookup y singleton son mejores indicadores pero también requieren confirmar contexto y ciclo de vida. No usar estas métricas para borrar scripts ni separar escenas automáticamente.

El diseño objetivo y los flujos comprobados están documentados en SCENE_REFACTOR_ARCHITECTURE_BLUEPRINT.md y FUNCTIONAL_FLOW_REFERENCE.md. No se han creado todavía escenas nuevas ni movido objetos.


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

El inventario YAML completo encuentra **seis** componentes con GUID c88ab... (no cinco): Star (1), Zombie_jackson (2), RhombusPortal (1), SquarePortal (1) y Zombie_digger (1). Unity Editor attempt 3 confirmó los seis Missing Script Light2D, incluido Zombie_digger, después de cargar los 250 prefabs. La versión histórica de Zombie_digger también usaba el GUID válido 073797... para Light2D.

Unity Editor registró que EFObj, Heronsbill y Zombie_digger no se pueden cargar porque detecta dos GameObjects raíz. El índice YAML actual/histórico identifica un único Transform raíz visible en cada archivo; por tanto existe una discrepancia entre el recorrido YAML y PrefabUtility que aún no está explicada. No combinar ni reparentar objetos a ciegas: capturar la jerarquía desde Unity Prefab Mode y determinar cuál es el segundo root que Unity está contando.

El alcance confirmado de Missing Script en los 247 prefabs que sí abrió Unity es 200 (195 DebugUI + 5 Light2D); el inventario estático añade el sexto Light2D potencial en Zombie_digger, dentro de un prefab no inspeccionado. No sumar ese sexto como Missing Script confirmado hasta que Unity pueda cargar el prefab.


### Addendum de cierre de preparación de GUID (12-12-2026)

La correspondencia de los 195 componentes DebugUI ya está completa y validada estáticamente: 195 filas mapeadas, cero GUID sintéticos sin correspondencia y cero discrepancias de conteo (run 49038159560). El reemplazo preparado toca exclusivamente `m_Script`; se conservan fileID, GameObject, campos, layout y eventos. Falta aplicar el lote y verificar importación/funcionamiento en Unity.

El GUID correcto de Light2D para los cinco componentes Missing Script de gameplay también está identificado por comparación histórica: `073797afb82c5a1438f328866b10b3f0`. El sexto componente en Zombie_digger está confirmado por Unity Editor. Ningún GUID se ha cambiado en prefabs todavía.

La inspección YAML de EFObj, Heronsbill y Zombie_digger confirma una raíz por archivo. La causa de la segunda raíz reportada por `LoadPrefabContents` quedó resuelta: los callbacks ExecuteInEditMode de SWF crean SwfManager cuando no existe singleton. El guard SWF temporal permitió 250/250 sin reparentar ni modificar assets.


### Catálogo unificado por script (informe 28)

El auditor genera ahora `28-script-migration-catalog.csv`: 472 filas (una por script), combinando área/responsabilidad, tamaño, métodos/callbacks aproximados, señales de riesgo y destino propuesto con las instancias exactas en escenas/prefabs. Validado en run [49039567034](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034), artefacto [16644727009](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034/artifacts/16644727009). Se verificó que las seis columnas de cruce y la dirección/área coinciden en 472/472 scripts con los informes 16 y 21. Este es el índice base para la migración individual de cada script; las relaciones dinámicas siguen sujetas a revisión manual.


## Actualización de cobertura del catálogo integral (13-12-2026)

El artefacto estático más reciente validado, run `49047890504`, contiene 29 informes y reconcilia el inventario:
- 472/472 scripts C# catalogados, incluidos 471 scripts de la rama base más `Assets/Editor/ProjectAuditRunner.cs`.
- 416 clips, 155 controllers, 250 prefabs, 2 escenas, 155 materiales, 58 shaders.
- 4.060 GameObjects de prefabs y 1.633 GameObjects de escenas en conjunto.
- Raíces: 3 en `Boot.unity` y 29 en `level0.unity` (32 en ambas escenas).
- 3.071 registros de callsites; 4.883 relaciones heurísticas de dependencia; 2.152 candidatos de campos serializados; 2.237 candidatos de llamadas a API públicas/protegidas; 449 declaraciones de herencia/interfaces; 38 candidatos de coste en callbacks de frame.
- 427 AnimationEvents con cero nombres sin candidato de método (esto no demuestra que el receptor concreto sea correcto).
- 17.304 referencias GUID serializadas; 84 GUID externos únicos sin resolver dentro de Assets; 0 GUID duplicados.
- 187 candidatos UnityEvent; un único destino/método sin coincidencia: `UIManager.ConfirmPassword`, ahora trazado en las secciones 37 y 42 de `ARCHITECTURE_AUDIT_CLOSURE.md`.

**Corrección de interpretación de conteos anteriores:** los valores 1.621 GameObjects/29 raíces corresponden solo a `level0.unity`; 1.633/32 es la suma de `Boot.unity` y `level0.unity`. No son cifras incompatibles.

El catálogo `28-script-migration-catalog.csv` contiene una fila por cada uno de los 472 scripts y cruza área, bytes, métodos aproximados, callbacks, reflexión, coroutines, pooling, red, consultas espaciales, Animator, persistencia, búsquedas de componentes, contratos de strings, instancias en escenas y prefabs, y dirección de refactor. Esto cierra el inventario de navegación, **no** la revisión semántica de cada método ni la validación funcional. El PR permanece Draft hasta completar esos cruces y las pruebas de Unity.


### Actualización del escáner de uso dinámico de shaders (13-12-2026)

Se agregó el informe 30 `30-shader-material-lookup-calls.csv` y se actualizó la validación CI a 30 reportes. El escáner busca `Shader.Find`, `Resources.Load` de Shader/Material, `Resources.LoadAll<Shader>`, Addressables y AssetBundle. El run [49092627317](https://github.com/ale5is/pvzecopavo/actions/runs/49092627317) terminó `success`: 0 lookups runtime y 2 llamadas Editor desde `ProjectAuditRunner`. El GUID de `FogMaterial.mat` no aparece en ninguna referencia de asset.

Esto permite clasificar `RollingFog`, `LitPlantShader` y cinco variantes TMP bloqueantes como sin uso runtime demostrado; no se eliminan por ahora. Los dos shaders bloqueantes con material y uso de escena/prefab confirmado son `CausticEffect` y `LitPlantShader2`. El resto de shaders activos de UI/TMP/SWF siguen en categoría REVIEW, y los clips FlashTools ausentes impiden certificar el subsistema SWF.
