# Cierre de auditoría arquitectónica — matriz de contratos y pendientes funcionales

Fecha: 2026-12-12  
Rama: `refactor/architecture-audit`  
PR: #4, Draft; no merge.  
Base runtime: `repair/sun-coin-shader-animation-audit`.  
Propósito: dejar una guía ejecutable para factorizar el proyecto sin perder referencias Unity, contratos de datos, autoridad de red ni comportamiento.

## 1. Alcance de la pasada ampliada

Se extendió `Tools/audit_static.py` para generar además de los informes 01–21:

| Informe | Contenido | Uso |
|---|---|---|
| 22 | Candidatos de campos serializados Unity: campos públicos, SerializeField y SerializeReference; excluye NonSerialized | Saber qué campos no se pueden renombrar/mover sin migración |
| 23 | Métodos public/protected y callsites textuales candidatos | Encontrar consumidores antes de cambiar APIs |
| 24 | Clases, structs e interfaces y sus bases/interfaces aproximadas | Identificar herencia y contratos que deben permanecer |
| 25 | Find/GetComponent, LINQ, asignaciones, Instantiate/Destroy, I/O, queries espaciales y coroutines dentro de Update/FixedUpdate/LateUpdate | Priorizar medición en Profiler; no declara cuellos de botella |
| 26 | Esquema de campos públicos de clases de Save Models y DTO de red, junto con atributo Serializable | Congelar formato JSON y detectar clases que requieren prueba de serialización |

Históricamente el workflow validó los informes 01–26 en [run 49034940936](https://github.com/ale5is/pvzecopavo/actions/runs/49034940936). Ese inventario fue ampliado después a 28 informes; la evidencia vigente es [run 49039567034](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034), artefacto [ID 16644727009](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034/artifacts/16644727009).

## 2. Contratos de datos que no se deben alterar

### Guardados (namespace SaveClass)

Modelos revisados directamente:
- `UserSave`: playerName, VersionCode, CmdEnable, IDs de progreso, dinero, slots, desbloqueos, SpItems, opciones, última selección y quick chat.
- `SettingSave`: último perfil, volúmenes, pantalla completa/resolución, FrameType, VSync, lluvia/niebla, selector, máximo rendimiento y calidad.
- `StatsAndAcvSave`: OverAcvNum y OtherStats.
- `LvSeries`: listas independientes de aventura, minijuegos y puzzles.
- `LvSave`: LvId, PassTime, PassNum, HardPTime, HardPNum.
- `CustomMapSave`: nombre/descripción, MapType, dimensiones, House/Fence y lista de TileType.
- `CustomLevelSave`: nombre/descripción, LVType, MapSeries, mapTypes y customMapFiles alineado por slot.
- `PlantStats` y `ZombieStats`: PlaceNum/LossNum.

Los campos públicos y sus nombres son parte del formato JsonUtility. No convertir enums a strings, no renombrar campos y no alterar listas/valores por defecto en una extracción. SavePath está marcado NonSerialized y no debe tratarse como dato persistido.

### Red (namespace SocketSave)

DTOs revisados directamente incluyen:
- `PlantSpawn`: OnlineId, PlacePlayer, GridPos, plantType, SPcode, CardId.
- `ZombieSpawn`: OnlineId, PlacePlayer, Type, SpawnPos, UpdateLine, SpCode[4], UpLv.
- `LoadLVBag`: tipo de carga, nombre/ID/semilla/reconexión, cartas, nombres, música, flags, banco, mapas, estados especiales y zombis.
- `PlayerInfo`: versión, nombre, permiso de comandos, heartbeat, reconexión y Password.
- `OnlinePlayerInfo`: HostPlayer y lista players.
- `SelectCard`: isBack, noAnim, PlayerName, plantType, zombieType y cardId.
- `SynItem`: OnlineId, Type, AName, Twofloat y SynCode[4].
- `CommandBag`: flags de comandos.

La herramienta debe recorrer los 47 archivos de mensajes y comprobar la presencia de `[Serializable]`; cualquier clase sin atributo es una alerta para validar con pruebas reales de `JsonUtility.ToJson/FromJson`, no una corrección automática. No cambiar el protocolo ni los nombres de campos.

## 3. Candidatos de rendimiento observados directamente

- `SceneInputCompat.Update` consulta input, obtiene cámara cacheada, hace raycast 3D y 2D y puede enviar OnMouseOver cada frame mientras hay puntero activo. Es un costo por frame a medir, pero no hay evidencia de que sea cuello de botella. Mantener el soporte táctil y la ruta de entrada hasta verificar Both/Input System.
- `SeedBank.Update` es pequeño: lee scroll solo cuando Time.timeScale no es cero y CardSelector está activo. No amerita refactor de rendimiento sin perfil.
- `PoolManager.GetObj` llama `PerformanceMode.ApplyTo` al activar instancias. Este recorre componentes y sistemas de partículas del objeto; ocurre en checkout/spawn, no en cada frame. Medir en escenarios con muchos spawns antes de cachear referencias.
- `PerformanceMode.SetMaximumPerformance` busca objetos de escena cuando se cambia el modo; es operación de transición. No trasladar esas búsquedas a Update.
- Los nuevos informes 25 y 23 deben servir para priorizar, no para eliminar métodos ni declarar código muerto. Los contadores estáticos no reemplazan Unity Profiler.

## 4. Contratos Unity que requieren preservación

- Mantener GUID de .meta, fileID de componentes, nombres de GameObjects relevantes, rutas jerárquicas, orden de componentes cuando afecte Awake/OnEnable, referencias UnityEvent, AnimationEvents y parámetros de Animator.
- Los campos serializados de MonoBehaviours pueden estar consumidos por prefabs y escenas aun cuando no haya referencias C#.
- Los métodos llamados desde UnityEvent/AnimationEvent deben permanecer con la misma firma hasta migrar y verificar todos los assets.
- Las clases base y derivadas necesitan preservar virtual/override y el orden de llamadas base. No mover campos protected sin inventario de subclases.
- Las 6 referencias de motion vacías y el UnityEvent sospechoso UIManager.ConfirmPassword se conservan como hallazgos abiertos; no rellenar ni borrar por conjetura.
- Los 3 prefabs que Unity no puede abrir con la discrepancia de raíz quedan para Prefab Mode; no reparentar automáticamente.

## 5. Plan final de refactorización por lotes

1. Congelar contrato de Save Models, DTOs y enums; añadir pruebas de serialización golden-file antes de extraer.
2. Mantener GameManager como fachada; extraer SaveFileStore y repositorios sin tocar rutas, XOR, nombres, backups ni JSON.
3. Extraer envelope/codec/router de red sin cambiar bytes, type1/type2, DTO, rate limits ni autoridad.
4. Extraer selección visual de SeedBank; separar el caso de uso de colocación en el componente que realmente valida/crea.
5. Extraer ZombieRegistry y consultas preservando listas, OnlineId, hipnosis y ciclo de pool.
6. Separar LevelSessionState/WaveDirector conservando orden de coroutines, tiempos, callbacks, PvP y servidor autoritativo.
7. Reorganizar presentación/escenas y luego medir/optimizar.
8. Cada lote: diff pequeño, pruebas de caracterización, chequeo de GUID/fileID, prefab/scene refs, UnityEvents/AnimationEvents y rollback.

## 6. Matriz de lo que ya se sabe y lo que no

| Área | Evidencia actual | Estado |
|---|---|---|
| Inventario completo | 472 scripts, 416 animaciones, 155 controllers, 250 prefabs, 155 materiales, 58 shaders, 2 escenas | Estático |
| Jerarquía/adjuntos | Boot y level0; prefabs y componentes extraídos del YAML | Estático; Unity debe confirmar prefabs problemáticos |
| GUID | 0 duplicados; unresolved requiere clasificar package/built-in/missing | Estático |
| UnityEvents | 187 candidatos; 1 método sospechoso no encontrado en script destino | Estático |
| AnimationEvents | 427 eventos; candidatos por nombre, sin resolver receiver/overload | Estático |
| Red | canales, códigos y autoridad inspeccionados; falta prueba host/cliente | Fuente; runtime pendiente |
| Guardados | formatos y fallback inspeccionados; faltan golden-file/I/O tests | Fuente; runtime pendiente |
| Herencia/callers/campos | informes 22–24 añadidos; pendiente validar outputs y casos ambiguos | CI pendiente |
| Hotspots | informe 25 añadido; no hay timings de Profiler | CI y profiling pendiente |
| Serialización DTO | informe 26 añadido; pruebas JsonUtility pendientes | CI y pruebas pendientes |
| Unity Editor | workflow disponible usando licencia compartida desde clickINTELINTE, ejecución manual aún requiere disparo por usuario | Pendiente |
| Play Mode / plataformas | no se ejecutó | Pendiente |

## 7. Criterio honesto de cierre

La fase estática puede cerrarse cuando el run del último commit termina correctamente, los 26 CSV/MD se revisan y los hallazgos se clasifican. La auditoría funcional solo puede cerrarse después de ejecutar Unity Editor con licencia, revisar los artefactos, ejecutar EditMode/PlayMode y reproducir casos de entrada, guardado, red, placement, oleadas, pooling, animación y render.

Hasta entonces, no se declara la auditoría funcional terminada, no se implementan reemplazos de gameplay, no se compila el juego y no se fusiona PR #4.


## 8. Resultado medido de la pasada estática ampliada

La ejecución [49035010322](https://github.com/ale5is/pvzecopavo/actions/runs/49035010322) pasó todos los pasos y generó el artefacto [16641793633](https://github.com/ale5is/pvzecopavo/actions/runs/49035010322/artifacts/16641793633). Resultados de los nuevos índices:
- 2.152 candidatos de campos serializados Unity, excluyendo `[NonSerialized]`.
- 2.237 declaraciones public/protected incluidas en el índice de callsites textuales.
- 449 declaraciones de class/struct/interface con bases/interfaces aproximadas.
- 87 operaciones candidatas dentro de Update/FixedUpdate/LateUpdate.
- 57 clases de modelos de guardado y mensajes de red incluidas en el inventario de contratos.
- 25 clases sin un `[Serializable]` adyacente detectadas como candidatas de revisión. No son defectos confirmados: deben cotejarse con su uso real y pruebas JsonUtility. La ejecución de seguimiento imprime los nombres exactos para poder clasificarlas.

La pasada principal confirmó 472 scripts, 416 clips, 155 controllers, 250 prefabs, 155 materiales, 58 shaders, 2 escenas, 4.060 GameObjects en prefabs, 1.633 GameObjects en escenas, 17.304 referencias GUID, 0 GUID duplicados y 187 UnityEvent persistentes. Queda pendiente resolver semánticamente las referencias ambiguas y validar en Editor.


## 9. Hallazgo crítico añadido: DTO sin Serializable

El run [49035089716](https://github.com/ale5is/pvzecopavo/actions/runs/49035089716) terminó en success y listó las 25 clases sin `[Serializable]`. El hallazgo está detallado en [NETWORK_DTO_SERIALIZATION_FINDING.md](NETWORK_DTO_SERIALIZATION_FINDING.md).

- 23 DTO se usan en `JsonUtility.FromJson<T>` en OnlineNetworkClient/Server.
- `SlotMchBag` se serializa en cliente con `JsonUtility.ToJson`, aunque el servidor rechaza ese código por autoridad.
- `WaitReconnectBag` no aparece en esos dos routers; queda como posible legacy/consumidor externo.
- La corrección exacta propuesta es añadir `[System.Serializable]` a cada clase sin cambiar ningún campo o código de mensaje.
- No se aplicó el cambio: primero debe correr una prueba Unity 2022.3.62f3 de round-trip para los 25 DTO y un test host/cliente. La documentación oficial exige el atributo para clases simples serializadas por JsonUtility.

Este hallazgo se clasifica como riesgo alto de protocolo y se debe resolver antes de factorizar o tocar DTOs.


## 10. Primera auditoría Unity Editor (247/250; snapshot histórico, actualizado en sección 32)

Esta sección **reemplaza las frases anteriores de las secciones 6 y 7 que indicaban que Unity Editor seguía pendiente de ejecución**. El workflow manual sí se ejecutó con los secretos de licencia del repositorio `ale5is/clickINTELINTE`, sin imprimir ni copiar sus valores:

- Workflow: [PvZ Unity Editor Audit (Click Inteligente license)](https://github.com/ale5is/clickINTELINTE/actions/workflows/pvz-unity-editor-audit.yml).
- Run: [49029333543](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543), `workflow_dispatch`, conclusión `success`.
- Unity: `2022.3.62f3`; job Windows completado. `ProjectAuditRunner.RunBatch` terminó con código 0 y subió diez informes.
- Artefacto: [pvz-unity-editor-audit, ID 16640288412](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543/artifacts/16640288412).
- SHA-256 del ZIP: `7a09fe5b9de0926b88fe14ea3abe76eba0a806f943c58937c220175748c4b380`.

### Resultados exactos del informe Unity Editor

| Medición | Resultado |
|---|---:|
| MonoScripts indexados | 472 |
| AnimationClips | 416 |
| Animator Controllers | 155 |
| Prefabs detectados | 250 |
| Prefabs realmente recorridos | 247 |
| Materiales detectados por AssetDatabase | 165 |
| Shaders | 58 |
| Escenas abiertas | 2 |
| AnimationEvents | 427 |
| Nombres de AnimationEvent sin candidato C# | 0 |
| UnityEvents persistentes | 170 |
| UnityEvents sin método público coincidente | 1 |
| Missing Scripts en assets inspeccionados | 200 |
| Referencias serializadas perdidas | 4 |

**Snapshot de la primera pasada 247/250 (superado por sección 32):** 200 Missing Scripts en 23 prefabs: 195 DebugUI y cinco Light2D en Star, Zombie_jackson, RhombusPortal y SquarePortal. La pasada completa posterior confirmó un sexto Light2D en Zombie_digger y el total actual es 201. No borrar automáticamente: restaurar GUID/clase y conservar datos serializados.

Las cuatro referencias perdidas de esa primera pasada eran: `Star.light2`; `Zombie_jackson.SpotLight`; `Zombie_jackson.CircleLight`; y `Zombie_boss.fla._Stage_.FTRuntime.SwfClip._clip`. La pasada 250/250 de la sección 32 añadió `Zombie_digger.HatLight` y `Zombie_digger/Digger_rising_dirt.FTRuntime.SwfClip._clip`, total actual seis.

En esa primera pasada Unity no abrió `EFObj.prefab`, `Heronsbill.prefab` ni `Zombie_digger.prefab` por la raíz extra generada por SWF Edit Mode. El guard temporal descrito en sección 32 ya permitió abrir los tres y recorrer 250/250; el Light2D de Zombie_digger está confirmado.

El único UnityEvent sin método público coincidente sigue siendo `UIManager.ConfirmPassword`, en el botón `Canvas/HostPassword/HostPassword/Confirm` de `level0.unity`. No se inventó un método sustituto ni se cambió el botón. Los 427 AnimationEvents tienen al menos un candidato por nombre, pero el reporte advierte correctamente que esto no prueba receiver, sobrecarga ni ejecución.

### Diferencias y límites que deben conservarse

- Reconciliación completada: el inventario estático contiene 155 archivos `.mat`. Unity `AssetDatabase.FindAssets("t:Material")` devolvió 165 objetos porque incluye además 10 assets de fuente que Unity carga como `Material`/material de texto: `Assets/Font/LiberationSans.ttf`, `PerfectDOSVGA437.ttf`, `SmileySans-Oblique SDF.asset`, `SmileySans-Oblique.ttf`, `ZIZHIQUXIMAITI-2.ttf`, `ZiHunBianTaoTi.ttf`, `字魂扁桃体.ttf`, `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` y los dos assets `LiberationSans SDF`/`Fallback` de TMP. El cruce exacto de rutas no muestra materiales `.mat` perdidos: 155/155 coinciden; los 10 adicionales son fuentes/materiales de texto y se conservan.
- El Editor audit se ejecutó contra la rama `refactor/architecture-audit` tal como estaba al despacharse el run. Los tres commits posteriores al commit de la pasada estática más reciente solo modificaron `ARCHITECTURE_AUDIT_CLOSURE.md` y añadieron `NETWORK_DTO_SERIALIZATION_FINDING.md`; no cambiaron Assets ni el analizador. La auditoría estática posterior fue ampliada y está respaldada por [run 49039567034](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034), success, con los informes 01–28.
- El workflow ejecutó una auditoría de Editor de solo lectura; no ejecutó EditMode Test Runner, Play Mode, sesiones host/cliente, profiling ni validación visual/plataforma. No equivale a una compilación/build de juego ni a pruebas funcionales.

### Pendientes funcionales que no se deben presentar como cerrados

1. ~~Abrir los tres prefabs y lograr 250/250~~ — completado por Unity Editor attempt 3; repetir con el gate estricto del runner actual.
2. Restaurar los seis GUID/clases Light2D faltantes conservando fileID y valores serializados, incluidos `Zombie_digger.HatLight`.
3. Resolver el método correcto del UnityEvent `ConfirmPassword` tras determinar el comportamiento esperado de la pantalla de contraseña.
4. Clasificar los 195 Missing Scripts DebugUI por GUID/paquete y decidir si el proyecto debe contener esa dependencia.
5. Ejecutar pruebas EditMode/PlayMode de entrada, UI, placement, oleadas, pooling, animaciones, render, guardados, protocolo y reconexión; añadir round-trip Unity de los 25 DTO candidatos de R-16.
6. Mantener reconciliado el inventario de 155 archivos `.mat` + 10 assets de fuente/TMP expuestos como Material por Unity; revisar los seis estados Animator vacíos con evidencia de comportamiento.

**Estado resultante histórico:** auditoría estática 01–26 y primera auditoría Unity Editor 247/250. Los resultados actuales de estática 01–28 y Unity Editor 250/250 se registran en las secciones 30–32. La auditoría funcional integral todavía no está cerrada. PR #4 permanece Draft, sin merge; `main` no se modifica.


## 11. Hallazgos de remapeo de componentes y discrepancia de prefabs

### 11.1 Light2D: GUID de origen y reemplazo exacto identificado

Se verificó la versión del paquete del proyecto: `com.unity.render-pipelines.universal 14.0.12`, Unity 2022.3.62f3. En el código oficial de esa misma rama de Unity Graphics, `Runtime/2D/Light2D.cs.meta` declara el GUID `073797afb82c5a1438f328866b10b3f0`.

En seis componentes del proyecto aparece en cambio `m_Script: {fileID: 796348501, guid: c88ab7b37c4f350242674d2efd621c19, type: 3}`. El bloque serializado y sus campos `m_LightType`, `m_Intensity`, `m_Color`, `m_Vertices`, etc. corresponden a Light2D. El remapeo correcto para esos seis componentes es:

- actual: `fileID 796348501 + GUID c88ab7b37c4f350242674d2efd621c19`
- destino de paquete verificado: `fileID 11500000 + GUID 073797afb82c5a1438f328866b10b3f0`

| Prefab | Componentes Light2D afectados | Referencia de gameplay |
|---|---:|---|
| `Assets/GameObject/Star.prefab` | 1 | `Star.light2` |
| `Assets/GameObject/Zombie_jackson.prefab` | 2 | `JacksonZombie.SpotLight`, `JacksonZombie.CircleLight` |
| `Assets/GameObject/RhombusPortal.prefab` | 1 | Componente de luz del portal |
| `Assets/GameObject/SquarePortal.prefab` | 1 | Componente de luz del portal |
| `Assets/GameObject/Zombie_digger.prefab` | 1 | Luz del prefab; no recorrida por Unity Editor |

La cuenta es seis componentes y los seis están confirmados por Unity Editor en la pasada 250/250: Star 1, Jackson 2, RhombusPortal 1, SquarePortal 1 y Zombie_digger 1. `DiggerZombie.HatLight` apunta al componente perdido y el código lo usa sin null guard: `InitZombieHpState()` ejecuta `HatLight.enabled = true` y `SpriteChangeEvent()` puede ejecutar `HatLight.enabled = false`; si la referencia no se restaura, puede provocar `NullReferenceException` al inicializar o cambiar el sombrero. La corrección futura debe cambiar solo la identidad `m_Script` de Light2D y preservar íntegros los campos serializados y fileIDs de referencias consumidoras. No se aplicó el cambio en esta fase de auditoría.

### 11.2 Los 195 Missing Scripts DebugUI son dos GUID compartidos, no 195 clases independientes

El cruce del informe estático `11-unresolved-script-guid-references.csv` con los 200 Missing Scripts del Editor confirma que los 195 componentes de los prefabs DebugUI se agrupan así:

- GUID `d3e719b59ab71ba3f6b398058c866280`: 153 componentes.
- GUID `57c9a3e5193e26c4b968cc86e528416d`: 42 componentes.

Cada GUID se reutiliza con distintos `m_Script.fileID`; por tanto, no se puede restaurar la clase cambiando únicamente el GUID de forma global. Se compararon los 17 widgets locales y los dos Resources canvases con los prefabs oficiales de URP Core 14.0.12 y los GUIDs reales de uGUI 1.0.0. La tabla completa está en `DEBUGUI_MISSING_SCRIPT_REMAP.md` y `Tools/debugui-script-guid-map.json`; cada pareja (GUID sintético, fileID sintético) tiene clase y GUID real, con `fileID 11500000`. Los 195 componentes no se deben eliminar ni reemplazar por componentes vacíos.

### 11.3 Causa resuelta del error de LoadPrefabContents

Los tres YAML (EFObj.prefab, Heronsbill.prefab, Zombie_digger.prefab) contienen una sola raíz y las relaciones m_Father/m_Children son consistentes. Unity inicialmente reportó dos roots porque FTRuntime.SwfClip y SwfClipController tienen ExecuteInEditMode; sus OnEnable() llaman SwfManager.GetInstance(true), que crea un nuevo GameObject raíz cuando no hay singleton durante la carga aislada de prefab.

ProjectAuditRunner instala un singleton SWF temporal inactivo en una escena auxiliar, lo usa para que los callbacks registren los componentes sin crear un segundo root, y restaura/destruye el guard en finally. Unity Editor run 49029333543 attempt 3 confirmó que la solución funciona: los tres prefabs se cargaron y el recorrido alcanzó 250/250. No se reparentó ni se modificó ningún prefab. El runner actual añade además un gate que hace fallar el job si no recorre el 100% y conserva CSV diagnósticos al fallar; ese nuevo gate debe validarse en una nueva ejecución con la licencia compartida.

**Resultado de este tramo:** se conoce el remapeo exacto de los seis Light2D y los 195 Missing Scripts DebugUI. El workflow 49038159560 validó el mapa 195/195. Unity Editor attempt 3 confirmó 250/250 y seis Light2D faltantes; la restauración de componentes sigue sin aplicar.

## 12. Efecto funcional de las referencias Light2D perdidas

Se contrastaron los prefabs rotos con dos prefabs funcionales del mismo repositorio (`BigGreenStar.prefab` y `CirclePortal.prefab`). Ambos usan exactamente `m_Script: {fileID: 11500000, guid: 073797afb82c5a1438f328866b10b3f0, type: 3}`; el GUID coincide además con el `.meta` oficial de URP 14.0.12.

La pérdida no es solo visual en todos los casos:

- `Assets/Scripts/01_Gameplay/CombatEffects/Star.cs`: declara `public Light2D light2` y `Init(...)` ejecuta `light2.enabled = !isCheck` sin null-check. La referencia perdida en `Star.prefab` puede producir `NullReferenceException` al inicializar el proyectil estrella. Debe restaurarse la referencia al componente del GameObject hijo `Light 2D`, no crear otra luz arbitraria.
- `Assets/Scripts/01_Gameplay/Zombies/JacksonZombie.cs`: declara `SpotLight` y `CircleLight`; la coroutine `StartSpotlight()` cambia sus colores por etapas. Si se dispara esa rutina con cualquiera de las referencias nulas, falla la presentación de baile/spotlight y la coroutine se interrumpe con excepción. Restaurar cada campo al Light2D correcto según el objeto/forma y conservar los colores/valores existentes.
- `Assets/Scripts/01_Gameplay/World/Portal.cs`: no consume directamente Light2D; los dos prefabs de portal conservan una luz serializada como presentación. No debe asignarse esa luz a un campo de gameplay inventado.
- `Assets/Scripts/01_Gameplay/Zombies/DiggerZombie.cs`: declara `public Light2D HatLight`; `InitZombieHpState()` ejecuta `HatLight.enabled = true` y `SpriteChangeEvent()` puede ejecutar `HatLight.enabled = false`, sin null guard. La referencia perdida `Zombie_digger.HatLight` puede lanzar `NullReferenceException` al inicializar el zombi o cambiar su sombrero. Restaurar el campo al Light2D correcto del prefab, conservando fileID y valores.

**El GUID no necesita remapeo:** `073797afb82c5a1438f328866b10b3f0` ya es el GUID real de `Light2D.cs.meta` en URP 14.0.12 y coincide con los dos prefabs funcionales. En Star, Jackson y Digger, los campos serializados apuntan a componentes originales identificables; el informe Editor confirma que las referencias de campo están perdidas aunque los component fileIDs originales siguen en YAML. No crear luces sustitutas ni cambiar los fileIDs: restaurar `m_Script` al GUID real y comprobar que `light2`, `SpotLight`, `CircleLight` y `HatLight` vuelven a enlazarse. Por tanto, primero se debe verificar la restauración/importación de `com.unity.render-pipelines.universal@14.0.12`, el PackageCache y los errores de compilación del Editor. No cambiar el GUID ni crear un script sustituto. Si el paquete está correctamente cargado y el componente sigue Missing, investigar la versión efectiva del paquete y la importación antes de tocar YAML.

Los seis componentes conservan sus propios `m_LightType`, color, intensidad, forma, vértices, cookie, sorting layers y propiedades de sombra. No copiar la configuración visual de otro prefab. Los portales y Zombie_digger también conservan componentes Light2D serializados, aunque no tienen los campos de gameplay de Star/Jackson.


## 13. Referencia de animación SWF perdida en level0

La cuarta referencia serializada perdida se identificó con precisión. En `Assets/Scenes/level0.unity`, el GameObject inactivo `New/Zombie_boss.fla._Stage_` contiene el componente `FTRuntime.SwfClip` (script GUID `57c37112d112a1b20c0a1300a1afd851`, válido y presente). Su campo `_clip` apunta a:

`{fileID: 11400000, guid: e30b2d486f58dfc4f80a90d78687a533, type: 2}`

El GUID `e30b2d486f58dfc4f80a90d78687a533` no aparece en ningún `.meta` del repositorio y el inventario estático lo registra como `not-in-Assets-package-or-missing`. El campo C# está declarado como `FTRuntime.SwfClipAsset`; esa clase existe en `Assets/Scripts/07_Framework/FTRuntime/SwfClipAsset.cs` y deriva de `ScriptableObject`. El componente conserva `_sequence: spawn` y `_currentFrame: 0`.

No es un problema del GUID del componente `SwfClip`: falta el asset ScriptableObject de animación al que apunta. El atlas `Assets/Sprite/Zombie_boss.fla._Atlas_.asset` sí existe, pero no es sustituto del clip: el clip contiene secuencias, frames, meshes, materiales, sprite y frame rate. No se debe asignar el atlas ni otro clip al azar.

**Remediación pendiente:** recuperar el `SwfClipAsset` original desde la fuente/exportación del proyecto o de un respaldo, conservar su GUID original `e30b2d486f58dfc4f80a90d78687a533`, verificar que contenga la secuencia `spawn` y volver a abrir `level0.unity` para comprobar el frame/render. Si el original no puede recuperarse, reconstruir el clip a partir de los datos fuente de Zombie_boss y validar visualmente la secuencia; no fabricar un asset vacío. El objeto está inactivo actualmente, pero eso no demuestra que sea prescindible ni que nunca se active durante gameplay.


## 14. UnityEvent ConfirmPassword: flujo actual y UI legado aislado

Se siguió la referencia completa del único UnityEvent no resuelto:

- `Assets/Scenes/level0.unity`, GameObject `Canvas/HostPassword/HostPassword/Confirm`.
- El Button conserva un `m_OnClick` persistente con `m_Target: fileID 5764`, `m_TargetAssemblyTypeName: UIManager, Assembly-CSharp` y `m_MethodName: ConfirmPassword`.
- El componente destino `fileID 5764` es `UIManager` en `Canvas`. `Assets/Scripts/00_Core/UIManager.cs` no declara `ConfirmPassword` ni otro método con ese nombre.
- El panel raíz `HostPassword` está inactivo en la escena. Su árbol contiene un InputField legado y el botón Confirm; el propio `UIManager` no tiene un campo serializado que apunte a ese panel.
- El flujo de host actual sí está implementado en `Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs`: el componente está en el mismo Canvas, recibe `hostCanvas` (fileID `160702175`) y `hostPasswordInput` (fileID `1570423566`), y su método `CreateGame()` lee esa contraseña y llama a `OnlineNetworkServer.StartServer(..., password)`. El botón `HostButton` abre `MultiplayerUI.OpenHostCanvas()`; Relay usa `CreateRelayGame()` y su propio campo de contraseña.

Esto demuestra que la ruta LAN vigente usa otro Canvas/campo y no depende del modal `HostPassword` roto. El modal es un candidato fuerte a UI legado huérfano, pero la auditoría no lo elimina: antes se debe comprobar en Play Mode que ningún flujo de inicio de partida o prefab dinámico lo activa indirectamente. No se debe crear un `ConfirmPassword()` vacío ni apuntarlo a `CreateGame()` sin comprobar el contrato de confirmación, porque eso podría iniciar el servidor dos veces o saltarse validaciones.

**Decisión para la refactorización:** conservar documentado el flujo vigente `HostButton → MultiplayerUI.OpenHostCanvas → MultiplayerUI.CreateGame → OnlineNetworkServer.StartServer`; tratar el panel `HostPassword` y su UnityEvent como legado pendiente de prueba de eliminación. El UnityEvent queda sin resolver hasta que se determine si el panel debe desaparecer o recuperar una función de confirmación real.


## 15. Auditoría GLES2 incorporada al cierre

Se añadió `GLES2_RENDERING_COMPATIBILITY_AUDIT.md` con la configuración Android/URP, la incompatibilidad del renderer 2D, el mapa de shaders/materiales usados, los blockers y el plan de remediación.

También se amplió `Tools/audit_static.py` para generar `10-gles2-shader-compatibility.csv` y se agregó ese archivo a la validación del workflow `pvz-static-audit.yml`.

- Run de validación más reciente: [49036779776](https://github.com/ale5is/pvzecopavo/actions/runs/49036779776), conclusión `success`.
- Artefacto: [16643590386](https://github.com/ale5is/pvzecopavo/actions/runs/49036779776/artifacts/16643590386).
- Resultado: 58 shaders; 9 con bloqueos estáticos, 47 que requieren revisión/compilación y 2 sin bloqueo estático detectado.
- Dos bloqueos usados confirmados: `LitPlantShader2` (SplitPea/GloomShroom) y `Shader Graphs_CausticEffect` (BackYard/CustomYard).
- La configuración Android actual usa Auto Graphics API con Vulkan y OpenGLES3; no incluye OpenGLES2. Unity 2022.3 sí marca GLES2 como compatible en Android, pero los proyectos nuevos no lo incluyen por defecto; se debe agregar manualmente desactivando Auto Graphics API.
- Los seis perfiles URP usan `UniversalRendererData`; no existe `Renderer2DData` en Assets, pese a los componentes `Light2D` y shaders `Universal2D`.

**Límite:** el workflow es un análisis estático, no compiló los shaders con GLES20 ni produjo APK. La migración GLES2 no está cerrada: faltan el renderer 2D correcto, fallbacks de los shaders usados, compilación de variantes y prueba en hardware GLES2 real. No se tocaron shaders/materiales/escenas/prefabs de gameplay ni se hizo merge.


## 16. FTRuntime/SWF: clips perdidos y animaciones que no pueden ejecutarse

El inventario de assets confirma que la clase `SwfClipAsset` existe (`Assets/Scripts/07_Framework/FTRuntime/SwfClipAsset.cs`, script GUID `b81fe925196120246486013f4073d19b`), pero no se encontró ningún asset ScriptableObject serializado de esa clase. Hay dos referencias no nulas a clips que apuntan a GUIDs inexistentes:

| Ubicación | Objeto | GUID del clip perdido | Secuencia/frame | Impacto |
|---|---|---|---|---|
| `Assets/GameObject/Zombie_digger.prefab` | `Digger_rising_dirt` | `86d6e12196d2cea418c30c84446ebf2b` | `Default`, frame 12 | El campo `DiggerZombie.dirtRenderer` apunta al MeshRenderer de ese mismo objeto; `DiggerZombie.MoveOut()` llama a `SwfClipController.GotoAndPlay(0)` en la línea 128. La animación de tierra del excavador no tiene datos de clip. |
| `Assets/Scenes/level0.unity` | `New/Zombie_boss.fla._Stage_` | `e30b2d486f58dfc4f80a90d78687a533` | `spawn`, frame 0 | Stage de animación del jefe; objeto actualmente inactivo, pero el clip sigue siendo una dependencia de escena perdida. |

Los dos GUIDs no tienen `.meta` correspondiente en el repositorio. No son errores del script `SwfClip`; son assets de animación ausentes y deben recuperarse desde la exportación original/respaldo. No se pueden reemplazar por un clip vacío.

### 16.1 Componentes SWF sin clip

- `Clematis.prefab`: el GameObject `Sun` tiene `SwfClip` y `SwfClipController`, pero `_clip=0`. El campo `Clematis.SunRender` apunta al MeshRenderer de ese mismo objeto. `Clematis.SunAnim()` activa el GameObject y cambia el color, pero no vuelve a habilitar el Renderer. `SwfClip.ChangeClip()` ejecuta `_meshRenderer.enabled = clip`; con clip nulo el renderer queda deshabilitado. La animación/recurso visual del sol está incompleto.
- `Heronsbill.prefab`: el hijo `ZZZ` tiene MeshRenderer deshabilitado, `SwfClip` sin clip y controller con autoplay. `Heronsbill.cs` no referencia ese hijo; candidato a residuo de animación, no eliminar hasta revisar la escena y el comportamiento visual esperado.
- `EFObj.prefab`: tiene MeshRenderer deshabilitado, `SwfClip` sin clip y campos `DoomCloud`, `Fire` y `Spalsh` nulos en `EFObj.cs`. `CreateInit()` asigna esos campos al clip y por tanto no puede mostrar ninguno de esos efectos con la configuración actual. `GameConf.asset` sí referencia el prefab EFObj, por lo que no se puede descartarlo como huérfano sin rastrear los consumidores del campo `GameConf.EFObj`.

El controller registra el componente en `SwfManager` desde `OnEnable` y activa autoplay. `SwfClip.ChangeClip()` habilita el MeshRenderer solo cuando existe clip; `UpdatePropBlock()` aplica `_Tint`, `_MainTex`, `_AlphaTex` y `_ExternalAlpha`. Cada frame del asset de clip contiene mesh/materiales. Por eso los materiales generados en `Assets/Resources/materials/generated` no se deben borrar por falta de referencias directas en escena/prefab: los assets de clip que debían enlazarlos faltan y el mapa de materiales por frame no se puede reconstruir sin recuperarlos.

**Dependencia para la migración:** recuperar ambos `SwfClipAsset` perdidos y sus secuencias/frames/meshes/materiales; resolver los tres campos de EFObj; después comprobar los shaders SWF en GLES2 conservando `_Tint`, `_MainTex`, `_AlphaTex`, `_ExternalAlpha`, el orden de sorting y los modos de máscara. Los shaders Grab también necesitan Opaque Texture; los shaders de máscara necesitan stencil. No sustituir el subsistema FlashTools por sprites estáticos sin aprobación funcional.


## 17. Correspondencia completa de los 195 Missing Scripts DebugUI (12-12-2026)

Se completó la preparación estática de los GUID para los 195 componentes DebugUI que aparecieron como Missing Script en el informe de Unity Editor.

- Fuente de mapeo: `Tools/debugui-script-guid-map.json`.
- Documento de reemplazo exacto: `DEBUGUI_MISSING_SCRIPT_REMAP.md`.
- Informe de verificación: `AuditReports/27-debugui-script-remap.csv`.
- Validación CI: [run 49038159560](https://github.com/ale5is/pvzecopavo/actions/runs/49038159560), conclusión `success`; artefacto [16644455136](https://github.com/ale5is/pvzecopavo/actions/runs/49038159560/artifacts/16644455136).
- Resultado: 195/195 filas `mapped`, 0 GUID sintéticos sin correspondencia, 0 diferencias entre conteos esperados y observados.

La correspondencia cubre 153 componentes de Unity UI/EventSystems y 42 componentes de URP Core DebugUI. El reemplazo preparado modifica únicamente el campo `m_Script` de cada componente, conservando fileID, GameObject, campos serializados, layout, eventos, fuentes, sprites y estilos locales.

**No se aplicó todavía la reparación a los prefabs.** La validación estática demuestra que existe una correspondencia GUID/clase para los 195 casos, pero no demuestra por sí sola que los paquetes se importen correctamente ni que la interfaz DebugUI funcione. La reparación debe ser un lote separado: aplicar solo los GUID mapeados, abrir/importar en Unity, confirmar cero Missing Scripts en los 19 prefabs/recursos afectados y probar foldouts, campos, botones, navegación, canvas persistente y estilos.

### Estado consolidado de integridad (actualizado tras attempt 3)

- 195 DebugUI: GUID/clase mapeados y validados estáticamente 195/195; la restauración de componentes y la validación visual siguen pendientes.
- 6 Light2D confirmados por Unity en cinco prefabs: Star (1), Zombie_jackson (2), RhombusPortal (1), SquarePortal (1), Zombie_digger (1). GUID URP 14.0.12 identificado; restauración pendiente.
- 6 referencias de objeto perdidas: Star.light2; Zombie_jackson.SpotLight/CircleLight; Zombie_digger.HatLight; y dos SwfClipAsset (Zombie_boss y Zombie_digger).
- 250/250 prefabs y 2/2 escenas recorridos en Unity Editor attempt 3. EFObj, Heronsbill y Zombie_digger cargan con el guard SWF temporal; no reparentar ni crear wrappers.
- 1 UnityEvent sin método público coincidente: UIManager.ConfirmPassword en el panel inactivo Canvas/HostPassword.

**Estado de auditoría:** inventario estático 01–28 validado; jerarquía Unity Editor 2/2 escenas y 250/250 prefabs validada; mapeo de GUID DebugUI 195/195 validado. La restauración de integridad, las pruebas Play Mode y la auditoría funcional end-to-end siguen pendientes. No se modificó gameplay, protocolo, escenas, prefabs ni shaders.


## 18. Diagnóstico adicional de los tres prefabs rechazados por Unity

Se volvió a inspeccionar el YAML versionado de `EFObj.prefab`, `Heronsbill.prefab` y `Zombie_digger.prefab`, separando todos los documentos Unity (`GameObject`, `Transform`/`RectTransform` y componentes) y validando las relaciones `m_Father` ↔ `m_Children`.

| Prefab | GameObjects | Transform/RectTransform | Raíces `m_Father: 0` | Hijos directos de la raíz |
|---|---:|---:|---:|---|
| EFObj | 1 | 1 | 1 (`EFObj`) | 0 |
| Heronsbill | 21 | 21 | 1 (`Heronsbill`) | 4 |
| Zombie_digger | 33 | 33 | 1 (`Zombie_digger`) | 7 |

En los tres archivos, cada GameObject tiene su Transform correspondiente; no se encontraron padres que apunten a Transform inexistente ni listas de hijos que contradigan el `m_Father` del hijo. No hay documentos `PrefabInstance` en esos YAML. Esto descarta, en el contenido versionado inspeccionado, una segunda raíz explícita o una relación padre/hijo rota.

El artefacto de Unity Editor conserva el error literal para cada archivo: `Could not load Prefab contents at path ... Prefabs should have exactly 1 root GameObject, 2 was found.` La causa de código ya está identificada: los tres prefabs contienen `FTRuntime.SwfClip` y `FTRuntime.SwfClipController`; ambos están marcados `[ExecuteInEditMode]` y sus `OnEnable()` llaman `SwfManager.GetInstance(allow_create: true)`. Si no existe instancia, `SwfManager.GetInstance` ejecuta `new GameObject("SwfManager").AddComponent<SwfManager>()`, que crea exactamente la segunda raíz en la escena aislada de `LoadPrefabContents`. La estructura YAML original sigue teniendo una sola raíz.

**Corrección del auditor:** `ProjectAuditRunner` ahora instala temporalmente un `SwfManager` inactivo, no persistente, en una escena auxiliar y asigna ese componente al singleton privado mediante reflexión antes de recorrer prefabs. Los callbacks SWF registran sus clips/controllers en ese manager sin crear un segundo GameObject raíz; el auditor restaura la instancia previa, destruye el objeto auxiliar y cierra la escena temporal en `finally`. No modifica runtime, escenas, prefabs ni jerarquías. La reejecución Unity Editor [run 49029333543, attempt 2](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543) falló antes de recorrer prefabs porque Batch Mode rechaza `NewSceneMode.Additive` sobre una escena untitled/unsaved. `ProjectAuditRunner` se corrigió para usar `NewSceneMode.Single` cuando no existe una escena guardada y conservar el modo aditivo/restauración cuando sí existe. La [attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543) terminó con `success`: **250/250 prefabs** y 2/2 escenas recorridas. El guard SWF inactivo evitó que `SwfClip`/`SwfClipController` crearan una segunda raíz, y `EFObj`, `Heronsbill` y `Zombie_digger` se inspeccionaron sin error. Artefacto [pvz-unity-editor-audit, ID 16646082732](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543/artifacts/16646082732); SHA-256 del ZIP: `f7c7dcfb2246f30c01a395b00fb9ddb5b881ea27d32f149831c23f14e8b6b8e4`. Generado 2026-12-13 00:08 UTC, Unity 2022.3.62f3, modo read-only. No introdujo wrappers ni reparentó prefabs.


## 19. Interpretación de las referencias GUID no resueltas por el análisis estático

El artefacto estático [16644455136](https://github.com/ale5is/pvzecopavo/actions/runs/49038159560/artifacts/16644455136) registra 17.304 referencias GUID: 14.721 resueltas dentro de `Assets`, 621 identificadas como built-in y 1.962 que no se resuelven dentro de `Assets`, correspondientes a 84 GUID distintos.

**Las 1.962 filas no significan 1.962 assets perdidos.** El analizador estático busca la resolución dentro de `Assets`; los GUID de scripts y recursos de paquetes (`com.unity.ugui`, URP, TMP y otros) pueden vivir en PackageCache y por eso aparecen como externos. Ejemplos de GUID frecuentes corresponden a `UnityEngine.UI.Image`, `Text`, `Button` y a componentes de DebugUI/URP. La ejecución del Editor, que sí importa paquetes, es la que determina Missing Scripts y referencias objeto realmente rotas en el proyecto importado.

Para no mezclar categorías, mantener estos conteos separados:
- 1.962 referencias estáticas externas/no resueltas en Assets (84 GUID; incluye paquetes y casos realmente faltantes).
- 201 Missing Script confirmados por Unity en 250 prefabs recorridos: 195 scripts DebugUI en 19 prefabs y 6 componentes Light2D con GUID antiguo `c88ab7b37c4f350242674d2efd621c19` en cinco prefabs (`RhombusPortal`, `SquarePortal`, `Star`, `Zombie_jackson` x2 y `Zombie_digger`).
- 6 referencias serializadas no resueltas: cuatro referencias a esos Light2D (`Star.light2`, `Zombie_jackson.SpotLight/CircleLight`, `Zombie_digger.HatLight`) y dos `FTRuntime.SwfClip._clip` (`Zombie_digger/Digger_rising_dirt` y `level0/New/Zombie_boss.fla._Stage_`).

No convertir el total estático de 1.962 en una lista de eliminación/reparación. La siguiente clasificación debe cruzar cada GUID externo con `Packages/manifest.json`, `Packages/packages-lock.json` y los GUID reales de los paquetes importados por Unity; solo los casos confirmados como faltantes tras importar paquetes pasan al lote de reparación.


## 20. Reconciliación de materiales estáticos y objetos Material de Unity

Se cruzaron por ruta `08-materials.csv` (análisis YAML) y `06-material-shaders.csv` (Unity Editor). Resultado: los 155 archivos `.mat` del inventario estático aparecen también en el informe de Unity; no hay `.mat` ausentes ni extras. Los diez registros adicionales del Editor son assets de fuentes (TTF/TMP SDF) que Unity expone como objetos Material/texto y no archivos `.mat` independientes. Por tanto, los conteos correctos son **155 archivos `.mat` + 10 assets de fuente/material de texto contabilizados por AssetDatabase = 165 objetos en el reporte Editor**. No se deben crear ni eliminar materiales para forzar que los números coincidan.


## 22. Scripts sin instancia directa en escena/prefab: clasificación de uso

El cruce de `16-script-responsibility-matrix.csv` con `21-script-scene-prefab-crossref.csv` encuentra 157 de los 472 scripts sin componente adjunto directamente a una escena o prefab. Esto **no significa que estén sin uso**: el grupo contiene contratos de red, DTO, enums, modelos de persistencia, clases base heredadas, helpers estáticos y framework SWF cargado/consumido por código.

Distribución por área:

| Área | Scripts sin adjunto directo |
|---|---:|
| Multiplayer | 54 |
| Domain types/contracts | 37 |
| Runtime framework (FTRuntime/SWF) | 19 |
| Core/global services | 10 |
| Persistence models | 9 |
| World/level content | 7 |
| Zombie gameplay | 6 |
| Combat/effects | 5 |
| Frontend/start scene | 3 |
| Editor tooling | 2 |
| Build/framework metadata | 2 |
| Plant gameplay | 2 |
| UI/presentation | 1 |

Ejemplos que **no deben eliminarse por falta de adjunto**: `PlantBase` y `ZombieBase` (clases base de jerarquías instanciadas mediante variantes); `Grid`, `MapBase`, `PoolManager` (servicios/objetos consumidos por managers); los 54 scripts Multiplayer (DTO/envelopes/handlers/control local); los nueve modelos Save; y las clases `SwfClipAsset`, `SwfAsset`, utilidades y yield instructions de FTRuntime. La clasificación final debe combinar herencia (informe 24), llamadas/candidatos (17/23), edges (18), referencias serializadas (22), recursos/carga dinámica y consumidores `Resources.Load`, reflexión, string dispatch y `AddComponent`.

**Regla para migración:** cada uno de los 472 scripts debe recibir destino y owner aunque no tenga instancias serializadas. Antes de eliminar o fusionar cualquiera de los 157, exigir búsqueda de constructores, `AddComponent`, `Resources.Load`, `ScriptableObject.CreateInstance`, reflexión, herencia, RPC/DTO, UnityEvents, AnimationEvents, `SendMessage`/`Invoke` y referencias por string.


## 23. Catálogo unificado de migración para los 472 scripts

Se añadió `28-script-migration-catalog.csv` al auditor estático y al gate obligatorio de CI. El reporte une por ruta exacta, no por orden de filas, la matriz de responsabilidad/riesgo (16) con el cruce de instancias en escenas y prefabs (21). Una primera validación detectó una unión posicional incorrecta; se corrigió a un join por `script_path` y el artefacto final se verificó campo por campo contra ambos informes de origen.

- Run final: [49039567034](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034), conclusión `success`.
- Artefacto: [16644727009](https://github.com/ale5is/pvzecopavo/actions/runs/49039567034/artifacts/16644727009), SHA-256 `690bd143d2689de3cd7e11862c5cbdfcd5f602febf79fc7ba264029e0146a264`.
- 472 filas, 472 scripts únicos.
- Coincidencia 472/472 con `16-script-responsibility-matrix.csv` para rol/dirección de refactor.
- Coincidencia 472/472 con `21-script-scene-prefab-crossref.csv` para instancias, conteos y listas de uso en escenas/prefabs.
- 300 instancias directas en escenas y 530 en prefabs registradas en el cruce.
- 157 scripts sin adjunto directo, ya clasificados por área en la sección 22; no se interpretan como código muerto.

Este catálogo es la entrada por script para la migración: indica área, tamaño, métodos/callbacks aproximados, señales de red/pooling/espacial/persistencia/reflexión/strings, riesgo, dirección propuesta y cada escena/prefab que lo adjunta. Los CSV 17, 18, 22, 23 y 24 aportan los detalles por método, edges, campos serializados, callers y herencia. Sigue siendo una extracción estática: overloads, dispatch, herencia, callbacks Unity y usos dinámicos requieren revisión antes de mover/eliminar tipos.


## 24. Estado exacto del PR y alcance de los cambios

A la última verificación, PR [#4](https://github.com/ale5is/pvzecopavo/pull/4) sigue `open` y `Draft`, sin merge. Su base configurada es `repair/sun-coin-shader-animation-audit` y su head es `refactor/architecture-audit`; **no está dirigido directamente a `main`**. No cambiar la base ni fusionar como parte de esta auditoría.

Los cambios de esta continuación afectan documentación de auditoría, el generador `Tools/audit_static.py`, `Assets/Editor/ProjectAuditRunner.cs` (solo el guard temporal para el singleton SWF durante la inspección), la validación CI y los mapas auxiliares de GUID. No se han modificado scripts de gameplay, escenas, prefabs, shaders, materiales, DTOs de red ni formatos de guardado. La rama `main` no fue modificada por estas operaciones. La compilación/build del juego no se ejecutó.


## 25. Reconciliación de 187 UnityEvents estáticos frente a 170 inspeccionados por Unity

La diferencia de 17 eventos ya está explicada al cruzar `15-unityevent-target-resolution.csv` con `07-missing-references.csv` del Editor:

- El análisis estático encuentra 187 candidatos: 167 en `level0.unity` y 20 en prefabs.
- Unity Editor inspecciona 170: 167 en `level0.unity` y 3 en prefabs (`CustomMapOption` y dos botones de `DebugUIEnumField`).
- Los otros 17 candidatos de prefab están en `DebugUIIntField` (4), `DebugUIUIntField` (4), `DebugUIFloatField` (4) y `DebugUIPanel` (5). Sus targets son componentes DebugUI con script GUID no resuelto; el runner no puede crear un `SerializedObject` válido para esos componentes Missing Script y por eso no los cuenta como UnityEvent inspeccionado.

No es una pérdida de 17 eventos durante la importación ni una diferencia arbitraria del contador: es una limitación de inspección por target Missing Script. Al aplicar los 195 GUID DebugUI, el siguiente run de Unity debe volver a recorrer esos prefabs y confirmar que los 17 UnityEvents se resuelven a métodos públicos del tipo correcto, con argumentos/overloads compatibles. No declarar los 187 como funcionales por coincidencia de nombre.


## 26. Reconciliación exacta del inventario de objetos y componentes de escenas

Se cruzaron los CSV `06-scene-hierarchy.csv` (YAML estático), `19-scene-object-script-map.csv` y el informe Unity Editor `05-scene-hierarchy.csv`:

- Los dos métodos encuentran **1.633 GameObjects**: Boot 12 y level0 1.621. Unity Editor tiene 1.633 filas Transform/RectTransform. El recuento por ruta única daba 1.632 porque hay dos objetos distintos llamados `Canvas/MoreOption/HardPage/TitleText`; sus fileIDs estáticos son 122 y 272 y ambos tienen el mismo padre. No falta un GameObject: el nombre de ruta no es una identidad única.
- Unity Editor genera 4.969 filas de componentes y el índice estático 4.966. La diferencia exacta son tres `UnityEngine.MeshFilter` adicionales en `AlmanacScence/CardPage/Almanac_Loader/Text1`, `Text2` y `Text3`, todos con `TMPro.TextMeshPro` (no `TextMeshProUGUI`). El paquete exacto del proyecto es `com.unity.textmeshpro@3.0.9`; su clase `TextMeshPro.meshFilter` obtiene el componente y, si no existe, lo crea con `gameObject.AddComponent<MeshFilter>()` y `HideInInspector | HideAndDontSave`. Como el script está marcado `ExecuteAlways`, el Editor puede observar esos MeshFilters generados sin que existan como bloques serializados en YAML. Fuente exacta: https://github.com/needle-mirror/com.unity.textmeshpro/blob/3.0.9/Scripts/Runtime/TextMeshPro.cs. El cuarto MeshFilter de la escena, en `New/Zombie_boss.fla._Stage_`, aparece serializado y en ambos inventarios.
- Los 32 root objects y sus nombres coinciden; no hay diferencia en la cantidad de raíces.

Por tanto, la jerarquía de escena está inventariada en 2/2 escenas y 1.633/1.633 objetos. Para reconstruir componentes se debe usar el CSV de Unity Editor como autoridad de componentes importados y el YAML estático para fileID/GUID/relaciones serializadas; los dos informes se complementan y no deben forzarse a tener igual número de filas cuando hay prefab inheritance.


## 27. Reconnect UI: instancia activa y panel legado duplicado

Se corrigió una hipótesis inicial al comparar las dos instancias ReConnect en el informe Unity Editor:

- **Instancia activa real:** Canvas/ReConnect tiene activeSelf=true y activeInHierarchy=true. Su Awake() ejecuta ReConnect.Instance = this; por tanto, el singleton que consumen OnlineNetworkClient y OnlineNetworkServer sí se inicializa al cargar level0. Esta instancia contiene el overlay real de reconexión (Panel, TitleText, Text1, NameText, TryConnect, Back). La visibilidad se controla por transform.localScale (OpenInit/OverClose), no desactivando el GameObject.
- **Instancia inactiva duplicada:** Canvas/HostPassword tiene activeSelf=false y activeInHierarchy=false, y contiene otro componente ReConnect más un formulario legado con InputField (1) y botón Confirm. Sus hijos pueden tener activeSelf=true, pero permanecen inactivos por el padre; su Awake() no se ejecuta y no reemplaza la instancia real.
- El botón Canvas/HostPassword/HostPassword/Confirm conserva un UnityEvent hacia UIManager.ConfirmPassword, pero ese método no existe en UIManager.cs; es el único UnityEvent sin método público coincidente detectado por Unity. El componente ReConnect actual no implementa ConfirmPassword ni procesa contraseñas. MultiplayerUI ya tiene campos independientes para contraseña de host local, join local y Relay.
- El flujo de reconexión real está respaldado por callers en OnlineNetworkClient (ProcessConnection, ConnectOver) y OnlineNetworkServer (RemovePlayer, ReConnectListChange), que usan la instancia activa Canvas/ReConnect.

**Conclusión corregida:** no hay evidencia de que el singleton de reconexión esté roto por inactividad; la instancia activa está presente. Canvas/HostPassword es un candidato fuerte a UI legado duplicado, y su evento ConfirmPassword está obsoleto/no resuelto, pero no se elimina ni se limpia automáticamente hasta comprobar que ningún flujo de host/join lo activa indirectamente.

**Pruebas antes de limpiar o migrar:** desconexión de cliente en partida; espera de reingreso en host; actualización de lista de jugadores; reingreso exitoso; Give Up en host/cliente; restauración de Time.timeScale; y confirmar que Canvas/HostPassword nunca se activa en los flujos actuales. Mantener Canvas/ReConnect y su contrato hasta pasar esas pruebas.


## 28. Ciclo de vida de singletons bajo Canvas: warmup real y dos excepciones

El inventario de 912 registros MonoBehaviour en jerarquías inactivas se cruzó con los scripts singleton y el bootstrap de UI:

- `UIManager.BattleUI` está serializado al GameObject `Canvas/Battle` (fileID 1153), que inicia con `m_IsActive: 0`. `UIManager.InitializeBattleUIOnSceneStart()` lo activa temporalmente, espera dos frames y vuelve a desactivarlo. Ese warmup ejecuta `Awake/OnEnable` de los componentes hijos y explica por qué estos singletons pueden estar inicializados aunque el árbol Battle termine oculto.
- Bajo `Canvas/Battle` están `BattlePlayerList`, `Timetable`, `GoOtherMap`, `FlagMeter`, `GobalEffManager`, `BigTitle`, `ZombieChooser`, `Shovel`, `NextWaveBtn`, `SkipRestBtn` y `SeedChooser`. No marcarlos como no inicializados solo por `activeInHierarchy=false`; el warmup de UIManager es su ruta de inicialización actual.
- **Excepción 1 — StatsManager:** vive en `Canvas/MoreOption/StatisticsPage`, fuera de `BattleUI`, y arranca inactivo en jerarquía. Su singleton se asigna solo en `Awake`. `GameManager` tiene una referencia serializada `StatsManager` y usa el singleton con guardas durante carga; pero `GoOtherMap.GoOtherYard2()` llama `StatsManager.Instance.AddStatsNum(...)` sin comprobar null. Si el jugador cambia al tercer mapa antes de abrir la página Statistics, la instancia puede no existir. `GoOtherMap.GoOtherYard()` usa en cambio `GameManager.Instance.StatsManager`, lo que demuestra una inconsistencia de acceso. Prueba obligatoria: entrar a partida sin abrir Statistics y usar el atajo/botón de mapa 3.
- **Excepción 2 — FadeEffPanel:** vive en `Canvas/FadeEffPanel`, `activeSelf=false`, fuera del warmup de Battle. Su `Awake` es el único setter de `FadeEffPanel.Instance`. `LVManager.SkipRest` y `ClientShowBigWave` protegen el null; `GoOtherMap` usa `FadeEffPanel.Instance.FadeIn()` sin guard cuando `SetPanel.isOpenMapFade` es true. El valor serializado actual es false y no hay otro setter encontrado para esa opción, así que el riesgo es latente/condicional, no un fallo confirmado en el default actual.

**Regla de arquitectura:** los servicios con estado/contratos (StatsManager, FadeEffPanel si se conserva) no deben depender de abrir una página o de activar una vista para inicializar su singleton. Inicializarlos desde un bootstrap explícito o usar referencias serializadas/DI; las vistas pueden permanecer inactivas. Antes de retirar el warmup de Battle, mover a inicialización explícita todos los singletons que hoy dependen de esos dos frames y validar orden de `Awake`, `OnEnable`, `Start` y llamadas de red.


### Validación de retención de singletons tras el warmup

Se revisaron los callbacks de los 11 scripts singleton bajo `Canvas/Battle`: `BattlePlayerList`, `Timetable`, `GoOtherMap`, `FlagMeter`, `GobalEffManager`, `BigTitle`, `ZombieChooser`, `Shovel`, `NextWaveBtn`, `SkipRestBtn` y `SeedChooser`. El warmup dispara `Awake`/`OnEnable` y, al desactivar BattleUI, ninguno limpia `Instance` en `OnDisable`; `BigTitle` solo limpia su instancia en `OnDestroy`, y `SeedChooser.OnDisable` no la pone en null. Por tanto, el singleton permanece registrado después del warmup actual. Esto no sustituye una prueba Play Mode, pero confirma el contrato de inicialización del código existente.


## 29. StatsManager: ocho escrituras dependen de una vista inactiva

El cruce de todas las referencias a `StatsManager` con el estado de escena y el código fuente confirma una dependencia que el diseño debe corregir:

- El único componente `StatsManager` está en `Canvas/MoreOption/StatisticsPage`, inactivo en jerarquía al arrancar y fuera del warmup de `Canvas/Battle`.
- `StatsManager.Awake()` es el único setter de `StatsManager.Instance`. No hay asignación alternativa desde `GameManager`.
- `GameManager` sí tiene el campo serializado `StatsManager` enlazado al componente (fileID 5721). El método de datos `AddStatsNum` funciona sobre esa referencia aunque el GameObject esté inactivo; no requiere que la vista Statistics haya ejecutado Awake.
- Hay **siete llamadas directas sin null guard** a `StatsManager.Instance` en cinco métodos/scripts: `Shovel.Update` (1, línea 134), `SeedBank.SetGridInfo` (3, líneas 2143/2168/2194), `GoOtherMap.GoOtherYard2` (1, línea 124), `Magnetshroom.GetIron` (1, línea 97) y `GoldMagnet.GetIron` (1, línea 140). Además, `Shovel` tiene una segunda ruta de escritura en línea 159 a través de `GameManager.Instance.StatsManager`; no depende del singleton de la vista, pero se normaliza a la misma API. **Total del parche: ocho callsites.** En contraste, `Sun`, `Vase`, `AcvmentManager`, `LVManager`, `LawnMower`, `StoreGoods` y varios caminos de `GameManager` sí comprueban null.
- Además hay **nueve rutas de incremento protegidas que silenciosamente omiten el contador** si `StatsManager.Instance` es null: `GameManager` (GameOpen), `Sun` (SunGet), `AcvmentManager` (logro), `StoreGoods` (SpendMoney), `LVManager` (restart/game-over/win), `Vase` (VaseBreak) y `LawnMower` (uso). La vista inactiva puede provocar tanto crash como pérdida de estadísticas según qué UI se haya abierto.

Esto puede producir `NullReferenceException` si el jugador no abrió la página Statistics antes de usar la pala, colocar una nuez de primeros auxilios, cambiar al tercer mapa o absorber equipamiento con Magnet-shroom/Gold Magnet. Es un riesgo de gameplay alto; requiere Play Mode para confirmar el momento exacto, pero la condición de inicialización estática está demostrada.

**Reemplazo de corto plazo preparado:** añadir en `GameManager` una única puerta de datos `TryRecordStat(StatsEnum stat, int amount = 1)` que compruebe `Instance` y `Instance.StatsManager`, y sustituir esos ocho callsites por `GameManager.TryRecordStat(...)` (o, mientras se migra, usar la referencia serializada `GameManager.Instance.StatsManager` con null guard). No mover el componente StatsManager junto con la página. **Destino final:** extraer `StatsService` persistente/activo (datos y mutaciones) de `StatisticsPageView` (ScrollView, filas y navegación); la vista consulta el servicio y puede permanecer inactiva.

**Prueba de aceptación:** iniciar una partida limpia sin abrir MoreOption/Statistics y ejercitar pala, primeros auxilios de nuez, mapa 3, Magnet-shroom y Gold Magnet; no debe haber excepción y los contadores deben persistirse exactamente una vez.

### Código propuesto para el punto único de escritura de estadísticas

Añadir dentro de `GameManager`:

```csharp
public static bool TryRecordStat(StatsEnum stat, int amount = 1)
{
    if (Instance == null)
    {
        Debug.LogError("[Stats] GameManager is not initialized; statistic was not recorded: " + stat);
        return false;
    }

    if (Instance.StatsManager == null)
    {
        Debug.LogError("[Stats] StatsManager reference is missing; statistic was not recorded: " + stat);
        return false;
    }

    if (Instance.StatsAcvSave == null)
    {
        Debug.LogError("[Stats] Stats save is not initialized; statistic was not recorded: " + stat);
        return false;
    }

    Instance.StatsManager.AddStatsNum(stat, amount);
    return true;
}
```

Los ocho callers pasan a `GameManager.TryRecordStat(StatsEnum.X)`; `GoldMagnet` conserva `Equips.Count` como segundo argumento. Mantener intactos los guards de jugador local, las condiciones PvP/online y el orden de RPC. La vista Statistics conserva `LoadStats`, `CloseViwer` y renderizado; no debe ser dueña del contador ni del estado persistente. El parche no se aplicó.

**Precisión adicional:** el warmup no dispara solo `Awake/OnEnable`: `UIManager.InitializeBattleUIOnSceneStart()` mantiene `Canvas/Battle` activo durante dos yields, por lo que los `Start()` de sus hijos también alcanzan a ejecutarse antes de volver a desactivar la raíz. El refactor debe inventariar los efectos de `Start` de cada hijo y sustituirlos por `Initialize(context)`/`OnViewShown` con orden explícito; no llamar `Awake` manualmente ni acortar los dos frames sin pruebas.

**Verificación del guard:** `SwfClip.OnEnable()` llama `SwfManager.GetInstance(true).AddClip(this)` y `SwfClipController.OnEnable()` registra su controller de la misma forma. El manager temporal tiene sus listas inicializadas por field initializers; no necesita ejecutar `OnEnable`/`LateUpdate` para que los callbacks registren los componentes durante la inspección. Al estar inactivo, no inicia procesamiento de animación ni crea objetos propios; el singleton se restaura antes de destruir el guard.

La modificación del runner pasó el workflow estático del repositorio en [run 49040278078](https://github.com/ale5is/pvzecopavo/actions/runs/49040278078), conclusión `success`. Ese gate valida los informes y el generador; la compilación/ejecución real del C# del Editor se valida por separado en el run Click Inteligente indicado arriba.

**Estado de validación tras la corrección Batch Mode:** la auditoría estructural Unity Editor quedó validada con 250/250 en [run 49029333543, attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543). El análisis estático posterior también pasó en [run 49043809338](https://github.com/ale5is/pvzecopavo/actions/runs/49043809338), conclusión `success`. El workflow Unity Editor automático del repo PvZ [run 49042285246](https://github.com/ale5is/pvzecopavo/actions/runs/49042285246) solo comprobó el secreto y omitió el job de Editor por no tener credencial en ese repo; no cuenta como validación Unity. Después de que attempt 3 comenzó, se añadieron al runner el gate estricto de cobertura y smoke tests JsonUtility para seis DTOs; **attempt 3 no valida esos cambios posteriores**. Hace falta una nueva ejecución Click Inteligente (attempt 4) para compilar/ejecutar el runner actualizado y registrar los seis round-trips.

## 30. Cierre de inventario de DTO de red (25 tipos y 48 archivos)

Se revisaron directamente los 48 archivos de Assets/Scripts/03_Multiplayer/Messages/ en la rama de código base. Resultado: 25 clases sin [Serializable] y 23 clases con el atributo como controles positivos. NETWORK_DTO_SERIALIZATION_FINDING.md ahora contiene los campos públicos exactos de cada una de las 25 clases y la matriz de consumo por router.

- 23 tipos se consumen mediante JsonUtility.FromJson<T> en OnlineNetworkClient o OnlineNetworkServer.
- SlotMchBag se serializa en el cliente (SendSlotMBag, type1/type2 (1,14)), pero el servidor rechaza deliberadamente ese mensaje antes de deserializarlo por falta de una transacción autoritativa por jugador.
- WaitReconnectBag no aparece en los routers actuales ni tiene un consumidor localizado; conservar como legacy hasta completar el rastreo dinámico.
- Se mapearon emisores server→client para AddCardBag, PvPTeamList, PvPModeSyn, SpectList, FlagMeterSyn, TimetableSyn, PortalSpawn, SynGrid, SynBooty, VaseSpawn, CardSpawn, MeltSpawn, FallHailSpawn, GetAcvment, además de ConnectInfo, ReConnectInfo y PrivateChatMsg. Se conservaron los pares type1/type2 existentes.

**Parche mínimo listo para la migración:** añadir [System.Serializable] inmediatamente antes de la declaración de cada una de las 25 clases, sin cambiar campos, inicializadores, enums, direcciones ni códigos. No se aplicó en este PR. La aceptación exige round-trip por tipo, payload legacy con campos ausentes y pruebas host/cliente en Unity 2022.3.62f3.
## 31. Gate de cobertura estricta del auditor Unity Editor

Se endureció `ProjectAuditRunner.RunAudit`: el resumen ahora registra cantidad inspeccionada/esperada de prefabs y escenas y el estado del guard SWF. Después de escribir los CSV, el runner lanza `InvalidOperationException` si el guard no quedó instalado/reutilizado o si no se recorrieron todos los prefabs/escenas. Así, un resultado 247/250 no puede quedar como job success ni confundirse con auditoría completa; los informes parciales se escriben antes del error para permitir diagnóstico.

El workflow `pvz-project-audit.yml` sube `AuditReports` con `if: always()`, incluso si falla el gate de cobertura. También se añadió `ResetAuditState()` para que ejecutar el menú dos veces en la misma sesión de Editor no acumule filas ni contadores de una pasada anterior.

**Validación pendiente:** el cambio de runner/workflow está en el head actual, pero la ejecución real con la licencia de Click Inteligente debe repetirse contra este head. El run 49029333543 attempt 3 comenzó antes de estos cambios y no valida el nuevo gate; sigue en ejecución al momento de esta actualización. El workflow automático del repo PvZ no tiene UNITY_LICENSE y solo valida/omite el job de Editor.
### Distribución del catálogo de 472 scripts y etiquetas de riesgo

El artefacto estático más reciente (run 49043492821, SHA de fuente auditada 52a1fb43828a9d494a71f57cbf1b97d1dc1842c0) contiene 472 filas en `16-script-responsibility-matrix.csv` y 472 filas en `28-script-migration-catalog.csv`. La distribución por área es: Multiplayer 81; Plant gameplay 68; Zombie gameplay 64; World/level content 49; Combat/effects 46; Domain types/contracts 37; UI/presentation 36; Core/global services 31; Frontend/start scene 24; Runtime framework 22; Persistence models 9; Build/framework metadata 3; Editor tooling 2.

Etiquetas estáticas de riesgo (no son fallos confirmados): Unity callbacks 161 scripts; string contracts 107; grid/spatial 78; pool lifecycle 66; persistence 57; large-file 13; network contract 5; reflection/dynamic 4. El informe 25 contiene 87 candidatos de operación costosa dentro de Update/FixedUpdate/LateUpdate; requiere Profiler para confirmar coste real.

Los mayores bloques por métodos aproximados son LV.cs (142), ZombieBase.cs (118), OnlineNetworkServer.cs (108), PlantBase.cs (99), CreatePanel.cs (83), MapManager.cs (60), OnlineNetworkClient.cs (56), ZombieManager.cs (55), LVManager.cs (55), SeedBank.cs (53), SetPanel.cs (52), BattlePlayerList.cs (49) y GameManager.cs (45). Esta lista define el orden recomendado de revisión, no un orden automático de extracción: primero se congelan contratos, luego se separan responsabilidades por lote.
### Corrección del informe de operaciones por frame

El primer scanner marcaba `new Vector2/Vector3/Quaternion/RaycastHit` como managed allocation, aunque son value types. Se excluyeron esos constructores en `Tools/audit_static.py`. El nuevo run [49043713196](https://github.com/ale5is/pvzecopavo/actions/runs/49043713196) terminó success y el informe 25 pasó de 87 candidatos a 38: 13 component-search, 10 instantiate/destroy, 10 spatial-query y 5 coroutine-scheduling; no hay coincidencias del patrón estrecho managed-allocation. No usar el ranking previo de BulletPult/SlotMachine; el actualizado queda en `ARCHITECTURE_OPTIMIZATION_ASSESSMENT.md`. La categoría es deliberadamente conservadora y no sustituye al Profiler.
### Corrección del esquema de datos: excluir NonSerialized

El scanner de contratos 26 también se ajustó: ahora excluye campos públicos marcados `[NonSerialized]`, igual que el índice general de campos serializados. El run [49043809338](https://github.com/ale5is/pvzecopavo/actions/runs/49043809338) terminó success; `CustomMapSave.SavePath` y `CustomLevelSave.SavePath` ya no aparecen en `public_field_schema`, y sus field_count quedan en 9 y 6. Se mantienen 57 clases de contrato (48 DTO/mensajes + 9 modelos de guardado) y 25 clases de mensaje sin Serializable. El JSON de guardado y los modelos runtime no se modificaron.
## 32. Unity Editor: recorrido completo 250/250 y seis referencias perdidas (13-12-2026)

El workflow Click Inteligente [run 49029333543, attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543) terminó `success` con Unity 2022.3.62f3. Artefacto [pvz-unity-editor-audit, ID 16646082732](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543/artifacts/16646082732). El resumen confirma que el guard SWF temporal se instaló, se recorrieron **250/250 prefabs** y **2/2 escenas**, y se inspeccionaron 472 scripts, 416 clips, 155 controllers y 58 shaders. No se generó build de juego; el trabajo fue read-only.

**Reconciliación actual de integridad:**
- **201 Missing Script**: 195 componentes DebugUI (19 prefabs) + 6 Light2D de gameplay: Star (1), Zombie_jackson (2), RhombusPortal (1), SquarePortal (1) y Zombie_digger (1). Ahora Zombie_digger ya fue abierto; el sexto Light2D deja de ser candidato y queda confirmado por Editor.
- **6 referencias de objeto perdidas**: `Star.light2`; `Zombie_digger.HatLight`; `Zombie_digger/Digger_rising_dirt.FTRuntime.SwfClip._clip`; `Zombie_jackson.SpotLight`; `Zombie_jackson.CircleLight`; y `level0.unity → New/Zombie_boss.fla._Stage_.FTRuntime.SwfClip._clip`.
- **170 UnityEvents** persistentes inspeccionados; uno sin método público coincidente: `UIManager.ConfirmPassword` en `Canvas/HostPassword/HostPassword/Confirm`.
- **427 AnimationEvents**, cero nombres sin candidato nominal de método C#; esto no prueba receiver/overload/runtime reachability.
- El reporte Editor cuenta 165 objetos Material: 155 archivos `.mat` + 10 assets de fuente/material de texto; no hay que crear ni borrar materiales para igualar el conteo.

El guard SWF resolvió la discrepancia de `LoadPrefabContents`: el YAML de los tres prefabs mostraba una raíz, y el singleton temporal impide que `ExecuteInEditMode` cree un segundo root al cargar `SwfClip`/`SwfClipController`. El run attempt 3 se ejecutó antes de añadir el gate que hace fallar el job cuando el recorrido es parcial; aun así logró 250/250. El runner actual añade ese gate y `if: always()` para subir diagnósticos; debe repetirse manualmente con la licencia compartida para validar también la nueva lógica de fallo/repetición.

**No reparar automáticamente:** los 195 DebugUI siguen requiriendo aplicar el mapa GUID 195/195; los seis Light2D deben restaurarse con el GUID URP 14.0.12 y conservar los fileID/referencias; los dos clips SWF deben recuperarse desde la fuente original; el evento ConfirmPassword sigue siendo UI legado pendiente de confirmar no activación. No se borró ni modificó ningún asset en este run.
### Workflow de licencia compartida: conservar diagnósticos cuando falle el gate

También se actualizó el workflow manual `ale5is/clickINTELINTE/.github/workflows/pvz-unity-editor-audit.yml`: el paso Upload PvZ Editor audit reports usa `if: always()`. Así, si el runner actual lanza `InvalidOperationException` por cobertura incompleta, el job puede subir los CSV parciales para diagnosticar el asset que falló. El workflow sigue siendo `workflow_dispatch`; no se inició otra ejecución automáticamente. Hay que repetirlo manualmente para validar el runner actualizado.

## 32. Reparación exacta de los seis Light2D faltantes

La causa quedó verificada contra el paquete URP instalado. El proyecto usa URP `14.0.12`; el archivo oficial `Light2D.cs.meta` de Unity Graphics branch `2022.3/staging` (package.json también `14.0.12`) tiene GUID `073797afb82c5a1438f328866b10b3f0`. Los seis componentes usan el GUID antiguo `c88ab7b37c4f350242674d2efd621c19` y `m_Script.fileID=796348501`. La clase actual `UnityEngine.Rendering.Universal.Light2D` incluye `[MovedFrom("UnityEngine.Experimental.Rendering.Universal")]` y conserva los campos serializados relevantes. `URP_LIGHT2D_REMAP.md` enumera los seis fileIDs y prepara el reemplazo exacto de `m_Script` por `fileID:11500000`, GUID `073797afb82c5a1438f328866b10b3f0`, `type:3`, preservando component fileID y todos los valores de luz. No se aplicó aún. Tras aplicarlo, se esperan 201→195 Missing Scripts y 6→2 referencias perdidas.

## 33. Dos SwfClipAsset faltantes: recuperación de origen necesaria

Las otras dos referencias son GUIDs no resueltos `86d6e12196d2cea418c30c84446ebf2b` (Digger rising dirt, secuencia `Default`, frame 12) y `e30b2d486f58dfc4f80a90d78687a533` (Zombie Boss stage, secuencia `spawn`, frame 0). El árbol Git recursivo (13.271 rutas) contiene los atlases `.fla._Atlas_.asset` y sus texturas, pero no los `.fla` originales ni los `FTRuntime.SwfClipAsset` con esos GUIDs. El clip asset contiene secuencias, frames, meshes, materiales y labels; no puede reconstruirse desde el atlas. `SWF_CLIP_ASSET_REPAIR.md` especifica la recuperación requerida. No asignar placeholders ni atlas al campo `_clip`. Estas dos referencias deben permanecer abiertas hasta recuperar los assets originales o las fuentes `.fla`.

### Identidad exacta de los dos SwfClipAsset perdidos

- `Zombie_boss.fla._Stage_` en `level0.unity`: `_clip` referencia `fileID 11400000`, GUID `e30b2d486f58dfc4f80a90d78687a533`.
- `Zombie_digger/Digger_rising_dirt` en `Zombie_digger.prefab`: `_clip` referencia `fileID 11400000`, GUID `86d6e12196d2cea418c30c84446ebf2b`.
- El asset `Assets/Sprite/Digger_rising_dirt.fla._Atlas_.asset` existe, pero su GUID es `7cb741e3713262847b04fbbd1a828376` y su tipo es atlas/sprite; **no** es el `SwfClipAsset` referenciado y no debe asignarse como reemplazo.
- Los dos GUID de clip permanecen en los YAML en los historiales consultados de octubre de 2026; no se encontró un `SwfClipAsset` coincidente en el árbol actual. Recuperar los assets `.meta`/`.asset` originales desde una fuente/commit que los contenga. No generar un clip vacío ni reconstruirlo desde el atlas sin comprobar secuencias, frames, labels y materiales.

## 34. StatsManager: reemplazo de callers con ruta segura y exacta (13-12-2026)

Se volvió a leer la versión base de los seis scripts implicados (GameManager, StatsManager, Shovel, SeedBank, GoOtherMap, Magnetshroom, GoldMagnet) para convertir la recomendación de la sección 29 en un parche de llamadas concreto. La referencia serializada GameManager.StatsManager existe y apunta al componente StatsManager; el componente puede recibir AddStatsNum aunque su GameObject esté inactivo, porque el método de escritura usa GameManager.Instance.StatsAcvSave y no depende de StatsManager.Instance.

### API única recomendada en GameManager

Añadir dentro de GameManager:

```csharp
public static bool TryRecordStat(StatsEnum stat, int amount = 1)
{
    if (Instance == null)
    {
        Debug.LogError("[Stats] GameManager is not initialized; statistic was not recorded: " + stat);
        return false;
    }

    if (Instance.StatsManager == null)
    {
        Debug.LogError("[Stats] StatsManager reference is missing; statistic was not recorded: " + stat);
        return false;
    }

    if (Instance.StatsAcvSave == null)
    {
        Debug.LogError("[Stats] Stats save is not initialized; statistic was not recorded: " + stat);
        return false;
    }

    Instance.StatsManager.AddStatsNum(stat, amount);
    return true;
}
```

Esta variante estática evita depender de StatsManager.Instance/StatsManager.Awake(), utiliza el campo serializado ya enlazado en GameManager y no confunde el tipo StatsManager con el campo homónimo. Devuelve false y registra un error explícito si la ruta de datos no está disponible; no oculta el fallo ni crea un contador alternativo.

### Reemplazos exactos de llamadas

En los archivos base indicados, sustituir únicamente las expresiones de escritura siguientes; conservar los if de jugador local, las condiciones PvP/online, la secuencia de animación, el envío de RPC y los amount actuales:

| Archivo | Ocurrencias actuales | Reemplazo |
|---|---:|---|
| Assets/Scripts/05_UI/Shovel.cs | 1 × StatsManager.Instance.AddStatsNum(StatsEnum.ShovelOffNum) (línea 134) | GameManager.TryRecordStat(StatsEnum.ShovelOffNum); |
| Assets/Scripts/05_UI/SeedBank.cs | 3 × StatsManager.Instance.AddStatsNum(StatsEnum.NutFirstAidNum) (líneas 2143, 2168, 2194) | GameManager.TryRecordStat(StatsEnum.NutFirstAidNum); en cada una |
| Assets/Scripts/01_Gameplay/World/GoOtherMap.cs | 1 × StatsManager.Instance.AddStatsNum(StatsEnum.ChangeMapNum) (línea 124) | GameManager.TryRecordStat(StatsEnum.ChangeMapNum); |
| Assets/Scripts/01_Gameplay/Plants/Magnetshroom.cs | 1 × StatsManager.Instance.AddStatsNum(StatsEnum.AbsorbEquipNum) (línea 97) | GameManager.TryRecordStat(StatsEnum.AbsorbEquipNum); |
| Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs | 1 × StatsManager.Instance.AddStatsNum(StatsEnum.AbsorbEquipNum, Equips.Count) (línea 140) | GameManager.TryRecordStat(StatsEnum.AbsorbEquipNum, Equips.Count); |

**Reconciliación importante:** el Shovel tiene además una segunda llamada, en línea 159, a GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ShovelOffNum). No forma parte de las siete referencias a StatsManager.Instance del hallazgo original, porque ya usa la referencia serializada de GameManager; para uniformidad, reemplazarla también por GameManager.TryRecordStat(StatsEnum.ShovelOffNum);. Total del lote: **ocho callsites** (siete dependientes del singleton del panel + una ruta directa que se normaliza).

### Límite de este parche

No mover el componente en la jerarquía, no activar Statistics para inicializarlo, no duplicar StatsManager, no cambiar StatsEnum, no reordenar llamadas alrededor de los RPC ni cambiar quién cuenta (local player). El parche no resuelve por sí solo las nueve rutas históricas que omiten estadísticas mediante null-checks; esas rutas deben migrarse al mismo método solo después de comprobar que el incremento original era intencional y ocurre una sola vez.

### Pruebas de aceptación

1. Entrar a una partida nueva sin abrir MoreOption/StatisticsPage; confirmar que el GameObject de la página sigue inactivo.
2. Ejecutar las ocho rutas anteriores; cada contador debe aumentar una sola vez y Equips.Count debe conservar el incremento múltiple.
3. Probar host y cliente: solo el jugador que satisface el PlacePlayer == LocalPlayerSave.playerName original debe contar los objetos absorbidos.
4. Desconectar deliberadamente GameManager.StatsManager en una escena de prueba: la llamada no debe lanzar NRE y debe producir el error explícito, no escribir en un contador alternativo.
5. Guardar/cargar el perfil y comparar StatsSave.OtherStats antes/después; no debe perderse ni duplicarse ningún incremento.
6. Unity Editor 2022.3.62f3 + Play Mode; no basta con la comprobación estática.

**Estado:** API y sustituciones documentadas a partir de los callsites base exactos; no se modificó ningún script runtime ni escena. Requiere aplicarse en la fase de migración controlada y pasar las pruebas anteriores.


## 35. Revalidación del detector Serializable en CI (13-12-2026)

Se corrigió Tools/audit_static.py para que el atributo se asocie únicamente al bloque de atributos contiguo a cada declaración de clase y reconozca las formas Serializable, System.Serializable y SerializableAttribute (incluido el alias global::). La implementación evita que un atributo de una clase anterior se herede por proximidad dentro de la ventana fija de 180 caracteres.

La ejecución [49047225859](https://github.com/ale5is/pvzecopavo/actions/runs/49047225859) terminó **success** sobre el commit 3d1ad4dc3d07cbc4a8e5b29dc764b21e8aac941b. Pasaron py_compile, el escaneo completo, la validación de los 29 reportes y la subida del artefacto [16647163568](https://github.com/ale5is/pvzecopavo/actions/runs/49047225859/artifacts/16647163568). El CSV 26 resultante conserva **57 contratos** (9 modelos de guardado + 48 mensajes), con **25 DTO sin atributo** y 32 tipos con atributo; los 25 nombres sin atributo coinciden con el inventario de la sección R-16. Esto valida el detector estático corregido, no la serialización real de Unity ni el protocolo host/cliente.

El commit de esta nota solo actualiza documentación; el workflow estático se ejecutó contra el commit de código indicado arriba. La nueva ejecución de Unity Editor con Click Inteligente sigue pendiente: el run 49029333543 attempt 3 no contiene el runner actualizado con el gate estricto y los seis smoke tests.


## 36. Cobertura real de pruebas JsonUtility: seis de 25 DTO y gate pendiente (13-12-2026)

Se releyó el código actual de `Assets/Editor/ProjectAuditRunner.cs` (blob `25d13c904be3eb013a4c7aa1d1c5b033680205e1`). La auditoría ejecuta `AuditDtoJsonRoundTrips()` con fixtures para exactamente seis tipos: `SynGrid`, `PlayerMap`, `FallHailSpawn`, `MeltSpawn`, `VaseSpawn` y `TimetableSyn`. Los predicados comprueban sus campos después de `JsonUtility.ToJson` + `FromJson<T>`; `RecordDtoRoundTrip` registra `PASS/FAIL`, JSON y excepción si la hubiera.

**La cobertura no cierra R-16 todavía:**
- De los 25 tipos sin `[Serializable]`, seis tienen una prueba de round-trip y 19 no tienen fixture.
- Los seis resultados son diagnósticos: el resumen declara expresamente que un `FAIL/ERROR` no aborta el recorrido.
- El workflow `pvz-project-audit.yml` solo valida que existan los reportes CSV/MD; no analiza los resultados `PASS/FAIL` de DTO.
- Por tanto, un Unity Editor run exitoso no demuestra que los DTO se serialicen correctamente. Tampoco prueba compatibilidad con payloads históricos ni interoperabilidad entre host y cliente.

### Inventario de los 19 tipos sin fixture actual

`AddCardBag`, `CardSpawn`, `ClickedSun`, `ConnectInfo`, `FlagMeterSyn`, `GetAcvment`, `JoinSpecApply`, `JoinTeamApply`, `PortalSpawn`, `PrivateChatMsg`, `PvPModeSyn`, `PvPTeamList`, `ReConnectInfo`, `SelectCard`, `SelectPrepare`, `SlotMchBag`, `SpectList`, `SynBooty` y `WaitReconnectBag`.

### Trabajo necesario antes de cerrar R-16

1. Crear un fixture no-default por cada uno de los 25 tipos, incluyendo todos sus campos públicos y valores representativos; para listas/arrays, probar colección vacía y colección con elementos; para enums, probar valores definidos y no asumir que el valor cero es representativo.
2. Incluir `SlotMchBag.card` y verificar primero el contrato serializable de `SlotMachineCard`; no alterar su forma ni el mensaje type1/type2 existente.
3. Para cada tipo, verificar que el JSON contiene las claves esperadas y que todos los valores sobreviven al round-trip. Un objeto vacío que se serializa como `{}` no debe poder pasar.
4. Añadir fixtures JSON legacy con campos omitidos para confirmar los valores por defecto que espera el código consumidor; no confundir compatibilidad con un JSON nuevo con compatibilidad hacia payloads históricos.
5. Hacer que el paso de validación de DTO falle si falta una prueba, si el JSON no contiene los campos esperados o si algún valor no sobrevive. Mantener la subida de reportes con `if: always()` para conservar diagnósticos.
6. Ejecutar en Unity 2022.3.62f3 con licencia y luego validar al menos un flujo host→cliente y cliente→host por familia de mensajes antes de aplicar los atributos en el lote de migración.

**No se cambió el runner ni se añadió [Serializable] en esta fase.** El código actual confirma una prueba parcial de seis DTO, no una suite completa. R-16 sigue abierto; no usar el éxito del workflow de recorrido de assets como criterio de aceptación de serialización.


## 37. UnityEvent persistente sin método receptor: ConfirmPassword (13-12-2026)

Se cotejó el único UnityEvent sin método público coincidente: objeto `Canvas/HostPassword/HostPassword/Confirm`, destino `UIManager.ConfirmPassword`. El método no existe en `UIManager.cs`. Luego se rastreó el árbol serializado: el botón `Confirm` (GO fileID 191) está dentro de `HostPassword` GO 1430, cuyo padre GO 429 tiene `m_IsActive: 0`; por tanto, el panel legado completo está inactivo en la jerarquía y el botón no puede recibir input en el flujo actual.

Se comprobó el flujo multiplayer vigente:
- `MultiplayerUI.InitializeFields()` desactiva los canvas al iniciar.
- El objeto de escena `HostLocButton` (GO 594) tiene `StartScene.HostButton`; su `OnMouseDown` llama `MultiplayerUI.Instance.OpenHostCanvas()`.
- El canvas `HostGameC` contiene el campo `hostPasswordInput` enlazado a `MultiplayerUI`.
- El botón activo de creación tiene UnityEvent a `MultiplayerUI.CreateGame`; ese método lee `hostPasswordInput.text` y llama `OnlineNetworkServer.StartServer(..., password)`.
- Join y Relay tienen sus propios métodos/canvas en `MultiplayerUI`.

Por tanto, `ConfirmPassword` pertenece a una UI de host antigua desactivada; no es el botón del flujo multiplayer actual. No crear un método vacío ni enlazarlo a `CreateGame`: eso conectaría un panel legado a un flujo distinto y podría duplicar la entrada. La acción correcta para esta auditoría es conservarlo como evento roto dormido, marcar el panel para limpieza futura y eliminarlo solo después de confirmar que ningún prefab/animator lo reactiva.

**Estado:** evento inexistente confirmado y clasificado como legacy inactivo; flujo multiplayer actual rastreado hasta `HostButton → OpenHostCanvas → CreateGame → StartServer`. No se modificó escena, prefab ni script.

## 38. Remapeo determinista preparado y contrato de los dos SwfClipAsset ausentes (13-12-2026)

### 38.1 Herramienta de remapeo preparada, todavía en modo de solo lectura

Se añadió `Tools/apply_unity_script_remaps.py` con el mapa versionado `Tools/debugui-script-guid-map.json`. La herramienta:
- Por defecto ejecuta *dry-run*; solo escribe YAML al recibir `--apply`.
- Busca exclusivamente los 17 widgets `Assets/GameObject/DebugUI*.prefab`, los dos canvas de Resources y los cinco prefabs con Light2D.
- Para DebugUI resuelve por pareja exacta (GUID sintético, `m_Script.fileID`), nunca por GUID solo.
- Para Light2D exige simultáneamente ruta, ancla de componente, GUID antiguo y fileID antiguo.
- Cambia únicamente la línea `m_Script` a `fileID: 11500000` y GUID actual. Conserva ancla/fileID del componente, GameObject, campos, eventos y referencias.
- Aborta si el número de reemplazos no coincide con 195 DebugUI + 6 Light2D, o si encuentra un componente Light2D objetivo con referencia inesperada.

Se añadió `Tools/test_apply_unity_script_remaps.py` con cuatro pruebas: todas las parejas del mapa, preservación de campos/refs, coincidencia estricta de Light2D y no modificación de componentes ajenos. El workflow está actualizado para compilar el script, ejecutar las pruebas y validar el dry-run antes del escaneo general. No se habilitó `--apply` en CI y no se modificó ningún prefab.

### 38.2 Dos referencias a clips FlashTools que no existen en el árbol versionado

La inspección directa de los YAML actuales encontró exactamente estas referencias de `SwfClip._clip`:

| Asset | Componente SwfClip | Clip GUID ausente | Secuencia / frame guardados |
|---|---:|---|---|
| `Assets/GameObject/Zombie_digger.prefab` | `114356319167443197` | `86d6e12196d2cea418c30c84446ebf2b` | `Default` / 12 |
| `Assets/Scenes/level0.unity` | `5478` | `e30b2d486f58dfc4f80a90d78687a533` | `spawn` / 0 |

El código fuente de FlashTools sí está presente. `SwfClipAsset` no es un clip vacío intercambiable: contiene `Sprite`, `FrameRate`, `Sequences`; cada secuencia contiene frames y cada frame conserva etiquetas, geometría de malla (submeshes, vertices, UVs, colores aditivos/multiplicativos) y materiales. El componente también guarda nombre de secuencia y frame actual. Por eso crear un ScriptableObject vacío, reasignar un clip de otro objeto o quitar `SwfClip` eliminaría comportamiento/animación y no repara el contrato.

Se comparó el árbol de `repair/full-project-audit` y el árbol de la rama de auditoría: ambos contienen runtime FlashTools y shaders, pero no contienen archivos `.swf` ni assets de clip que resuelvan estos GUID. Los dos GUID tampoco aparecen como recursos versionados encontrados por la búsqueda de código. No hay datos fuente suficientes para reconstruir las mallas, secuencias y materiales exactos.

**Recuperación requerida:** localizar en el proyecto original/backup los dos ScriptableObjects y sus archivos `.meta` correspondientes, o recuperar los SWF originales junto con la versión compatible del importador FlashTools y regenerar los clips. Al recuperar, verificar que los GUID enlacen exactamente y comparar sprite, frame rate, nombres/cantidad de secuencias, cantidad de frames, etiquetas, vértices/índices, UVs, colores y materiales. Después probar la animación del casco de Zombie Digger y el efecto `spawn` de `level0`.

**Estado:** el remapeo de los 201 Missing Scripts está preparado con una herramienta opt-in y pruebas; sigue sin aplicarse ni validarse en Unity Editor. Los dos clips SWF permanecen bloqueantes para una migración que preserve comportamiento.


## 39. Validación CI del remapeo y recuento real (13-12-2026)

El workflow estático actualizado terminó correctamente en el commit de herramienta `287e7a9b2f8fe53e4f1f0f3f85f0709bbe16b633`:
- Run [49047890504](https://github.com/ale5is/pvzecopavo/actions/runs/49047890504): `success`.
- Se completaron `py_compile` del scanner y de la herramienta, cuatro pruebas unitarias, dry-run del remapeo, escaneo de los 472 scripts/activos, validación de los 29 informes y subida del artefacto.
- Artefacto [16648565225](https://github.com/ale5is/pvzecopavo/actions/runs/49047890504/artifacts/16648565225).
- Se descargó y revisó `27-debugui-script-remap.csv`: 195 filas de componentes, las 195 con estado `mapped`; cero GUID sintéticos sin mapa y cero discrepancias de conteo.
- El dry-run también verificó los seis objetivos Light2D con GUID/fileID de origen exactos y no escribió cambios en los prefabs.

**Alcance de este éxito:** valida el scanner, la lógica de transformación YAML y los conteos contra los archivos versionados. No significa que el remapeo se haya aplicado ni que Unity haya importado los componentes reemplazados. Los 195 DebugUI y seis Light2D siguen intactos hasta la fase de migración controlada y validación Editor.


## 40. CI del parche DTO: dry-run y pruebas completados (13-12-2026)

El workflow [49048138218](https://github.com/ale5is/pvzecopavo/actions/runs/49048138218) terminó `success` en el commit `724c3a539e8df63a4eb85f8298b0bef99ed1809a`. Pasaron:
- compilación Python de scanner y ambas herramientas de parche;
- cuatro pruebas del remapeo YAML;
- tres pruebas del parche `[System.Serializable]` (incluye las 25 declaraciones);
- dry-run de los 25 DTO y dry-run de los 201 componentes;
- escaneo del proyecto y validación/subida de los 29 reportes.

Este run confirma que ambos parches opt-in están bien formados, que el inventario de objetivos coincide y que no se escriben cambios en modo predeterminado. No ejecutó Unity ni aplicó cambios C# o YAML. Los 25 DTO, 195 DebugUI y seis Light2D siguen sin modificarse.


## 41. Seis estados Animator sin Motion: revisión contextual, no son seis fallos (13-12-2026)

Se cotejaron los seis estados `m_Motion: {fileID: 0}` del índice estático con capas, transiciones y llamadas de los scripts:

| Controller / state | Capa | Contexto confirmado | Clasificación |
|---|---|---|---|
| `Squash_Controller` / `New State` | Eye Layer | La capa ocular tiene peso 1; `Squash.SetEyeTex(100)` llama `PlayAnim("anim_blink", 1)`; el clip `anim_blink` vuelve al estado vacío | Estado neutral de ojos, intencional |
| `ScaredyShroom_Controller` / `New State` | Eye Layer | `ScaredyShroom.SetEyeTex(100)` reproduce `anim_blink` en layer 1; el estado vacío es el reposo ocular | Estado neutral de ojos, intencional |
| `FrontYardLeaf` / `New State` | Base Layer | `FrontYard.WindScaleReset`/actualización establece `Change=0` sin viento, `1` o `2` según dirección; las transiciones de controlador usan esos valores | Reposo sin viento, intencional |
| `BackYardLeaf` / `New State` | Base Layer | `BackYard` establece `Change=0` sin viento y `1/2` según dirección; coincide con las transiciones | Reposo sin viento, intencional |
| `Cage_Controller` / `New State` | Base Layer | `Cage.HurtThis` ejecuta `Animator.Play("CageSplit")` al romperse; el clip/estado no requiere transición desde el estado base | Reposo previo a ruptura, intencional |
| `SlotMachine_Controller` / `New State` | Base Layer | `SlotMachine` reproduce `down` al iniciar, `up` durante el giro y `New State` al cerrar/ocultar la máquina | Reposo de máquina cerrada, intencional |

**Conclusión:** no agregar clips vacíos ni crear transiciones automáticas. El informe estático los marca como candidatos porque ve `fileID: 0`, pero el contexto confirma estados neutrales o estados activados por código. Se mantienen los seis controladores sin cambios. La validación visual de cada animación sigue pendiente de Unity/Play Mode, pero estos seis registros no deben contarse como defectos confirmados ni repararse mecánicamente.


## 42. ConfirmPassword: el botón pertenece a un panel legacy inactivo, no al flujo de host actual (13-12-2026)

Se amplió el rastreo del evento en `Assets/Scenes/level0.unity`:
- El botón está en `Canvas/HostPassword/HostPassword/Confirm` (GameObject fileID `191`); el listener apunta al componente `5764` del Canvas, assembly type `UIManager`, método inexistente `ConfirmPassword`.
- El componente `5764` usa GUID `8fee9c72e836bc0b2aee6c80f9b602fb`, que coincide con `Assets/Scripts/00_Core/UIManager.cs.meta`. El script no declara el método.
- El padre exterior `Canvas/HostPassword` (GameObject fileID `429`) está guardado inactivo. El objeto interior `HostPassword` (fileID `1430`) está activo solo dentro de ese padre inactivo.
- El componente `MultiplayerUI` está en el mismo Canvas, pero sus campos serializados apuntan a `HostGameC`, `JoinGameLoc`, `HostGameOnline` y `JoinGameOnline`, no al panel legacy `HostPassword`.
- El flujo actual de `MultiplayerUI` toma la contraseña desde `hostPasswordInput` y ejecuta `CreateGame()`/`OnlineNetworkServer.StartServer(..., password)`; Relay usa `CreateRelayGame()`. No depende de `UIManager.ConfirmPassword`.

**Diagnóstico actualizado:** el listener roto está dentro de un panel legacy que no forma parte de los cuatro canvas conectados al flujo actual de `MultiplayerUI`. Es muy probable que sea UI obsoleta, no una interrupción del flujo de host vigente. Aun así, no se elimina el panel ni se redirige el botón en auditoría: antes de migrar se debe comprobar que ningún código lo activa por nombre/reflexión y que ningún evento externo depende de él. Si se confirma que no tiene consumidores, el reemplazo más conservador es retirar solo el listener inválido (o el panel legacy completo en un cambio separado), conservando los cuatro canvas y sus campos de contraseña actuales. No añadir un método vacío ni conectar a `CreateGame` sin cambiar el contexto de formulario.


## 43. ReplacePlant: ruta real de FrozenEvolution y contrato de replicación (13-12-2026)

El índice de callers confirma que `SeedBank.ReplacePlant(PlantBase, PlantType)` tiene un único caller textual: `PlantBase.Frozen()` (línea base 1181). No es un reemplazo genérico de plantas.

### Secuencia observada en código

1. `PlantBase.Frozen()` incrementa `FrozenLevel`. En el branch de evolución, el servidor emite primero un `SynItem` de tipo Plant con `SynCode[1]=6` para reproducir el efecto de congelación en el cliente.
2. Obtiene el prefab de efecto `FrozenEvolutionParticle` y llama `SeedBank.Instance.ReplacePlant(this, FrozenEvolution)`.
3. `ReplacePlant` instancia el nuevo tipo, copia `PlacePlayer`, guarda `currGrid`, ejecuta `plant.Dead()` sobre la entidad antigua y llama `PlantConfirm(newPlant, currGrid, -2, 3, newPlant.PlacePlayer)`.
4. `Dead()` limpia relaciones/grid y, en servidor, envía el mensaje de muerte para el `OnlineId` antiguo.
5. `PlantConfirm` asigna un nuevo `OnlineId` en servidor, emite `PlantSpawn` (type1/type2 = 2/0), inicializa con `SPcode != 3` igual a false y usa `NeedSun=-2` para no cobrar soles.
6. Al volver de `ReplacePlant`, `Frozen()` envía el mensaje `SynItem` de estado congelado (type1/type2 = 1/6) con `SynCode[1]=3` y el `OnlineId` del objeto antiguo. El handler cliente busca por ese ID y llama `OnlineSynPlant`; si el orden fiable de mensajes ya procesó muerte + spawn, el objeto antiguo ya no está y este último estado no encontrará entidad.

### Punto que requiere caracterización, no parche especulativo

El nuevo objeto nace con el estado por defecto de `PlantBase`; `ReplacePlant` no copia `FrozenLevel`, `isFrozen`, ni el `OnlineId` anterior. El último mensaje de congelación usa el ID anterior. Esto puede ser intencional si la evolución reinicia el estado de congelación; también puede ser una sincronización redundante/obsoleta. No cambiarlo sin definir el comportamiento de diseño.

Además, `Dead()` llama a `ClearGrid`, que también procesa `CarryPlant` y `ProtectPlant`; la sustitución no es una asignación simple de tipo y debe probarse con plantas base, protectoras y portadoras. El caller de `Frozen()` propaga el congelamiento a algunas relaciones, pero no en todos los vectores/estados.

### Pruebas requeridas antes de extraer o refactorizar

- Host + un cliente: evolucionar cada tipo que declare `FrozenEvolution`; confirmar un único death del ID anterior, un spawn del nuevo ID, misma celda, propietario, coste cero y sin duplicados.
- Confirmar si el nuevo tipo debe iniciar con `FrozenLevel=0` o heredar el valor; comprobar el comportamiento en el servidor y en el cliente después de la secuencia completa.
- Ejecutar con `ProtectPlant`, `CarryPlant`, plantas protectoras y plantas portadoras; verificar que ninguna entidad desaparezca, quede huérfana o cambie de padre incorrectamente.
- Verificar la entrega/orden de mensajes Netcode y que el `SynItem` final con ID anterior no deje estado divergente.

**Estado:** mapa de caller y secuencia de red documentados; no se modificó `PlantBase`, `SeedBank`, DTO ni protocolo. Este flujo debe quedar caracterizado antes de extraer un `PlantReplacementService` o tocar el orden de replicación.


## 44. AnimationEvent receiver wiring: tres patrones distintos que la refactorización debe conservar (13-12-2026)

El inventario estático registra 427 AnimationEvents. Todos encuentran al menos un método candidato por nombre, pero eso por sí solo no valida el componente receptor. Se revisaron los tres dispatchers reutilizados por prefabs y sus dependencias reales:

| Dispatcher | Presencia en prefabs | Cómo obtiene el receptor | Invariante de jerarquía/serialización |
|---|---:|---|---|
| `PlantAnimEvent` | 66 componentes / 61 prefabs | En `Start()`: `transform.parent.GetComponent<PlantBase>()` | Debe seguir en el hijo directo cuyo padre tiene `PlantBase`; el método no comprueba null antes de invocar |
| `ZombieAnimEvent` | 72 componentes / 51 prefabs | En `Start()`: `transform.parent.parent.GetComponent<ZombieBase>()` | Debe seguir a dos niveles del root con `ZombieBase`; los eventos de movimiento/ataque/muerte dependen de ese receptor |
| `PlantZombieAnimEvent` | 21 componentes / 21 prefabs | Campo público `zombie`, asignado por `PlantZombie.InitZombieHpState()` mediante `PlantHeadAnimator.GetComponent<PlantZombieAnimEvent>()` y `animationEvents.zombie = this` | El campo `zombie` está serializado como fileID 0 en los 21 prefabs de origen; eso es intencional porque se enlaza al inicializar cada instancia. El handler debe estar en el mismo GameObject que `PlantHeadAnimator`. |

### Riesgos de refactorización

- No mover `PlantAnimEvent` o `ZombieAnimEvent` a un GameObject distinto del Animator sin cambiar explícitamente su resolución del receptor y validar todos los clips.
- No intentar rellenar manualmente los 21 campos `PlantZombieAnimEvent.zombie` en prefab: apuntarían a una instancia de escena inexistente. Mantener la asignación runtime y garantizar que `InitZombieHpState()` ocurre antes de reproducir eventos.
- `PlantZombie.InitZombieHpState()` ya registra warning si falta `PlantZombieAnimEvent` y error si `PlantHeadAnimator` es null. La auditoría de prefab debe comprobar el componente en el mismo GameObject, además de que la referencia `PlantHeadAnimator` esté asignada.
- Los métodos de los tres dispatchers delegan a `PlantBase`/`ZombieBase`; extraer lógica de gameplay no implica renombrar métodos AnimationEvent ni trasladarlos a un servicio que Unity no invoque como receptor.

### Pruebas de aceptación

1. Instanciar los 61 prefabs de planta con `PlantAnimEvent`; verificar que el padre directo resuelve exactamente el `PlantBase` de esa instancia.
2. Instanciar los 51 prefabs con `ZombieAnimEvent`; verificar que el abuelo resuelve exactamente el `ZombieBase` correspondiente.
3. Instanciar los 21 prefabs PlantZombie, ejecutar el ciclo real de inicialización y comprobar `PlantHeadAnimator != null`, componente en el mismo GameObject y `animationEvents.zombie == this`.
4. Reproducir los clips con eventos representativos: movimiento, ataque, muerte, `SpecialEvent1..6`, `WaitAnim`, `DropHead` y `DirectDead`. Comprobar que el evento llega una sola vez al receptor correcto y que el servidor/cliente conserva su autoridad.

**Estado:** dependencias y patrones de wiring identificados; no se movieron componentes ni se alteró ningún AnimationClip. El mapa de nombres de eventos es estático; la aceptación final requiere instanciación y Play Mode en Unity.


## 45. Búsqueda de recuperación de los clips en todas las ramas y Releases (13-12-2026)

Se amplió la recuperación de los dos `SwfClipAsset` a todas las ramas remotas listadas por GitHub:
- `main`
- `fix/android-touch-placement`
- `refactor/architecture-audit`
- `repair/full-project-audit`
- `repair/mobile-pc-audit`
- `repair/sun-coin-shader-animation-audit`

En las seis ramas aparecen el runtime `FTRuntime/SwfClip*.cs`, los atlas `Digger_rising_dirt.fla._Atlas_.asset` y `Zombie_boss.fla._Atlas_.asset` y sus PNG, pero no aparecen los ScriptableObjects de clip, los fuentes `.fla` ni archivos `.swf` que puedan regenerarlos. La API de Releases del repositorio no devuelve releases ni assets adjuntos.

**Resultado de recuperación:** no hay copia recuperable en las ramas o Releases del repositorio actual. La recuperación requiere un backup/proyecto original externo o los fuentes FLA. No se fabrican placeholders ni se reasignan atlas.


## 46. Persistencia de CustomMap/CustomLevel: SavePath es runtime-only y se reconstruye al cargar (13-12-2026)

Se revisaron los nueve modelos de guardado del inventario y sus tipos anidados. Los nueve modelos de `Assets/Scripts/04_Save/Models` tienen `[Serializable]`; el faltante de 25 atributos pertenece a DTO de red, no a los modelos de guardado identificados. En `UserSave`, `SpItem` es enum (no una clase anidada que requiera `[Serializable]`); `MapSeries` y `TileType` también son enums.

Dos modelos tienen metadatos de ruta explícitamente excluidos del JSON:
- `CustomMapSave.SavePath` tiene `[NonSerialized]`.
- `CustomLevelSave.SavePath` tiene `[NonSerialized]`.

El ciclo actual reconstruye esa propiedad después de deserializar:
- `LoadCustomMapFileInternal` valida dimensiones, normaliza el nombre, inicializa `tileTypes` si es null, asigna `map.SavePath = canonicalPath` y luego admite la ruta en la lista cargada.
- `LoadCustomLevelFileInternal` valida que el nivel no esté vacío, normaliza nombre/lista `mapTypes`, asigna `level.SavePath = canonicalPath` y luego lo agrega.
- Las cargas enumeran `.config`, `.config.bak`, extensión legacy y backup legacy; una copia corrupta/inválida no bloquea que una alternativa válida se recupere.
- `SaveCustomMapFile` y `SaveCustomLevelFile` exigen que la ruta esté directamente dentro del directorio administrado `custom/maps` o `custom/levels` y que termine en `.config`; después escriben JSON cifrado mediante `TryWriteSaveFile`.
- `TryWriteSaveFile` escribe primero `.tmp`, usa `File.Replace` o fallback con backup y restauración en error.

**Conclusión de migración:** no serializar `SavePath` ni convertirlo en un campo persistente. Es metadato runtime derivado del archivo validado. La extracción futura debe conservar la asignación posterior a deserialización, canonicalización, recuperación legacy/backup, validación de directorio y escritura temporal; mover solo el DTO sin mover este ciclo rompería SaveCustomMap/SaveCustomLevel.

### Pruebas de caracterización necesarias

- Cargar un `.config` válido y comprobar que `SavePath` se reconstruye con ruta canónica.
- Recuperar desde `.config.bak`, extensión legacy y backup legacy cuando la copia primaria esté corrupta o inválida.
- Rechazar dimensiones inválidas de mapa y niveles vacíos sin marcar el path como cargado, permitiendo fallback.
- Rechazar rutas fuera de `custom/maps` y `custom/levels`, rutas de otro perfil y extensiones distintas de `.config`.
- Simular fallo entre escritura temporal, replace/copy/delete/move y comprobar que queda una copia recuperable.
- Verificar que el JSON no contiene `SavePath` y que cargarlo siempre lo vuelve a asignar.

**Estado:** contrato estático y flujo de recuperación rastreados; no se modificaron los modelos ni el código de persistencia. Falta ejecutar pruebas de archivos/IO en Unity/entorno objetivo.


## 47. PlantConfirm: punto central real de creación, cobro y replicación (13-12-2026)

El índice de callers y la inspección de los 14 callsites confirman que `SeedBank.PlantConfirm` no es un método de UI: es el caso de uso central de colocación de plantas. Los callers no se deben cambiar a un servicio nuevo de forma independiente; primero se extrae una implementación única y se conserva `SeedBank.PlantConfirm` como fachada compatible.

### Los 14 callsites observados

| Caller | Contexto | Parámetros/semántica observada |
|---|---|---|
| `ChatInput` | Herramienta/debug de plantación en área | `NeedSun=-2`, `SPcode=0`; llama antes a `CheckPlant` |
| `PlantManager` | Preparación/spawn de mapa | `NeedSun=-2`, `SPcode=3`; sin coste ni efecto de colocación |
| `CreatePanel` | Editor/creación de contenido | `NeedSun=-2`, `SPcode=3`; destruye instancia si falla |
| `PlantCard` (3) | Colocación por carta normal y en múltiples grids | coste de carta; `SPcode=2` para Imitater y 0 para normal |
| `SeedBank` | Plantación especial tipo columna | `NeedSun=-1` para derivar el coste desde la carta; propaga `SPCode` |
| `SeedBank.ReplacePlant` | Evolución por congelación | `NeedSun=-2`, `SPcode=3`; mantiene grid/propietario, asigna nueva entidad |
| `GuestPlayerManager` | Jugador local invitado | coste de carta; 2 para Imitater, 0 para normal |
| `OnlineNetworkClient` | Recepción de `PlantSpawn` autorizado | `NeedSun=-1`, `SPcode` y propietario del mensaje; replica local sin reemitir |
| `OnlineNetworkServer` | Comando de colocación validado del cliente | coste calculado desde carta; valida selección/propietario y confirma en host |
| `Roof` | Colocación automática de macetas | `NeedSun=0`, `SPcode=3` |
| `RottenImitater` | Conversión de planta | `NeedSun=-2`, `SPcode=0`; aplica Hypno/Rat después |
| `Imitater` | Transformación de Imitater | `NeedSun=-2`, `SPcode=1`; activa modo blanco/negro |

### Contrato funcional dentro de PlantConfirm

La implementación actual centraliza y ordena:
1. Validación de referencias requeridas (plant, grid, managers).
2. Sustitución de Imitater cuando `SPcode==2`, copia de datos, identidad y destrucción de instancia temporal.
3. Asignación de `OnlineId` en servidor y emisión de `PlantSpawn` con tipo, propietario, posición y `SPcode`.
4. Alta en `PlantManager.plants`.
5. Resolución de `NeedSun==-1` desde la carta; `FreeDay` fuerza coste cero; `NeedSun==-2` es un sentinel que se convierte en cero al cobrar.
6. `InitForPlace(grid, CurrOrderNum, SPcode != 3)`; `SPcode==3` suprime `PlaceEff`.
7. `SetGridInfo`: plantas base, carry/protect, sustitución de nueces de primeros auxilios, limpieza de ocupantes y stats.
8. Cobro del recurso según tipo de planta y propietario; `SPcode==1` abre blanco/negro; PvP puede aplicar `RatThis`; termina con `PlaceOverEvent`.

### Segundo punto de entrada al mismo contrato: MoveToGrid

`PlantBase.MoveToGrid` no llama a `PlantConfirm`: valida con `SeedBank.CheckPlant`, limpia la celda anterior, llama `PlaceOn`, luego `SeedBank.SetGridInfo` y envía `SynItem` code 12 en servidor. Por tanto, extraer solo `PlantConfirm` y dejar `SetGridInfo` dentro de SeedBank mantendría un acoplamiento inverso desde `PlantBase`. El servicio destino debe ofrecer la operación de registro de grid que usen ambos casos, con `SeedBank.SetGridInfo` como adaptador temporal si es necesario.

### Orden de extracción y pruebas

- Extraer una única implementación `PlantPlacementService.Confirm(...)` con parámetros tipados (cost policy, placement mode, owner, network authority) sin perder compatibilidad de los 5 valores de `NeedSun`/`SPcode` usados.
- Mantener temporalmente `SeedBank.PlantConfirm` y `SeedBank.SetGridInfo` como wrappers; actualizar los 14 callers solo después de probar equivalencia.
- No duplicar el cobro en el caller ni en el servicio; el servicio confirma creación y solo cobra después de tener una instancia válida y un grid aceptado.
- Caracterizar Imitater, FirstAidNut, BasePlant/Carry/Protect, FreeDay, PvP, modo Roof, columna especial, invitado local, host, cliente y custom editor.
- Verificar rollback: si el factory falla o la confirmación devuelve false, no queda planta registrada, no se cobra recurso y no se emite `PlantSpawn`.
- Verificar red: host valida card/propietario/posición; cliente solo aplica `PlantSpawn` recibido; cliente no vuelve a emitir spawn.

**Estado:** caller map y contrato de colocación rastreados con precisión; no se movió `PlantConfirm`, `SetGridInfo`, `PlantBase.MoveToGrid` ni ningún caller. Esta extracción requiere caracterización y pruebas de red antes de refactorizar.


### Dependencias de escena implícitas en el branch PvP

En la ruta de envío del host, si `LV.CurrLVType == PvP`, `PlantConfirm` llama `PvPSelector.Instance.IsSameTeam(PlacePlayer)` sin null-check. `IsSameTeam` a su vez usa `GameManager.Instance` y `SpectatorList.Instance`. Se verificó que `level0.unity` contiene los componentes activos `PvPSelector` (component fileID `6292`, GameObject `1466`) y `SpectatorList` (component fileID `5671`, GameObject `819`); ambos establecen sus singletons en `Awake`.

Esto es una precondición de composición real, no una dependencia opcional. El futuro servicio debe recibir una política/adapter PvP o validar explícitamente esa composición antes de emitir el spawn. No sustituir el null-check por un fallback que coloque plantas en coordenadas no reflejadas: la inversión horizontal de la posición en equipos opuestos forma parte del protocolo PvP.


## 48. CheckPlant: validador separado de Confirm y 18 callsites (13-12-2026)

`SeedBank.CheckPlant(PlantBase, Grid, int NeedSun, string PlacePlayer)` tiene 18 callsites textuales. Su responsabilidad es validar una intención antes de colocar/mover, no crear la entidad ni cobrar. No debe fusionarse mecánicamente dentro de `PlantConfirm`, porque hay spawns internos/escena que usan `PlantConfirm` con distintos contratos y porque el cliente recibe una colocación ya autorizada.

### Qué valida hoy

- Instancia de planta/grid y disponibilidad de `LV`/ `PlayerManager`.
- `NeedSun==-1`: deriva coste desde `GetPlantNc(plant.GetPlantType())`; `FreeDay` fuerza coste cero.
- Recurso correcto según planta normal/zombi y jugador `PlacePlayer`.
- PvP: `PvPSelector` presente, equipo del jugador frente al tipo de grid y compatibilidad de equipo con planta ocupante.
- Bloqueos de grid: hielo, jarrones, cráter, ocupado y vacío.
- Graves: Gravebuster solo sobre tumba sin planta; el resto no se coloca en tumba.
- Reglas de `BasePlant`, FirstAidNut, Carry/Protect, agua, césped, hard ground, charcos y `SpecialPlantCheck`.

### Callers por familia

- Input/preview de carta: `PlantCard` (6 puntos), que usa el resultado para activar/desactivar previews y validar click.
- Herramientas de mover: `Glove` (2) y `PlantBase.MoveToGrid` (1).
- Spawns locales y editor: `ChatInput`, `PlantManager`, `CreatePanel`, `SeedBank`, `RottenImitater`, `Imitater`.
- Multijugador: `GuestPlayerManager` y `OnlineNetworkServer`; el servidor debe validar la intención antes de llamar a `PlantConfirm`.
- No todos los callsites usan el mismo `NeedSun`: `-2` significa bypass de coste para spawns/movimientos internos; `-1` deriva coste desde carta; valores positivos son coste explícito.

### Regla de arquitectura

La extracción debe producir dos operaciones distintas:
1. `PlantPlacementValidator.CanPlace(...)`: lógica actual de `CheckPlant`, con una fuente explícita de coste/carta y contexto de jugador/equipo.
2. `PlantPlacementService.Confirm(...)`: lógica actual de `PlantConfirm`, que instancia/sustituye, registra, cobra y replica según autoridad.

Mantener temporalmente `SeedBank.CheckPlant` y `SeedBank.PlantConfirm` como wrappers hacia esos dos componentes. No hacer que `Confirm` vuelva a ejecutar siempre `CanPlace`: los spawns de nivel, editor, Roof, reemplazos y aplicación de mensajes tienen precondiciones diferentes; añadir validación duplicada puede rechazar estados legítimos o cobrar dos veces.

### Pruebas de equivalencia

- Tabla de combinaciones de `NeedSun=-2,-1,0,positivo`, `SPcode=0,1,2,3`, planta normal/zombi, jugador local/remoto, FreeDay y PvP.
- Grids: libre, planta base, carry, protect, agua, hielo, charco, hard ground, tumba, cráter, jarrón, ocupado/vacío.
- Preview debe usar exactamente el mismo validador que el commit de jugador; si el estado cambia entre preview y click, el servidor vuelve a validar.
- Mover con Glove y `MoveToGrid` debe limpiar el grid anterior, registrar el nuevo y replicar code 12 sin duplicar plantas.
- Los spawns internos que omiten `CheckPlant` deben quedar listados como operaciones privilegiadas con precondiciones propias, no heredar una excepción genérica sin pruebas.

**Estado:** contrato de validación separado y 18 callers mapeados; no se modificó `CheckPlant` ni `PlantConfirm`. La extracción debe conservar explícitamente la separación entre validar y confirmar.


## 49. Parche StatsManager preparado y validado en CI (13-12-2026)

Se añadió `Tools/centralize_stats_recording.py` como parche opt-in para centralizar los ocho callsites que dependen del singleton de la página de estadísticas. La herramienta:
- Inserta en `GameManager` un único `TryRecordStat(StatsEnum stat, int amount=1)`, usando la referencia serializada `GameManager.StatsManager` en lugar de `StatsManager.Instance`.
- Sustituye los dos callsites de `Shovel` (incluido el que accedía directamente a `GameManager.Instance.StatsManager`), tres de FirstAidNut en `SeedBank.SetGridInfo`, uno de `GoOtherMap`, uno de `Magnetshroom` y uno de `GoldMagnet` conservando `Equips.Count`.
- Exige coincidencia exacta de todos los patrones y aborta si el helper ya existe o si un conteo cambió.
- Por defecto hace dry-run; solo `--apply` escribe los seis archivos C#. No cambia las condiciones de los callers ni la lógica de estadísticas.

Se añadieron tres pruebas unitarias que validan las ocho sustituciones, el parámetro de cantidad, la inserción única del helper y el rechazo de inventario incompleto/duplicado.

El workflow [49049253622](https://github.com/ale5is/pvzecopavo/actions/runs/49049253622) terminó `success`:
- compilación de las tres herramientas opt-in;
- cuatro pruebas de remapeo YAML;
- tres pruebas de `[System.Serializable]`;
- tres pruebas de centralización StatsManager;
- dry-run de los 25 DTO, 201 componentes y ocho callsites de estadísticas;
- escaneo del proyecto, validación de los 29 reportes y subida del artefacto [16648696291](https://github.com/ale5is/pvzecopavo/actions/runs/49049253622/artifacts/16648696291).

El artefacto confirma que el inventario sigue en 472 scripts, 250 prefabs, 2 escenas, 416 clips, 155 controladores, 155 materiales y 58 shaders; los 57 contratos siguen mostrando 25 clases sin atributo porque no se aplicó el parche.

**Estado:** el reemplazo de StatsManager está preparado y probado como transformación textual; no se modificó `GameManager`, `SeedBank`, `Shovel`, `GoOtherMap`, `Magnetshroom` ni `GoldMagnet`. Falta validar el comportamiento en Unity con la página de estadísticas inactiva y en los escenarios de FirstAidNut/GoldMagnet.


## 50. Confirmación de por qué StatsManager.Instance puede ser null en la escena real (13-12-2026)

La inspección YAML de `Assets/Scenes/level0.unity` confirmó la causa del fallo, no solo la hipótesis:
- `GameManager` está activo en la raíz (`GameObject 1776070180`) y su campo serializado `StatsManager` apunta al componente `5721`.
- El componente `StatsManager` (`GameObject 867`, nombre `StatisticsPage`) está habilitado, pero su ruta jerárquica es `Canvas[active=1]/MoreOption[active=0]/StatisticsPage[active=1]`.
- Como `MoreOption` está inactivo, `StatisticsPage` está inactivo en jerarquía; por tanto su `Awake()` no se ejecuta hasta abrir esa página, y el setter de `StatsManager.Instance` aún no ocurrió.
- La referencia serializada de `GameManager.StatsManager` sí existe aunque el GameObject del componente esté inactivo; el método de instancia `AddStatsNum` se puede invocar por esa referencia sin depender de `StatsManager.Instance`.

Esto valida el diseño de `GameManager.TryRecordStat` propuesto: resolver el servicio por la referencia estable del GameManager activo, no por el singleton de una vista/página inactiva. No se activó StatisticsPage ni se alteró el Canvas.


## 51. Corrección del alcance StatsManager: inventario completo de 22 llamadas, no solo las ocho iniciales (13-12-2026)

Al cruzar el CSV completo de callers de `StatsManager.AddStatsNum` se detectaron 22 llamadas en 15 ubicaciones, no solo las ocho primeras que cubría la versión inicial del parche. La herramienta se amplió y ahora valida **22 reemplazos en 14 archivos**, todos hacia `GameManager.TryRecordStat`:
- Las 7 llamadas directas vía `StatsManager.Instance` y las llamadas directas vía `GameManager.Instance.StatsManager`.
- Los bloques con null-check que antes omitían silenciosamente la estadística si la página estaba inactiva: `GameManager`, `Sun` (2), `Allcoin`, `AcvmentManager`, `StoreGoods`, `LVManager` (3), `Vase`, `LawnMower` y `PlayerManager`.
- `SkyManager` también usaba su referencia serializada privada `statsManager`; en `level0.unity` esa referencia apunta al mismo componente `5721` que `GameManager.StatsManager`, por lo que la herramienta lo centraliza sin quitar ni alterar el campo serializado de la escena.

La herramienta ahora aborta si falta cualquiera de las 22 coincidencias; conserva las condiciones externas de gameplay (p. ej. `!IsClicked`, incremento real de dinero, lado servidor, etc.) y conserva `Equips.Count` como cantidad. El helper se inserta una sola vez en `GameManager`.

El workflow [49049667926](https://github.com/ale5is/pvzecopavo/actions/runs/49049667926) terminó `success`. En logs se verificó explícitamente: `Summary: 22 AddStatsNum callsites + 1 central helper validated` y `DRY RUN: no gameplay source files written.` También pasaron las pruebas unitarias, el dry-run DTO, el dry-run 195+6 remaps, el escaneo y los 29 reportes.

**Corrección de estado:** la sección 49 describe la primera versión limitada a ocho callsites y queda supersedida por esta ampliación. El parche completo sigue sin aplicarse a los scripts runtime; solo está validado como transformación textual.


## 42. UnityEvent Confirm: jerarquía y flujo de contraseña rastreados (13-12-2026)

Se siguió el destino exacto en `Assets/Scenes/level0.unity`:
- El botón `Confirm` es GameObject `191`, dentro del `RectTransform 4802`.
- `4802` es hijo de `4126`, que pertenece al GameObject `429` llamado `HostPassword`; ese padre está serializado con `m_IsActive: 0`.
- El GameObject `1430`, también llamado `HostPassword`, contiene los controles internos y es hijo del panel inactivo.
- El botón tiene un único listener persistente: destino `UIManager` del Canvas (`fileID 5764`), método `ConfirmPassword`, modo `Void`.
- El componente destino es el `UIManager` real (GUID `8fee9c72e836bc0b2aee6c80f9b602fb`). Su clase y su historial disponible no contienen `ConfirmPassword`, ni campos de contraseña. El método tampoco aparece en la búsqueda del repositorio.
- La UI de red actual está separada en `MultiplayerUI`: sus cuatro inputs host/join local/relay se leen directamente en `HostGame`, `JoinGame`, `HostRelay` y `JoinRelay`. `HostGame` pasa la contraseña a `OnlineNetworkServer.StartServer`; Relay usa `StartRelayServer`. Ninguno de esos métodos depende de `HostPassword` ni de `UIManager.ConfirmPassword`.

Esto confirma que el listener es huérfano y que no se debe redirigir automáticamente a `MultiplayerUI.HostGame`: hacerlo iniciaría un servidor con un flujo de UI diferente y podría saltarse campos/validaciones. También se buscó el nombre `HostPassword` en el repositorio sin hallar código que active ese panel. El panel está inactivo en el YAML actual.

**Decisión de auditoría:** clasificar el panel `HostPassword` como UI heredada sin consumidor de código encontrado y el listener `ConfirmPassword` como referencia obsoleta. La reparación segura probable es quitar solo el listener persistente del botón (dejar el panel/objetos intactos hasta confirmar que el panel ya no se usa), pero no se aplica todavía porque la validación final de Unity debe confirmar que ningún prefab/escena externa o carga dinámica activa el panel. Si Unity confirma que es inalcanzable, eliminar el listener es preferible a inventar un método vacío o reintroducir un flujo de contraseña paralelo.


## 43. SeedBank.ReplacePlant: validación del supuesto borrado de planta (13-12-2026)

Se revisó `SeedBank.ReplacePlant(PlantBase plant, PlantType type)` junto con `PlantConfirm`, `PlantBase.Dead`, `ClearGrid` e `InitForPlace`.

Flujo exacto:
1. `ReplacePlant` exige `plant`, `plant.currGrid`, `PlantManager`, `PlayerManager`, `LV`, `GameManager` y `MapManager`.
2. Crea la nueva instancia con `PlantManager.GetNewPlant(type)`; si falla, retorna y conserva la original.
3. Copia `PlacePlayer` y conserva la referencia a la cuadrícula.
4. Llama `plant.Dead()`, que ejecuta `ClearGrid`, reduce HP, emite `DeadEvent`/red y programa `WaitDead`; no destruye el objeto de forma inmediata en ese método.
5. Llama `PlantConfirm(newPlant, currGrid, -2, 3, newPlant.PlacePlayer)`. `-2` evita coste de sol; `SPcode=3` evita el efecto de colocación normal.
6. Si `PlantConfirm` devuelve false, destruye la nueva instancia.

La primera condición de retorno false de `PlantConfirm` vuelve a comprobar exactamente las referencias singleton/objetos ya verificadas al principio de `ReplacePlant`. La rama Imitater solo corre con `SPcode == 2`, no con el 3 de reemplazo. Por lo tanto, no hay evidencia estática de que el camino normal actual pierda la planta por un fallo ordinario de validación: no se invoca `CheckPlant` para el reemplazo y el método presupone que sustituir una planta conserva la legalidad de la casilla.

**Riesgo residual:** el orden es no transaccional. Si un `DeadEvent`/callback ejecutado durante `plant.Dead()` altera una dependencia global o si la inicialización del nuevo objeto dispara una excepción, la antigua ya fue retirada. El método tampoco comprueba que `PlantConfirm` haya completado efectos laterales antes de salir por excepción. No se debe cambiar el orden a ciegas: `SetGridInfo` usa el estado actual de `Grid.CurrPlantBase`, por lo que intentar colocar primero puede modificar la semántica de plantas base, protectoras y transportadoras.

**Resultado de auditoría:** no se confirma un bug reproducible de pérdida de planta en el flujo ordinario. Se clasifica como reemplazo no transaccional con riesgo ante callbacks/excepciones. Recomendación para la futura refactorización: separar una operación de reemplazo que prepare la nueva instancia y valide invariantes, preserve `PlacePlayer`, `OnlineId`, vínculos Carry/Protect y orden de red, y solo entonces confirme el cambio en Grid; añadir pruebas para planta normal, base/carry, protectora, PvP, host/cliente y fallo de creación. No se modificó el script.


## 44. R-02 Maximum Performance: brecha aparente resuelta por guards en los productores (13-12-2026)

Se cotejó `PerformanceMode.ApplyToScene` con `ApplyTo`, los cuatro tipos de efecto y los puntos reales de creación:

- `ApplyToScene` sí busca y procesa `ArmDropEF`, `EquipDropEF`, `HeadDropEF` y `ZombieHeadParticle` que ya estén activos/inactivos en escena.
- `PoolManager.GetObj` llama a `PerformanceMode.ApplyTo(instanceObject)` al devolver cualquier instancia; `ApplyTo` no tiene los cuatro handlers específicos, solo el pase genérico de ParticleSystem.
- Sin embargo, los productores actuales protegen la creación: `ZombieBase.DropEquip`, `DropArm` y `DropHead` no piden esos efectos cuando `PerformanceMode.IsMaximumPerformance` es true. `ZombieHeadParticle.InitCreate` también devuelve el objeto al pool inmediatamente en ese modo.
- `Cage.SetMaximumPerformance` no descarta una jaula sana: solo detiene el brillo y completa `SplitAnim` si la colisión ya estaba deshabilitada y `CurrGrid` asignada, es decir, si la jaula ya había sido destruida y faltaba completar el evento visual.
- Los tres efectos de caída son cosméticos; sus llamadas actuales quedan protegidas antes de solicitar el objeto.

**Conclusión corregida:** la diferencia entre `ApplyToScene` y `ApplyTo` es una asimetría estática, pero con los productores encontrados no demuestra que aparezcan efectos nuevos durante Maximum Performance. No se confirma R-02 como regresión funcional en las rutas actuales. La refactorización puede unificar el registro para reducir divergencia, pero no es una corrección urgente ni debe ampliar supresión a animadores de gameplay. Falta comprobar cualquier productor externo por búsqueda global en Unity Editor y una prueba Play Mode que active/desactive el modo mientras mueren zombis y se destruyen jaulas.


## 45. R-04/R-05: trazabilidad completa del camino autoritativo de colocación (13-12-2026)

Se siguió `OnlineNetworkServer.PlacePlant` hasta `SeedBank.CheckPlant`, `PlantConfirm` y `PlantBase.PlaceOn`.

### R-05 — PvPSelector

El camino de red actual llama `CheckPlant(plant, grid, -1, player.Name)` antes de `PlantConfirm`. `CheckPlant` sí exige `PvPSelector.Instance != null` cuando `LVType.PvP` y rechaza si falta. Por eso el camino normal autoritativo de colocación online no llega a la desreferencia insegura de `PlantConfirm` con selector ausente.

Sin embargo, `PlantConfirm` es público y no declara esa precondición en su entrada. En su rama `sendOnlineSpawn && PvP` desreferencia `PvPSelector.Instance` antes de inicializar la planta y consumir recursos; la comprobación posterior al coste sí usa null-check. `ReplacePlant` llama a `PlantConfirm` directamente con `SPcode=3` sin ejecutar `CheckPlant`. Aunque la búsqueda estática no ha demostrado un consumidor runtime de `ReplacePlant`, la API queda frágil ante futuras llamadas o dependencias destruidas.

**Conclusión:** R-05 no se reproduce en el flujo normal servidor→CheckPlant→PlantConfirm; sigue siendo un defecto de contrato interno/guard defensivo. El reemplazo exacto futuro debe comprobar `LVType.PvP && PvPSelector.Instance == null` al inicio de `PlantConfirm`, antes de publicar `PlantSpawn`, y devolver false sin efectos laterales.

### R-04 — mapa dueño de Grid

`MapManager.GetCurrMap(pos)` devuelve un mapa solo si `pos` cae estrictamente dentro de sus límites; si no, devuelve null. `PlantBase.PlaceOn` asigna `currGrid`, intenta resolver `CurrMap` y, si es null, solo registra error: continúa con posición, sorting, sombra, `InitForPlace`, `SetGridInfo`, descuento de sol y `PlaceOverEvent`.

El flujo de servidor obtiene Grid con `GetGridByWorldPos(spawn.GridPos)`, que elige primero el mapa más cercano y luego la Grid más cercana, sin validar que la posición recibida esté dentro de los límites ni a distancia razonable. En ese camino, la Grid devuelta suele tener una posición válida dentro del mapa, así que no prueba por sí sola el caso de `CurrMap == null`; pero el servidor sí acepta coordenadas remotas arbitrariamente alejadas y las convierte en una Grid válida cercana. Ese es el riesgo de autoridad R-13, separado de R-04.

**Contrato que falta en la refactorización:** antes de confirmar una planta, validar que `grid` pertenece por referencia a un `MapBase.GridList` activo y que `MapManager.GetCurrMap(grid.Position)` devuelve ese mismo mapa. En el handler online, validar además que la posición solicitada está dentro de un mapa permitido y dentro de una distancia máxima respecto de la Grid resuelta. Rechazar antes de `SpawnPlant`, registro, colocación o consumo de recursos. No cambiar `GetGridByWorldPos` globalmente, porque UI y gameplay local también la usan.

**Pruebas requeridas:** Grid válida de cada mapa, borde exacto de mapa, Grid retirada/destruida, posición remota muy alejada, NaN/Infinity, múltiples mapas próximos, host y cliente, modo PvP y cambio de mapa. No se modificó runtime.


## 46. Código de reemplazo propuesto para resolver Grid en el servidor (R-13)

El mismo patrón vulnerable aparece en `OnlineNetworkServer.PlacePlant` y `PlaceZombie`: ambos validan que la posición sea finita, aplican `ReversePvP` y llaman `GetGridByWorldPos(Vector2)`. Esa sobrecarga elige `GetNearestMap` sin exigir que la posición solicitada esté dentro de un mapa. Después la Grid resultante pasa por las reglas de carta/terreno, por lo que una coordenada remota muy alejada puede terminar convertida en la Grid más cercana.

**Helper exacto para añadir dentro de `OnlineNetworkServer` (sin cambiar la API global de MapManager):**

```csharp
private static bool TryResolveServerPlacementGrid(
    Vector2 requestedPosition,
    out Grid grid)
{
    grid = null;

    if (!IsFinitePosition(requestedPosition) ||
        MapManager.Instance == null)
    {
        return false;
    }

    MapBase map =
        MapManager.Instance.GetCurrMap(requestedPosition);

    if (map == null ||
        map.GridList == null ||
        map.GridList.Count == 0)
    {
        return false;
    }

    Grid resolved =
        MapManager.Instance.GetGridByWorldPos(
            map,
            requestedPosition);

    if (resolved == null ||
        !map.GridList.Contains(resolved))
    {
        return false;
    }

    grid = resolved;
    return true;
}
```

**Reemplazo en ambos handlers**, después de `ReversePvP(ref spawn.GridPos, player.Name)`:

```csharp
if (!TryResolveServerPlacementGrid(
        spawn.GridPos,
        out Grid grid))
{
    Debug.LogWarning(
        "[OnlineNetworkServer] Rejected placement outside an active map.");
    return;
}
```

Eliminar en ambos métodos la resolución anterior:

```csharp
var grid = MapManager.Instance.GetGridByWorldPos(
    spawn.GridPos);
```

Este cambio mantiene el mismo snapping a la Grid más cercana **dentro del mapa que contiene la posición pedida** y rechaza puntos fuera de todos los mapas. No altera `GetGridByWorldPos(Vector2)`, que sigue disponible para UI, selección local y consultas existentes. La reversión PvP debe permanecer antes de resolver el mapa, porque el servidor refleja la coordenada del equipo contrario.

**No aplicar todavía sin pruebas:** verificar PvP de ambos lados, varios mapas, bordes y esquinas, coordenadas dentro del rectángulo pero fuera del polígono/juego real, GridList incompleta y todos los mapas custom. El rectángulo `MapHalfLengthWidth` es el contrato geométrico actual de `GetCurrMap`; si mapas custom tienen regiones jugables no rectangulares, el helper deberá además consultar su máscara/ocupación. El cambio debe ejecutarse antes de crear o consumir la entidad; la instancia temporal debe destruirse si la resolución falla después de crearla. En el orden actual los handlers crean la entidad antes de resolver la Grid, por lo que el bloque de rechazo debe destruir esa instancia o, preferiblemente, mover la resolución antes de `GetNewPlant/GetNewZombie`.


## 47. R-06/R-07: mensajes legacy sin productor activo; funcionalidad online expresamente deshabilitada (13-12-2026)

### R-06 — Cooldown tipo 8

Se cruzó el protocolo con el catálogo global de callsites:
- `OnlineNetworkClient.UpdateCD(int,bool)` existe y serializa tipo 8, pero el inventario de 472 scripts no encontró ningún consumidor que invoque ese método.
- `OnlineNetworkServer.ProcessGameMessage(type==8)` lo rechaza; el método privado `OnlineNetworkServer.UpdateCD` que actualizaba el estado a partir del cliente tampoco tiene callsite.
- El camino de cooldown que sí está conectado es servidor→cliente, tipo de mensaje 4: `PlacePlant/PlaceZombie` crean `UpdateCardCD`, el servidor llama `BattlePlayerList.UpdateCardCD`, y el cliente recibe el broadcast en `OnlineNetworkClient` para actualizar el HUD local/remoto. El host usa además `SendHostCD` como API de servidor, aunque no se halló un callsite en el inventario.
- `OnlineSeedBank.UpdateCD` es una rutina de UI del host que mapea el ID de carta local al slot remoto; no es el método que envía tipo 8.

**Conclusión:** no hay evidencia de que el rechazo del tipo 8 rompa un flujo activo en los 472 scripts. La API cliente y el handler servidor tipo 8 son residuos de protocolo sin productor encontrado. Mantener el rechazo es correcto desde autoridad: el cliente no puede declarar su propio cooldown listo. No reactivar tipo 8 ni eliminar aún los DTO/métodos hasta comprobar llamadas por reflexión/UnityEvents y compatibilidad con builds anteriores.

### R-07 — Slot machine tipo 14

Se siguió `SlotMachine.OnMouseDown`: si `GameManager.Instance.isOnline` es true, muestra el texto de función no disponible y retorna antes de iniciar `Roll` o llamar a `ClientSend`. Si es offline, la ruta descuenta localmente el coste y no entra en `ClientSend`, que solo envía si `isClient` es true. El barrido de callsites no encontró invocaciones externas a `SendSlotMBag`; el método privado `ClientSend` solo se llama desde el flujo anterior, que ya retorna en online. El handler tipo 14 del servidor rechaza el paquete y el cliente conserva `SlotMachine.ClientSyn`, pero no se encontró un camino activo hacia ese método.

**Conclusión:** la máquina tragamonedas online está deshabilitada explícitamente, no es una función online activa que se haya roto accidentalmente por el rechazo. El paquete tipo 14, `SendSlotMBag` y `ClientSyn(SlotMchBag)` son compatibilidad/residuos sin productor activo encontrado. La función online solo debe volver cuando exista una transacción servidor-autoritativa por jugador: coste cobrado una sola vez, RNG ejecutado en servidor, premio calculado en servidor, identidad ligada a la conexión, ID anti-replay, resultado replicado y persistencia/reconexión coherentes. No usar el payload de cliente para elegir premio, tipo de carta, cantidad ni posición de spawn.

**Estado:** R-06/R-07 pasan de “regresión activa probable” a “ruta legacy explícitamente deshabilitada, sin productor activo en el inventario estático”. La experiencia online de la máquina tragamonedas sigue sin estar disponible por diseño. No se modificó el protocolo ni el runtime.


## 48. R-08 reconexión: ciclo real del token y límites de la propuesta (13-12-2026)

El flujo exacto del servidor:
- `LoadLv` genera un entero de seis dígitos por cada conexión de cliente, único entre los valores actualmente guardados en `reconnectCodes`, y lo envía en `LoadLVBag.ReCntCode`.
- `ValidatePlayer` solo exige el token si `CanReConnect(info)` encuentra el nombre en `reConnectPlayer`; si el nombre no está en esa lista, el código no habilita una reconexión.
- Al reconectar correctamente, `AddNewPlayer` quita `reconnectCodes[player.Name]`.
- Al desconectar durante partida, `RemovePlayer` mueve el jugador a `reConnectPlayer`; no borra el token.
- Al abandonar/expulsar definitivamente, `RemoveDone` actualiza UI/equipo/espectador, pero no elimina el token. `GiveUpReConnect` vacía `reConnectPlayer` después de `RemoveDone`, pero tampoco limpia los códigos individuales.
- `ClearServerState` sí vacía todo el diccionario. Los códigos huérfanos no permiten entrar por sí solos porque `CanReConnect` depende de la lista; sí permanecen ocupando valores hasta nuevo ingreso con el mismo nombre o cierre de sesión.

**Riesgos confirmados:** espacio de 900.000 códigos, generador `UnityEngine.Random` no criptográfico, ausencia de expiración explícita por credencial y entradas obsoletas tras `GiveUpReConnect/RemoveDone`. No se encontró evidencia de que un código obsoleto sea aceptado si el nombre ya no está en `reConnectPlayer`. No afirmar que exista explotación remota sin conocer el rate limit efectivo de la ruta de conexión y la exposición de ese mensaje.

**Parche de limpieza de bajo riesgo para una fase posterior:** cuando `RemoveDone(player)` finalice la elegibilidad de reconexión, retirar `reconnectCodes.Remove(player.Name)`; no hacerlo en la desconexión recuperable ni antes de que `ValidatePlayer` compare el código. `GiveUpReConnect` debe retirar cada nombre de forma explícita y luego limpiar la lista. La generación de credenciales debe migrar a `System.Security.Cryptography.RandomNumberGenerator` manteniendo inicialmente el tipo `int`/rango wire actual para compatibilidad, y después versionar el protocolo si se decide aumentar entropía a token opaco largo. Una migración de tipo int→string no es compatible con clientes antiguos y no debe hacerse en silencio.

**Pruebas:** desconexión recuperable, reconexión correcta/incorrecta, abandono voluntario, expulsión, GiveUpReConnect, nueva sesión con el mismo nombre, dos jugadores con tokens distintos, token expirado y reinicio del servidor. Verificar que un código antiguo nunca autorice a un nombre fuera de `reConnectPlayer`. No se modificó el protocolo.


## 49. R-09: ruta loopback del host se descarta antes de validar (defecto confirmado estáticamente) (13-12-2026)

Se siguió el recorrido completo:
1. `OnlineNetworkClient.SendMsg` detecta `NetworkManager.IsServer` y llama a `OnlineNetworkServer.ReceiveClientMessage(ServerClientId, ...)`.
2. `ReceiveClientMessage` acepta `ServerClientId` y delega a `HandleClientMessage`.
3. Para mensajes distintos del canal de conexión, `HandleClientMessage` exige `clientPlayers.TryGetValue(clientId, out player)`; si no existe, retorna silenciosamente.
4. `InitializeHostPlayer` solo asigna `hostPlayer`; no inserta `ServerClientId` en `clientPlayers`. Ese diccionario se llena en `HandleConnectionMessage` para clientes remotos.
5. Por tanto, cualquier petición de juego/chat que llegue por el loopback de `SendMsg` del host queda descartada antes de `ProcessGameMessage/HandleChatMessage`.
6. La respuesta unicast también necesita ruta local: `SendMessageToClient` comprueba `ConnectedClientsIds` y llama a Named Message; no invoca el receptor local del host. `OnlineNetworkClient.ReceiveMessage(byte,byte,string)` ya existe y llama a `ProcessMessage`, y el componente `OnlineNetworkClient` está presente en `level0.unity` como `ServerOnlineClient`.

**Corrección de código propuesta — no aplicada aún:**

En `HandleClientMessage`, sustituir la búsqueda obligatoria por resolución explícita de identidad:

```csharp
PlayerInfo player;

if (clientId == NetworkManager.ServerClientId)
{
    player = hostPlayer;
    if (player == null)
        return;
}
else if (!clientPlayers.TryGetValue(clientId, out player))
{
    return;
}
```

Mantener a continuación los mismos rate limits, validaciones de espectador, `ProcessGameMessage` y `HandleChatMessage`. La ventana de rate limit puede usar `ServerClientId` como clave independiente; no compartirla con ningún cliente remoto.

En `SendMessageToClient`, antes de consultar `ConnectedClientsIds`, agregar:

```csharp
if (clientId == NetworkManager.ServerClientId)
{
    OnlineNetworkClient.Instance?.ReceiveMessage(
        type1,
        type2,
        content ?? "");
    return;
}
```

La respuesta local se procesa por la misma lógica de cliente que una respuesta remota, pero no se envía como Named Message al propio servidor. No agregar el host a `clientPlayers`: ese diccionario representa conexiones remotas y se usa para desconexión, heartbeat y reconexión.

**Pruebas obligatorias:** host LAN, host Relay, cliente remoto LAN/Relay, chat público/privado, pala/guante, acciones de gameplay, respuestas de rechazo y cooldown, rate limit independiente host/cliente, host que inicia la partida y host tras reinicio de sesión. Verificar que el host no se registra como jugador remoto ni aparece duplicado en listas, y que un mensaje remoto nunca puede suplantar `hostPlayer`.

**Estado:** defecto de loopback confirmado por control de flujo y jerarquía de escena; código de reemplazo listo para aplicar en fase de corrección. No se modificó runtime ni protocolo.


## 50. R-10/R-11: firma de carga y semántica real de VersionCode (13-12-2026)

### R-10 — parámetro `file` no usado

Se confirmó que `TryLoadSaveFile(string file, string directory)` nunca lee `file`; llama a `TryReadUserProfile(directory, out save)`. Este último construye por sí mismo la lista canónica `Player.config`, `Player.config.bak`, archivo legacy y backup legacy. Por lo tanto, el parámetro no selecciona el archivo real y las rutas que construyen `TryLoadLastSave` y `TryLoadFirstAvailableSave` son código redundante.

Reemplazo exacto propuesto:

```csharp
private bool TryLoadSaveFile(string directory)
{
    if (!TryReadUserProfile(directory, out var save))
        return false;

    LoadSaveInternal(save, directory, true);
    return LocalPlayerSave != null;
}
```

En `TryLoadLastSave`, eliminar la variable local `file` y devolver `TryLoadSaveFile(lastSavePath)`. En `TryLoadFirstAvailableSave`, eliminar la variable local `file` y llamar `TryLoadSaveFile(directory.FullName)`. La selección de backups/legacy queda exclusivamente en `TryReadUserProfile`; no se cambia el orden de candidatos ni el fallback.

### R-11 — VersionCode no es versión de esquema

En los nueve modelos de `Assets/Scripts/04_Save/Models`, todos aparecen con `[Serializable]`. `UserSave.VersionCode` se escribe desde `GameManager.VersionCode` en `SaveUserInfo`, pero la lectura del código no lo consulta para migrar campos o formatos. La cadena es versión de juego/cliente, no un migrador de esquema. `SettingSave`, `LvSeries`, `StatsAndAcvSave`, `CustomMapSave` y `CustomLevelSave` se serializan en archivos separados; no hay un único pipeline versionado para esos contratos.

**Arquitectura de migración propuesta:**
- Añadir `SchemaVersion` numérico solo a cada raíz JSON persistida (UserSave, SettingSave, LvSeries, StatsAndAcvSave, CustomMapSave y CustomLevelSave); no a cada submodelo/lista. El valor ausente de saves antiguos se interpreta como versión 0.
- Crear migradores explícitos `MigrateUserSave`, `MigrateSettingSave`, `MigrateLvSeries`, `MigrateStatsAndAcvSave`, `MigrateCustomMapSave` y `MigrateCustomLevelSave`, cada uno con pasos deterministas `vN -> vN+1`. No usar `VersionCode` para decidir el esquema.
- Leer primero a un objeto temporal, migrar y validar invariantes; escribir el archivo canónico con la estrategia temp/backup existente solo después de una migración válida. Conservar el original/backup si falla.
- Mantener exactamente nombres, tipos y valores actuales de todos los campos públicos. No renombrar `playerName`, `MoneyNum`, `MoreOptions`, `LvSaves`, etc. durante la extracción.
- Las listas nulas/campos ausentes se normalizan en migradores con defaults documentados; no sobrescribir valores válidos como volumen 0 ni opciones false.
- `SpItem`, `LvSave`, `PlantStats`, `ZombieStats`, `MapSeries` y colecciones anidadas se mantienen serializables y sin cambios de identidad hasta que se compruebe cada JSON histórico.

**Pruebas mínimas:** fixtures reales anonimizados de cada versión publicada, archivo canónico válido, backup válido, legacy válido, JSON vacío/truncado, campo ausente, lista nula, enum fuera de rango, volumen 0, cambio de perfil, interrupción entre temporal y reemplazo, y carga de mapa/nivel custom. Comparar antes/después el árbol completo de valores y volver a guardar/cargar.

**Estado:** R-10 tiene reemplazo mecánico exacto listo para fase de corrección. R-11 queda como deuda de evolución del formato; no introducir SchemaVersion hasta obtener fixtures de saves históricos y fijar versión inicial de cada raíz. No se modificó código runtime ni archivos de guardado.


## 51. R-01 entrada: fuente duplicable identificada, reproducción aún pendiente (13-12-2026)

Se revisaron los dos scripts y el ajuste de PlayerSettings:
- `ProjectSettings.asset` contiene `activeInputHandler: 2` (Both).
- `InputCompat` lee `Mouse.current` y `Touchscreen.current` del Input System nuevo.
- `SceneInputCompat.Update` usa esas lecturas para hacer raycast 2D/3D y enviar manualmente `OnMouseDown`, `OnMouseUp`, `OnMouseEnter`, `OnMouseExit` y `OnMouseOver` mediante `SendMessage`.
- El shim no limita el envío manual a touch: también lo ejecuta cuando el puntero activo es mouse.
- Con Both, la ruta legacy del motor sigue habilitada; por tanto, el mismo objeto con Collider puede recibir el callback nativo y el manual. Esto es una condición de duplicación demostrable por arquitectura, pero la cantidad/orden de callbacks depende del backend y plataforma y no se declara como bug reproducido sin Play Mode.

**Candidato de corrección de menor alcance:** reservar el shim para el puntero táctil y dejar que la ruta legacy nativa procese mouse en escritorio; no desactivar Both ni quitar el shim hasta probar touch real. La condición debe distinguir un contacto activo de un `lastPointerWasTouch` retenido, y no puede cambiar la semántica de `OnMouseUp` cuando el dedo se levanta fuera del collider. Antes de aplicar, instrumentar contadores en un collider 2D y otro 3D, con UI superpuesta, y verificar exactamente un Down/Up por interacción en Windows, Android mouse y Android touch.

**No aplicar un guard simple basado solo en `isTouch` sin la prueba anterior:** `InputCompat.IsTouchPointer` conserva `lastPointerWasTouch` para elegir posición, pero el shim ya limpia hover al terminar el contacto; el parche debe basarse en estado real del contacto, no solo en el último dispositivo usado. No se modificó código.


### Comprobación ampliada de recuperación SWF (13-12-2026)

Se inspeccionaron los árboles Git de las seis ramas visibles del repositorio: `main`, `fix/android-touch-placement`, `refactor/architecture-audit`, `repair/full-project-audit`, `repair/mobile-pc-audit` y `repair/sun-coin-shader-animation-audit`. Ninguna contiene archivos `.swf`, los dos GUID ausentes no aparecen como archivos `.meta`, y no se encontró un `SwfClipAsset` serializado recuperable por nombre. El código runtime `SwfClipAsset.cs` está presente, pero eso no contiene las mallas/frames de esos dos clips.

Esto amplía la búsqueda a todas las ramas visibles actuales, pero no prueba que el asset nunca haya existido en el historial Git ni en backups externos. La recuperación sigue requiriendo el proyecto original, un backup o los SWF fuente.


## 52. Runner Editor ampliado: 25 fixtures JsonUtility, todavía sin ejecución Unity (13-12-2026)

Se amplió `Assets/Editor/ProjectAuditRunner.cs` para que `AuditDtoJsonRoundTrips` cubra los 25 DTO que el escáner marcó sin `[Serializable]`, no solo seis ejemplos. La prueba crea fixtures no-default mediante reflexión para cada campo público:
- strings, bool, int, float, enum y Vector2;
- arrays y listas con dos elementos;
- tipos anidados como `SlotMachineCard` dentro de `SlotMchBag`.

Después serializa con `JsonUtility.ToJson`, deserializa con `JsonUtility.FromJson(json, dtoType)` y compara recursivamente todos los campos públicos. Un payload vacío ya no pasa solo porque el objeto exista: la comparación de valores debe coincidir. Los errores se contabilizan en `dtoRoundTripFailures` y se escriben en el resumen del Editor.

Por ahora sigue siendo diagnóstico (no aborta el recorrido), porque los 25 atributos todavía no se han aplicado al runtime y se espera que los DTO afectados fallen. Tras aplicar el parche opt-in de `Tools/add_network_dto_serializable.py --apply`, el criterio será 25/25 PASS y 0 fallos; entonces se puede convertir en gate estricto.

**Validación pendiente:** el cambio de C# Editor no se ha compilado ni ejecutado en Unity 2022.3.62f3. No declarar estas 25 pruebas como pasadas. El workflow Python estático no compila este runner; se requiere una ejecución Editor real con licencia desde Click Inteligente.


## 53. SteelWheel.Update: resultado Grid sin null-check y destrucción sin salida temprana (13-12-2026)

La revisión de los candidatos de coste en callbacks encontró un riesgo de estado más concreto en `Assets/Scripts/01_Gameplay/World/SteelWheel.cs`:
- Al salir del mapa o superar `x > 8.6`, llama `DestroyThis()`, pero no retorna.
- `Obstacle.DestroyThis()` llama a `Object.Destroy(gameObject)`; la destrucción de Unity es diferida hasta el final del frame, por lo que el método actual sigue ejecutándose.
- Si `ForceValue != 0`, consulta `MapManager.Instance.GetGridByWorldPos(CurrMap, position, CurrLine)`.
- Esa sobrecarga devuelve null si el mapa/lista ya no existe o no hay Grid en la línea; el código dereferencia `CurrGrid.Position` antes de comprobar `CurrGrid != null`. La comprobación que aparece después llega tarde.
- `CreateInit` también puede dejar `CurrMap` o `CurrGrid` sin resolver si la escena/mapa está incompleto; el fallo se manifiesta cuando recibe `PushForce`.

**Reemplazo de control de flujo propuesto para el inicio de Update:**

```csharp
private void Update()
{
    if (MapManager.Instance == null)
    {
        DestroyThis();
        return;
    }

    MapBase currentMap =
        MapManager.Instance.GetCurrMap(
            base.transform.position);

    if (base.transform.position.x > 8.6f ||
        currentMap == null ||
        CurrMap == null ||
        currentMap != CurrMap)
    {
        DestroyThis();
        return;
    }

    if (ForceValue == 0f)
        return;

    CurrGrid =
        MapManager.Instance.GetGridByWorldPos(
            CurrMap,
            base.transform.position,
            CurrLine);

    if (CurrGrid == null)
    {
        DestroyThis();
        return;
    }

    // Conservar desde aquí la lógica actual de daño, rueda y ForceValue.
```

Este guard evita seguir el Update después de pedir destrucción, evita operar sobre una Grid inexistente y evita que una rueda sobreviva al cambio de mapa. No cambia la aceleración, fuerza, línea, daño ni orden de animación cuando el estado es válido.

**Pruebas:** empuje normal en mapa válido; rueda en borde de mapa; cambio/destrucción de mapa mientras la rueda está activa; línea sin Grid; GridList nula; MapManager destruido; rueda que ya cruzó el límite con ForceValue distinto de cero. No se modificó runtime; queda pendiente verificar si los mapas válidos garantizan siempre Grid para CurrLine.


## 54. TrackBullet.Update: continúa escribiendo después de devolver el proyectil al pool (13-12-2026)

En `Assets/Scripts/01_Gameplay/CombatEffects/TrackBullet.cs`, cuando `percent >= 1f`, el proyectil aplica daño y llama `Destroy()`, que en realidad ejecuta `PoolManager.PushObj(CattailBullet, gameObject)`. `PushObj` desactiva y parenta el objeto al pool inmediatamente. El Update actual continúa, consulta el mapa y modifica `Bullet.rotation` aun cuando la instancia ya está inactiva/en el pool. Si además la posición queda fuera del mapa, intenta devolverla por segunda vez (el pool actual rechaza duplicados, pero el flujo sigue siendo innecesario). También desreferencia `MapManager.Instance` sin guard en el chequeo espacial.

**Reemplazo exacto del final de Update**, después de la interpolación de movimiento:

```csharp
if (percent >= 1f)
{
    if (targetzombie != null)
        targetzombie.Hurt(attackValue, Vector2.zero);

    if (targetplant != null)
        targetplant.Hurt(attackValue, Vector2.zero, null);

    Destroy();
    return;
}

if (MapManager.Instance == null ||
    MapManager.Instance.GetCurrMap(base.transform.position) == null)
{
    Destroy();
    return;
}

Vector3 toDirection = lastPos - base.transform.position;
toDirection.z = 0f;
Bullet.rotation =
    Quaternion.FromToRotation(Vector3.left, toDirection);
```

La corrección conserva el mismo daño y trayectoria; solo evita procesar una instancia ya devuelta al pool y evita un acceso nulo durante cierre/cambio de mapa. No cambiar el nombre del método `Destroy` sin revisar los AnimationEvents/UnityEvents; el método es privado y no se ha encontrado como callback serializado.

**Pruebas:** impacto sobre zombi, impacto sobre planta, objetivo destruido durante vuelo, salida del mapa, MapManager ausente durante transición, reutilización inmediata del proyectil y orientación inicial del siguiente uso. No se modificó runtime.


## 55. PlantCard.Update: preview/ghost queda obsoleto cuando no se resuelve Grid (13-12-2026)

En `Assets/Scripts/05_UI/PlantCard.cs`, mientras `WantPlace` está activo, el objeto provisional sigue el puntero. Si `GetGridByWorldPos(vector)` devuelve null, el método retorna directamente. Las rutas de posición no válida dentro del mapa sí llaman a `ClearInGrid()` cuando el puntero no está sobre UI, pero la rama de Grid null no lo hace. Si el jugador mueve el puntero fuera de todos los mapas después de haber mostrado una planta/zombi provisional, las instancias `plantInGrids/zombieInGrids` y el preview remoto anterior pueden permanecer en la última Grid.

`ClearInGrid` ya es la operación existente para retirar esas instancias y emitir el preview `Nope`; no se necesita inventar otro protocolo. La excepción del puntero sobre UI se debe conservar, porque el código actual evita limpiar mientras el jugador pasa por encima de controles de interfaz.

**Reemplazo exacto:**

```csharp
Grid gridByWorldPos =
    MapManager.Instance.GetGridByWorldPos(vector);

if (gridByWorldPos == null)
{
    if (!MyTool.IsPointerOverGameObject())
        ClearInGrid();

    return;
}
```

**Pruebas:** mover una planta y un zombi desde una Grid válida hasta fuera del mapa; volver a entrar; pasar por encima de UI con el preview activo; probar PvP remoto y host; probar selección tipo columna; cancelar con botón derecho. Verificar que los previews remotos reciben `PlantType.Nope/ZombieType.Nope` y que no se borra el preview al cruzar UI. No se modificó runtime.


## 56. R-13 consumidores de Grid en AnimationEvents: fallback seguro y límites de gameplay (13-12-2026)

Se cotejaron los tres consumidores más directos de la matriz espacial con sus métodos completos:

### DolphinriderZombie.SpecialAnimEvent4

`GetFarestGrid` puede devolver null; si la distancia excede 4.2, la segunda búsqueda también puede devolver null. Ambas rutas dereferencian `grid.Position`. El propio método ya contempla `CheckHigh()` con movimiento a la posición actual, por lo que el fallback menos invasivo cuando no hay Grid es mantener la posición actual y continuar la rutina de entrada al agua, sin elegir otra línea:

```csharp
Grid grid = MapManager.Instance != null
    ? MapManager.Instance.GetFarestGrid(
        base.transform.position,
        base.IsFacingLeft,
        base.CurrLine)
    : null;

if (grid == null)
{
    StartCoroutine(MoveTo(base.transform.position));
    return;
}

if (Vector2.Distance(base.transform.position, grid.Position) > 4.2f)
{
    Grid fallback = MapManager.Instance.GetGridByWorldPos(
        base.transform.position + new Vector3(-4.2f, 0f),
        base.CurrLine);

    if (fallback != null)
        grid = fallback;
}

Vector2 position = grid.Position;
position.x -= 0.3f;
StartCoroutine(MoveTo(position));
```

Si la segunda consulta falla, se conserva la Grid original, en vez de sustituirla por null.

### Polevaulter.SpecialAnimEvent6

La consulta desplazada 2.4 unidades puede quedar fuera del mapa. El fallback debe mantener la línea actual y no seleccionar una Grid de otra línea:

```csharp
Grid landingGrid = MapManager.Instance != null
    ? MapManager.Instance.GetGridByWorldPos(
        base.transform.position + new Vector3(-2.4f, 0f, 0f),
        base.CurrLine)
    : null;

float landingY = landingGrid != null
    ? landingGrid.Position.y
    : (base.CurrGrid != null
        ? base.CurrGrid.Position.y
        : base.transform.position.y);

StartCoroutine(MoveDown(landingY));
```

### SquashZombie.DoDown

La coroutine dereferencia la Grid al inicio y vuelve a depender de `base.CurrGrid` para el daño por línea. El fallback coherente es usar la Grid actual del zombi si la consulta por posición no resuelve; si tampoco existe, no aplicar daño ni continuar con accesos a línea:

```csharp
Grid grid = MapManager.Instance != null
    ? MapManager.Instance.GetGridByWorldPos(
        base.transform.position,
        base.CurrLine)
    : null;

if (grid == null)
    grid = base.CurrGrid;

if (grid == null)
{
    Debug.LogWarning(
        "[SquashZombie] Impact aborted: no valid grid for landing.");
    yield break;
}
```

Después, las dos llamadas de daño deben usar `grid.Point.y` en lugar de dereferenciar `base.CurrGrid.Point.y` sin protección. El daño solo se ejecuta cuando existe una línea válida.

### BungiZombie

La ruta autoritativa de creación `ZombieManager.OutBungiSky` sí resuelve Grid antes de crear el bungee y llama `component.Init(..., grid.Position)`; en ese flujo, `SpawnGrid` debería poder reconstruirse desde `SpawnPos`. El riesgo restante es el momento de recepción del paquete `ServerInitInfo/OnlineSyn` en cliente si MapManager/GridList aún no está lista. `BungiZombie.InitZombieHpState`, `ServerInitInfo`, `SpecialAnimEvent1` y las coroutines `MoveDown/MoveUp` usan `SpawnGrid` sin guard en varias líneas. No aplicar un `DirectDead` inmediato en cliente: podría desincronizar una entidad ya registrada. La solución correcta debe diferir la aplicación del estado hasta que la Grid esté disponible o descartar el mensaje de spawn completo antes de registrar el zombie; eso requiere probar el orden de LoadLV, creación de mapas y sincronización NGO.

**Estado:** los tres primeros tienen snippets de guard/fallback sin cambiar la línea de gameplay; Bungi requiere solución de orden de sincronización. No se modificó runtime.


## 57. CI estática de los borradores GLES2/Renderer2D corregida y aprobada (13-12-2026)

Se detectaron y corrigieron dos defectos reales en las herramientas de migración:
- El generador CausticEffect comprobaba el número de tags `UniversalForward` después de haberlo sustituido, por lo que su test fallaba siempre. Se corrigió el orden de validación/sustitución.
- El generador de los tres shaders unlit no fijaba target para `Unlit_GameUnitShader`; se amplió para insertar `#pragma target 2.0` cuando falta y rechazar targets incompatibles. Se corrigieron además los fixtures de prueba para usar líneas reales de shader.

El workflow [49092150393](https://github.com/ale5is/pvzecopavo/actions/runs/49092150393) terminó `success` y validó los generadores, los cinco borradores de shader, el instalador Renderer2D/GLES2, los parches opt-in de DTO/DebugUI/Light2D/StatsManager y el escaneo integral de 29 informes. Artefacto [16666572312](https://github.com/ale5is/pvzecopavo/actions/runs/49092150393/artifacts/16666572312).

**Importante:** esta aprobación es Python/estructura textual. No equivale a compilación C# del Editor, importación de shaders, compilación de shader variants ni ejecución en dispositivo. Los borradores siguen fuera de `Assets`; no se modificaron shaders originales, pipelines, cámara, APIs ni componentes Light2D.


## 58. Barrido de carga dinámica de shaders/materiales añadido y validado (13-12-2026)

Se amplió `Tools/audit_static.py` con el informe `30-shader-material-lookup-calls.csv`, que indexa `Shader.Find`, `Resources.Load` tipado y overloads con `typeof`, `Resources.LoadAll<Shader>`, Addressables y AssetBundle. El workflow [49092627317](https://github.com/ale5is/pvzecopavo/actions/runs/49092627317) terminó `success`; el informe encontró 0 llamadas runtime y solo 2 consultas Editor de `ProjectAuditRunner` (`AssetDatabase.LoadAssetAtPath<Shader/Material>`). El artefacto se publicó como [16666624504](https://github.com/ale5is/pvzecopavo/actions/runs/49092627317/artifacts/16666624504).

Se verificó el GUID de `FogMaterial.mat` contra el índice completo de referencias: no existe ningún asset que lo referencie. Esto refuerza la clasificación de `RollingFog` como material huérfano; `LitPlantShader` y cinco variantes TMP marcadas BLOCKER tampoco tienen materiales ni cargas runtime conocidas. Los dos shaders con migración GLES2 activa demostrada siguen siendo CausticEffect y LitPlantShader2.

**Cobertura actual del informe:** 30 reportes, con validación CI de la lista completa. El escáner sigue siendo estático: no excluye reflexión, código nativo ni AssetBundles externos.


## 59. Instalador Renderer2D endurecido y workflow completo en verde (13-12-2026)

Se cambió el borrador de configuración para usar las APIs públicas `Renderer2DData.lightBlendStyles` y `UniversalAdditionalCameraData.SetRenderer(1)`, manteniendo preflight del índice serializado. El workflow [49092816251](https://github.com/ale5is/pvzecopavo/actions/runs/49092816251) terminó `success`: tests de Renderer2D/GLES2, generadores shader, pruebas de DTO, remapeos, StatsManager, escáner de 472 scripts y validación de los 30 informes. Artefacto [16667058613](https://github.com/ale5is/pvzecopavo/actions/runs/49092816251/artifacts/16667058613).

El informe 30 confirma cero lookups runtime Shader/Material y dos llamadas Editor del runner. **No se ha compilado C# dentro de Unity, no se han importado shaders y no se ha cambiado el renderer ni las APIs Android.**


## 60. Scanner GLES2 mejorado y dos shaders TMP activos añadidos a migración (13-12-2026)

Se prepararon `TMP_Mobile_DistanceField_GLES2.shader` y `TMP_Sprite_GLES2.shader`, con generador `Tools/generate_tmp_gles2_drafts.py` y pruebas. Ambos convierten HLSL `Texture2D/SamplerState/.Sample` a `sampler2D/tex2D`, añaden target2.0 y tag `SRPDefaultUnlit`, preservando Properties y estados de render. El workflow [49093273254](https://github.com/ale5is/pvzecopavo/actions/runs/49093273254) pasó.

Se amplió el escáner GLES2 para detectar object-sampler syntax y separar variantes de instancing de macros condicionales. Run [49093429221](https://github.com/ale5is/pvzecopavo/actions/runs/49093429221): `success`, 30 informes validados, artefacto [16667621333](https://github.com/ale5is/pvzecopavo/actions/runs/49093429221/artifacts/16667621333). Los dos shaders TMP activos que usan object samplers ya tienen borradores. El shader TMP oficial mobile tiene macros de instancing pero cero variantes instancing; se valida su ruta no instanciada. El shader desktop TMP con object samplers tiene materiales sin referencias y permanece sin migrar.

El total de borradores GLES2 activos preparados es siete. Ninguno se aplicó a `Assets`.


## 61. FrozenEvolution: ReplacePlant deja un sync de FrozenLevel para el OnlineId muerto (13-12-2026)

Se completó la trazabilidad del flujo:
- Los únicos overrides de `FrozenEvolution` encontrados al revisar los 68 scripts de Plants son `PeaShooter → SnowPea`, `Melonpult → Wintermelonpult` y `Repeater → SnowRepeater`.
- `SnowPea` llama a `PlantBase.Frozen` al impactar; `Frozen` retorna inmediatamente en clientes (`GameManager.isClient`), por lo que la evolución solo se decide en host/offline.
- En host, al evolucionar, `Frozen` envía primero `SynCode[1]=6` (efecto), luego `SeedBank.ReplacePlant`.
- `ReplacePlant` crea el nuevo prefab, guarda la Grid, llama `plant.Dead()` (que envía `SynCode[1]=0` para el OnlineId antiguo) y después `PlantConfirm(..., NeedSun=-2, SPcode=3, ...)` (que envía un nuevo PlantSpawn con un OnlineId nuevo).
- Al volver a `Frozen`, el método continúa y envía `SynCode[1]=3` con `FrozenLevel` para el OnlineId antiguo. El cliente lo aplica en `OnlineSynPlant` si aún encuentra ese objeto; es un update obsoleto después de la muerte/reemplazo.

**Corrección preparada sin romper la firma pública existente:**

En `SeedBank`, conservar `public void ReplacePlant(PlantBase plant, PlantType type)` como wrapper y mover la operación a un nuevo método:

```csharp
public enum PlantReplaceResult
{
    NotStarted,
    Replaced,
    OldPlantRemoved
}

public void ReplacePlant(PlantBase plant, PlantType type)
{
    TryReplacePlant(plant, type);
}

public PlantReplaceResult TryReplacePlant(
    PlantBase plant,
    PlantType type)
{
    if (plant == null ||
        !plant.gameObject.activeInHierarchy ||
        plant.currGrid == null ||
        PlantManager.Instance == null ||
        PlayerManager.Instance == null ||
        LV.Instance == null ||
        GameManager.Instance == null ||
        MapManager.Instance == null)
    {
        return PlantReplaceResult.NotStarted;
    }

    PlantBase newPlant = PlantManager.Instance.GetNewPlant(type);
    if (newPlant == null)
        return PlantReplaceResult.NotStarted;

    newPlant.PlacePlayer = plant.PlacePlayer;
    Grid currGrid = plant.currGrid;

    // From this point the old plant is consumed, even if placement later fails.
    plant.Dead();

    if (!PlantConfirm(newPlant, currGrid, -2, 3, newPlant.PlacePlayer))
    {
        if (newPlant != null)
            Object.Destroy(newPlant.gameObject);

        Debug.LogError(
            "[SeedBank] Frozen evolution removed the old plant but failed to place its replacement.",
            this);
        return PlantReplaceResult.OldPlantRemoved;
    }

    return PlantReplaceResult.Replaced;
}
```

En `PlantBase.Frozen`, sustituir la llamada actual por:

```csharp
if (SeedBank.Instance != null)
{
    SeedBank.PlantReplaceResult result =
        SeedBank.Instance.TryReplacePlant(this, FrozenEvolution);

    if (result != SeedBank.PlantReplaceResult.NotStarted)
        return; // No enviar FrozenLevel al OnlineId que ya fue eliminado.
}
else
{
    Debug.LogWarning(
        "[PlantBase] Cannot replace frozen plant because SeedBank is unavailable.",
        this);
}
```

El resultado `OldPlantRemoved` es distinto de `NotStarted`: si el nuevo prefab no existe antes de matar el anterior, se conserva el antiguo y se envía su FrozenLevel; si el antiguo ya murió, el método retorna y no envía el sync obsoleto. Se mantiene el wrapper `void ReplacePlant` para preservar compatibilidad con posibles referencias UnityEvent/reflection.

**Comportamiento de Grid comprobado:** los dos orígenes no habilitan `CanCarryOtherPlant`; `PlantBase.ClearGrid` conserva un `ProtectPlant` (por ejemplo Pumpkin) como `CurrPlantBase` y `SetGridInfo` lo puede volver a asociar al nuevo plant. No se debe cambiar ese orden. La nueva planta recibe un OnlineId distinto y coste 0 (`NeedSun=-2`).

**Pruebas obligatorias:** evolución offline de los tres pares (PeaShooter/SnowPea, Melonpult/Wintermelonpult y Repeater/SnowRepeater); host+cliente con orden efecto→muerte vieja→spawn nuevo y sin `SynCode[1]=3` del ID viejo; prefab de evolución ausente (el original permanece y sincroniza FrozenLevel); Pumpkin protector; LilyPad debajo; confirmar que la nueva planta empieza con FrozenLevel 0 y que esto es el diseño esperado. No se modificó runtime.


## 62. PlantConfirm en PvP: preflight faltante antes de publicar PlantSpawn (13-12-2026)

Se revalidó R-05 contra la implementación exacta de `SeedBank.PlantConfirm` (base `repair/full-project-audit`, líneas 1884–2040). El método comprueba `plant`, `grid`, `PlantManager`, `PlayerManager`, `LV`, `GameManager` y `MapManager`, pero después calcula `sendOnlineSpawn` y, si `LV.CurrLVType == PvP`, ejecuta `PvPSelector.Instance.IsSameTeam(PlacePlayer)` sin validar `PvPSelector.Instance`. Ese acceso ocurre antes de `SpawnPlant`, `InitForPlace`, `SetGridInfo` y el cobro.

La ruta autoritativa normal `OnlineNetworkServer.PlacePlant → SeedBank.CheckPlant → PlantConfirm` valida el selector en `CheckPlant`. Pero `SeedBank.ReplacePlant` llama directamente a `PlantConfirm(..., SPcode=3)` y no pasa por `CheckPlant`; por tanto, el preflight de `CheckPlant` no protege la evolución congelada. Si la escena está en PvP y el singleton desaparece, `PlantConfirm` puede lanzar NullReferenceException después de que `ReplacePlant` haya ejecutado `plant.Dead()`.

Además, `PvPSelector.IsSameTeam` usa `GameManager.Instance` y `SpectatorList.Instance` sin guardas internas. En el `level0.unity` actual ambos componentes existen y están activos (PvPSelector GO 1466; SpectatorList GO 819), por lo que el flujo normal de esa escena tiene los dependientes presentes; esto no sustituye el contrato defensivo.

**Preflight exacto para PlantConfirm**, inmediatamente después de calcular `sendOnlineSpawn` y antes del bloque Imitater/publicación:

```csharp
bool sendOnlineSpawn =
    GameManager.Instance.isServer &&
    OnlineNetworkServer.Instance != null;

bool isPvp = LV.Instance.CurrLVType == LVType.PvP;
if (sendOnlineSpawn &&
    isPvp &&
    (PvPSelector.Instance == null || SpectatorList.Instance == null))
{
    Debug.LogError(
        "[SeedBank] Cannot confirm PvP plant: PvPSelector or SpectatorList is unavailable.",
        this);
    return false;
}
```

**Preflight adicional para TryReplacePlant**, antes de instanciar el nuevo prefab y antes de matar la planta antigua:

```csharp
bool sendOnlineSpawn =
    GameManager.Instance.isServer &&
    OnlineNetworkServer.Instance != null;

if (sendOnlineSpawn &&
    LV.Instance.CurrLVType == LVType.PvP &&
    (PvPSelector.Instance == null || SpectatorList.Instance == null))
{
    return PlantReplaceResult.NotStarted;
}
```

En el bloque final que aplica `RatThis`, añadir `SpectatorList.Instance != null` al guard junto a `PvPSelector.Instance != null`, para que el modo PvP offline tampoco desreferencie un SpectatorList ausente. La protección de `PvPSelector.IsSameTeam` para los callers de Shovel/Glove debe tratarse como tarea separada: no convertir una dependencia ausente en `false` silencioso sin definir si el caller debe cancelar la acción.

**Pruebas obligatorias:** host PvP con ambos singletons presentes; host PvP sin PvPSelector; host PvP sin SpectatorList; offline PvP sin SpectatorList; evolución congelada con dependencia ausente (la planta antigua permanece activa y conserva Grid/FrozenLevel); ninguna llamada a SpawnPlant ni cobro cuando el preflight falla. No se modificó runtime.


### 62.1 Dependencia SpectatorList y sobrecargas distintas de IsSameTeam

La lectura completa corrigió una distinción importante:
- \`PvPSelector.IsSameTeam(string PlayerName)\` usa \`GameManager.Instance\` y \`SpectatorList.Instance\` para tratar espectadores; no tiene null-check interno.
- \`PvPSelector.IsSameTeam(string PlayerName, string Name2)\` solo compara \`RedTeamNames/BlueTeamNames\`; no consulta \`SpectatorList\`.
- \`SeedBank.CheckPlant\` usa la sobrecarga de dos argumentos para comparar al dueño de la planta ocupante; ya comprueba \`PvPSelector.Instance\` antes. No necesita \`SpectatorList\` para ese callsite.
- \`SeedBank.PlantConfirm\` usa la sobrecarga de un argumento en la publicación host y en el bloque final \`RatThis\`; esos dos lugares sí requieren \`PvPSelector\` y \`SpectatorList\`.
- \`Shovel.ClearPlant\` y \`Glove.GetTarget\` llaman a ambas sobrecargas sin comprobar \`PvPSelector.Instance\`; además, sus guards de entrada leen \`SpectatorList.Instance.LocalIsSpectator\` sin null-check. Los handlers de red de Glove sí comprueban \`PvPSelector.Instance\` antes de llamar a la sobrecarga de dos argumentos, por lo que no dependen de SpectatorList.

Por tanto, ajustar el preflight así:
1. \`CheckPlant\`: mantener el guard actual de \`PvPSelector.Instance\`; no añadir una dependencia SpectatorList que esa sobrecarga no usa.
2. \`PlantConfirm\`: en PvP host, comprobar \`PvPSelector.Instance != null && SpectatorList.Instance != null\` antes de Imitater/SpawnPlant/InitForPlace/cobro. El bloque final \`RatThis\` solo llama a la sobrecarga de un argumento si ambos están presentes.
3. \`TryReplacePlant\`: misma condición antes de instanciar y antes de \`plant.Dead()\`.
4. \`Shovel.ClearPlant\` y \`Glove.GetTarget\`: cancelar la acción si falta \`PvPSelector\` o \`SpectatorList\`; sus guards de entrada también deben ser null-safe.

No basta con hacer que \`IsSameTeam(string)\` devuelva false silenciosamente: algunos callers interpretan false como "equipo contrario" y pueden invertir coordenadas o aplicar comportamiento enemigo. La solución arquitectónica correcta es introducir \`TryIsSameTeam(..., out bool sameTeam)\` con resultado separado de "dependencias no disponibles", y actualizar callers para cancelar la operación ante ese tercer estado.

Pruebas adicionales: CheckPlant PvP con PvPSelector ausente devuelve false sin excepción; PlantConfirm PvP con PvPSelector presente pero SpectatorList ausente devuelve false antes de SpawnPlant; Shovel/Glove cancelan la acción ante contexto PvP incompleto; los handlers de red de Glove siguen funcionando con la sobrecarga de dos argumentos sin depender de SpectatorList.

## 63. PlantConfirm: nueve de catorce callers ignoran el resultado (13-12-2026)

Se releyeron los 14 callsites y el comportamiento posterior a cada llamada. Solo cinco consumen el bool:
- **Comprueban:** `CreatePanel`, el camino individual de `PlantCard`, `SeedBank.ReplacePlant`, `OnlineNetworkClient` y `OnlineNetworkServer`.
- **Ignoran:** `ChatInput`, `PlantManager`, los dos caminos multi-grid de `PlantCard`, `SeedBank.LikeColumnPlace`, `GuestPlayerManager`, `Roof`, `RottenImitater` e `Imitater`.

### Matriz de retorno por callsite (líneas de la rama base)

| Caller | Línea | ¿Comprueba bool? | Efecto relevante si devuelve false |
|---|---:|---|---|
| \`ChatInput.cs\` | 639 | No | \`num\` ya fue incrementado; debug puede sobrecontar |
| \`PlantManager.cs\` | 311 | No | spawn de mapa no registra/limpia la instancia rechazada |
| \`CreatePanel.cs\` | 960 | Sí | \`placed\` incorpora el resultado y destruye la instancia si falla |
| \`PlantCard.cs\` | 640 | Sí | \`placementSucceeded\` decide la finalización de la carta |
| \`PlantCard.cs\` | 890 | No | el preview principal se limpia en \`PlantOver\`; la carta puede reintentarse |
| \`PlantCard.cs\` | 894 | No | la instancia extra recién creada no se conserva para cleanup si falla |
| \`SeedBank.cs\` | 1517 | No | \`LikeColumnPlace\` no limpia explícitamente el prefab rechazado |
| \`SeedBank.cs\` | 2438 | Sí | \`ReplacePlant\` destruye el nuevo prefab si la confirmación falla |
| \`GuestPlayerManager.cs\` | 913 | No | la carta de belt se elimina después del retorno, incluso si falla |
| \`OnlineNetworkClient.cs\` | 1069 | Sí | destruye la instancia local y rechaza la aplicación |
| \`OnlineNetworkServer.cs\` | 1472 | Sí | rechaza el comando y limpia la instancia del host |
| \`Roof.cs\` | 73 | No | spawn automático no limpia el prefab rechazado |
| \`Imitater.cs\` | 63 | No | ejecuta post-transformación sin confirmar el nuevo plant |
| \`RottenImitater.cs\` | 99 | No | ejecuta Hypno/RatThis y muerte anterior sin confirmar el nuevo plant |

Los riesgos concretos son:
1. `GuestPlayerManager.OnPlayerConfirm` emite `ConfirmRequested` antes de `PlaceGuestPlant`. Este método sí comprueba `CheckPlant` y retorna sin consumir si esa validación falla; pero después ignora el bool de `PlantConfirm`. Si el branch `SPcode==2` falla porque falta el componente `Imitater`, `PlantConfirm` destruye sus objetos y devuelve false, y el invitado igualmente elimina la carta del belt, limpia la selección y llama `RemoveDropCard`.
2. `PlantCard` multi-grid ignora los resultados. `PlantOver()` limpia los previews, pero los `newPlant` creados para grids secundarios no se guardan en `plantInGrids`; si `PlantConfirm` falla antes de registrarlos, esas instancias pueden quedar activas sin Grid/Manager. No se afirma que `PlantOver()` consuma la carta: el comportamiento correcto debe contar confirmaciones exitosas, conservar la carta si hubo cero y definir si la operación permite colocación parcial.
3. `SeedBank.LikeColumnPlace` comprueba `CheckPlant`, pero ignora `PlantConfirm`; si el contexto cambia o el nuevo preflight rechaza, no destruye explícitamente `newPlant`.
4. `ChatInput` incrementa `num` antes de confirmar; si la confirmación falla, el mensaje de debug puede contar una planta no creada.
5. `PlantManager` comprueba `CheckPlant`, pero ignora el resultado final; `Roof` llama directamente a `PlantConfirm` sin ese validador. En ambos casos, un rechazo temprano puede dejar una instancia creada sin registrar ni limpiar.
6. `Imitater` y `RottenImitater` matan la entidad anterior antes o independientemente de confirmar la nueva; además ejecutan Hypno/RatThis sin comprobar el resultado. Si el nuevo contexto PvP/manager falla, la transformación no es atómica.
7. El branch `SPcode==2` de PlantConfirm destruye internamente `imitater` y `plant` si falta el componente `Imitater`, y devuelve false; los callers no tienen un contrato uniforme sobre quién es dueño de esos objetos.
La ruta de red normal suele llamar primero a `CheckPlant`, pero eso no resuelve el contrato de retorno: PlantConfirm tiene guards propios y el branch Imitater puede fallar después de CheckPlant. La nueva guarda PvP también aumentará las rutas de false, por lo que no debe añadirse aislada dejando callers que consumen recursos.

### Contrato destino recomendado

Introducir un resultado tipado y que el servicio no destruya objetos pertenecientes al caller:

```csharp
public enum PlantConfirmStatus
{
    Confirmed,
    RejectedInvalidContext,
    RejectedMissingImitaterComponent
}
```

`PlantPlacementService.Confirm(...)` debe:
- validar todos los managers, grid, contexto PvP y componente Imitater antes de publicar, inicializar, registrar o cobrar;
- devolver `Rejected...` sin destruir la instancia que recibió;
- no consumir carta, cooldown ni recursos del caller;
- solo emitir PlantSpawn y ejecutar `InitForPlace/SetGridInfo` cuando el estado sea `Confirmed`.

Mantener `SeedBank.PlantConfirm(...): bool` como fachada transitoria, pero migrar los 14 callers a `Confirm(...): PlantConfirmStatus` en el mismo cambio coordinado. Cada caller destruye únicamente sus instancias temporales y consume carta/cooldown solo con `Confirmed`. Para Imitater, el factory debe validar el componente antes de consumir la carta; para Imitater/RottenImitater transformadores, no matar la entidad antigua ni aplicar Hypno/RatThis hasta que el reemplazo esté confirmado.

### Pruebas obligatorias de retorno

- PlantConfirm falla por cada dependencia nula: no PlantSpawn, no InitForPlace, no SetGridInfo, no cobro, no carta consumida y cleanup único.
- Imitater prefab sin componente: no consumir carta, no doble Destroy, no entidad huérfana.
- GuestPlayerManager: PlantPlacementStatus(false) en rechazo y belt/cooldown intactos.
- PlantCard multi-grid: contar solo grids confirmados; especificar si la operación es parcial o atómica y no consumir si cero éxitos.
- LikeColumnPlace, ChatInput, PlantManager y Roof: cleanup y contadores solo tras confirmación.
- Imitater/RottenImitater: fallo de reemplazo conserva la entidad anterior o ejecuta rollback definido; éxito envía una sola entidad nueva.
- Host y cliente: una sola emisión PlantSpawn, un solo cobro, y el cliente no reemite.

**Estado:** los 14 callers están mapeados y 9 contratos de retorno incompletos identificados. No se modificó runtime. Esta corrección debe formar parte de la extracción PlantPlacementService, no parchearse caller por caller antes de tener pruebas de equivalencia.


## 64. PlantConfirm: orden de efectos y ventana de desincronización host/cliente (13-12-2026)

La lectura exacta de `SeedBank.PlantConfirm` (líneas 1884–2040) confirma este orden en host:

1. Valida referencias base.
2. Si `SPcode==2`, instancia Imitater, verifica su componente y copia datos; solo después continúa. El comentario del código explica que esto evita publicar una planta que el host ya rechazó. Esta garantía debe conservarse.
3. Calcula `sendOnlineSpawn`; asigna `OnlineId`, construye `PlantSpawn` y llama `OnlineNetworkServer.SpawnPlant`.
4. Después del envío, añade la entidad a `PlantManager.plants`.
5. Resuelve `NeedSun==-1` y FreeDay.
6. Ejecuta `plant.InitForPlace` y `SetGridInfo`.
7. Incrementa `CurrOrderNum`, normaliza `NeedSun==-2`, cobra con `PlayerManager.AddSunNum`.
8. Aplica blanco/negro, `RatThis` y `PlaceOverEvent`; retorna true.

La validación especial de Imitater ya está antes del envío y no debe retroceder. Sin embargo, el mensaje de red sale antes de que el host termine `PlantManager.plants.Add`, `InitForPlace`, `SetGridInfo` y el cobro. Si cualquiera de esas operaciones lanza una excepción o falla parcialmente, el cliente ya recibió `PlantSpawn` mientras el host puede quedar sin grid, sin registro o sin cobro. No existe rollback/compensación visible en `PlantConfirm`.

**Esto es un riesgo transaccional, no una desincronización reproducida.** No mover `SpawnPlant` a ciegas: `InitForPlace` y `SetGridInfo` pueden contener eventos o RPCs que requieren un orden concreto. La extracción `PlantPlacementService` debe:
- separar preflight puro, preparación local, commit de Grid/Manager, coste y publicación;
- definir qué operaciones pueden fallar y qué mutaciones ya ocurrieron en cada punto;
- publicar `PlantSpawn` solo cuando el host haya alcanzado un estado local confirmado, o implementar un mensaje compensatorio/rollback explícito si se conserva el orden actual;
- conservar la regla de Imitater: no publicar antes de validar su componente y copiar la identidad/datos;
- evitar doble cobro y doble emisión al aplicar el mismo contrato en cliente, host, invitado, Roof, custom map y FrozenEvolution.

**Pruebas de aceptación:** inyectar fallo controlado antes de InitForPlace, dentro de SetGridInfo y durante el cobro; verificar que host y cliente terminan con el mismo número de plantas, misma Grid, mismo OnlineId, mismo saldo y mismo CurrOrderNum. Verificar también que una confirmación rechazada no emite PlantSpawn y que una confirmación exitosa emite exactamente uno.

No se modificó runtime ni se cambió el orden de llamadas.


## 65. Confirmación de interacción crítica: StatsManager puede abortar SetGridInfo después de mutar Grid y publicar PlantSpawn (13-12-2026)

Se revisaron los tres callsites de `StatsManager.Instance.AddStatsNum(StatsEnum.NutFirstAidNum)` dentro de `SeedBank.SetGridInfo` (líneas 2143, 2168 y 2194). Corresponden a:
1. reemplazar una planta base dañada del mismo tipo, preservando su `ProtectPlant`;
2. reemplazar una planta del mismo tipo en `CarryPlant`;
3. reemplazar una planta del mismo tipo en `ProtectPlant`.

En cada rama, el código primero destruye la entidad anterior y asigna la nueva en Grid/Carry/Protect; después ejecuta `StatsManager.Instance.AddStatsNum`. La página Statistics está inactiva por defecto y `StatsManager.Awake` es el único setter de `StatsManager.Instance`. Si el jugador no abrió Statistics, el singleton puede ser null: se lanza NullReferenceException **después de mutar el grid**, antes de que `PlantConfirm` termine de incrementar `CurrOrderNum`, cobrar el recurso y ejecutar `PlaceOverEvent`.

La secuencia completa agrava el efecto: `PlantConfirm` ya envió `PlantSpawn` al cliente y añadió la planta al manager antes de llamar `InitForPlace/SetGridInfo`. Así, el host puede quedar con el reemplazo aplicado pero sin coste/evento final, mientras el cliente ya recibió el spawn. No es solo una estadística perdida: es una ruta concreta de estado parcial.

**Corrección necesaria antes de refactorizar PlantPlacementService:** reemplazar las tres llamadas por `GameManager.TryRecordStat(StatsEnum.NutFirstAidNum)` manteniendo exactamente el guard `PlacePlayer == LocalPlayerSave.playerName`. La API usa `GameManager.Instance.StatsManager` serializado, que existe aunque la vista esté inactiva; si falta, registra el error y permite que la colocación continúe sin NRE.

**Prueba de aceptación prioritaria:** iniciar partida sin abrir Statistics; ejecutar las tres formas de FirstAidNut (base, carry y protect) en host y offline; confirmar que no hay excepción, la Grid queda coherente, el recurso se cobra una sola vez, se ejecuta PlaceOverEvent, el cliente recibe una sola planta y el contador aumenta exactamente una vez cuando la ruta de datos está disponible.

**Estado:** orden de mutaciones y causa de NRE demostrados estáticamente; el parche de ocho callsites sigue preparado y no aplicado. La reproducción Play Mode está pendiente.


### 65.1 Guard adicional de persistencia

Se inspeccionó `StatsManager.AddStatsNum`: `EnsureStatsCapacity` retorna silenciosamente cuando `StatsSave` (que delega a `GameManager.Instance.StatsAcvSave`) es null; luego `AddStatsNum` también retorna sin registrar. Por eso el helper no debe devolver true solo por encontrar el componente `StatsManager`. El parche `Tools/centralize_stats_recording.py` ahora valida además `manager.StatsAcvSave != null`, registra un error explícito y devuelve false si el save aún no está inicializado. La prueba `Tools/test_centralize_stats_recording.py` comprueba este guard. El estado de save ausente no debe cancelar la acción de juego: solo omite la estadística con diagnóstico visible.


## 42. Corrección del estado de compatibilidad GLES2 de LitPlantShader2 (13-12-2026)

La inspección del draft reveló un defecto de criterio en el generador: cambiar `#pragma target 3.0` por `2.0` y quitar variantes de instancing no convierte automáticamente los pases URP en GLES2. El supuesto fallback seguía incluyendo `Core.hlsl`, `Core2D.hlsl`, `LightingUtility.hlsl`, `CombinedShapeLightShared.hlsl` y `NormalsRenderingShared.hlsl`. Los tests anteriores no detectaban esa incompatibilidad porque solo comprobaban la transformación textual.

Se corrigió el riesgo documental:
- Generador y shader generado llevan advertencia explícita `NOT GLES2-COMPILABLE`.
- Se añadió una prueba que exige esa advertencia y verifica que las dependencias URP incompatibles siguen identificadas.
- `GLES2_RENDERING_COMPATIBILITY_AUDIT.md` ahora clasifica el archivo como experimento no aprobado y describe el subshader CGPROGRAM/UnityCG real que falta, incluyendo el contrato pendiente de Light2D/BlendStyle 0 y normales.

Esto es una corrección de la auditoría, no una solución de shader. No se tocó el shader original, materiales, escenas ni prefabs. El Renderer2D configurator permanece como borrador y no debe ejecutarse hasta que el shader real compile y las escenas se validen.


## 43. UnityEvent huérfano: HostPassword/ConfirmPassword (13-12-2026)

El reporte CI más reciente `15-unityevent-target-resolution.csv` tiene 187 eventos persistentes:
- 167 métodos encontrados en el script objetivo.
- 19 eventos apuntan a los scripts DebugUI con GUID sintético no resuelto; coinciden con el grupo de 195 componentes que tiene remapeo preparado.
- **1 evento real no resuelto:** `Assets/Scenes/level0.unity:155509`, botón `Confirm` (GameObject fileID 191), dentro de `HostPassword` (GameObject fileID 1430), invoca `UIManager.ConfirmPassword` en el componente UIManager fileID 5764.

La revisión exacta confirma:
- `Assets/Scripts/00_Core/UIManager.cs` no declara `ConfirmPassword`; solo conserva una referencia a `ConfirmPanel`.
- `HostPassword` tiene un botón hijo `Confirm`; su evento está habilitado (`m_CallState: 2`) y el target es el UIManager de la escena.
- El flujo de red actual vive en `MultiplayerUI`: el componente está en el GameObject fileID 914 y tiene campos asignados `hostCanvas`, `hostPasswordInput`, `joinPasswordInput`, `relayHostPasswordInput` y `relayJoinPasswordInput`. Su método `StartHost()` toma directamente `hostPasswordInput` y arranca `OnlineNetworkServer.StartServer`.
- El botón legado `HostPassword/Confirm` no está enlazado a `MultiplayerUI`; tampoco hay una prueba de que el panel legado siga siendo el flujo activo. Reasignarlo directamente a `StartHost` podría iniciar un servidor al confirmar un diálogo antiguo o duplicar el flujo del canvas nuevo.

**Corrección segura aún no decidida:** comprobar en Unity Editor si `HostPassword` es alcanzable/visible en runtime y si hay scripts que activan ese panel. Si está obsoleto, retirar el listener persistente (o eliminar el panel solo tras confirmar que no hay referencias) manteniendo el flujo de `MultiplayerUI`. Si sigue siendo parte del flujo activo, implementar un método de confirmación explícito que valide el estado/entrada y delegue una sola vez a `MultiplayerUI.CreateGame()`, con protección contra doble clic. No cambiar el destino del evento por suposición.

**Estado:** único UnityEvent no resuelto fuera de los eventos DebugUI; requiere comprobación funcional en Editor. No se modificó escena ni runtime.


## 44. Gate incremental de serialización real añadido al Unity Editor runner (13-12-2026)

Se endureció `Assets/Editor/ProjectAuditRunner.cs`: ahora los DTO que ya tengan `[Serializable]` quedan bajo gate de round-trip estricto de `JsonUtility`. Si cualquier campo fixtureado no vuelve con el mismo valor, el runner escribe los informes y termina con error. Los tipos aún no migrados se mantienen como diagnóstico para no bloquear la auditoría antes de aplicar el atributo.

Esto cierra una brecha de aceptación que existía: antes los 25 tests eran solo diagnósticos y podían fallar sin invalidar la ejecución. No se aplicó ningún atributo a los DTO, por lo que el gate estricto todavía no se ha ejercitado. Falta ejecutar Unity Editor 2022.3.62f3 para compilar el runner y verificar los 25 round-trips después de la migración.


## 45. Estado de ejecución del Unity Editor audit (13-12-2026)

El workflow `pvz-project-audit.yml` se activó por el cambio de `ProjectAuditRunner.cs`. Run `49118672323` terminó correctamente en el job de comprobación, pero el job `Unity read-only asset and reference audit` quedó `skipped`: el workflow detectó que el secret `UNITY_LICENSE` no está configurado. No se inició Unity 2022.3.62f3, no se compiló el runner y no se generó un nuevo artefacto Editor.

El cambio del gate incremental de DTO queda pendiente de compilación Unity real. El static Python CI no compila C# ni sustituye la ejecución del Editor. Para habilitar esa validación hay que configurar el secret de licencia Unity en el repositorio y volver a ejecutar el workflow; no se debe presentar el job de comprobación como una auditoría Unity exitosa.


## 46. Revalidación CI tras corregir el test del draft GLES2 (13-12-2026)

La ejecución estática más reciente [49118746430](https://github.com/ale5is/pvzecopavo/actions/runs/49118746430) terminó `success` en el commit `79f79d91dbb5a368a33efadcf195022322c59c6a`. Pasaron nuevamente:
- tests Renderer2D, remapeo YAML, DTO, StatsManager y generadores de shaders;
- el test que etiqueta `LitPlantShader2_GLES2.shader` como borrador no compilable;
- verificaciones de que los drafts comprometidos coinciden con sus generadores;
- escaneo estático integral y validación de los reportes.

El fallo anterior `49118672312` fue un error del test: seguía buscando el marcador antiguo `GLES2 fallback:` después de cambiarlo por `EXPERIMENTAL DRAFT ONLY`. Se corrigió el delimitador del test y el run nuevo pasó. No fue un error del shader original ni se aplicó ningún draft a Assets.

La auditoría Unity Editor sigue sin ejecutarse: run `49118672323` omitió el job de Unity por falta del secret `UNITY_LICENSE`.


## 47. Hallazgo nuevo confirmado: FrozenEvolution envía SPcode=3 y el cliente lo rechaza (13-12-2026)

Se rastreó el productor y receptor de `PlantSpawn`:
- `PlantBase.Frozen` llama a `SeedBank.ReplacePlant`.
- `ReplacePlant` llama a `PlantConfirm(..., NeedSun=-2, SPcode=3, ...)`.
- `PlantConfirm` publica `PlantSpawn.SPcode=3` y usa `SPcode != 3` para desactivar el efecto de colocación.
- `OnlineNetworkClient.ProcessSpawn` solo acepta 0 y 2; para 3 retorna antes de instanciar.

Es un desajuste de protocolo demostrado en código: el host puede evolucionar la planta y el cliente descarta el spawn. Se añadió R-19 con el reemplazo exacto del filtro (aceptar solo 0, 2 y 3), el coste `NeedSun=-2` para SPcode 3 en el cliente y pruebas host/cliente. No se aplicó el parche runtime ni se ejecutó Play Mode.


## 48. Contrato FrozenEvolution: parche de receptor preparado y validado estáticamente (13-12-2026)

Se añadió una herramienta reproducible para preparar el cambio mínimo de `OnlineNetworkClient.ProcessSpawn` sin modificar gameplay en esta rama de auditoría:

- `Tools/prepare_frozen_evolution_spawn_fix.py` extrae y valida los métodos reales `PlantBase.Frozen`, `SeedBank.ReplacePlant`, `SeedBank.PlantConfirm`, `OnlineNetworkClient.ProcessSpawn` y `OnlineNetworkServer.PlacePlant`.
- `Tools/test_prepare_frozen_evolution_spawn_fix.py` comprueba la transformación, los códigos inválidos, la conservación de Imitater (`SPcode=2`), la semántica de coste y la frontera de autoridad del servidor.
- `.github/workflows/pvz-static-audit.yml` ahora compila, ejecuta el test y valida el generador en CI.

### Reemplazo exacto que prepara el generador

En `OnlineNetworkClient.ProcessSpawn`, aceptar solo los códigos host-originados documentados:

```csharp
(plant.SPcode != 0 && plant.SPcode != 2 && plant.SPcode != 3)
```

Antes de `PlantConfirm`, calcular el coste remoto equivalente al host:

```csharp
int needSun = plant.SPcode == 3 ? -2 : -1;

if (!SeedBank.Instance.PlantConfirm(
        obj,
        grid,
        needSun,
        plant.SPcode,
        plant.PlacePlayer) &&
    obj != null)
{
    Destroy(obj.gameObject);
}
```

El generador produce el diff exacto con `python Tools/prepare_frozen_evolution_spawn_fix.py --write`. El parche cambia únicamente el receptor cliente. No amplía el protocolo de solicitudes cliente: `OnlineNetworkServer.PlacePlant` debe seguir aceptando solo `SPcode=0` y `SPcode=2`, porque `SPcode=3` es una notificación de evolución originada por el host.

### Evidencia y límites

- El productor `PlantBase.Frozen` delega en `SeedBank.ReplacePlant`.
- `ReplacePlant` confirma la nueva planta con `NeedSun=-2` y `SPcode=3`.
- `PlantConfirm` mantiene `PlaceEff=false` para el código 3 y normaliza `NeedSun=-2` a coste cero.
- El receptor anterior rechazaba 3 antes de instanciar; para los códigos normales e Imitater se conservan las rutas existentes.
- La validación es estática y de transformación fuente. No demuestra todavía sincronización real host/cliente, ausencia de duplicados por `OnlineId`, PvP ni efectos visuales.

**Estado:** parche preparado fuera de `Assets`; no se modificó `OnlineNetworkClient.cs` ni ningún archivo runtime. La aceptación final requiere CI verde y una prueba Play Mode host/cliente que confirme misma especie, Grid, coste cero y un solo objeto por `OnlineId`.

## 49. UnityEvent ConfirmPassword: jerarquía legacy inactiva y flujo MultiplayerUI actual (13-12-2026)

Se amplió el rastreo desde el evento hasta la jerarquía de escena y el flujo de entrada actual:

- El botón `Confirm` (GameObject fileID `191`) tiene el listener persistente `UIManager.ConfirmPassword` dirigido al componente UIManager fileID `5764`.
- El GameObject `HostPassword` fileID `1430` tiene `m_IsActive: 1`, pero su padre inmediato `HostPassword` fileID `429` tiene `m_IsActive: 0`. El padre está bajo el Canvas activo. Por tanto, el botón está inactivo en la jerarquía efectiva al cargar la escena, aunque su propio `activeSelf` sea true.
- El padre inactivo no tiene un `UIManager` ni un componente de red. La instancia `UIManager` sigue en Canvas y no declara `ConfirmPassword`.
- La instancia actual de `MultiplayerUI` está en Canvas (componente fileID `196579827`) y apunta a `hostCanvas` GameObject fileID `160702175` (`HostGameC`), no al panel legacy `HostPassword`.
- `MultiplayerUI.InitializeFields()` desactiva los canvas de host/join/relay al iniciar; `OpenHostCanvas()` activa el canvas local actual. `StartScene.HostButton.OnMouseDown()` llama a `MultiplayerUI.Instance?.OpenHostCanvas()`, y el botón de ese flujo debe ejecutar `MultiplayerUI.CreateGame()` para iniciar el servidor con los campos actuales.

### Corrección de precisión

Una nota anterior de esta auditoría nombraba `MultiplayerUI.StartHost()`; el método que existe en la fuente actual es `MultiplayerUI.CreateGame()`. No reasignar el listener antiguo a `CreateGame()`: son paneles distintos y no se ha demostrado que el panel legacy sea una ruta de usuario válida.

### Decisión segura

El hallazgo queda clasificado como **listener huérfano en una jerarquía legacy inactiva**, no como un flujo actual confirmado que esté rompiendo el host online en cada sesión. El saneamiento mínimo, cuando se autorice modificar escenas, es retirar solo el listener persistente `ConfirmPassword` del botón legacy, conservar el panel inactivo y no tocar el flujo actual `MultiplayerUI`. Antes de borrar el panel completo, comprobar que ningún sistema externo/reactivo lo activa por nombre o reflexión.

**Estado:** la causa de la referencia inválida está localizada y la ruta actual de host está identificada. No se modificó `level0.unity` ni runtime. La limpieza de escena y la comprobación Play Mode siguen pendientes.
## 50. Búsqueda de recuperación SWF ampliada a todas las ramas (13-12-2026)

Se recorrieron recursivamente las seis ramas publicadas (`main`, `refactor/architecture-audit`, `repair/full-project-audit`, `repair/mobile-pc-audit`, `repair/sun-coin-shader-animation-audit` y `fix/android-touch-placement`). Ninguna contiene los `.fla` fuente ni una instancia `SwfClipAsset` para los GUID perdidos de Zombie Boss o Digger. Solo están los atlas/texturas, sprites relacionados y la implementación `SwfClipAsset.cs`. Por tanto, no existe una copia recuperable en las ramas actuales; la recuperación necesita los assets originales/exportaciones Flash y el importer compatible. Esto no descarta objetos en historial Git no alcanzable o copias externas.

**Estado R-18:** referencias exactas y dependencia de datos documentadas; recuperación bloqueada por ausencia del origen, sin sustitutos válidos. No se modificaron clips, atlas, prefabs ni escenas.
### Validación automatizada de R-15 y R-19

El workflow estático [49121097464](https://github.com/ale5is/pvzecopavo/actions/runs/49121097464) terminó `success` en el commit `9667e985400acd38bfd41dbde50048791261e9da`. Pasaron el test de jerarquía/evento legacy HostPassword, los cuatro tests del contrato FrozenEvolution, el dry-run de los generadores de migración y el escaneo integral. Artefacto de 30 informes: [16678579945](https://github.com/ale5is/pvzecopavo/actions/runs/49121097464/artifacts/16678579945), SHA-256 `f8146e119ceb7162409b7eaf5e1740577028cb31a6a712ece67df8d19a0dca2e`.

Esta ejecución valida las comprobaciones estáticas y los preparadores de parche; no abre Unity, no aplica cambios a escenas/runtime y no sustituye Play Mode.
## 51. R-09: parche reproducible para el loopback del host preparado (13-12-2026)

Se añadió `Tools/prepare_host_loopback_fix.py` y su test `Tools/test_prepare_host_loopback_fix.py`. El preparador valida ambos sentidos del contrato antes de generar un diff para `OnlineNetworkServer.cs`:

1. `OnlineNetworkClient.SendMsg` detecta `NetworkManager.IsServer` y llama a `ReceiveClientMessage(NetworkManager.ServerClientId, ...)`.
2. `ReceiveClientMessage` permite expresamente `ServerClientId` y lo entrega a `HandleClientMessage`.
3. `InitializeHostPlayer` crea `hostPlayer`, pero el handler actual exige `clientPlayers.TryGetValue` para todos los mensajes no-conexión. El host no está en ese diccionario de clientes remotos y se descarta.
4. `SendMessageToClient` intenta enviar todas las respuestas mediante Named Message después de consultar `ConnectedClientsIds`; el host necesita entrega local a `OnlineNetworkClient.ReceiveMessage(byte, byte, string)`.

### Reemplazo exacto que prepara el generador

En `HandleClientMessage`, sustituir la búsqueda obligatoria por resolución de identidad explícita:

```csharp
PlayerInfo player;

if (clientId == NetworkManager.ServerClientId)
{
    player = hostPlayer;
    if (player == null)
        return;
}
else if (!clientPlayers.TryGetValue(
             clientId,
             out player))
{
    return;
}
```

En `SendMessageToClient`, inmediatamente después del guard `if (!IsServer) return;` y antes de `ConnectedClientsIds`, insertar:

```csharp
if (clientId == NetworkManager.ServerClientId)
{
    OnlineNetworkClient.Instance?.ReceiveMessage(
        type1,
        type2,
        content ?? "");
    return;
}
```

El parche mantiene `clientPlayers` exclusivamente para conexiones remotas y conserva después de la resolución de identidad los mismos rate limits, validación de espectador, procesamiento de juego/chat y Named Messages remotos. La clave de rate limit del host es `ServerClientId`, separada de las conexiones remotas.

El generador valida también que el overload local `ReceiveMessage(byte, byte, string)` siga delegando en `ProcessMessage`; no confunde ese overload con el callback NGO que rechaza mensajes entrantes cuando el propio NetworkManager es servidor.

**Estado actualizado:** el reemplazo está aplicado en `OnlineNetworkServer.cs`. `HandleClientMessage` resuelve el host local con `hostPlayer`; `SendMessageToClient` enruta los mensajes unicast dirigidos a `ServerClientId` hacia el overload local de `OnlineNetworkClient.ReceiveMessage`. El generador y sus pruebas son idempotentes. Unity Editor compila el código sin errores. Falta Play Mode host LAN/Relay + cliente remoto para comprobar chat, acciones, respuestas unicast, rate limits y ausencia de host duplicado en listas.
## 52. R-13: preparador de resolución de Grid dentro del mapa añadido (13-12-2026)

Se añadió `Tools/prepare_server_placement_grid_fix.py` con pruebas en `Tools/test_prepare_server_placement_grid_fix.py`. El preparador comprueba las APIs reales `MapManager.GetCurrMap(Vector3)`, `MapManager.GetGridByWorldPos(MapBase, Vector2)` y `MapBase.GridList`, y genera un diff receiver/server-only para `OnlineNetworkServer.cs`.

El cambio reemplaza la resolución global por mapa más cercano en `PlacePlant` y `PlaceZombie` por `TryResolveServerPlacementGrid`. La función exige posición finita, mapa que contenga la posición según `GetCurrMap`, lista de Grid disponible y pertenencia de la Grid resuelta a ese `MapBase.GridList`. Ambos handlers resuelven antes de llamar a `GetNewPlant/GetNewZombie`, evitando crear una instancia temporal cuando la coordenada queda fuera de todos los mapas.

Se conserva `ReversePvP` antes de resolver, el snapping actual a la Grid más cercana dentro del mapa que contiene la posición, las validaciones de carta/terreno y el resto del protocolo. No se cambia `MapManager.GetGridByWorldPos(Vector2)`, porque otras rutas locales pueden depender deliberadamente de la búsqueda del mapa más cercano.

**Límite geométrico:** `GetCurrMap` define pertenencia mediante el rectángulo `MapHalfLengthWidth`; mapas custom con geometría no rectangular requieren una comprobación adicional de ocupación si su contrato real lo exige.

**Estado actualizado:** `TryResolveServerPlacementGrid` está integrado en `PlacePlant` y `PlaceZombie` de `OnlineNetworkServer.cs`. El código valida posición finita, mapa contenedor, lista Grid y pertenencia antes de crear la instancia. El generador es idempotente y sus pruebas pasan; Unity Editor compila sin errores. Faltan pruebas host/cliente con mapas múltiples, bordes, posiciones fuera de mapa, mapas custom, PvP y coordenadas no finitas.
### Preservación del comportamiento de broadcast

Se verificó además que `OnNetworkSpawn` llama `InitializeHostPlayer()` después de confirmar `IsServer` y antes de iniciar las rutinas de heartbeat/check de conexión. `SendMessage` y `SendMessageExcept` excluyen explícitamente `NetworkManager.ServerClientId` de los broadcasts. El parche no cambia esas exclusiones: el host es la autoridad y ya comparte el estado del servidor; solo las respuestas unicast dirigidas explícitamente al host deben entrar por `OnlineNetworkClient.ReceiveMessage(byte,byte,string)`. El test del preparador comprueba que esas exclusiones sigan presentes.
## 53. FrozenEvolution: resultado de reemplazo y sync obsoleto preparados (13-12-2026)

Se añadió `Tools/prepare_frozen_replace_result_fix.py` y `Tools/test_prepare_frozen_replace_result_fix.py` para convertir el borrado/reemplazo en un resultado explícito sin cambiar la firma pública `void ReplacePlant(PlantBase, PlantType)` que pudiera estar serializada o invocada externamente.

El parche generado:
- Mantiene `ReplacePlant` como wrapper y añade `PlantReplaceResult { NotStarted, Replaced, OldPlantRemoved }` más `TryReplacePlant`.
- Ejecuta preflight de managers, planta activa, Grid y dependencias PvP (`PvPSelector`/`SpectatorList`) antes de matar la planta original cuando la publicación es host online.
- Obtiene el prefab nuevo antes de consumir la planta antigua; conserva Grid, `PlacePlayer`, `NeedSun=-2` y `SPcode=3`.
- En `PlantBase.Frozen`, solo retorna si el resultado es `Replaced` u `OldPlantRemoved`; si es `NotStarted`, conserva el sync `FrozenLevel` del objeto antiguo porque sigue vivo.
- Evita enviar `SynCode[1]=3` para el `OnlineId` antiguo después de que `Dead()` haya publicado su retirada y `PlantConfirm` haya creado el nuevo ID.

El preparador valida que `InitForPlace → InitForAll` siga reiniciando `FrozenLevel` a 0. El parche conserva ese comportamiento actual; la prueba funcional debe confirmar que una planta evolucionada debe empezar descongelada. La corrección de recepción de `SPcode=3` en clientes se prepara por separado en `prepare_frozen_evolution_spawn_fix.py`.

**Estado actualizado:** el resultado de reemplazo está integrado en `SeedBank.cs` y `PlantBase.cs`; el cliente acepta `SPcode=3` en el receptor de `ProcessSpawn`. El wrapper `ReplacePlant` conserva su firma pública. Las pruebas del generador pasan y Unity Editor compila sin errores. **Límite importante:** permanece el riesgo de excepción inesperada dentro de `PlantConfirm`/`SetGridInfo` después de retirar la planta antigua (R-64/R-65), y todavía no se ha migrado de forma coordinada a los 14 callers de `PlantConfirm` (R-63). La validación funcional host/cliente sigue siendo necesaria.
### Precisión PvP añadida al generador

El preparador también añade `SpectatorList.Instance != null` al guard del bloque `RatThis` de `PlantConfirm`, porque `PvPSelector.IsSameTeam(string)` consulta `SpectatorList`. En `TryReplacePlant`, el preflight `sendOnlineSpawn && CurrLVType == PvP` exige ambos singletons antes de `plant.Dead()`. No se añade todavía un `return false` general al principio de `PlantConfirm`: nueve callers ignoran su bool (R-63), por lo que hacerlo sin migrarlos podría dejar instancias/cooldowns/carta sin cleanup. El preflight general forma parte de la extracción coordinada `PlantPlacementService`.

## 54. Integraciones aplicadas y validación Unity (13-12-2026)

Se recuperó el checkout auténtico de `ale5is/pvzecopavo`, rama `refactor/architecture-audit`, con HEAD inicial `054aad1091980b102c75b7eadd98b0dcb5581fcf`. El trabajo de esta sección se realizó sobre ese repositorio; el proyecto ajeno de `/trabajo` no se modificó.

**DTO y serialización:** los 25 DTO identificados en `NETWORK_DTO_SERIALIZATION_FINDING.md` tienen `[Serializable]`. `ProjectAuditRunner` usa fixtures no-default, listas/arrays con varios elementos y tipos anidados; Unity 2022.3.62f3 confirmó 25/25 round-trips `JsonUtility.ToJson/FromJson`, cero fallos estrictos. El transporte host/cliente y los payloads históricos con campos omitidos siguen pendientes.

**Referencias de assets:** se aplicaron 195 referencias DebugUI y seis referencias Light2D mediante `Tools/apply_unity_script_remaps.py`. `Tools/debugui-script-remap-inventory.json` fija el asset y component fileID de cada uno de los 195 destinos, evitando confundir componentes uGUI ordinarios que comparten GUID de reemplazo. El remapper es idempotente. Unity inspeccionó 250 prefabs y dos escenas: cero Missing Scripts. Quedan dos referencias serializadas rotas a `FTRuntime.SwfClip._clip` en `Zombie_digger.prefab` y `level0.unity`.

**Renderer 2D:** se creó `Assets/Settings/PvZ_Renderer2DData.asset` con blend style 0 `Multiply`, compartido por los seis perfiles URP en renderer index 1. `UniversalRenderer` se conserva como default index 0; la cámara de `level0` selecciona index 1. `ConfigurePvZRenderer2D.Apply` puede repetir la configuración y `ProjectAuditRunner.AuditRenderer2DConfiguration` verifica los seis assets, el estilo y la cámara. Resultado: cero fallos de configuración.

**FTRuntime:** `SwfClip.Internal_UpdateMesh` enlaza `Frame.Materials` junto al `CachedMesh` y limpia ambos al no existir frame activo. `SwfClipAsset.OnDestroy` libera los meshes generados por cada Frame con `Destroy` en Play Mode y `DestroyImmediate` en Editor. El runner crea un `SwfClipAsset` temporal, genera un mesh y confirma que `DestroyImmediate(asset)` destruye el mesh: PASS. Los dos `_clip` perdidos siguen sin poder reconstruirse sin los clips SWF fuente.

**Red y ciclo de vida:** `OnlineNetworkServer.OnDestroy` ahora sobrescribe y llama `base.OnDestroy()` para permitir la liberación de `NetworkBehaviour`; el servidor local devuelve `Task<bool>` y `MultiplayerUI.CreateGame` espera el resultado antes de mostrar éxito; Relay invalida intentos anteriores por generación y bloquea inicios duplicados; `UnityServicesInitializer` comparte un único `Task<bool>` por inicialización concurrente. Los cuatro reemplazos preparados también están integrados: recepción de `SPcode=3`, resultado explícito de `FrozenEvolution`, loopback del host y resolución de Grid dentro del mapa.

**Validación ejecutada:** la suite Python completa y los generadores idempotentes pasan; Unity 2022.3.62f3 compila los assemblies y ejecuta los gates Editor de DTO, mesh cleanup y Renderer2D. La auditoría Editor más reciente reporta cero errores de compilación, cero Missing Scripts, dos referencias SWF rotas y un callback persistente legacy `UIManager.ConfirmPassword` sin método, situado bajo un padre inactivo. Permanece un warning C# de variable local sin uso en `ZombieManager.cs`.

**Pendiente funcional y de plataforma:** Play Mode de host LAN/Relay y cliente remoto; validación de los reemplazos FrozenEvolution/placement en PvP y mapas múltiples; reconstrucción de los clips SWF ausentes; comprobación visual de luces 2D y shaders; build Android con OpenGLES2 y prueba en dispositivo GLES2. Un build GLES2 no se considera aprobado hasta que el ShaderCompiler confirme los fallbacks usados y el dispositivo valide los resultados.

## 55. Snapshot actualizado de auditoría y validación reproducible (13-12-2026)

Esta sección supersede los conteos y estados anteriores cuando difieren de las ejecuciones locales `audit-current.log`, `gles2-probe-current.log` y `Tools/audit_static.py` de esta fecha. No cambia el commit base: todo continúa como cambios locales en `refactor/architecture-audit`, sin commit ni push.

### 55.1 Resultado estático actualizado

- 475 scripts C#; 416 AnimationClips; 155 AnimatorControllers; 250 prefabs; 2 escenas; 155 materiales; 55 shaders; 6.598 `.meta`.
- 3.242 registros de callsites; 4.060 GameObjects en prefabs; 1.633 GameObjects en escenas; 32 raíces de escena; 14.367 componentes indexados.
- 17.331 referencias GUID serializadas; 1.983 GUID no built-in no resueltos dentro de `Assets`, correspondientes a 113 GUID únicos. No interpretar cada referencia como missing: el índice incluye paquetes/recursos externos. Unity Editor confirma dos referencias serializadas ausentes, ambas `_clip` de FTRuntime.
- 0 GUID duplicados; 0 Missing Scripts; 427 AnimationEvents sin nombre de método candidato faltante; 186 UnityEvents persistentes sin método público candidato faltante.
- 6 estados Animator con `m_Motion: {fileID: 0}`: `BackYardLeaf`, `Cage_Controller`, `FrontYardLeaf`, `ScaredyShroom_Controller`, `SlotMachine_Controller` y `Squash_Controller`. No asignar motions por nombre sin revisar transiciones y comportamiento.
- 38 operaciones candidatas de coste en Update/FixedUpdate/LateUpdate; son puntos de inspección, no regresiones de rendimiento demostradas.
- 57 clases de contratos save/network y cero clases sin `[Serializable]` adyacente en el inventario.

### 55.2 Resultado actual de Unity Editor

`ProjectAuditRunner.RunBatch` en Unity 2022.3.62f3 terminó con exit code 0. Los gates reportan:
- 28 DTO serializables con round-trip `JsonUtility`, cero fallos.
- cero fallos de cleanup de mesh FTRuntime; `DestroyImmediate(asset)` libera el mesh generado.
- cero fallos de configuración Renderer2D; seis URP profiles comparten `PvZ_Renderer2DData` en index 1, UniversalRenderer permanece default index 0 y `level0` selecciona index 1.
- cero fallos de recursos TMP.
- 250/250 prefabs y 2/2 escenas inspeccionados; cero Missing Scripts.
- dos referencias serializadas ausentes: `FTRuntime.SwfClip._clip` en `Zombie_digger.prefab` y `level0.unity`.
- 186 UnityEvents persistentes; cero sin método público coincidente. El hallazgo antiguo `UIManager.ConfirmPassword` no aparece como listener persistente en el YAML actual y queda supersedido por esta inspección.

### 55.3 Resultado actual de GLES2

El probe Android GLES2 compila siete shaders (cinco de gameplay, TMP SDF Mobile y TMP Sprite) con `errors=0`, `warnings=17`, APK ZIP de 152.367.160 bytes y SHA-256 `396300F057FBBBF1913077BAF062C334852C81638EC4742363E2DB5033282845`. Se incluyen variantes TMP Outline/Underlay/Underlay Inner, `RectMask2D` y `Mask`. El harness fue corregido para la escena untitled de batchmode, el include relativo `TMPro_Properties.cginc` y la salida fuera de `Library`. El APK y assets temporales se eliminan al finalizar. Falta prueba visual en hardware GLES2 y build Android completo del juego.

### 55.4 Red, reconexión y Windows

- Tokens: 32 bytes RNG, hash SHA-256 en servidor, comparación de tiempo constante, uso único, expiración de 300 s desde la desconexión en partida, rotación privada. La rotación ahora reemplaza el token solo después de crear RNG/hash correctamente. `CloseServer`/quit/destrucción invalidan estado.
- Relay usa DTLS. LAN directa sigue sin cifrado autenticado; Password y ReconnectToken viajan por el transporte directo y requieren diseño de seguridad antes de uso en redes no confiables.
- `AuthProtocolVersion=0` se acepta para conexión normal legacy, mientras reconexión exige versión 1. Compatibilidad parcial intencional a decidir/documentar.
- `LoadLVBag` todavía se valida dentro de `StartLv`, después de que `StartGame` ha cambiado estado y UI. Falta `TryValidateLoadLVBag` puro previo a cualquier transición.
- Windows usa `persistentDataPath`; migración copy-first, verificación byte a byte y rename atómico por archivo; el origen no se borra. Faltan guardas contra reparse points, deduplicación de manifest de conflictos, restauración de `.legacy-conflict`, estado de migración incompleta, lock entre procesos y prueba bajo `Program Files`.

### 55.5 Ownership de escenas y plan de migración

Los índices de ownership registran 29 raíces, 134 grupos directos de Canvas, 21 pares de raíces con dependencias cruzadas, 12 cruces entre subárboles Canvas y otras raíces, 9.157 objetos de escena/assets en el grafo y 12.960 referencias exactas. Estos datos son la base para la migración, no una autorización para reparentar automáticamente.

No se movieron escenas, GameObjects, prefabs ni scripts. El plan seguro es migrar por unidades de ownership con dependencias explícitas: (1) aislar servicios persistentes y eliminar referencias directas a UI de escena; (2) dividir UI por subárbol Canvas y mantener contratos serializados; (3) separar sesión de nivel/oleadas y estado de gameplay; (4) extraer colocación de plantas/zombis y autoridad de red; (5) extraer repositorios de guardado sin cambiar JSON, rutas ni XOR; (6) mover contenido de escenas solo después de mapear UnityEvents, AnimationEvents, fileIDs, GUIDs, Animator y consumers dinámicos. Cada lote necesita fixture de caracterización, prueba de carga de prefab/scene y Play Mode antes de borrar el origen.

### 55.6 Tests y limitaciones

La suite Python finalizó con 95/95 tests PASS. `Tools/audit_static.py` finalizó con exit 0. `git diff --check` finalizó con exit 0; muestra warnings de conversión LF→CRLF para varios archivos y no errores whitespace. Los tests de red/migración son en su mayoría guards de fuente: no sustituyen host/cliente real, replay, RNG fault injection, filesystem protegido, ACL, interrupción/reanudación ni dos procesos simultáneos.

**Cierre honesto:** la auditoría estática y los gates Editor/GLES2 del probe están ejecutados y documentados. La auditoría funcional integral y la migración arquitectónica de escenas no están cerradas hasta completar los casos runtime/filesystem listados en `NETWORK_RECONNECT_AND_SAVE_PATH_AUDIT.md`, recuperar los dos clips SWF, resolver la validación previa de `LoadLVBag` y ejecutar la migración de ownership por lotes.

### 55.7 El mapa de scripts anterior no es una guía válida para mover el árbol actual

Se contrastaron `Assets/README.md` y `Assets/SCRIPT_MAP.csv` con el árbol real de `Assets/Scripts`:

- `SCRIPT_MAP.csv` contiene 454 entradas y describe el árbol generado desde `Scripts.zip`; sus categorías (`02_Gameplay/Plants`, `03_Gameplay/Zombies`, `04_Gameplay/CombatEffects`, `07_StartScene`, etc.) no coinciden con las carpetas actuales (`01_Gameplay`, `02_StartScene`, `03_Multiplayer`, `04_Save`, `05_UI`, `06_Types`, `07_Framework`, `08_Framework`, `09_Framework`).
- Solo 79 rutas `new_path` siguen existiendo literalmente bajo `Assets`; 375 no coinciden con el árbol actual. Esto no significa que falten esos scripts: la mayoría se encuentran en carpetas actuales distintas.
- Hay dos entradas que apuntan al mismo destino `Scripts/01_Gameplay/World/SwampStone.cs`, desde `Scripts/SwampStone.cs` y `Scripts/StartScene/SwampStone.cs`. No se puede resolver por basename sin identificar cuál clase/asset es la autoridad.
- El árbol actual contiene 470 scripts runtime bajo `Assets/Scripts`; 19 basenames no aparecen en el mapa anterior (entre ellos InputCompat/SceneInputCompat, GuestPlayer, controles locales y el bloque OnlineNetcode). Los cinco scripts de `Assets/Editor` se inventarían aparte.

Por tanto, `Assets/README.md` y `Assets/SCRIPT_MAP.csv` son antecedentes de una reorganización previa, no el mapa de migración vigente. Antes de mover o factorizar scripts debe generarse un mapa nuevo desde las rutas actuales, con clase/namespace, GUID `.meta`, referencias serializadas, herencia, callsites y destino semántico; resolver la colisión `SwampStone` y todos los 19 no mapeados. No aplicar el `SCRIPT_MAP.csv` antiguo en modo copia/movimiento.

### 55.8 Dependencia WGPU

La búsqueda de `wgpu`/`webgpu` en `Assets`, `Packages`, `ProjectSettings` y `Tools` no encontró código ni paquete de WGPU en este checkout Unity. No hay base para crear una variante Android-only ni para cambiar dependencias desktop dentro de este repositorio. Si el requerimiento apunta a un subproyecto externo, debe auditarse en ese repositorio por separado; no inferir ni incorporar una dependencia aquí.

## 56. Primera migración aplicada a una escena aditiva (13-12-2026)

Esta sección actualiza el estado de las secciones 55.5 y 55.7, que describían el estado previo a la primera migración. No declara terminada la reconstrucción integral ni la validación funcional.

### 56.1 FrontendCatalog

- Se creó `Assets/Scenes/FrontendCatalog.unity` y se trasladaron desde `level0.unity` las raíces autocontenidas `AcvmentScence`, `AlmanacScence`, `AwardScene`, `StoreScence`, `MoregameScene`, `Mailbox_table`, `StartScenes` y `CustomScence`.
- El migrador `Assets/Editor/FrontendCatalogSceneMigration.cs` requiere el grafo de dependencias entre raíces y el índice exacto de UnityEvents; rechaza informes ausentes/desactualizados, referencias serializadas externas entre raíces y UnityEvents persistentes externos dirigidos a las raíces trasladadas.
- La evidencia previa al movimiento no encontró aristas serializadas entre las ocho raíces y otras raíces ni listeners persistentes externos dirigidos a ellas. Se preservó el orden de componentes y la jerarquía.
- El informe `AuditReports/UnityEditor/FrontendCatalog-migration-map.csv` contiene 1.314 GameObjects/componentes persistentes con sus GlobalObjectId anterior/nuevo, GUID de asset, local fileID, GUID de script y propietario. Se verificó que el cambio de GUID de escena fuera el único remapeo de asset necesario y que todos los local fileIDs/GUIDs de script/owners permanecieran consistentes.
- Tres `MeshFilter` transitorios sin identidad persistente no se pueden mapear a un local fileID; se excluyeron explícitamente y el migrador verifica que el número no cambie tras la recarga. No se ocultaron Missing Scripts.
- Se verificaron 1.656 referencias serializadas no nulas internas antes del movimiento y tras guardar, cerrar y reabrir `FrontendCatalog.unity`. La escena está habilitada en Build Settings. No se movieron prefabs ni scripts.
- `FrontendCatalogSceneBootstrap` carga la escena aditivamente cuando se carga `level0`. `GameManager` espera la disponibilidad de la escena antes de cargar el perfil/ajustes y bloquea el inicio si el loader informa error.
- El gate Unity inspeccionó 958 registros de GameObjects/componentes en las raíces migradas, encontró cero Missing Scripts y registró cero fallos de migración. `ProjectAuditRunner.RunBatch` terminó con exit code 0. `GameManagerMapSeriesSelectionMigration` valida ahora que `SelectMap` y las dos piedras estén en FrontendCatalog y que no quede una copia en level0. `CustomContentPanelsMigration` valida que Canvas registre exactamente un `CustomMapPanel` y un `CustomLevelPanel` y que `CustomScence` consuma ambos mediante el registry.

### 56.2 Mapa vigente y pruebas

- `Tools/generate_script_map.py` regeneró `Assets/SCRIPT_MAP.csv` desde el árbol actual: 480/480 archivos C#, cero GUID `.meta` ausentes, cero filas obsoletas y cero scripts sin fila. Incluye los nuevos scripts Editor/runtime y los índices de ownership/dependencias disponibles.
- La coincidencia de basename `SwampStone.cs` no representa una colisión de tipo C#: las rutas tienen GUID distintos y las clases son `SwampStone` y `StartScene.SwampStone`. El mapa conserva ambas entradas; no se fusionaron ni renombraron para forzar una coincidencia por nombre.
- Suite Python: 121/121 PASS, incluida la prueba específica de escena. `git diff --check`: PASS; permanecen únicamente avisos informativos de conversión LF/CRLF.
- El inventario estático actual registra 480 scripts, 416 clips, 155 controllers, 250 prefabs, tres escenas, 155 materiales, 55 shaders, 3.371 registros de callsites, 1.633 GameObjects de escena, 17.332 referencias GUID, cero GUID duplicados, seis Animator states sin motion y 38 candidatos de coste por frame.

### 56.3 Alcance que sigue abierto

- Esta migración separa un grupo de catálogo/presentación, pero no factoriza aún el `Canvas` compartido, `Managers`, `GameManager`, MultiplayerSession, cámara, iluminación, gameplay ni los subárboles Canvas ambiguos. La matriz de reconstrucción sigue siendo la fuente de contratos y gates para los próximos lotes.
- La carga aditiva se verificó en Editor batch y por inspección de archivos; no se ejecutó Play Mode ni una prueba visual de navegación/estado persistente. No declarar el comportamiento runtime aprobado.
- Permanecen seis estados Animator sin motion y dos referencias SWF ausentes; no se inventaron recursos.
- El cifrado LAN/Relay requiere handshake real, pinning/MITM y sesión Relay remota; la reconexión requiere pruebas host/cliente de replay, RNG fault, TTL, carreras y desconexión NGO. La migración Windows aún requiere Player bajo `Program Files`, ACL y procesos concurrentes reales.
- La auditoría y esta migración se publican en la rama del PR #4. El PR permanece Draft y no se fusiona como parte de esta tarea.

## 57. Corrección de gate CI TMP GLES2 obsoleto (13-12-2026)

El workflow estático del commit `c3254203` falló en el paso de verificación de borradores TMP porque `Tools/generate_tmp_gles2_drafts.py` esperaba dos fuentes bajo `Assets/Shader/` que ya habían sido retiradas como DummyShaderTextExporter. El fallo no era causado por la escena nueva ni por el mapa; las pruebas unitarias del transformador pasaban, pero la verificación de sus inputs era inválida.

- Se contrastaron las rutas activas y los materiales consumidores. Las fuentes vigentes son `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader` y `TMP_Sprite.shader`; ambas ya declaran target 2.0 y usan `tex2D`.
- El workflow dejó de invocar el generador obsoleto y ahora ejecuta `Tools/test_tmp_shader_material_references.py`, que valida target, muestreo GLES2, variantes SDF (outline/underlay), clipping/alpha clip y GUID de materiales.
- Se retiraron los dos drafts TMP y el generador/test que dependían de fuentes inexistentes. El historial de la transformación anterior queda documentado en `GLES2_RENDERING_COMPATIBILITY_AUDIT.md`; no se modificaron los shaders activos.
- La corrección debe considerarse validada por CI solo cuando el nuevo run de GitHub Actions termine `success`. No sustituye el probe Unity ya ejecutado ni la validación visual en dispositivo.
- El siguiente run encontró otro gate de migración de una sola vez: `add_network_dto_serializable.py` rechazaba los 25 DTO porque ya tenían `[System.Serializable]`. El patcher ahora es idempotente: valida los 25, informa cero cambios requeridos y no reescribe fuentes ya migradas. `Tools/add_network_dto_serializable.py` (dry-run), su test unitario y la suite completa (121/121) pasan localmente. La CI debe volver a confirmar este arreglo.

## 58. Desacoplamiento de LVManager respecto de SeedBank (14-12-2026)

Se completó el siguiente consumidor de `SeedBank` sin cambiar la lógica de niveles ni los contratos serializados:

- Nuevo contrato `ILevelSeedBankContext` en `Assets/Scripts/00_Core/`: expone únicamente el número/lista de cartas, habilitación de clicks, creación/limpieza de slots, movimiento del banco, cancelación de colocación, incorporación de cartas y cooldowns requeridos por `LVManager`.
- `SeedBank` implementa el contrato mediante adaptadores explícitos hacia sus APIs existentes. No se renombraron ni eliminaron los métodos públicos legacy.
- `LVManager` mantiene el contexto en un campo `[NonSerialized]` y ya no usa `SeedBank.Instance` en la orquestación. El único acceso restante está en `Awake`, como punto de composición para el orden en que `LVManager` se inicialice después de `SeedBank`.
- `SeedBank.Awake` cubre el orden inverso; `SeedBank.OnDestroy` desregistra solo la instancia que corresponde, sin borrar una vinculación posterior.
- `LVManagerSeedBankContextMigration` prueba en Unity Editor ambos órdenes de `Awake` y la desvinculación. El runner principal incluye esta prueba.
- No se modificaron campos serializados, jerarquías, GUID existentes, DTO, autoridad de red, transporte ni comportamiento de oleadas.

### 58.1 Validación

- Unity 2022.3.62f3: `Tundra build success`; la única advertencia de compilador observada es la ya existente `ZombieManager.cs(1629,7)`, variable local `num` asignada y no usada.
- `ProjectAuditRunner.RunBatch`: exit code 0; `PlantCardPlacementContextMigration` y `LVManagerSeedBankContextMigration` informaron `PASS`.
- Suite Python: 340/340 PASS; `compileall Tools`: PASS; `git diff --check`: PASS.
- Auditoría estática: 554 scripts, 6.681 `.meta`, cero GUID duplicados, cero scripts sin GUID y cero filas faltantes/obsoletas del catálogo. `Assets/SCRIPT_MAP.csv` contiene 554 filas; la única colisión de basename conocida sigue siendo `SwampStone.cs`.
- El inventario vigente incluye 416 clips, 155 controllers, 250 prefabs y tres escenas. Los informes 00–30, el mapa y las aristas de managers se regeneraron desde el árbol actual.

### 58.2 Siguiente consumidor

`LVManager` queda desacoplado salvo su binding de composición en `Awake`. Los siguientes consumidores directos con más referencias son `PlayerManager` (18), `SetPanel` (12) y `OnlineNetworkServer` (12). El siguiente lote debe separar `PlayerManager` según su responsabilidad de presentación de recursos, manteniendo la distinción entre jugador local/equipo y los caminos de host/cliente. PR #4 permanece Draft y sin merge.

## 59. Desacoplamiento de PlayerManager de la fachada SeedBank (14-12-2026)

`PlayerManager` dejó de llamar a `SeedBank.Instance.UpdateSunNum/UpdateMoonNum` en sus rutas de recursos. Se reutilizó el contrato de presentación existente `ISeedBankResourcePresentation`; no se creó un segundo contrato con las mismas operaciones:

- `PlayerManager` conserva una referencia `[NonSerialized]` al contrato y escribe los contadores mediante `SetSunAmount`/`SetMoonAmount`.
- `SeedBank` expone `ResourceCounterPresentation` como punto de composición sobre el adaptador ya serializado en escena. Ambos componentes se enlazan desde `Awake`, de modo que se cubren los dos órdenes de inicialización.
- `SeedBank.OnDestroy` desvincula la referencia por identidad; una instancia antigua no borra una referencia distinta ya inyectada.
- Se preservaron las condiciones de visualización para el jugador local, equipo rojo/azul y PvP; la actualización de los pools de recursos y los mensajes `SunNumBag` de red permanecen en `PlayerManager` sin cambios.
- El único uso restante de `SeedBank.Instance` en `PlayerManager` es el binding de composición de `Awake`. No se alteraron campos serializados, DTO, códigos de mensaje, autoridad, transporte ni referencias de escena.
- `PlayerManagerSeedBankPresentationMigration` valida los dos órdenes de `Awake` y el unbind al destruir `SeedBank`; está integrado en `ProjectAuditRunner.RunBatch`.

### 59.1 Validación

- Unity 2022.3.62f3: `Tundra build success`; se mantiene únicamente la advertencia previa `ZombieManager.cs(1629,7)` por variable asignada y no usada.
- `ProjectAuditRunner.RunBatch`: exit code 0; las pruebas Editor de `PlantCard`, `LVManager` y `PlayerManager` informaron `PASS`.
- Suite Python: 344/344 PASS; `compileall Tools`: PASS; `git diff --check`: PASS.
- Auditoría estática: 555 scripts, 6.682 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas del catálogo. `Assets/SCRIPT_MAP.csv` tiene 555 filas y conserva la única colisión conocida `SwampStone.cs`.
- Los informes de callsites, dependencias, catálogo, mapa y bindings de managers se regeneraron desde el árbol actualizado.

### 59.2 Siguiente consumidor

Los 18 accesos previos de `PlayerManager` quedan reducidos al binding de composición (dos menciones al singleton dentro de `Awake`); las escrituras de HUD usan ahora el contrato de presentación. El siguiente frente acotado es `SetPanel` (12 accesos), que debe mantener los ajustes de selector y cooldown sin cambiar el formato de `SettingSave`. `OnlineNetworkServer` (12) queda después por su mayor sensibilidad de autoridad y protocolo.

## 60. Desacoplamiento de SetPanel del singleton SeedBank (14-12-2026)

`SetPanel` ya no accede a `SeedBank.Instance` para cargar/guardar el selector de cartas ni para controlar el cooldown reducido:

- Nuevo contrato mínimo `ISeedBankSettingsContext`, limitado a `CardSelector` e `IsCooldownDown`.
- `SeedBank` implementa ambos miembros explícitamente, conservando sus campos públicos legacy y su propiedad `IsCdDown`; no se renombraron campos ni se cambió su serialización.
- `SetPanel` mantiene una referencia `[NonSerialized]` al contrato. `UIManager` hace el binding desde su referencia serializada existente a `SetPanel`, y `SeedBank` completa el orden inverso cuando `UIManager` ya está disponible. `SeedBank.OnDestroy` desregistra por identidad.
- Se preservan `SettingSave.isCardSelector`, el orden de `MoreOptionRead`, los valores de cooldown y la UI de los botones. `GameManager.LoadSetting/SaveSetting` y el JSON de ajustes no se modificaron.
- `SetPanelSeedBankSettingsContextMigration` prueba la inicialización UI-first y SeedBank-first, además de la desvinculación. Está incluida en `ProjectAuditRunner.RunBatch`.

### 60.1 Validación

- Unity 2022.3.62f3: `Tundra build success`; permanece la advertencia previa `ZombieManager.cs(1629,7)` por variable asignada y no usada.
- `ProjectAuditRunner.RunBatch`: exit code 0; las cuatro migraciones Editor de `PlantCard`, `LVManager`, `PlayerManager` y `SetPanel` informaron `PASS`.
- Suite Python: 348/348 PASS; `compileall Tools`: PASS; `git diff --check`: PASS.
- Auditoría estática: 557 scripts, 6.684 `.meta`, cero GUID duplicados. `Assets/SCRIPT_MAP.csv` contiene 557 filas, cero GUID faltantes, cero filas faltantes/obsoletas y conserva la única colisión de basename conocida `SwampStone.cs`.
- Se regeneraron los informes de callsites, dependencias, catálogo, mapa y bindings de managers.

### 60.2 Siguiente consumidor

Los 12 accesos directos de `SetPanel` quedan eliminados. Los siguientes consumidores con mayor número de referencias son `OnlineNetworkServer` (12), `ChatInput` (9), `GameManager` (8) y `CreatePanel` (8). `OnlineNetworkServer` debe abordarse con un contrato que no mueva autoridad ni cambie los paquetes de red; `GameManager.SaveSetting` conserva por ahora su lectura legacy de `CardSelector`, fuera del alcance de este lote.

## 61. Desacoplamiento de OnlineNetworkServer de SeedBank (14-12-2026)

`OnlineNetworkServer` dejó de usar `SeedBank.Instance` para colocar plantas/zombis, sincronizar cartas Drop y generar el estado de cooldown de `CommandBag`:

- Nuevo contrato `ISeedBankNetworkContext`, que expone únicamente las operaciones de colocación autoritativa, coste de planta, colocación en columna, sincronización de DropCard y estado `IsNoCooldown` que consume el servidor.
- `SeedBank` adapta el contrato a sus métodos existentes (`CheckPlant`, `PlantConfirm`, `LikeColumnPlace`, `CheckZombie`, `ZombieConfirm`, `SynDropCard`) y a `IPlantPlacementContext`/`IZombiePlacementContext`. Las fachadas públicas permanecen disponibles para los demás consumidores.
- El binding se realiza desde `OnlineNetworkServer.Awake` si `SeedBank` ya existe y desde `SeedBank.Awake` en el orden inverso; la destrucción de SeedBank desregistra solo la instancia correspondiente.
- La resolución del coste de imitater ahora usa `ResolvePlantCost`, que delega al mismo `GetPlantNc(...).NeedNum`; si no existe coste, el servidor sigue destruyendo la instancia provisional y abortando la colocación.
- El servidor conserva la autoridad, validaciones de mapa/equipo/carta, `PlantPlacementService`/`ZombiePlacementService`, destrucción de instancias fallidas, actualización de cooldown y orden de envío. No se cambiaron IDs de mensajes, DTO, campos serializados ni transporte.
- `OnlineNetworkServerSeedBankContextMigration` verifica ambos órdenes de `Awake` y el unbind; está integrado en `ProjectAuditRunner.RunBatch`.

### 61.1 Validación

- Unity 2022.3.62f3: `Tundra build success`; la única advertencia de compilación sigue siendo la previa `ZombieManager.cs(1629,7)` por variable asignada y no usada.
- `ProjectAuditRunner.RunBatch`: exit code 0; las cinco pruebas Editor de contexto (`PlantCard`, `LVManager`, `PlayerManager`, `SetPanel` y `OnlineNetworkServer`) informaron `PASS`.
- Suite Python: 353/353 PASS; `compileall Tools`: PASS; `git diff --check`: PASS.
- Auditoría estática: 559 scripts, 6.686 `.meta`, cero GUID duplicados. `Assets/SCRIPT_MAP.csv` contiene 559 filas, cero GUID faltantes, cero filas faltantes/obsoletas y conserva la única colisión de basename conocida `SwampStone.cs`.
- Se regeneraron el catálogo, el mapa y los informes de callsites/dependencias/bindings de managers.

### 61.2 Siguiente consumidor

Los 12 accesos de `OnlineNetworkServer` quedan reducidos al binding de composición en `Awake`. El siguiente consumidor de red es `OnlineNetworkClient` (8 referencias), que debe reutilizar el contrato de sincronización de DropCard sin mover recepción ni cambiar los códigos de paquete. Después siguen `ChatInput` (9), `GameManager` (8) y `CreatePanel` (8); el recuento es por callsites y no por tamaño del frente.

## 62. Desacoplamiento de OnlineNetworkClient de SeedBank (14-12-2026)

`OnlineNetworkClient` dejó de acceder a `SeedBank.Instance` al aplicar mensajes recibidos:

- Se amplió `ISeedBankNetworkContext` para cubrir ambos sentidos del protocolo: el servidor conserva sus operaciones de colocación autoritativa y el cliente recibe `AddCards`, `PlantConfirm`, `PlantFailClearCD`, `ClientSpawnCard`, `SynDropCard` y el setter de `IsNoCooldown`.
- `SeedBank` implementa estos miembros mediante adaptadores explícitos a las mismas APIs públicas; `isNoCD` continúa siendo el estado subyacente.
- `OnlineNetworkClient.Awake` enlaza si `SeedBank` ya existe; `SeedBank.Awake` enlaza en el orden inverso. `SeedBank.OnDestroy` desregistra el contexto coincidente.
- Se conservaron el parseo y despacho de mensajes, los tipos de mensaje (incluidos AddCard, PlantSpawn, UpdateCardCD, CardSpawn y CommandBag), la validación de spawn, la destrucción de plantas cuya confirmación falla y el flujo de cooldown. No se modificaron DTO, códigos, transporte, autoridad ni campos serializados.
- El parcheador histórico `prepare_frozen_evolution_spawn_fix.py` ahora reconoce también el receptor `seedBankNetworkContext`, de modo que sigue siendo idempotente sobre el cliente migrado.
- `OnlineNetworkClientSeedBankContextMigration` prueba ambos órdenes de `Awake` y el unbind, restaurando además el valor previo de `Application.runInBackground`; está integrado en `ProjectAuditRunner.RunBatch`.

### 62.1 Validación

- Unity 2022.3.62f3: `Tundra build success`; persiste únicamente la advertencia previa `ZombieManager.cs(1629,7)` por variable asignada y no usada.
- `ProjectAuditRunner.RunBatch`: exit code 0; las seis pruebas Editor de contexto (`PlantCard`, `LVManager`, `PlayerManager`, `SetPanel`, `OnlineNetworkServer` y `OnlineNetworkClient`) informaron `PASS`.
- Suite Python: 357/357 PASS; `compileall Tools`: PASS; `git diff --check`: PASS.
- Auditoría estática: 560 scripts, 6.687 `.meta`, cero GUID duplicados. `Assets/SCRIPT_MAP.csv` contiene 560 filas, cero GUID faltantes, cero filas faltantes/obsoletas y conserva la única colisión de basename conocida `SwampStone.cs`.
- Catálogo, mapa e informes de callsites/dependencias/bindings regenerados desde el árbol actual.

### 62.2 Siguiente consumidor

Los ocho accesos previos de `OnlineNetworkClient` quedan reducidos al binding de composición en `Awake`. El siguiente frente es `ChatInput` (9 referencias), que mezcla confirmación de colocación, selección de cartas y controles de chat; habrá que separar únicamente sus operaciones de SeedBank sin alterar comandos ni mensajes. Después siguen `GameManager` (8) y `CreatePanel` (8).

## 63. Desacoplamiento de ChatInput de SeedBank (14-12-2026)

`ChatInput` ya no usa `SeedBank.Instance` para ejecutar comandos de juego:

- Nuevo contrato `ISeedBankCommandContext`, limitado al estado no-cooldown, limpieza de cooldowns, validación/confirmación de plantas y cambio de carta.
- `SeedBank` implementa el contrato con adaptadores explícitos a sus métodos existentes y enlaza `ChatInput` desde `Awake`; `ChatInput.Awake` realiza el binding inverso si `SeedBank` ya existe. `SeedBank.OnDestroy` elimina solo la vinculación coincidente.
- `ResetAllCmd`, `/cd clear`, `/cd infinite`, `/fill` y `/card` conservan sus acciones y orden. Si falta el contexto en un comando que lo necesita, se responde con `CommandError` en lugar de dereferenciar un singleton ausente.
- Se conservan los mensajes de chat, permisos, condiciones de modo/partida, `SendCommandBag`, las llamadas de colocación y el orden de argumentos de `ChangeCard`. No se cambiaron códigos de chat, DTO, transporte ni campos serializados.
- `ChatInputSeedBankCommandContextMigration` verifica ambos órdenes de `Awake` y la desvinculación; está integrada en `ProjectAuditRunner.RunBatch`.

### 63.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (6.25 s); permanece la advertencia previa `ZombieManager.cs(1629,7)` por variable asignada y no usada.
- `ProjectAuditRunner.RunBatch`: exit code 0; las siete pruebas Editor de contexto (`PlantCard`, `LVManager`, `PlayerManager`, `SetPanel`, `OnlineNetworkServer`, `OnlineNetworkClient` y `ChatInput`) informaron `PASS`.
- Suite Python: 362/362 PASS; `compileall Tools`: PASS; `git diff --check`: PASS.
- Auditoría estática: 562 scripts, 6.689 `.meta`, cero GUID duplicados. `Assets/SCRIPT_MAP.csv` contiene 562 filas, cero GUID faltantes, cero filas faltantes/obsoletas y conserva la única colisión de basename conocida `SwampStone.cs`.
- Catálogo, mapa e informes de callsites/dependencias/bindings regenerados desde el árbol actual.

### 63.2 Siguiente consumidor

Las nueve referencias de `ChatInput` quedan reducidas al binding de composición en `Awake`. Los siguientes consumidores con mayor número de accesos son `GameManager` (8) y `CreatePanel` (8). `GameManager` debe tratarse con especial cuidado para conservar el formato de `SettingSave` y la persistencia de recursos; no se modificó en este lote.

## 64. Desacoplamiento de persistencia de GameManager respecto de SeedBank (15-12-2026)

`GameManager` ya no consulta directamente `SeedBank.Instance` al cargar o guardar el estado persistido del banco:

- Nuevo contrato mínimo `ISeedBankPersistenceContext`, limitado a `LastSelectCard`, `IsCooldownDown` y `CardSelector`. La interfaz no introduce estado serializado ni depende de `SettingSave`.
- `SeedBank` implementa el contrato mediante adaptadores explícitos a sus campos y propiedades existentes. Su `Awake` enlaza el contexto con `GameManager` cuando este ya existe; `OnDestroy` lo desvincula por identidad.
- `GameManager.Awake` delega la composición al método `BindExistingSeedBankPersistenceContext`; si `SeedBank` aparece después, el `Awake` de `SeedBank` completa el enlace. La migración Editor comprueba ambos órdenes y la limpieza al destruir el banco sin ejecutar `DontDestroyOnLoad` fuera de Play Mode.
- La carga de perfil restaura `LastSelectedCard` mediante el contrato. El guardado conserva `MoreOptions[1]` para el cooldown y copia la lista de selección, y `SaveSetting` conserva `SettingSave.isCardSelector` mediante el mismo contexto.
- No se modificaron los campos serializados existentes, el JSON, el orden de opciones, las rutas de guardado, los DTO, la autoridad de red ni el transporte. La lectura del singleton queda confinada al punto de composición de `GameManager.Awake`.
- `GameManagerSeedBankPersistenceContextMigration` se integró en `ProjectAuditRunner.RunBatch`; `GameSettingsStoreMigration` se actualizó para verificar el nuevo límite sin cambiar el round-trip de ajustes.

### 64.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (4.52 s); `ProjectAuditRunner.RunBatch` finalizó con código de salida 0.
- Las 17 migraciones Editor registradas en el runner informaron `PASS`, incluida `GameManagerSeedBankPersistenceContextMigration` (dos órdenes de binding y unbind por destrucción).
- Suite Python: 367/367 PASS; `compileall Tools`: PASS; `git diff --check`: PASS. Se mantienen únicamente avisos informativos LF/CRLF.
- Auditoría estática regenerada: 564 scripts, 6.691 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; la única colisión de basename conocida sigue siendo `SwampStone.cs`.
- Se regeneraron los informes de auditoría, callsites, dependencias, bindings de managers y el mapa de scripts desde el árbol actual.

### 64.2 Siguiente consumidor

`GameManager` conserva únicamente el acceso de composición a `SeedBank.Instance` dentro de `BindExistingSeedBankPersistenceContext`, llamado desde `Awake`. El siguiente consumidor acotado es `CreatePanel` (9 referencias directas al iniciar este lote); se reutiliza el contrato `ISeedBankCommandContext` para sus controles y colocación de plantas. PR #4 permanece abierto, en Draft y sin fusionar.

## 65. Desacoplamiento de CreatePanel del singleton SeedBank (15-12-2026)

`CreatePanel` dejó de acceder directamente a `SeedBank.Instance` para los controles de cooldown y la colocación de plantas del editor:

- Se reutilizó `ISeedBankCommandContext`, que ya cubre `IsNoCooldown`, `CheckPlant` y `PlantConfirm`; no se duplicó el contrato ni se movieron las reglas de colocación.
- `CreatePanel` mantiene una referencia runtime `[NonSerialized]`. Su `Awake` enlaza si `SeedBank` ya existe; `SeedBank.Awake` completa el orden inverso. `SeedBank.OnDestroy` desvincula por identidad y `CreatePanel.OnDestroy` limpia su singleton solo si corresponde.
- `RefreshNormalPage` consulta `IsNoCooldown`; `CDInfiniteBtnEvent` conserva el toggle, el envío de `CommandBag` cuando el servidor es autoridad y la actualización del checkbox.
- `PlacePlant` conserva los argumentos y el orden de `CheckPlant(newPlant, grid, -2, null)` seguido de `PlantConfirm(newPlant, grid, -2, 3, null)`. Si falla, continúa destruyendo la instancia provisional. No se cambió el servicio de placement, el coste ni la autoridad.
- `CreatePanelSeedBankCommandContextMigration` comprueba ambos órdenes de inicialización y el unbind por destrucción; está integrada en `ProjectAuditRunner.RunBatch`. Se amplió la descripción del contrato compartido para documentar también los controles del editor.
- No se cambiaron campos serializados, DTO, códigos de mensaje, transporte, jerarquías, prefabs ni referencias de escena.

### 65.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (2.74 s); `ProjectAuditRunner.RunBatch` terminó con código 0.
- `CreatePanelSeedBankCommandContextMigration` y `GameManagerSeedBankPersistenceContextMigration` informaron `PASS`; el runner también completó las migraciones previas de contexto.
- Suite Python: 372/372 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (solo avisos informativos LF/CRLF).
- Auditoría estática regenerada: 565 scripts, 6.692 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; permanece la colisión conocida `SwampStone.cs`.
- Se regeneraron los informes de auditoría, callsites, dependencias, bindings de managers y el mapa de scripts.

### 65.2 Siguiente paso

`CreatePanel` ya no tiene referencias directas a `SeedBank.Instance` fuera del punto de composición de `Awake`. Continuar con una auditoría global de los consumidores restantes de SeedBank y con los frentes de escena Gameplay y validación funcional LAN/Relay; no declarar completada la reconstrucción integral a partir de esta migración acotada. PR #4 permanece Draft y sin merge.

## 66. Desacoplamiento de PlantManager al cargar plantas iniciales (15-12-2026)

`PlantManager.LoadLvStartPlant` dejó de consultar directamente `SeedBank.Instance`:

- Se reutilizó `ISeedBankCommandContext` para `CheckPlant` y `PlantConfirm`, sin introducir una interfaz paralela ni trasladar reglas de gameplay.
- `PlantManager` mantiene un campo `[NonSerialized]` y enlaza desde `Awake` si `SeedBank` ya existe; `SeedBank.Awake` completa el orden inverso. `SeedBank.OnDestroy` desvincula el contexto por identidad.
- Se conservaron los guards de cliente/servidor, la copia y mezcla de `StartPlants`, la resolución de grids y los argumentos de colocación (`needSun=-2`, `spCode=3`, `playerName=null`). Se mantiene la destrucción del objeto provisional tanto si falla `CheckPlant` como si falla `PlantConfirm`.
- `PlantManagerSeedBankCommandContextMigration` verifica ambos órdenes de inicialización y la limpieza al destruir SeedBank; está integrada en `ProjectAuditRunner.RunBatch`.
- No se modificaron campos serializados, configuración de prefabs, DTO, red, orden de spawn ni datos de escenas.

### 66.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (2.91 s); `ProjectAuditRunner.RunBatch` terminó con código 0.
- `PlantManagerSeedBankCommandContextMigration` y `CreatePanelSeedBankCommandContextMigration` informaron `PASS`; el runner completó las migraciones registradas.
- Suite Python: 376/376 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (avisos LF/CRLF informativos).
- Auditoría estática regenerada: 566 scripts, 6.693 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; permanece la colisión conocida `SwampStone.cs`.

### 66.2 Siguiente auditoría de consumidores

El inventario global registró 83 apariciones de `SeedBank.Instance` antes de las migraciones de `PlantManager` y `Glove`; varias son puntos de composición ya protegidos por contratos. Tras esas dos migraciones quedan 78 apariciones en el árbol, incluyendo puntos de composición de los componentes ya desacoplados. Los consumidores funcionales restantes con más referencias incluyen `UIPlantCardNC` y `GuestPlayerManager` (6 cada uno), `RottenImitater` (5), y `Vase`, `UIPlantCardAnimation` y `UIPlantCard` (4 cada uno). Deben revisarse por responsabilidad y autoridad antes de elegir el siguiente contrato; no se deben eliminar accesos de composición necesarios. PR #4 permanece Draft y sin merge.

## 67. Desacoplamiento del control Glove respecto de SeedBank (15-12-2026)

`Glove` dejó de consultar directamente `SeedBank.Instance` para cancelar la colocación y validar destinos de plantas/zombis:

- Nuevo contrato mínimo `IGloveSeedBankContext`: `CancelAllCardPlacement`, `CheckPlant` y `CheckZombie`. `SeedBank` lo implementa sin duplicar reglas de validación.
- `Glove` enlaza el contexto en `Awake` si `SeedBank` ya existe; `SeedBank.Awake` cubre el orden inverso y `SeedBank.OnDestroy` desvincula por identidad. `Glove.OnDestroy` limpia su singleton solo cuando corresponde.
- El setter `IsGlove` conserva la cancelación completa con `NoSelect=true`; la comprobación local de movimiento de plantas y las revalidaciones host de `SynClient` usan el mismo contrato. Se conserva el rechazo por permisos de modo/equipo, ID, destino inválido y reglas de placement.
- `GloveSeedBankContextMigration` valida ambos órdenes de Awake y el unbind al destruir SeedBank; está integrada en `ProjectAuditRunner.RunBatch`.
- No se cambiaron payloads de `ToolApply`, IDs, autoridad host, reglas PvP, ni la ejecución de `MoveToGrid`/`TeleportTo`.

### 67.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (4.79 s); `ProjectAuditRunner.RunBatch` terminó con código 0.
- `GloveSeedBankContextMigration` informó `PASS`; las 20 migraciones Editor registradas completaron sin errores.
- Suite Python: 381/381 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (avisos LF/CRLF informativos).
- Auditoría estática regenerada: 568 scripts, 6.695 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; permanece `SwampStone.cs` como única colisión de basename.

### 67.2 Siguiente consumidor

El siguiente bloque de mayor volumen es `UIPlantCardNC` (6 referencias). `GuestPlayerManager` (6 referencias al iniciar esta auditoría) se desacopla en el lote siguiente con un contrato local específico. `UIPlantCardNC` combina presentación y selección de cartas; revisar si se puede reutilizar `IPlantCardSeedBankContext` sin ampliar dependencias ajenas. PR #4 permanece Draft y sin merge.

## 68. Desacoplamiento de GuestPlayerManager respecto de SeedBank (15-12-2026)

`GuestPlayerManager` dejó de consultar directamente `SeedBank.Instance` para colocar plantas con los jugadores locales y recorrer las cartas activas:

- Nuevo contrato mínimo `IGuestPlayerSeedBankContext`: `SlotCards`, `CheckPlant`, `PlantConfirm` y `RemoveDropCard`. `SeedBank` implementa el contrato usando los miembros públicos ya existentes.
- `GuestPlayerManager.Awake` delega la composición en `BindExistingSeedBankContext`; `SeedBank.Awake` enlaza el orden inverso y `SeedBank.OnDestroy` desvincula por identidad. La referencia es `[NonSerialized]`.
- `PlaceGuestPlant` conserva los guards, el cálculo de `needSun` (carta de cinta frente a carta normal), el código `2` para Imitater, la secuencia CheckPlant/PlantConfirm y la destrucción de la planta provisional si la colocación falla.
- Para cartas de cinta, la eliminación sigue ocurriendo solo después de confirmar la colocación: se elimina de `beltCardSet`, se limpia la selección del jugador y se retira la carta mediante `RemoveDropCard`.
- `ShouldRun` y la recopilación de slots leen el contexto inyectado. `GuestPlayerManagerSeedBankContextMigration` verifica ambos órdenes de inicialización y el unbind; está integrada en `ProjectAuditRunner.RunBatch`.
- No se cambiaron perfiles de controles, asignación automática de mandos, slots serializados, autoridad host, payloads de red ni ciclo de vida de los jugadores invitados.

### 68.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (5.07 s); `ProjectAuditRunner.RunBatch` terminó con código 0.
- `GuestPlayerManagerSeedBankContextMigration` informó `PASS`; las 21 migraciones Editor registradas completaron.
- Suite Python: 386/386 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (avisos LF/CRLF informativos).
- Auditoría estática regenerada: 570 scripts, 6.697 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; permanece `SwampStone.cs` como única colisión de basename.

### 68.2 Siguiente consumidor

Tras las migraciones de `PlantManager`, `Glove`, `GuestPlayerManager` y `UIPlantCardNC`/`ZombieChooser`, quedaban 70 apariciones de `SeedBank.Instance`; `RottenImitater` se desacopla en la siguiente ampliación del contexto de PlantManager. PR #4 permanece Draft y sin merge.

## 69. Desacoplamiento de UIPlantCardNC respecto de SeedBank (15-12-2026)

`UIPlantCardNC` dejó de acceder directamente a `SeedBank.Instance` para mostrar el sprite de carta bloqueada y seleccionar cartas de planta/zombi:

- Nuevo contrato mínimo `ISeedBankCardChooserContext`: `NoCardSprite`, `WorldPosition`, `IsFull`, `ChooseCard` y `LastChosenCardId`. `SeedBank` adapta sus miembros existentes sin cambiar la selección ni la autoridad de red.
- `UIPlantCardNC.Awake` enlaza si `SeedBank` ya existe. `SeedBank.Awake` enlaza las cartas ya registradas en `SeedChooser` y el contexto completo de `ZombieChooser`; ambos selectores también enlazan sus cartas al inicializarse si el banco ya existe. Así se cubren los dos órdenes incluso cuando Awake de los objetos de escena ocurre en distinto orden.
- `ZombieChooser.StartMove` usa `WorldPosition` del contexto en vez de leer `SeedBank.Instance.transform.position`; su binding también cubre las cartas zombi y se limpia por identidad al destruir el banco.
- `SeedBank.OnDestroy` recorre ambos selectores y desvincula cada tarjeta solo si conserva el contexto exacto. Las referencias inyectadas son `[NonSerialized]` y no se alteraron prefabs ni campos serializados.
- `IsUnLock` conserva el sprite de reemplazo; `ClickThis` mantiene el guard de capacidad, la llamada `ChooseCard`, el sonido, el registro en `BattlePlayerList`, el envío al cliente y el uso del `LastChosenCardId` devuelto por el banco.
- `UIPlantCardNCSeedBankContextMigration` crea cartas de planta y zombi y comprueba ambos órdenes de inicialización más la limpieza al destruir SeedBank; está integrada en `ProjectAuditRunner.RunBatch`.

### 69.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (5.33 s); `ProjectAuditRunner.RunBatch` terminó con código 0.
- `UIPlantCardNCSeedBankContextMigration` informó `PASS`; las 22 migraciones Editor registradas completaron.
- Suite Python: 393/393 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (avisos LF/CRLF informativos).
- Auditoría estática regenerada: 572 scripts, 6.699 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; permanece `SwampStone.cs` como única colisión de basename.

### 69.2 Siguiente consumidor

Los siguientes candidatos son `UIPlantCardAnimation`, `UIPlantCard` y `Vase` (4 cada uno), seguidos por `PlantBase`, `Mint` y `BattlePlayerList` (3 cada uno). PR #4 permanece Draft y sin merge.

## 70. Contexto de transformaciones para PlantManager y RottenImitater (15-12-2026)

`RottenImitater` dejó de acceder directamente a `SeedBank.Instance` para validar y confirmar las transformaciones que generan una planta o un zombi:

- Se añadió `ISeedBankPlantTransformationContext`, limitado a `CheckPlant`, `PlantConfirm`, `CheckZombie` y `ZombieConfirm`. `SeedBank` implementa los cuatro miembros explícitamente mediante las APIs actuales; no se duplicaron reglas de placement.
- `PlantManager` reemplaza su dependencia anterior de `ISeedBankCommandContext` por el contrato de transformación, lo expone como referencia runtime y enlaza/desenlaza por identidad. `SeedBank.Awake`/`OnDestroy` cubren el orden inverso.
- `PlantManager.LoadLvStartPlant` mantiene el guard de host, el recorrido de `StartPlants`, shuffle IZombie, coste `-2`, `spCode=3` y destrucción de instancias rechazadas. `RottenImitater.SpecialAnimEvent2/3` conserva la autoridad del host, el coste `-2`, `spCode=0` para plantas, el player, y el comportamiento Hypno/Rat; el argumento `isRat=false` mantiene la llamada zombi original.
- La nueva `PlantManagerSeedBankContextMigration` sustituye la prueba del contrato genérico anterior y comprueba ambos órdenes de Awake, la referencia expuesta y el unbind al destruir SeedBank. Está integrada en `ProjectAuditRunner.RunBatch`.
- No se cambiaron campos serializados, prefabs, DTO, IDs de mensajes, transporte, autoridad ni estructura de escenas.

### 70.1 Validación

- Primera compilación: detectó `CS1739` por el nombre de argumento `ratZombie`, que no coincide con la firma `isRat` del contrato. Se corrigió la llamada a argumento posicional y se repitió la ejecución.
- Unity 2022.3.62f3: la ejecución verificada final registró `Tundra build success` (0.28 s, incremental); `ProjectAuditRunner.RunBatch` terminó con código 0 y las 22 migraciones Editor informaron `PASS`, incluidas `PlantManagerSeedBankContextMigration` y `UIPlantCardNCSeedBankContextMigration`.
- Suite Python: 398/398 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS.
- Inventario: 573 scripts, 6.700 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; `SwampStone.cs` sigue como única colisión de basename.
- Las referencias `SeedBank.Instance` bajaron de 70 a 65; `RottenImitater` ya no tiene ninguna. Los consumidores con más referencias restantes son `UIPlantCardAnimation`, `UIPlantCard` y `Vase` (4 cada uno).
- Los CSV/logs regenerados en `AuditReports` y `Temp` se mantienen fuera del commit como artefactos de validación. El resumen reproducible queda registrado en esta sección y `CONTINUATION_STATUS.md`.

### 70.2 Siguiente consumidor

`UIPlantCardAnimation` se completó en la sección 71. Los siguientes candidatos son `UIPlantCard` y `Vase`; comprobar si cada referencia es composición, presentación o una operación de gameplay. No ampliar el contrato de transformaciones para cubrir responsabilidades ajenas. PR #4 permanece abierto, Draft y sin merge.

## 71. Registro de ciclo de vida de UIPlantCardAnimation (15-12-2026)

`UIPlantCardAnimation` dejó de depender de `SeedBank.Instance`; el registro de instancias activas pasó a un contrato específico:

- Nuevo `ISeedBankCardAnimationRegistry` con `RegisterCardAnimation` y `UnregisterCardAnimation`. `SeedBankAuxiliaryPresentationAdapter` mantiene su lista runtime `activeCardAnimations`, registra de forma idempotente y elimina las animaciones al destruirse.
- `UIPlantCardAnimation.CreateInit` recibe el registry que crea la animación; `DestroyThis` lo utiliza para desregistrar antes de devolver el objeto al pool o destruirlo. La clase ya no consulta el singleton.
- Las animaciones locales reciben el adapter desde `PlayChooseAnimation`/`PlayClearChooseAnimation`. `SeedBank` también implementa el contrato y delega en el adapter más la lista legacy `uICardAnims`; `UIPlantCardNC.CardAnimationRegistry` permite que `OnlineSeedBank` pase el registry al crear animaciones remotas cuyo `PlantCard` local es `null`.
- `ClearAnimations` limpia tanto las animaciones activas del adapter como las entradas del registry legacy, manteniendo la compatibilidad con `SeedBank.ClearCardAnimations`, cancelaciones de slot y teardown.
- `SeedBankAuxiliaryPresentationMigration` ahora valida la ruta remota sin `PlantCard` local y el cleanup de ambas listas. `UIPlantCardAnimationRegistryMigration` valida registro duplicado, unregister en `DestroyThis`, limpieza de la lista activa y limpieza del registry legacy; está integrada en `ProjectAuditRunner.RunBatch`.
- No se cambiaron velocidades, callbacks, movimiento, parent/cámara, pool key ni la dirección de las animaciones.

### 71.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (4.58 s); `ProjectAuditRunner.RunBatch` terminó con código 0 y 23 migraciones `PASS`, incluida `UIPlantCardAnimationRegistryMigration`.
- Suite Python: 405/405 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (avisos LF/CRLF informativos).
- Auditoría estática: 575 scripts, 6.702 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; `SwampStone.cs` continúa como única colisión de basename.
- Quedan 61 apariciones de `SeedBank.Instance` en el árbol; `UIPlantCardAnimation` ya no tiene ninguna. Los consumidores funcionales más numerosos son `UIPlantCard` y `Vase` (4 cada uno), seguidos por `PlantBase`, `Mint` y `BattlePlayerList` (3 cada uno).

### 71.2 Siguiente consumidor

`UIPlantCard` y `Vase` se completaron en la sección 72. Mantener separados los contratos de presentación/animación, placement y persistencia. La nueva escena Gameplay y las pruebas funcionales LAN/Relay siguen pendientes; PR #4 permanece abierto, Draft y sin merge.

## 72. Desacoplamiento de UIPlantCard y Vase (15-12-2026)

Los dos consumidores dejaron de acceder directamente a `SeedBank.Instance`:

- `UIPlantCard` resuelve los datos de la planta imitada a través de `SeedChooser.GetCardInfo(PlantType)` y, si no encuentra la carta, `ZombieChooser.GetCardInfo(PlantType)`. Este es el mismo orden de búsqueda de `SeedBank.GetPlantNc`; se conserva el caso de `preCard` ausente y la restauración de la carta Imitater.
- Nuevo `ISeedBankVaseContext` con lookup de la carta de planta y `SpawnDropCard`. `SeedBank` implementa el contrato mediante `GetPlantNc` y el método público actual de spawn; no se duplicó creación de cartas, RNG, autoridad ni sincronización.
- `LvItemManager` es el composition root: enlaza/desenlaza el contexto con `SeedBank` en ambos órdenes de Awake, pasa el contexto a `Vase.CreateInit` y actualiza las vasijas existentes de `AllVase` cuando cambia el contexto. `OnDestroy` limpia el contexto de las vasijas.
- `Vase` recibe el contexto como argumento runtime no serializado; lo utiliza para mostrar el sprite de la planta y para generar la carta al romper la vasija. Ya no consulta `SeedBank.Instance`.
- `VaseSeedBankContextMigration` verifica ambos órdenes de inicialización, el enlace de vasijas existentes y el unbind al destruir SeedBank. Está integrada en `ProjectAuditRunner.RunBatch`.
- No se modificaron campos serializados, prefabs, escenas, DTO, mensajes de red ni la autoridad host/cliente.

### 72.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (4.63 s); `ProjectAuditRunner.RunBatch` terminó con código 0 y 24 migraciones Editor `PASS`, incluida `VaseSeedBankContextMigration`.
- Suite Python: 410/410 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS.
- Inventario: 577 scripts, 6.704 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; `SwampStone.cs` continúa como única colisión de basename.
- `SeedBank.Instance` bajó de 61 a 55 apariciones; `UIPlantCard` y `Vase` quedaron en cero. `LvItemManager` conserva dos apariciones en un único punto de composición que cubre el orden inverso de Awake.

### 72.2 Siguiente consumidor

`PlantBase` se completó en la sección 73. Los siguientes consumidores son `Mint` y `BattlePlayerList` (3 referencias cada uno); revisar sus callsites y separar placement, presentación y red. La escena Gameplay y las pruebas LAN/Relay reales siguen pendientes. PR #4 permanece abierto, Draft y sin merge.

## 73. PlantBase consume el contexto de placement compartido (15-12-2026)

`PlantBase` dejó de consultar directamente `SeedBank.Instance` para la evolución congelada y la validación de colocación:

- `ISeedBankPlantTransformationContext` ahora hereda `IPlantPlacementContext`, además de conservar `CheckPlant`, `PlantConfirm`, `CheckZombie` y `ZombieConfirm`. `SeedBank` ya implementaba ambos contratos; no se añadió un segundo proveedor ni se duplicó lógica.
- `PlantManager.SeedBankPlantTransformationContext` expone el contexto runtime ya enlazado. `PlantBase.Frozen` llama a `PlantPlacementService.TryReplacePlant` y conserva el tratamiento de `NotStarted`, `Replaced` y `OldPlantRemoved` antes de enviar el sync de FrozenLevel.
- `PlantBase.MoveToGrid` llama a `PlantPlacementService.CanPlacePlant` con el mismo `grid`, coste `-2`, `PlacePlayer` y contexto. Se conserva el bypass de cliente y la validación de mapa.
- Los generadores/verificadores `prepare_frozen_evolution_spawn_fix.py` y `prepare_frozen_replace_result_fix.py` se actualizaron para reconocer la ruta nueva por `PlantManager` y el enum de `PlantPlacementService`; siguen validando la autoridad host, SPcode 3 y el reemplazo result-aware.
- No se cambiaron los DTO de sincronización, `SynCode[1]`, autoridad, prefabs ni datos serializados.

### 73.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (5.51 s); `ProjectAuditRunner.RunBatch` terminó con código 0 y 24 migraciones Editor `PASS`, incluida la comprobación de que el contexto de transformación hereda `IPlantPlacementContext`.
- Suite Python: 415/415 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS.
- Inventario: 577 scripts, 6.704 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; `SwampStone.cs` continúa como única colisión de basename.
- `SeedBank.Instance` bajó de 55 a 52 apariciones; `PlantBase` quedó en cero. Los mayores consumidores ahora son `Mint` y `BattlePlayerList` (3 cada uno).

### 73.2 Siguiente consumidor

`Mint` y `BattlePlayerList` se completaron en la sección 74 usando contratos separados. La escena Gameplay y las pruebas LAN/Relay reales siguen pendientes. PR #4 permanece abierto, Draft y sin merge.

## 74. Contexto de cooldown para Mint y lookup de carta para BattlePlayerList (15-12-2026)

Los dos consumidores dejaron de acceder directamente a `SeedBank.Instance`, pero conservan responsabilidades separadas:

- Nuevo `ISeedBankCooldownContext.ClearCooldown(PlantType)`. `SeedBank` lo adapta explícitamente a `ClearCD`, conservando `SeedBankCooldownService`, la validación de autoridad y el envío `SendHostCD`.
- `PlantManager` enlaza el contexto de cooldown junto al de transformación en un único punto de composición. `SeedBank.Awake` y `OnDestroy` cubren el orden inverso y limpian ambos contratos por identidad. `PlantManagerSeedBankContextMigration` ahora verifica ambos campos, propiedades y órdenes de Awake.
- `Mint.OverAwake` usa el contexto de cooldown para las tres prioridades originales: `CarryPlant`, planta principal y `ProtectPlant`. Se conserva el orden y el sonido de despertar cuando `ClearCD` devuelve true.
- `BattlePlayerList` resuelve la vista de carta directamente mediante `SeedChooser.GetCardInfo(PlantType)`, fallback a `ZombieChooser.GetCardInfo(PlantType)` y luego `GetCardInfo(ZombieType)`. El orden coincide con `SeedBank.GetPlantNc`/`GetZombieNc`; no se movió lógica de red al selector.
- No se cambiaron prefabs, escenas, campos serializados, payloads de red ni la autoridad de cooldown.

### 74.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (5.09 s); `ProjectAuditRunner.RunBatch` terminó con código 0 y 24 migraciones Editor `PASS`, incluida la verificación de los dos contextos de PlantManager.
- Suite Python: 420/420 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS.
- Inventario: 578 scripts, 6.705 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; `SwampStone.cs` sigue como única colisión de basename.
- `SeedBank.Instance` bajó de 52 a 47 apariciones; `Mint` y `BattlePlayerList` quedaron en cero. `PlantManager` conserva tres usos en un único punto de composición para ambos contratos.

### 74.2 Siguiente consumidor

`StartButton` y `OnlineSeedBank` se completaron en la sección 75. Entre los consumidores restantes, los candidatos funcionales son `Imitater`, `Booty`, `Roof`, `Shovel`, `SeedCChangePage` y `Sun`; `OnlineNetworkClient`, `OnlineNetworkServer`, `GuestPlayerManager`, `PlayerManager`, `UIPlantCardNC`, `ZombieChooser`, `CreatePanel` y otros conservan referencias de composición. Auditar por responsabilidad y evitar agrupar contratos de red, UI y lifecycle. PR #4 permanece abierto, Draft y sin merge.

## 75. StartButton y OnlineSeedBank usan contextos de GameManager/PlayerManager (15-12-2026)

Se eliminaron los dos últimos accesos funcionales directos de estos consumidores:

- `ISeedBankPersistenceContext` expone `SaveSelectedCard`. `GameManager.TrySaveSelectedCard` devuelve false si no hay contexto y delega el guardado al contexto enlazado. `StartButton` usa ese método; conserva el guard de disponibilidad antes del audio y del flujo de inicio de partida.
- Nuevo `ISeedBankCardInventoryContext.AddCard`, implementado por `SeedBank` mediante su método público existente. `PlayerManager` mantiene el contexto runtime no serializado, lo enlaza en Awake en ambos órdenes y lo limpia por identidad.
- `OnlineSeedBank` devuelve las cartas seleccionadas al banco mediante `PlayerManager.SeedBankCardInventoryContext`; conserva los parámetros de cooldown, `CanUnChoose` y `canAddSlot`, así como los guards de servidor y nivel.
- `PlayerManagerSeedBankPresentationMigration` valida ambos órdenes para el contexto de inventario además del HUD. `GameManagerSeedBankPersistenceContextMigration` ejecuta un fake del contrato y verifica forwarding, retorno true con contexto y false sin contexto.
- No se alteraron los slots, el cálculo de cooldown, los mensajes de red ni campos serializados.

### 75.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (4.58 s); `ProjectAuditRunner.RunBatch` terminó con código 0 y 24 migraciones Editor `PASS`. Queda un warning no relacionado `CS0219` por variable local `num` sin usar en `ZombieManager.cs:1629`.
- Suite Python: 427/427 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS.
- Inventario: 579 scripts, 6.706 `.meta`, cero GUID duplicados, cero GUID faltantes y cero filas faltantes/obsoletas en `Assets/SCRIPT_MAP.csv`; `SwampStone.cs` sigue como única colisión de basename.
- `SeedBank.Instance` bajó de 47 a 42 apariciones. `StartButton` y `OnlineSeedBank` quedaron en cero; `PlayerManager` conserva una referencia en su único punto de composición.

### 75.2 Siguiente consumidor

`Imitater` usa `ISeedBankPlantTransformationContext`; `Booty` usa `ISeedBankCardChooserContext`; `Roof` y `SeedCChangePage` ya no tienen acceso directo a `SeedBank.Instance`. `Shovel`/`ReConnect`, `Sun` y `Glove` ahora usan sus contextos/registries específicos en las secciones 78–80. Este conjunto de seis consumidores está cerrado; los siguientes singleton callers deben auditarse por su propio contrato, sin combinar selección, cancelación, anchors y validación de destino.

## 76. GameManager desacopla la selección de series del componente SelectMap (15-12-2026)

- Nuevo `IMapSeriesSelectionContext`: expone solo `SeriesCount`, `TrySelectSeries(oneBasedSeriesId)` y `TryGetSelectedSeriesCounts(Adventure, MiniGame, Puzzle)`. No expone `UnityEngine`, `MapStoneBase`, listas mutables ni componentes de escena.
- `SelectMap` implementa el contrato y registra el contexto en `MapSeriesSelectionRegistry`; el registro es identity-safe, se limpia en `OnDestroy` y se resetea al iniciar el subsistema. Se preservan el singleton legado y el comportamiento de `SelectStone`/`SelectThis` para los consumidores de presentación.
- `GameManager` deja de referenciar `SelectMap`/`MapStoneBase` y elimina su propiedad `SelectedStone`. `FirstLoadLvSeries` selecciona por la interfaz; `LoadLvInfo` recibe los tres límites de niveles por el mismo contrato. `Booty` y `LVManager` usan `TryGetSelectedSeriesCounts`.
- `level0` no cambia: SelectMap component `4890`, GameObject `21`, Stones `5289` y `5821`, `SelectedStone` null inicial. `GameManagerMapSeriesSelectionMigration` valida IDs, referencias, interfaz y reemplazo/desregistro por identidad del registry. `LevelProgressStoreMigration` se actualizó para comprobar el nuevo contrato.

### 76.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (1.95 s), `GameManager map-series selection port: PASS`, `LevelProgressStore integration validation: PASS`, ProjectAuditRunner completado.
- Python: 475/475 PASS; `compileall Tools`, generadores de reportes y `git diff --check` PASS. Inventario: 591 scripts, 6.718 `.meta`, cero GUID duplicados/faltantes, cero filas SCRIPT_MAP faltantes/obsoletas; una colisión conocida `SwampStone.cs`.
- El grafo de escena mantiene 52 grupos raíz, 20 pares cross-root/60 edges; las dependencias de los diez scripts Managers bajan de 535 a 534 edges al quitar la referencia a `MapStoneBase`.
- Falta Play Mode: selección de serie inicial/alternativa, recarga de progreso, serie bloqueada y progreso de `LastAdventureId` al recoger recompensas.

## 77. Versionado explícito del protocolo de autenticación multijugador (15-12-2026)

- `OnlineAuthProtocol` centraliza `LegacyVersion = 0` y `CurrentVersion = 1`. El cliente actual envía la versión 1; el servidor acepta 0 y 1 para entradas nuevas y rechaza valores negativos o versiones futuras desconocidas.
- Versión 0 es solo fresh-join: si el nombre está reservado para reconexión, el servidor exige exactamente versión 1 y el token privado vigente. El antiguo `ReCntCode` ya no autentica reconexiones.
- Los tokens aleatorios de 32 bytes se almacenan como SHA-256, se entregan solo por mensajes privados por cliente (`LoadLVBag` inicial y respuesta de reconexión), se dejan vacíos en los listados públicos y rotan al reconectar. La ventana de cinco minutos comienza al desconectarse, no mientras el jugador sigue conectado.
- La política y matriz de compatibilidad están en `MULTIPLAYER_AUTH_PROTOCOL.md`; pruebas en `Tools/test_auth_protocol_compatibility.py` y `Tools/test_online_network_lifecycle.py`. No se cambió el `VersionCode` del juego ni se introdujo negociación automática.
- La compilación Unity y la suite estática pasan; falta probar en red real cliente legacy/new, fresh join, reconexión válida/expirada, token repetido y versión futura. No declarar validada la interoperabilidad de red hasta esa sesión.

## 78. Shovel y ReConnect usan el contexto de cancelación de SeedBank (15-12-2026)

- `SeedBankCardPlacementCancellationRegistry` publica el contrato existente `ISeedBankCardPlacementCancellationContext`. `SeedBank.Awake` registra y sigue enlazando consumidores que ya despertaron; `OnDestroy` desregistra por identidad, deshace los bindings y limpia `SeedBank.Instance` solo si pertenece a esa instancia.
- `Shovel` y `ReConnect` resuelven el contexto desde el registry, no desde `SeedBank.Instance`. Si despiertan antes de SeedBank, SeedBank los enlaza; si despiertan después, leen el registro. El HostPassword `ReConnect` inactivo usa el mismo registry cuando se activa más tarde.
- No se cambiaron firmas de los consumidores ni el comportamiento: ambos siguen llamando `CancelAllCardPlacement(cancelSelection: true)`. Glove conserva su contrato más amplio `IGloveSeedBankContext` y sus checks de destino; no se mezclaron en el contrato estrecho.
- La escena no se modificó: SeedBank component `5673`/GO `821`, Shovel `4912`/GO `44`, ReConnect activo `6263`/GO `1438` e instancia inactiva HostPassword `5271`/GO `429` preservados. `SeedBankCardPlacementCancellationMigration` verifica esas identidades y el reemplazo/desregistro por identidad del registry.

### 78.1 Validación

- Unity 2022.3.62f3: `Tundra build success` (3.94 s), `SeedBank placement cancellation registry: PASS`; las validaciones ChooseSave, map-series y LevelProgressStore también pasan; ProjectAuditRunner completado.
- Python: **479/479 PASS**; `compileall Tools`, `audit_static.py`, generadores de dependencias/bindings/script map y `git diff --check` PASS. Inventario: 593 scripts, 6.720 `.meta`, cero GUID duplicados/faltantes y cero filas faltantes/obsoletas en SCRIPT_MAP.
- Play Mode pendiente: alternar pala/cancelación durante placement local/online, abrir/cerrar reconexión y destruir/recrear SeedBank/Canvas durante una escena activa. El Editor valida contrato, identidad y wiring, no el comportamiento de partida.
- Siguiente: auditar los 17 callers restantes de `SeedBank.Instance` por límites propios; priorizar `PlantManager` (3 usos) y luego los consumers de UI/command que aún componen directamente con el singleton.

## 79. Sun resuelve los anchors de recursos mediante SeedBankResourceAnchorRegistry (15-12-2026)

- `SeedBankResourceAnchorRegistry` publica el contrato existente `ISeedBankResourceAnchorContext`; `SeedBank` registra/desregistra por identidad y limpia el contexto al destruirse.
- `Sun` ya no referencia `SeedBank.Instance`. `ResolveSeedBankResourceAnchorContext` consulta el registry tanto en `Awake` como justo antes de resolver el destino de Sun/Moon al recogerlos. Si el provider destruido se invalida, limpia la referencia y vuelve a consultar el registro.
- No se cambió el comportamiento espacial: Sun/Moon siguen usando `SunPos`/`MoonPos` del SeedBank; si el anchor no está disponible, conservan el destino previo en lugar de lanzar NullReference.
- `SeedBankCardPlacementCancellationMigration` valida ambos transforms con contextos fake, reemplazo de owner, unregister identity-safe y limpieza de objetos temporales. Unity 2022.3.62f3: Tundra build success (4.11 s), resource anchor registry PASS y ProjectAuditRunner completado. Python suite: **484/484 PASS** antes del siguiente registro de Glove; inventario estático 594 scripts/6.721 `.meta`.

## 80. Glove resuelve la validación de destino mediante GloveSeedBankContextRegistry (15-12-2026)

- `GloveSeedBankContextRegistry` publica el contrato especializado `IGloveSeedBankContext` (cancelación + `CheckPlant` + `CheckZombie`). `SeedBank` registra/desregistra por identidad; `Glove.Awake` resuelve el provider desde el registry y no usa `SeedBank.Instance`.
- Se mantienen los bind/unbind de `SeedBank` hacia `Glove.Instance` para el orden inverso de Awake. `GloveSeedBankContextMigration` ahora prueba ambos órdenes, registro/desregistro y limpieza del provider; el contrato de Glove sigue separado del de cancelación simple.
- `SeedBank.Instance` baja a **17 apariciones** en `Assets/Scripts`; las restantes pertenecen a PlantManager, CreatePanel, UIPlantCardNC, ZombieChooser, GameManager, UIManager, ChatInput, PlayerManager y SeedChooser y requieren auditorías independientes.
- Unity 2022.3.62f3: Tundra build success (5.51 s), `GloveSeedBankContextMigration` PASS, resource-anchor/cancellation/map-series/ChooseSave/LevelProgressStore PASS. Python suite actual: **481/481 PASS**; static audit 595 scripts/6.722 `.meta`, cero GUID duplicados/faltantes, cero filas SCRIPT_MAP faltantes/obsoletas. Play Mode de uso real de guante y recolección de recursos sigue pendiente.

## 81. PlantManager compone transformación y cooldown desde un contrato SeedBank único (15-12-2026)

- `IPlantManagerSeedBankContext` compone `ISeedBankPlantTransformationContext` + `ISeedBankCooldownContext`; `SeedBank` implementa el contrato compuesto y registra/desregistra `PlantManagerSeedBankContextRegistry` por identidad.
- `PlantManager.BindExistingSeedBankContexts` resuelve el provider desde el registry y enlaza ambos contextos. `PlantManager` ya no contiene referencias a `SeedBank.Instance`; `SeedBank` mantiene el bind inverso para el caso en que PlantManager despierte primero.
- `PlantManagerSeedBankContextMigration` comprueba ambos órdenes de Awake, ambos contratos, el owner actual del registry y el unbind al destruir SeedBank. Mint, Imitater y el placement inicial siguen usando los contratos específicos sin cambios de lógica.
- La búsqueda superficial de ese momento contó **14 apariciones** en los archivos que alcanzó, pero omitió consumers en subdirectorios profundos; la sección 84 documenta los 13 callsites adicionales y el cierre recursivo.
- Unity 2022.3.62f3: `Tundra build success` (6.81 s), `PlantManagerSeedBankContextMigration` PASS y ProjectAuditRunner completado. Python **481/481 PASS**; 597 scripts, 6.724 `.meta`, cero GUID duplicados/faltantes y cero filas SCRIPT_MAP faltantes/obsoletas. Hay un warning CS0219 preexistente en `ZombieManager.cs:1629`; no hubo errores de compilación.
- Play Mode pendiente: Imitater, Mint cooldown, placement inicial y recreación de SeedBank/PlantManager. Siguiente: `CreatePanel` y `ChatInput`, que comparten `ISeedBankCommandContext`.

## 82. ChatInput y CreatePanel resuelven comandos desde SeedBankCommandContextRegistry (15-12-2026)

- `SeedBankCommandContextRegistry` publica `ISeedBankCommandContext`; `SeedBank` registra/desregistra por identidad y limpia el registro al destruirse.
- `ChatInput` y `CreatePanel` consultan el registry en `Awake`; no contienen referencias a `SeedBank.Instance`. SeedBank conserva los bind/unbind inversos para consumers que despiertan antes del provider. `ChatInput.OnDestroy` limpia su singleton por identidad.
- Las migraciones Editor de ambos consumers comprueban ambos órdenes de Awake, owner actual, teardown y unregister. Se preservan las cinco operaciones del contrato (cooldown, clear, placement, confirm y cambio de carta) y los argumentos/acciones de los comandos.
- No se modificó ningún campo serializado ni UnityEvent de escena. Los contratos permanecen no serializados en runtime.

## 83. SeedBank card chooser, persistencia, settings y PlayerManager pasan a registries por capacidad (15-12-2026)

- `SeedBankCardChooserContextRegistry` sirve `ISeedBankCardChooserContext` a `UIPlantCardNC`, `ZombieChooser` y `SeedChooser`. `SeedChooser` conserva su referencia serializada `SeedBank` como preferencia anterior; cuando no está asignada, resuelve el provider por registry. `ZombieChooser.OnDestroy` limpia su singleton/contexto. Los bind/unbind de SeedBank hacia los choosers y sus 120 cards siguen cubriendo el orden inverso y destrucción.
- `SeedBankPersistenceContextRegistry` sirve `ISeedBankPersistenceContext` a `GameManager`; `SeedBankSettingsContextRegistry` sirve `ISeedBankSettingsContext` a `UIManager`/`SetPanel`.
- `IPlayerManagerSeedBankContext` compone `ISeedBankCardInventoryContext` y la presentación de recursos opcional. `PlayerManagerSeedBankContextRegistry` permite que `PlayerManager` resuelva ambas capacidades sin conocer el MonoBehaviour `SeedBank`; el adapter visual sigue siendo opcional y el binding inverso permanece.
- Los tres grupos de migración Editor validan ambos órdenes de Awake, selección del owner, unregister y forwarding. No se cambiaron datos serializados ni el formato de guardado, slots, cooldown o HUD.
- La primera búsqueda superficial de este lote informó cero referencias, pero omitió directorios anidados. La sección 84 corrige ese dato: se encontraron 13 usos y se migraron antes de confirmar el cero recursivo.
- Unity 2022.3.62f3: Tundra build success (5.89 s), ProjectAuditRunner completado; `PlantManager`, `PlayerManager`, `SetPanel`, `ChatInput`, `CreatePanel`, `UIPlantCardNC` y `GameManager` migration PASS. Python **481/481 PASS**, `compileall`, generadores y `git diff --check` PASS. Inventario: 603 scripts, 6.730 `.meta`, cero GUID duplicados/faltantes, cero filas SCRIPT_MAP faltantes/obsoletas y una colisión conocida de basename `SwampStone.cs`.
- Play Mode sigue pendiente para selección de cartas, comandos, persistencia de selección, toggles de settings, HUD de recursos e inventario multiplayer. Las migraciones Editor prueban wiring y lifecycle, no el flujo real de partida.

## 84. Cierre recursivo de los últimos consumidores SeedBank en mundo y multiplayer (15-12-2026)

- Corrección de auditoría: el recuento `0` de la sección 83 se obtuvo con un glob PowerShell `Assets/Scripts/**/*.cs` que no descendió por todos los niveles. Un escaneo correcto con `Get-ChildItem Assets/Scripts -Recurse -Filter *.cs` encontró 560 scripts y 13 usos reales adicionales: `LV` (2), `LVManager` (3), `LvItemManager` (2), `GuestPlayerManager` (2), `OnlineNetworkClient` (2) y `OnlineNetworkServer` (2). El cero de la sección 83 no debe considerarse válido para el commit `3218b3ff` aislado.
- `LevelSeedBankContextRegistry`, `SeedBankVaseContextRegistry`, `GuestPlayerSeedBankContextRegistry` y `SeedBankNetworkContextRegistry` publican las capacidades existentes. `SeedBank` registra/desregistra cada una por identidad; se mantienen los bind/unbind inversos para el orden en que el consumer despierta antes del provider.
- `LVManager` resuelve nivel + card chooser desde sus registries; `LV.SpSeedBankMove` usa `LevelSeedBankContextRegistry.Current` y `ILevelSeedBankContext` directamente. `LvItemManager`, `GuestPlayerManager` y ambos peers de red resuelven sus contratos específicos desde los registries.
- Se limpian referencias runtime al destruir `LVManager`, `LvItemManager`, `GuestPlayerManager`, `OnlineNetworkClient` y `OnlineNetworkServer`; el `OnDestroy` existente de `OnlineNetworkServer` se extendió, no se duplicó.
- Unity 2022.3.62f3: Tundra build success (6.41 s); `LVManagerSeedBankContextMigration`, `VaseSeedBankContextMigration`, `GuestPlayerManagerSeedBankContextMigration`, `OnlineNetworkClientSeedBankContextMigration` y `OnlineNetworkServerSeedBankContextMigration` PASS; ProjectAuditRunner completado. Python **484/484 PASS**, `compileall`, generadores y `git diff --check` PASS.
- Inventario recursivo final: **560 C# files / 607 scripts indexados**, 6.734 `.meta`, cero GUID duplicados/faltantes, cero filas SCRIPT_MAP faltantes/obsoletas y **0 referencias `SeedBank.Instance`** en todos los C# de `Assets/Scripts`. El dependency-edge inventory de los diez managers pasa de 534 a **533** tras sustituir el singleton por el registry de nivel; reportes regenerados y prueba exacta actualizada.
- No se cambiaron campos serializados, escenas ni prefabs. Play Mode multiplayer, spawn de vases, selección/animación de cartas y transiciones de escena sigue pendiente.

## 85. Matriz exhaustiva de mensajes y hardening de la frontera de red (15-12-2026)

- `NETWORK_MESSAGE_FLOW_MATRIX.md` enumera los 18 pares cliente→servidor y 46 servidor→cliente, con sender, receiver, DTO, validación, mutación, replicación y loopback host. `Tools/test_network_message_flow_matrix.py` compara los pares reales de `SendMsg`/`SendJson` con la matriz.
- Se corrigieron dos referencias del inventario anterior: el cliente envía chat privado por `(2,1)`; el cooldown real es server→client `(2,4)`. `(1,8)` y `(1,14)` no tienen emisor actual cliente y se conservan como rechazos legacy; `SlotMchBag` no tiene callsite. `(1,8)` y `(1,14)` tienen significados distintos server→client (`GameOver`, `TimetableSyn`).
- El host local usa `ReceiveClientMessage(ServerClientId, ...)` para solicitudes y `ReceiveMessage` para respuestas dirigidas; los broadcasts omiten `ServerClientId`. Se documentó esta asimetría para no romper el host al refactorizar el protocolo.
- Hardening sin cambiar wire codes/DTOs: `ChatText.prefab` y ambos `ChatText.GetContent` overloads fuerzan texto plano (`m_RichText=0`), y el servidor rechaza posiciones no finitas para previews y `PlayerMap.Pos`.
- Python **492/492 PASS**, incluyendo 3 pruebas de matriz, 3 de límites de mensaje y 2 de chat plain-text. Unity 2022.3.62f3 Tundra build success (4.78 s), ProjectAuditRunner completado; único warning CS0219 preexistente en `ZombieManager.cs:1629`.
- No se cambió el protocolo ni se probaron todavía dos Players reales. Host LAN/Relay, reconexión, chat privado, placement, PvP y gameplay de vases requieren Play Mode con peers; los dos clips SWF siguen bloqueados por falta de source original.

## 86. GameManager en Boot y CobCannonTarget en WorldRuntime (17-12-2026)

- `GameManager` se trasladó de `level0` a `Boot.unity`, conservando GameObject `1776070180`, Transform `1776070182` y componente `1776070181`. `UIManager`, `SkyManager`, `SeedChooser` y `Timetable` resuelven `GameManager.Instance`; se retiraron sus cuatro referencias serializadas. `GameManager` persiste a través de Boot→level0, limpia el singleton por identidad en `OnDestroy` y lo reinicia en SubsystemRegistration.
- `FrontendCatalogSceneBootstrap` trata Boot y level0 como escenas que requieren readiness y carga CoreServices, WorldRuntime, FrontendCatalog, Multiplayer y WorldLighting antes de permitir que GameManager continúe el startup de perfil/settings.
- `CobCannonTarget` se trasladó de `level0` a `WorldRuntime.unity`, conservando GameObject `994`, Transform `1893`, SpriteRenderer `2726`, componente `5839` y CapsuleCollider2D `2267`. Se preservaron sprite, sorting order, posición, escala y dimensiones/estado del collider. CobCannon y Hepatica conservan `StartAim`; Glove, Shovel y LVManager conservan `StopAim`. El root no tiene referencias serializadas entrantes ni UnityEvents.
- El singleton de CobCannonTarget ahora descarta duplicados, limpia por identidad en `OnDestroy` y se reinicia en SubsystemRegistration. El validador exige que WorldRuntime tenga exactamente MapManager y CobCannonTarget y que la escena cargue antes de abrir readiness.
- Se corrigió `SwfManager.GetInstance(true)` para crear el fallback solo durante Play Mode. Los callbacks SWF en Edit Mode ya no crean un manager persistente que pueda guardarse accidentalmente al inspeccionar level0 directamente.
- El grafo actualizado registra siete escenas, 12.888 filas, 9.146 scene-object edges, 3.738 asset references, 3 referencias built-in/non-persistent y una referencia SWF ausente; 38 grupos de raíces, 6 pares cross-root/27 edges, 31 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 5/14, CoreServices 1/5, WorldRuntime 2/2, FrontendCatalog 8/359, level0 8/1.152, Multiplayer 5/93 y WorldLighting 3/8.
- Unity 2022.3.62f3: `GameManagerBootSceneMigration.RunBatch`, `CobCannonTargetWorldRuntimeMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; siete escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes conocidas. Python **540/540 PASS** con `ResourceWarning` como error, `compileall Tools` PASS y `git diff --check` PASS excluyendo YAML serializado por Unity.
- Play Mode, runtime visual parity y Windows Player build siguen pendientes. El Canvas raíz de Boot conserva la escala cero que ya tenía en el level0 de entrada; comprobar la visibilidad del loading UI antes de decidir un cambio que afectaría todo el HUD.
## 87. GameplayWorld inicial y extracción de BlockSprite (17-12-2026)

- Se creó `Assets/Scenes/GameplayWorld.unity` y se trasladó el root `BlockSprite` desde level0, preservando GameObject `920`, Transform `1868`, SpriteRenderer `2706`, sprite, posición `(-43.5742,-9.5647,1)` y escala `(10,8.601,1)`.
- El objeto contiene solo Transform y SpriteRenderer; no tiene scripts, colliders, code callers, referencias serializadas entrantes ni UnityEvents. Los destinos X usados por CameraControl en el código actual no alcanzan su posición; el objeto queda disponible como contenido aislado para futuras expansiones del mundo.
- GameplayWorld se añadió a Build Settings y al bootstrap. Carga después de WorldRuntime y antes de FrontendCatalog; `IsReady` exige las seis escenas aditivas antes de continuar startup.
- El grafo actualizado cubre ocho escenas, 12.888 filas, 9.146 scene-object edges, 3.738 asset references, 3 built-in/non-persistent y una referencia ausente en el grafo; 38 grupos de raíz, 6 pares cross-root/27 edges, 31 grupos Canvas y cero referencias serializadas entre escenas. Unity informa cero Missing Scripts y dos referencias SWF ausentes conocidas.
- Composición: Boot 5/14, CoreServices 1/5, WorldRuntime 2/2, GameplayWorld 1/1, FrontendCatalog 8/359, level0 7/1.151, Multiplayer 5/93 y WorldLighting 3/8 (32 raíces/1.633 GameObjects).
- `GameplayWorldSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS en Unity 2022.3.62f3. Play Mode, runtime visual parity y Windows Player build siguen pendientes.
- Python **545/545 PASS** con `ResourceWarning` como error; `compileall Tools` y `git diff --check` excluyendo YAML serializado por Unity PASS.
- Se extrajeron 22/29 raíces originales de level0 (75,9% por ownership); quedan Canvas, Main Camera, Managers, New, TallNut_1, Hammer y debug. Hammer requiere identificar su activador y liberar materiales clonados; TallNut_1 no tiene sprite; debug es tooling inactivo; New conserva subárboles inactivos y un clip SWF ausente.
- El Canvas de Boot es Screen Space Overlay con CanvasScaler Scale With Screen Size (1920x1080, scaleFactor 1). Ningún script escribe la escala raíz; el localScale cero también existía en el Canvas original y no prueba por sí solo que la UI esté colapsada. Validar escala efectiva, GetWorldCorners y píxeles visibles en Play Mode.

## 88. GameplayWorld: managers editables y ownership de efectos transitorios (20-12-2026)

- El root `Managers` (GO `597`, Transform `1765`) es ahora un composition root Transform-only con seis hijos: PlantManager GO `6000000001` / componente `5452`, ZombieManager `6000000002` / `5453`, LV `6000000003` / `5455`, LVManager `6000000004` / `5454`, SkyManager `6000000005` / `5456` y RuntimeObjects `6000000006` / Transform `6000000016`. Los cinco componentes originales conservan sus fileID, pero cada uno tiene un GameObject/Transform independiente y seleccionable en el Inspector.
- PlantManager, ZombieManager, LVManager y SkyManager serializan el mismo RuntimeObjects Transform con etiquetas Header/Tooltip. `PlayerManager` sigue como root independiente (GO `613636323`, componente `613636324`); `GlobalEffectStateService` conserva su root independiente (GO `468067431`, componente `468067432`) y las referencias a los managers originales.
- `PoolManager.GetObj` conserva el parent nulo; `GetRuntimeObj` adjunta pooled transient effects a RuntimeObjects antes de activarlos. Se migraron los spawns de partículas de plantas/combate, efectos de zombi, Imitater y moneybag. Efectos no pooled como Melt/Doom/CharredZombie/EquipDropEF/ArmDropEF/HeadDropEF/JalapenoBoom declaran ownership RuntimeObjects.
- Los transitorios ligados a una arena se parentan a MapBase: Basketball, SteelWheel, Crater, Iceroad, Puddle, MapCloud y Snow. Los sprites temporales de GoldMagnet/Magnetshroom son hijos de su planta. El reset limpia RuntimeObjects después de MapManager.ResetScence y PoolManager.ClearPool, sin destruir los managers.
- `GameplayManagersInspectorMigration.ValidateCurrentProject`, `GameplayWorldSceneMigration` y `ManagersServiceOwnershipSplitMigration` PASS. `ProjectAuditRunner.RunBatch` en Unity 2022.3.62f3 terminó con exit 0; 13 escenas/250 prefabs, 0 Missing Scripts, 2 referencias serializadas ausentes en el alcance combinado (PrototypeStaging Zombie_boss y Zombie_digger), 186 UnityEvents persistentes y 0 destinos sin método.
- Play Mode smoke 1/1 PASS: startup aditivo/readiness, geometría de UI, creación de PeaParticle real bajo RuntimeObjects, limpieza del efecto y conservación de los cinco objetos de manager. Python suite 893/893 PASS, `compileall`, auditoría estática, generadores de reportes y `git diff --check` PASS.
- El grafo actualizado contiene 13.239 filas, 9.320 scene-object edges, 39 grupos de raíz, 3 pares cross-root/11 edges y 28 grupos Canvas. SCRIPT_MAP contiene 774 rutas, sin GUID/catálogo faltantes u obsoletos; queda una colisión de basename conocida `SwampStone.cs`.
- No se hizo Player build ni una partida de gameplay completa con paridad visual/red después de este cambio. El smoke valida arranque, jerarquía, geometría UI y ownership de reset, no sustituye esa validación.
- Addendum de auditoría exacta (final4): `SceneOwnershipReferenceAudit` registró 13 escenas, 1.643 GameObjects, 5.169 componentes, 13.238 referencias serializadas, 1 referencia ausente y 166 UnityEvents persistentes. La referencia ausente está en `PrototypeStaging.unity`, objeto `New/Zombie_boss.fla._Stage_`, campo `FTRuntime.SwfClip._clip`, GUID `e30b2d486f58dfc4f80a90d78687a533`; `PrototypeStaging` no está en Build Settings. Es la copia de staging del clip perdido; la copia de `level0` ya fue retirada por `ResidualSceneRootsMigration`. El audit Editor más amplio informa dos referencias ausentes: esta y el clip conocido de `Zombie_digger.prefab`. Ninguna fue introducida por la migración de GameplayWorld; no se borró la escena ni se asignó un placeholder.
## 89. Separación del progreso de logros del controlador de presentación (25-12-2026)

- `AcvmentManager` conserva la API pública, la delegación de logros remotos al servidor, los anuncios de primer desbloqueo, el audio y el guardado. Ya no contiene reglas de conteo ni estado de duplicados por nivel.
- `AchievementProgressService` ahora posee la capacidad de la lista persistida, la supresión de duplicados dentro del nivel, los dos logros de una sola finalización (`Plant49`, `Money100w`) y los incrementos saturados de los logros repetibles. `AchievementProgressResult` distingue registro, primer desbloqueo y contador resultante.
- `AchievementCatalog` sigue siendo la fuente única del orden/nombre/descripción y `AcvmentManagerPresentationAdapter` sigue siendo el propietario de las filas, iconos y contadores visuales. No se cambiaron valores numéricos de `Acvname`, orden visual, prefab, GUID ni los 17 iconos.
- `AcvmentManagerPresentationMigration.ValidateProgressServiceBehavior` ejercita capacidad, duplicado en un mismo nivel, reinicio, límite de logros únicos, incremento repetible, saturación `int.MaxValue` y rechazo de enum inválido. El validador también exige que el controlador no recupere los campos/lógica extraídos.
- Unity 2022.3.62f3 batch: compilación exit 0; `StatsManagerPresentationMigration` PASS; `AcvmentManagerPresentationMigration` PASS tras reabrir `FrontendCatalog` desde disco; `ProjectAuditRunner` completado. No se abrió la GUI ni se ejecutó Play Mode.
- Python: suite completa **1049/1049 PASS** con warnings como errores; `compileall Tools` y `git diff --check` focalizado PASS. El inventario de scripts se regeneró y la prueba de `SCRIPT_MAP` pasó.
- No se publica ni se stagea este lote todavía: el checkout contiene numerosas modificaciones preexistentes de usuario, saves/configs, evidencias Crash y artefactos de auditoría que se preservan. La suite también verificó/aplicó la migración existente de `FpsDisplay` al objeto `FrameDisplay`; el cambio de escena se conserva y se audita por separado, sin revertirlo.
- Pendiente funcional: probar el desbloqueo desde gameplay, el loopback host, la ruta de jugador remoto, la persistencia tras cambiar perfil y la presentación en Play Mode. La validación batch no sustituye esas pruebas.
## 90. Dispatcher explícito para los 125 niveles integrados (25-12-2026)

- `LV.LoadLocalLevel` ya no usa `GetType().GetMethod("LV" + id)` ni `MethodInfo.Invoke`. El despacho de los 125 métodos privados `LV####` está en `LV.LevelMethodCatalog.cs`, con referencias directas compilables que evitan depender de reflection/stripping de IL2CPP.
- Se conservaron los rangos exactos `10001–10055` (55), `11001–11035` (35), `12001–12010` (10) y `20001–20025` (25). Los casos especiales `1` (PvP), `10001` (debug/real) y `10002` (debug/real) mantienen su precedencia y comportamiento.
- Los IDs ajenos al catálogo siguen recibiendo la inicialización base `LV10001` necesaria para payloads custom/legacy; ahora el fallback queda explícitamente registrado con warning, en vez de ocultar el ID desconocido. Los errores durante una definición conservan el reset y fallback previo.
- `LevelMethodCatalogMigration` valida los 125 IDs únicos y la existencia/firma de cada método; `ProjectAuditRunner` lo ejecuta. La prueba Python comprueba igualdad exacta entre métodos declarados, casos del switch y rangos.
- Unity 2022.3.62f3 batch: `Tundra build success` (9.04 s), `CompileScripts` 11.41 s, `LevelMethodCatalogMigration` PASS, `LevelDefinitionCatalogMigration`, Stats y Achievements PASS, `ProjectAuditRunner` completado y salida 0. No se abrió la GUI ni se ejecutó Play Mode.
- Python: **1054/1054 PASS** con `-W error`; `compileall Tools`, prueba del `SCRIPT_MAP` y `git diff --check` focalizado PASS. `SCRIPT_MAP.csv`: 817/817 scripts, 0 GUID faltantes, 0 filas de catálogo faltantes y 0 obsoletas; una colisión de basename conocida (`SwampStone.cs`).
- No se modificaron los 125 cuerpos de nivel, sus datos, enums, IDs guardados, DTOs ni protocolo. Play Mode de una muestra de cada rango y validación Android IL2CPP siguen pendientes; la compilación Editor no certifica el Player Android.
- `audit_static.py` coalesce declaraciones `partial` al archivo canónico (p. ej. `LV` → `LV.cs`) para no duplicar aristas hacia el archivo auxiliar; el inventario exacto de dependencias de los nueve Managers se regeneró y valida 521 edges.

## 91. Extracción del catálogo de ofertas de la tienda (25-12-2026)

- `StoreCatalog` ahora concentra las 18 ofertas: precio, descripción, condición de agotado y consulta del inventario de perfil. `StoreOffer` devuelve un resultado inmutable por lectura; el catálogo no modifica `UserSave`, no accede a Unity ni realiza compras.
- Se preservan los precios de los 17 artículos y los seis niveles de precio de `CardSlot` (2500, 5000, 20000, 60000, 100000 y 160000), agotando solo después de cinco espacios comprados. Las comprobaciones de `SpItems` y `UnlockedPlants` mantienen los mismos enum/ítems, incluida la correspondencia `WinterMelon` → `Wintermelonpult`.
- `StoreGoods.InitGoods` delega precio, descripción y estado vendido; conserva el binding del componente, hover, renderer, texto y confirmación. El flujo de compra/cobro, `AddNewPlant`, `SpendMoney`, `SaveUserInfo` y `SaveSAInfo` queda en el controlador, sin cambio de transacción.
- `StoreGoodsCatalogMigration` ejecuta casos C# para los 18 precios/descripciones, los siete estados de `CardSlot`, todos los 4 artículos especiales y 13 desbloqueos de planta; también comprueba los 18 componentes `StoreGoods` de `FrontendCatalog`.
- Unity 2022.3.62f3 batch: Tundra build success (7.23 s), `CompileScripts` 9.54 s, Stats, Achievements, LevelMethod y StoreGoods catalog migrations PASS; `ProjectAuditRunner` completado con salida 0. No se abrió la GUI ni se ejecutó Play Mode.
- Python: **1058/1058 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática actualizada a 819 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato de método y 0 UnityEvent methods-not-found. `SCRIPT_MAP.csv` cubre 819/819.
- Pendiente: compra real en Play Mode, persistencia/reload del perfil y actualización visual de agotado después de confirmar; el validador batch comprueba el contrato y las reglas puras, no una transacción real de tienda.

## 92. Extracción de reglas visuales del tiempo y pronóstico (25-12-2026)

- `TimetableWeatherCatalog` resuelve el clima actual y los iconos/textos del pronóstico desde `IWeatherStateProvider`, `WeatherType`, escala y `NormalSpriteCatalog`. `Timetable` conserva el ciclo de vida, el viento, la selección del mapa, la temperatura/WhiteBalance, el despacho a `ITimetableView` y la sincronización `TimetableSyn`.
- Se mantienen la precedencia tormenta→lluvia→nieve→granizo→despejado, los límites `<=4`/`<=7`, los textos localizados, los iconos exactos (incluido el icono MidRain para lluvia media/fuerte en el clima actual) y el comportamiento `updateIcon=false` para enums desconocidos.
- `TimetablePresentationMigration` prueba 11 estados actuales y 13 casos de pronóstico con sprites de fixture; la prueba Python comprueba que el controlador delegue y que el puerto de estado siga leyendo las mismas propiedades. No se tocó el contrato `ITimetableView` ni sus 11 referencias serializadas.
- Unity 2022.3.62f3 batch: Tundra build success (5.62 s), `CompileScripts` 9.87 s, `TimetablePresentationMigration` PASS junto con Stats, Achievements, LevelMethod y StoreGoods; `ProjectAuditRunner` completado con salida 0. No se abrió la GUI ni se ejecutó Play Mode.
- Python: **1059/1059 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 820 scripts, 0 GUID faltantes, 0 duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 820/820.
- Pendiente: validar visualmente clima actual/pronóstico y el efecto de WhiteBalance en Play Mode con lluvia, nieve, granizo, tormenta y despejado; batch valida reglas e interfaces, no la escena renderizada.

## 93. Extracción de política de opciones de resolución (25-12-2026)

- `DisplayResolutionOptionsCatalog` concentra la construcción, filtrado, deduplicación, orden, búsqueda exacta/por cercanía y navegación cíclica de resoluciones. `SetPanel` conserva la selección persistida, la UI, el guardado, `Screen.SetResolution` y la aplicación de escala URP mediante `MobileDisplayResolution`.
- Se preservan los 13 presets de ventana, la restricción de tamaño por escritorio, los modos fullscreen soportados, los cuatro fallbacks desktop, los cinco presets móviles 16:9 y el criterio Manhattan para la opción más cercana. El modo móvil sigue cambiando `renderScale`, no el modo físico del panel.
- `SetPanelPresentationMigration` valida opciones de ventana/fullscreen, deduplicación, límites, fallback, lista móvil y ciclo adelante/atrás; el mismo validator mantiene los 10 bindings del adapter y los 31 eventos persistentes originales.
- Unity 2022.3.62f3 batch: Tundra build success (2.15 s), `CompileScripts` 2.56 s, `SetPanelPresentationMigration` PASS y `ProjectAuditRunner` completo con salida 0. No se abrió la GUI.
- Python: **1063/1063 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 821 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 821/821.
- Pendiente: comprobar la selección de resolución en teléfonos reales y una ventana desktop durante Play Mode; batch valida reglas, no el escalado visual en dispositivos.

## 94. Extracción de presets de FPS persistidos (25-12-2026)

- `FrameRateCatalog` posee el mapping de `SettingSave.FrameType` a FPS/etiqueta; `SetPanel` conserva el texto visible y la asignación de `Application.targetFrameRate`.
- Se preservan los seis valores existentes: 0→60, 1→120, 2→160, 3→320, 4→sin límite (-1), 5→30; cualquier valor inválido se normaliza a tipo 0 / 60 FPS. El default de perfil nuevo continúa en `FrameType = 0`.
- `SetPanelPresentationMigration` ejecuta los seis casos y el valor inválido, además de los 10 bindings y 31 eventos originales.
- Unity 2022.3.62f3 batch: Tundra build success (4.79 s), `CompileScripts` 9.23 s, `SetPanelPresentationMigration` PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Python: **1067/1067 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 822 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 822/822.
- No se modificaron los datos serializados ni los valores de `FrameType`; el FPS efectivo en un dispositivo real sigue pendiente de Play Mode.

## 95. Extracción del parser de comandos de chat (25-12-2026)

- `ChatCommandParser` convierte el slash-command en `ChatCommandKind` y conserva el array original de argumentos. `ChatInput` mantiene el despacho a los handlers existentes, permisos, cooldown, mensajes de error, cambios de gameplay, guardado y envío por LAN/Relay.
- Se preservan los 17 comandos (`test`, `sun`, `summon`, `time`, `cd`, `weather`, `fill`, `msg`, `kick`, `kill`, `gamerule`, `win`, `card`, `open`, `money`, `unlock`, `create`), `Remove(0,1)`, `Split(" ")`, `ToLower()`, tokens vacíos por espacios repetidos, comandos desconocidos y el `catch` que convierte fallos en `CommandError`.
- `ChatInputPresentationMigration` valida los 17 mappings, casing mixto, argumentos repetidos/vacíos y unknown; la validación del scene binding continúa comprobando el InputField original y el adapter en el mismo GameObject tras reabrir `GameplayUI`.
- Unity 2022.3.62f3 batch: Tundra build success (6.78 s), `CompileScripts` 8.77 s, `ChatInputPresentationMigration` PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Python: **1071/1071 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 823 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 823/823.
- No se cambiaron transportes, protocolo, autoridad ni sincronización; el test batch valida parser/contrato, no una sesión LAN/Relay real.

## 96. Extracción del catálogo de clips de audio (25-12-2026)

- `AudioClipCatalog` resuelve los 15 tracks de BGM y los clips de lluvia, granizo y viento desde `AudioConf`. `AudioManager` conserva los `AudioSource`, límites de efectos simultáneos, estado de capas, fade, cross-fade, reproducción, pausa y transiciones.
- Se preservan los 15 mapeos `BgmType`, `Nope`/IDs desconocidos→null, lluvia `<=4`/`5–7`/`>7`, granizo `<=6`/`>6`, viento `<3`/`>=3` y configuración null. No se alteró el asset `AudioConf` ni sus referencias.
- `AudioClipCatalogMigration` compara identidad de 15 clips BGM y los límites de weather audio con clips fixture; la prueba de puerto de `SkyManager` se actualizó para validar la delegación sin volver a exigir las reglas dentro de AudioManager.
- Unity 2022.3.62f3 batch: Tundra build success (9.64 s), `AudioClipCatalogMigration` PASS, `ProjectAuditRunner` completado y salida 0. No se abrió la GUI.
- Python: **1075/1075 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 825 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 825/825.
- Pendiente: escuchar transiciones reales de BGM y clima en Play Mode; el validator compara selección de clips, no la mezcla de audio renderizada.

## 97. Extracción de grants de compra de la tienda (25-12-2026)

- `StorePurchaseService` aplica los grants de inventario después del cobro: cinco artículos especiales y trece desbloqueos de planta. El controlador conserva validación, diálogo, pago, reembolso ante un grant inválido, `SpendMoney`, guardado de perfil y guardado de estadísticas/logros.
- Se preserva la cantidad de Rack (tres unidades), `StoreCardSlot`, limpiadores y FirstAidNut; las plantas se delegan a `GameManager.AddNewPlant` en el mismo orden posterior al débito, para mantener su persistencia existente.
- `StoreGoodsCatalogMigration` ahora prueba cada grant especial, cantidad, identidad de ítem y correspondencia de las trece plantas; rechaza enum inválido, save null y callback de planta null.
- Unity 2022.3.62f3 batch: Tundra build success (6.80 s), `CompileScripts` 8.90 s, `StoreGoodsCatalogMigration` PASS y `ProjectAuditRunner` completo con salida 0. No se abrió la GUI.
- Python: **1075/1075 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 826 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 826/826.
- Pendiente: compra end-to-end en Play Mode y reload del perfil; el batch valida el grant y la secuencia del controlador, no una compra real con UI.

## 98. Extracción de política de espera entre oleadas (25-12-2026)

- `WaveTimingPolicy.CalculateAutoTime` concentra el cálculo puro de espera automática desde pesos de oleada y `NextWaveLossTime`. `LVManager` mantiene coroutines, spawn, transiciones, UI y notificaciones de red; solo delega la fórmula en los dos puntos de cálculo.
- Se conserva la suma entera de pesos, recargo de 50% (división entera), offset `NextWaveLossTime`, mínimo `50 + loss` y clamp final `[10,85]`, incluidos pesos negativos y límites.
- `WaveTimingPolicyMigration` valida casos normal, mínimo, techo, offset extremo y pesos negativos; el inventario de dependencias de Managers se regeneró a 523 aristas tras agregar las dos llamadas desde `LVManager`.
- Unity 2022.3.62f3 batch: Tundra build success (5.09 s), `CompileScripts` 9.21 s, `ProjectAuditRunner` completo y salida 0. No se abrió Unity GUI.
- Python: **1078/1078 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 828 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 828/828.
- Pendiente: verificar el tiempo entre oleadas en Play Mode con niveles reales y modos Last Stand/PvP; batch valida la fórmula, no la cadencia visual/de red.

## 99. Extracción del cálculo de peso de oleadas (25-12-2026)

- `WaveWeightCalculator` valida y suma los pesos de spawn de todas las filas, excluyendo los índices de big wave y limitando cada peso a cero como mínimo. `LVManager.SumWeight` conserva `AllWeight` y la presentación del error; el resto del ciclo de oleadas no se movió.
- Se preserva el comportamiento de entradas ausentes (total 0 sin error), filas nulas/cortas (total 0 con el mismo error), filas vacías, índices big-wave secuenciales, duplicados/no ordenados y pesos negativos.
- `WaveWeightCalculatorMigration` prueba suma multi-mapa, exclusión big-wave, negativos, filas vacías, filas malformadas y referencias nulas. El grafo de los nueve Managers se regeneró a **526 aristas** por la nueva llamada y el tipo de resultado.
- Unity 2022.3.62f3 batch: Tundra build success (4.98 s), `CompileScripts` 9.38 s, `WaveWeightCalculatorMigration` PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Python: **1081/1081 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 830 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 830/830.
- Pendiente: comparar AllWeight contra partidas reales con niveles de varias filas y múltiples big waves en Play Mode; batch valida el cálculo con fixtures.

## 100. Extracción del tiempo total planificado del nivel (25-12-2026)

- `WaveDurationCalculator` calcula el tiempo total de subnivel desde `SetupTime`, cantidad de big waves, número de oleadas, filas de peso por mapa y `WaveTimingPolicy`. `LVManager.AllTime` conserva el guard inicial, `LvTotalTime`, logging y las transiciones que se disparan al llegar a cero.
- Se preserva el cast entero de `SetupTime.y`, setup solo en el primer subnivel, +4 por big wave, +5 por oleada, una espera calculada por oleada, lista de big waves nula como cero y validación de cantidad/longitud de filas según mapas activos.
- `WaveDurationCalculatorMigration` cubre primer/subsiguientes subniveles, ausencia de big waves, cero mapas, pesos faltantes y filas cortas. `WaveTimingPolicy` y `WaveWeightCalculator` también pasan en la misma ejecución.
- Unity 2022.3.62f3 batch: Tundra build success (3.26 s), `CompileScripts` 3.81 s, `WaveWeightCalculatorMigration` y `WaveDurationCalculatorMigration` PASS, `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Python: **1084/1084 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 832 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 832/832; grafo de Managers 529 aristas.
- Pendiente: comprobar el cronómetro y los saltos de subnivel en partidas reales y mapas múltiples en Play Mode.

## 101. Defaults de controles móviles y FPS inicial (25-12-2026)

- `SettingSave` declara explícitamente `FrameType = 0` (60 FPS) e `isCardSelector = false`; `SeedBank.CardSelector` también arranca en false. Se conserva la carga de preferencias guardadas, así que un usuario que ya eligió mantener selección puede seguir haciéndolo.
- `SetPanelPresentationMigration` valida que un `SettingSave` recién creado use 60 FPS y selección mantenida desactivada; la misma migración comprueba que el selector de FPS continúe independiente de `isDisFrame` y que los 31 eventos originales permanezcan.
- Unity 2022.3.62f3 batch: Tundra build success (5.93 s), `CompileScripts` 6.38 s, `SetPanelPresentationMigration` PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Python: **1084/1084 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS.
- El valor visual del selector y el gesto de tap-to-place requieren la última comprobación de Play Mode en móvil; no se ha iniciado una sesión de juego.

## 102. Extracción de la regla de desbloqueo de plantas (25-12-2026)

- `PlantUnlockService` aplica la elegibilidad, normaliza una lista nula, impide duplicados y devuelve el nuevo total. `GameManager.AddNewPlant` conserva la fachada de UI del selector, guardado del perfil y desbloqueo de `Plant49` al llegar a 49.
- Se mantienen bloqueados `Nope`, `MoonTombStone`, `RepeaterReverse`, `ExplodeNut` y `HugeNut`; las plantas ya desbloqueadas no se vuelven a agregar ni provocan guardado/actualización visual/achievement repetidos.
- `PlantUnlockServiceMigration` valida perfil nulo, lista nula, los cinco tipos excluidos, inserción única, duplicado y el umbral 49; Unity batch terminó con `ProjectAuditRunner` exit 0.
- Python: **1087/1087 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. Auditoría estática: 835 scripts, 0 GUID faltantes, 0 GUID duplicados, 0 AnimationEvents sin candidato y 0 UnityEvent methods-not-found; `SCRIPT_MAP.csv` 835/835.
- Pendiente: probar visualmente el desbloqueo desde un cofre y desde la tienda, y comprobar el achievement en Play Mode; el batch valida la regla de lista y el contrato de fachada.

## 103. Centralización de búsqueda de progreso por ID (25-12-2026)

- `LevelProgressStore.FindSave` ahora concentra la búsqueda de la primera entrada cuyo `LvId` coincide, reutilizando el enrutamiento existente de nivel normal, minijuego y puzzle. `GameManager.GetLvSave` delega en el servicio.
- `RecordLevelResult` reutiliza el mismo lookup y conserva la semántica de contador, mejor tiempo válido (`passTime > 10`) y rechazo de series/IDs sin entrada.
- La migración Unity valida las tres categorías, IDs desconocidos, serie nula, referencia al primer save y los resultados easy/hard. Unity batch completó `ProjectAuditRunner` con exit 0.
- Suite Python: **1087/1087 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS.
- Pendiente: Play Mode con progreso real cargado de los tres tipos de nivel; el batch cubre fixtures de modelo y lookup, no la navegación visual del catálogo.

## 104. Extracción de resolución de rutas de perfiles heredados (25-12-2026)

- `ProfileStorageService.ResolveSavedProfilePath` ahora posee la resolución de la ruta del último perfil: acepta primero un directorio administrado actual; en Windows solo migra rutas cuyo padre sea exactamente `legacyInstallRoot/saves` y cuyo perfil correspondiente ya exista bajo el nuevo `saveRoot`.
- `GameManager` conserva la fachada y aporta plataforma, raíz de instalación heredada y raíz actual. No se modifica el orden de migración, los nombres de archivos, ni se copian/mueven/eliminen partidas.
- `ProfileStorageServiceMigration` prueba perfil actual, mapeo Windows válido, ruta externa rechazada y ruta heredada rechazada en plataforma no Windows usando directorios temporales aislados.
- Unity 2022.3.62f3 batch: Tundra build success (9.17 s; 1199 evaluados), `CompileScripts` 10.31 s, `ProfileStorageService` integration PASS y `ProjectAuditRunner` exit 0. No se abrió la GUI.
- Las pruebas dirigidas `test_profile_storage_service.py` (7/7) y `test_windows_save_migration.py` (14/14) pasan. La suite completa se vuelve a ejecutar tras actualizar el guard de arquitectura.

## 105. Extracción del catálogo de pesos y nombres de zombis (25-12-2026)

- `ZombieCatalog` posee las 82 entradas de peso y 90 nombres de presentación que antes estaban dentro de `ZombieManager`. Se conservaron los valores, el fallback de peso `1` y el nombre `???`; no se cambió ningún enum ni el orden de spawn.
- `ZombieManager.GetZombieWeight` y `GetZombieName` permanecen como fachadas públicas compatibles y delegan en el catálogo.
- `ZombieCatalogMigration` compara el conteo exacto de entradas, los wrappers y valores/nombres representativos, incluidos fallbacks. Unity batch: Tundra build success (5.57 s; 1199 evaluados), `CompileScripts` 9.52 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Auditoría estática: **836 C# scripts**, 0 GUID duplicados, 0 `.meta` faltantes, 0 filas de `SCRIPT_MAP.csv` faltantes/obsoletas, 0 AnimationEvent names sin candidato y 0 UnityEvent methods-not-found; grafo de los nueve Managers: 530 aristas. Colisión conocida de basename: `SwampStone.cs` en dos rutas distintas.
- `ZombieCatalog.IsGargantuar` también posee la clasificación de los nueve tipos únicos; `ZombieManager.IsGargantuar` permanece como fachada y se conserva el duplicado inofensivo de `SwampGargantuar` del listado original como equivalencia de pertenencia.
- `ZombieCatalog.CreateRottenPool` concentra la lista elegible y las 13 exclusiones exactas; conserva el orden de `Enum.GetValues` y `ZombieManager.Start` solo asigna el resultado después de iniciar `Yell`, como antes.
- `ZombieCatalog.GetComponentType` centraliza los 86 mappings enum→componente que usaba `ZombieManager`; el facade privado sigue delegando y el runtime valida que el prefab contenga el componente esperado antes de instanciar.
- `ZombieCatalog.GetPrefab` concentra los 86 mappings enum→prefab y recibe `GameConf` explícitamente; `ZombieManager` conserva la fachada y el guard de `GameManager/GameConf` nulos.
- Unity batch posterior: Tundra 2.85 s, `CompileScripts` 3.37 s, `ZombieCatalogMigration` PASS para 82 pesos, 90 nombres, 86 tipos de componente, 86 prefabs, clasificación y pool; `ProjectAuditRunner` exit 0. Grafo de los nueve Managers: 533 aristas. Suite Python: **1091/1091 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. No se abrió Unity GUI.

## 106. Extracción del catálogo de plantas (25-12-2026)

- `PlantCatalog` concentra la lista elegible para el selector aleatorio (enum original menos `Nope`, `Hepatica` y `MoonTombStone`), la clasificación de planta-zombi, los 62 mappings enum→prefab y los 62 nombres de presentación.
- `PlantManager` conserva sus APIs, el orden de inicialización de la lista, el ciclo de pooling/creación de objetos y la asignación de tipos especiales a `WallNut`/`Repeater`; sus fachadas delegan al catálogo.
- `PlantCatalogMigration` comprueba el orden y exclusiones de la lista, clasificación, cantidades exactas, prefabs representativos, null fallback y nombres. Unity batch: Tundra 5.74 s, `CompileScripts` 6.23 s, migración PASS y `ProjectAuditRunner` exit 0; no se abrió GUI.
- Inventario: **838 C# scripts**, 6978 metas, 0 GUID duplicados, 0 metas faltantes, `SCRIPT_MAP` 838/838, 0 AnimationEvent names sin candidato y 0 UnityEvent methods-not-found. El grafo de los nueve Managers bajó de 533 a **481 aristas** tras mover mappings de catálogo fuera de los managers. La colisión de basename `SwampStone.cs` sigue siendo dos scripts distintos y conocida.
- `36-script-migration-ownership-review.csv` y `SCRIPT_MAP.csv` ya asignan propiedad explícita a ambos catálogos (sin revisión semántica pendiente).
- Suite Python completa: **1094/1094 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS.

## 107. Extracción de la distribución de cartas por jugador (25-12-2026)

- `CardDistributionService` concentra el reparto normal (división equitativa con resto asignado primero a jugadores anteriores) y el reparto PvP (equipos rojo/azul, primer integrante recibe el resto y jugadores externos reciben cero).
- `LVManager` conserva autoridad servidor/cliente, cálculo del número total de cartas a partir de preferencias/perfil, selección del total local, y las escrituras a `seedBankContext.CardNum`.
- `CardDistributionServiceMigration` valida fixtures PvP y normales, resto, cero jugadores, cero cartas y rechazo de capacidad negativa; Unity batch Tundra 6.79 s, `CompileScripts` 9.14 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Inventario actualizado: **840 C# scripts**, 6980 metas, 0 GUID faltantes/duplicados, `SCRIPT_MAP` 840/840; grafo de nueve Managers: **484 aristas**.
- Suite Python completa: **1097/1097 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. No se abrió Unity GUI.

## 108. Extracción del catálogo de mapas (25-12-2026)

- `MapCatalog` posee los tres nombres de series, ocho etiquetas de tipo y ocho asociaciones `MapType`→`GameConf` prefab. `MapManager` conserva las fachadas y el mensaje/guard cuando falta `GameManager` o `GameConf`.
- Se preserva expresamente la asociación histórica `MapType.Basement`→`GameConf.BackSwamp`; no se reinterpretó el dato ni se alteró el enum.
- `MapCatalogMigration` valida los conteos exactos, labels representativos, los prefabs `FrontYard`, `Basement`, `PvPYard`, `CustomYard` y el fallback con config nulo. Unity batch: Tundra 4.38 s, `CompileScripts` 4.92 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Auditoría: **842 C# scripts**, 6982 metas, 0 GUID faltantes/duplicados, `SCRIPT_MAP` 842/842, grafo de nueve Managers 484 aristas. La suite completa se vuelve a ejecutar después de actualizar el ownership.

## 109. Extracción de consultas espaciales de mapas (25-12-2026)

- `MapSpatialQueryService` concentra búsqueda del mapa que contiene una posición, prueba de contención, índice de mapa y selección del mapa más cercano. `MapManager` conserva las cuatro APIs públicas como fachadas.
- Se mantienen límites estrictos (los puntos exactamente en el borde no pertenecen al mapa), orden del primer mapa coincidente, comparación por distancia cuadrada, índice `-1` para mapas ausentes y tolerancia a listas/mapas nulos.
- `MapSpatialQueryServiceMigration` usa dos `FrontYard` temporales para comprobar interior, exterior, borde, nearest, índice y null handling. Unity batch Tundra 5.06 s, `CompileScripts` 9.15 s, migración PASS y `ProjectAuditRunner` exit 0; no se abrió GUI.
- Inventario: **844 C# scripts**, 6984 metas, 0 GUID faltantes/duplicados, `SCRIPT_MAP` 844/844; grafo Managers 484 aristas. Suite Python completa: **1103/1103 PASS** con `-W error`; `compileall Tools` y `git diff --check` focalizado PASS. No se abrió Unity GUI.

## 110. Extracción de consultas de grillas (25-12-2026)

- `GridSpatialQueryService` concentra nearest-grid por distancia cuadrada, nearest dentro de una línea, lookup por coordenadas, selección de columna y consulta de altura de línea. `MapManager` conserva las cinco APIs como fachadas y el lookup del mapa activo/nearest map.
- Se preservan el sentinel `99999f * 99999f`, desempate por primer elemento (comparación estricta `<`), línea por distancia X, primera coincidencia por coordenadas, orden original de columna y retorno `null`/`0` en datos ausentes.
- `GridSpatialQueryServiceMigration` crea una grilla `FrontYard` temporal y comprueba las cinco rutas con cuatro celdas. Unity batch Tundra 6.13 s, `CompileScripts` 11.52 s, migración PASS y `ProjectAuditRunner` exit 0; no se abrió GUI.
- Inventario: **846 C# scripts**, 6986 metas, 0 GUID faltantes/duplicados, `SCRIPT_MAP` 846/846, grafo Managers 484 aristas. Suite completa pendiente tras esta extracción.

## 111. Extracción de consultas de plantas (26-12-2026)

- `PlantSpatialQueryService` concentra selección de planta comestible más cercana (con/sin dirección), grilla con planta más lejana en dirección, enumeración de plantas por mapa, radio y línea. `MapManager` mantiene las seis fachadas y resuelve el mapa activo.
- Se preservan filtros `ZombieCanEat` donde existían, filtro `isHypno`, frontera izquierda estricta/derecha inclusiva, desempate por primer grid, selección más lejana con distancia cuadrada y radio estricto (`<`, no `<=`).
- Migración Unity comprueba fachadas y resultados vacíos/null con fixture de mapa y grillas. Unity batch Tundra 7.34 s, `CompileScripts` 9.81 s; Map/ Grid/Plant spatial migrations PASS y `ProjectAuditRunner` exit 0, sin GUI.
- Inventario: **850 C# scripts**, 6990 metas, 0 GUID faltantes/duplicados, `SCRIPT_MAP` 850/850, grafo Managers 484 aristas. Suite Python completa pendiente tras esta extracción.
- Suite Python completa posterior: **1112/1112 PASS** (`-W error`); `compileall Tools` y diff check focalizado PASS. Un mensaje de error simulado de `FpsDisplay` pertenece a una prueba que termina correctamente y no es fallo de la suite.

## 112. Extracción de selección de grillas (26-12-2026)

- `GridSelectionService` concentra selección de grilla extrema por dirección/línea, selección aleatoria primero de mapa y después de grilla, y selección aleatoria de grillas no acuáticas a partir de una columna mínima. `MapManager` conserva sus tres APIs públicas.
- Se preservan comparaciones estrictas de extremos, exclusión de `Point.x < 0`, ponderación uniforme por mapa válido y luego por grilla dentro del mapa elegido, y filtro `Point.x >= outLine && !isWaterGrid`.
- Migración Unity comprueba fachadas, nulls y grillas extremas izquierda/derecha y línea inexistente. Unity batch Tundra 4.95 s, `CompileScripts` 9.21 s; migraciones Plant/GridSelection PASS y `ProjectAuditRunner` exit 0, sin GUI.
- Inventario: **852 C# scripts**, 6992 metas, 0 GUID faltantes/duplicados, `SCRIPT_MAP` 852/852, grafo Managers 484 aristas. Suite Python completa pendiente tras esta extracción.

## 111. Extracción de consultas del registro de obstáculos (25-12-2026)

- `ObstacleQueryService` concentra el filtrado ordenado de obstáculos por mapa y por radio. `MapManager` conserva `AddObstacle`/`RemoveObstacle`, el registro de ciclo de vida y las dos APIs públicas como fachadas.
- Se preservan el orden del registro, filtro de referencias Unity nulas, mapa exacto, radio positivo y límite estricto por distancia cuadrada (`<`, no `<=`).
- `ObstacleQueryServiceMigration` valida ambos filtros con tres objetos temporales, orden y entradas nulas. Unity batch Tundra 6.91 s, `CompileScripts` 8.91 s, migración PASS y `ProjectAuditRunner` exit 0; sin GUI.
- Inventario: **848 C# scripts**, 6988 metas, 0 GUID faltantes/duplicados, `SCRIPT_MAP` 848/848, grafo Managers 484 aristas. Suite completa pendiente de repetición tras esta extracción.
- Suite Python completa posterior: **1109/1109 PASS** (`-W error`); `compileall Tools` y `git diff --check` focalizado PASS.
## 113. Extracción de mutaciones rectangulares de grilla (26-12-2026)

- `GridAreaEffectService` concentra las mutaciones de contadores de luz, calor y cobertura. `MapManager.LightGrid`, `WarmGrid` y `CoverGrid` mantienen las firmas de compatibilidad y solo resuelven el mapa activo antes de delegar.
- Se preservan el rectángulo `2*r+1`, el límite inferior inclusivo y superior exclusivo, la exclusión de esquinas para luz/cobertura, el nivel de luz, el incremento/decremento sin clamp y el setter `Grid.LightNum` con sus llamadas a `Vase.CheckLight`.
- `GridAreaEffectServiceMigration` crea una grilla 3×3 temporal y valida centro, esquinas, contadores, aplicación/retiro y mapas nulos. El validador se integró al `ProjectAuditRunner`.
- Unity 2022.3.62f3 batch: Tundra build success (8.97 s; 1199 evaluados), `CompileScripts` 11.42 s, migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- Python suite completa: **1118/1118 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. `SCRIPT_MAP.csv` actualizado a 854 scripts, 0 GUID `.meta` faltantes y 0 filas semánticas faltantes/obsoletas; se mantiene la colisión conocida `SwampStone.cs` en dos rutas.
- Pendiente: probar en Play Mode los efectos reales de plantas/jarrones y la aplicación/retiro repetida de luz/calor/cobertura durante una partida. La migración batch valida fixtures y compatibilidad de fachadas, no sustituye esa prueba funcional.

## 114. Extracción de consultas ambientales de grilla (26-12-2026)

- `GridEnvironmentQueryService` concentra la selección de grillas de agua, líneas sin agua, grillas con plantas y grillas afectadas por hielo/nieve. `MapManager` conserva sus cinco APIs públicas como fachadas y mantiene la resolución espacial del mapa.
- Se preservan la prioridad del primer mapa con agua, el orden de los candidatos, `Random.Range`, deduplicación de líneas, sentinel `-1`, el `break` antes de añadir la primera fila de agua congelada cuando `moveOnIce` es true, el filtro de `CurrPlantBase` y la consulta de columna del grid más lejano para `IceRoadNum`, `SnowLvl` o `IsIce`.
- `GridEnvironmentQueryServiceMigration` valida esos contratos con fixtures temporales, incluyendo mapas nulos/vacíos, prioridad de mapas, fila congelada, planta y columna de hielo.
- Unity 2022.3.62f3 batch: Tundra build success (7.07 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- `SCRIPT_MAP.csv`: 856 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas; se mantiene la colisión conocida `SwampStone.cs` en dos rutas.
- Suite Python completa posterior: **1121/1121 PASS** (`-W error`); `compileall Tools` y `git diff --check` focalizado PASS. Esta extracción queda validada en batch y automatizada; la prueba Play Mode se reserva para la fase final.

## 115. Extracción de consultas geométricas del mapa (26-12-2026)

- `MapSpatialQueryService` también calcula la altura superior del mapa y devuelve su posición XY. `MapManager.GetMapYHighest` y `GetMapPos` conservan las firmas públicas y delegan tras resolver el mapa activo.
- Se preservan la fórmula `transform.position.y + MapHalfLengthWidth.y`, el cast XY del transform y los sentinels para mapa nulo (`-1f`, `Vector2.zero`).
- `MapSpatialQueryServiceMigration` prueba ambos valores con mapas en distintas posiciones y el caso nulo.
- Unity 2022.3.62f3 batch: Tundra build success (7.04 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- Suite Python completa posterior: **1121/1121 PASS** (`-W error`); `compileall Tools` y `git diff --check` focalizado PASS. Play Mode queda reservado para la fase final.

## 116. Extracción de selección de objetivos de destello de plantas (26-12-2026)

- `PlantFlashTargetService` selecciona objetivos de `PlantFlash` y `PlantnoFlash` manteniendo el orden de mapas/grillas y la prioridad padre→planta transportada. `MapManager` conserva ambas APIs y aplica los efectos `StartFlash`/`StopFlash`.
- Se preserva el filtro `isHypno` únicamente al iniciar, tanto para la planta principal como para `CarryPlant`; al detener se mantiene la búsqueda sin filtro de hipnosis. La rama `else if` evita aplicar la orden a padre y transportada en una misma grilla.
- `PlantFlashTargetServiceMigration` prueba el orden, el caso de padre hipnotizado con planta transportada, el padre hipnotizado al detener y el tratamiento de mapas/grillas nulos.
- Unity 2022.3.62f3 batch: Tundra build success (5.56 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- `SCRIPT_MAP.csv`: 858 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1124/1124 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 117. Extracción de consultas de candidatos de aparición de zombis (26-12-2026)

- `MapZombieSpawnQueryService` enumera las grillas con lápidas y filtra los candidatos de agua sin hielo con `Point.x > 3`. `MapManager` conserva las decisiones de nivel, la selección aleatoria de tipos/grillas y las llamadas de spawn.
- La consulta de lápidas usa `IEnumerable` lazy para preservar el intercalado original de lectura de grilla y `ZombieManager.OutGround`; la lista de candidatos de agua continúa construyéndose por mapa antes del bucle de spawn.
- `MapZombieSpawnQueryServiceMigration` verifica orden de mapas/grillas, null handling, estado de lápida y exclusión de agua congelada/columnas no válidas.
- Unity 2022.3.62f3 batch: Tundra build success (6.08 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- `SCRIPT_MAP.csv`: 860 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1127/1127 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 118. Extracción del registro de obstáculos (26-12-2026)

- `ObstacleRegistryService` centraliza el alta y la baja de la lista privada de obstáculos. `MapManager` conserva la propiedad del registro y sus APIs públicas; `ObstacleQueryService` sigue siendo responsable de filtrar consultas.
- Se preservan los casos nulos, la creación perezosa de la lista al registrar el primer obstáculo válido, la prevención de duplicados, el orden de inserción y la semántica de `List.Remove`.
- `ObstacleRegistryServiceMigration` verifica esos contratos con componentes temporales provistos de `Collider2D`.
- Unity 2022.3.62f3 batch: Tundra build success (5.18 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- `SCRIPT_MAP.csv`: 862 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1130/1130 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 119. Extracción de reglas de configuración inicial IZombie (26-12-2026)

- `IZombieMapSetupService` calcula la franja inicial desde `StartPlants` y aplica las flags `CanPlaceZombie`. `MapManager.LoadIZombieMap` conserva la validación de LV, advertencia por datos insuficientes y `MapBase.SetStripe`.
- Se preservan el índice `Count - 1`, el valor por defecto 0 para datos ausentes/vacíos y el límite estricto `grid.Point.x > stripe`.
- `IZombieMapSetupServiceMigration` valida las flags a ambos lados del límite y los casos nulos/vacíos con una grilla temporal.
- Unity 2022.3.62f3 batch: Tundra build success (6.06 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- `SCRIPT_MAP.csv`: 864 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1133/1133 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 120. Extracción de la secuencia de colocación de Vase Breaker (26-12-2026)

- `VaseBreakerPlacementService` produce la secuencia aleatoria de fila/columna. `MapManager` conserva la resolución de grilla, creación de jarrones, clasificación por tipo y asignación final de tipos especiales.
- El plan se enumera de forma lazy para conservar el intercalado de `UnityEngine.Random` con `CreateVase`; mantiene los índices de fila posteriores al shuffle, huecos nulos y el mapeo original entre índice de elemento y columna barajada.
- `VaseBreakerPlacementServiceMigration` compara la salida con el algoritmo legacy usando la misma semilla y referencias `VaseType` idénticas; restaura el estado global de `UnityEngine.Random` en `finally`.
- Unity 2022.3.62f3 batch: Tundra build success (5.17 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- `SCRIPT_MAP.csv`: 866 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1136/1136 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 121. Extracción de consultas de vecindad y área de grillas (26-12-2026)

- `GridSpatialQueryService` también resuelve grilla superior, siguiente/anterior, vecindad cuadrada y todos los grids de una fila. `MapManager` conserva las APIs públicas y resuelve el mapa activo.
- Se preservan el orden de `GridList`, el `IndexOf` original para vecinos, la regla especial `Point.y == 0`, el área `2*radius+1`, los radios negativos y la eliminación de coordenadas ya consumidas.
- `GridSpatialQueryServiceMigration` valida adyacencias, área, fila, orden de resultados y null handling con un mapa 2×2 temporal.
- Unity 2022.3.62f3 batch: Tundra build success (7.39 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- Inventario: 866 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1136/1136 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 125. Planificación lazy de solicitudes de aparición de zombis (26-12-2026)

- `MapZombieSpawnQueryService` produce solicitudes con `Grid` y `ZombieType` para apariciones desde lápidas y agua. `MapManager` conserva las comprobaciones de autoridad/datos y sigue siendo el único owner de las llamadas `ZombieManager.OutGround`.
- Se preservan los candidatos de lápida en orden mapa/grilla, el filtro de agua `isNoIceWater && Point.x > 3`, una instantánea de candidatos por mapa y el orden de llamadas aleatorias tipo→grilla.
- Los iteradores son lazy para que cada `OutGround` ocurra entre solicitudes y pueda consumir aleatoriedad antes de la siguiente selección. La migración compara con secuencias legacy seeded e inyecta un consumo aleatorio entre yields; restaura `UnityEngine.Random.state` incluso ante fallo.
- Unity 2022.3.62f3 batch: Tundra build success (5.13 s), `CompileScripts` 5.81 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1141/1141 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.

## 126. Separación física de las 125 definiciones LV en partial sources (26-12-2026)

- Los métodos `LV####` se agruparon por familia en `LVLevels_10.cs`, `_11.cs`, `_12.cs` y `_20.cs` (55 + 35 + 10 + 25). `LV.cs` mantiene el estado y el bootstrap del único `MonoBehaviour`; los partials no crean componentes adicionales ni cambian el dispatcher directo ya existente.
- Comparación de cuerpos contra `HEAD:Assets/Scripts/01_Gameplay/World/LV.cs`: **125/125 hashes idénticos**, sin IDs perdidos o agregados. `LVLevelPartialMigration` valida los grupos fuente y los 125 métodos compilados.
- Los tests de catálogo y oleadas ahora recorren los partials. Unity 2022.3.62f3 batch: Tundra build success (5.58 s), migración PASS y runner exit 0; no se abrió Unity GUI. Suite Python posterior: **1141/1141 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.
- Alcance explícito: ordenamiento físico de código, no migración a objetos `LevelDefinition` ni eliminación del modelo de configuración por métodos. La equivalencia de gameplay en Play Mode por rango sigue pendiente.

## 127. Extracción del teardown ordenado de mapas y registros transitorios (26-12-2026)

- `MapSceneCleanupService` centraliza la destrucción de caminos de hielo, charcos, grids, mapas, portales y obstáculos. `MapManager.ResetScence` conserva la normalización de listas, el tratamiento del mapa enfocado y la decisión de limpiar el foco antes de destruirlo.
- Se mantiene el orden de side effects y los snapshots de listas cuyos callbacks se autoeliminan (`Iceroad.Dead`, `Obstacle.DestroyThis`). También se conservan `Grid.DesToryGrid`, `MapBase.StopAllCoroutines`, la destrucción diferida de GameObjects y la limpieza de los registros.
- `MapSceneCleanupServiceMigration` prueba dos caminos, dos charcos, dos obstáculos, entradas nulas, un mapa y un portal temporales; confirma que la mutación de registros no omite elementos.
- Unity 2022.3.62f3 batch: Tundra build success (11.89 s), `CompileScripts` 15.05 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1144/1144 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.
- La validación de reinicio en Play Mode sigue pendiente; el batch verifica fixtures de Editor, no un ciclo real de partida.

## 128. Extracción de la fábrica de lápidas y cráteres (26-12-2026)

- `MapEnvironmentObjectFactory` concentra la instanciación e inicialización de lápidas y cráteres; `MapManager` conserva sus APIs públicas, la validación de `GameConf` y la resolución del mapa propietario.
- Se preservan el orden `GraveStone.CreateInit`→`SetParent`, el offset del cráter `(0, -0.3)`, la llamada `Crater.CreateInit(isWaterGrid, grid)` y el rechazo/destrucción de un prefab sin componente `Crater`.
- `MapEnvironmentObjectFactoryMigration` verifica los guards y el orden del contrato. Unity 2022.3.62f3 batch: Tundra build success (7.54 s), `CompileScripts` 9.68 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1147/1147 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.
- La comprobación visual de los prefabs en Play Mode sigue pendiente.

## 129. Extracción de la política matemática de temperatura de mapas (26-12-2026)

- `MapTemperaturePolicy` contiene las curvas piecewise de contribución fade/entity, el cálculo de man-made/target y los ajustes legacy cuando el target supera ±30, el avance de temperatura hacia target y la progresión/clamp de fade.
- `MapBase` conserva los campos/propiedades, clamps, notificaciones `MapFocusRegistry` y la coroutine de un segundo; las asignaciones siguen pasando por los setters originales.
- `MapTemperaturePolicyMigration` prueba ambos signos, umbrales de contribución, ajustes de target, snap de 0.2, paso mínimo de ±2/20 y clamps de fade.
- Unity 2022.3.62f3 batch: Tundra build success (5.34 s), `CompileScripts` 9.16 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1150/1150 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.
- La equivalencia visual de temperatura/clima sigue pendiente de Play Mode.

## 130. Extracción de la presentación transitoria de selectores de grilla (26-12-2026)

- `MapGridSelectorPresenter` concentra la creación/reutilización, posicionamiento, activación, ocultamiento y limpieza de los `GridSelector`. `MapBase` conserva el prefab serializado, la lista y las APIs públicas.
- Se preservan el orden de `GridList`, el filtrado de nulos, la condición de rebuild, el parentado al mapa, las posiciones de mundo y la reactivación de selectores reutilizados.
- `MapGridSelectorPresenterMigration` valida cantidad/orden, referencias de `Grid`, parentado, posición, hide/show, reuse y null cleanup con GameObjects temporales.
- Unity 2022.3.62f3 batch: Tundra build success (4.00 s), `CompileScripts` 4.70 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1153/1153 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.
- La interacción de selección y drag en Play Mode sigue pendiente.

## 131. Extracción de la política aleatoria de línea de spawn (26-12-2026)

- `MapSpawnLinePolicy` posee el pool no repetitivo de líneas y la exclusión `SpawnLimitLine`; `MapBase` conserva `GetRandomLine`, el campo de cola y la selección del mapa.
- Se conserva la extensión `MyTool.Shuffle` y su orden exacto, el consumo FIFO, el filtro exclusivo para `spCode == 1`, los intentos máximos por cantidad de líneas y el resultado `-1` si todas quedan excluidas.
- `MapSpawnLinePolicyMigration` compara secuencias seeded y la cola restante contra el algoritmo legacy; verifica además los casos sin filas, todas excluidas y sin filtro.
- Unity 2022.3.62f3 batch: Tundra build success (6.81 s), `CompileScripts` 9.10 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1156/1156 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.

## 132. Extracción de la consulta de tiles vecinos de mapas custom (26-12-2026)

- `CustomMapTileQueryService` posee la búsqueda de tiles vecinos; `MapBase.GetAroundTile` conserva la API pública y la lista privada de tiles.
- Se preservan el vecindario Chebyshev 1, exclusión del centro, filtros null, orden de origen y máximo de ocho resultados.
- `CustomMapTileQueryServiceMigration` verifica el orden exacto con nueve candidatos, centro, tile lejano y entradas nulas.
- Unity 2022.3.62f3 batch: Tundra build success (5.66 s), `CompileScripts` 10.19 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1159/1159 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.

## 133. Extracción de posiciones aleatorias de preview de zombis (26-12-2026)

- `MapZombiePreviewPositionPolicy` genera las coordenadas de preview y su orden descendente por Y; `MapBase.GetShowZombiePos` mantiene el método virtual y suministra el origen del mapa.
- Se preservan los rangos X `[9.5, 13]`, Y `[-5, 3.2]`, la cantidad/orden de draws aleatorios, la suma del transform y el ordenamiento.
- `MapZombiePreviewPositionPolicyMigration` compara 16 posiciones y el siguiente valor RNG con el algoritmo legacy seeded; verifica que count negativo no consume RNG.
- Unity 2022.3.62f3 batch: Tundra build success (8.21 s), `CompileScripts` 14.26 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI. Suite Python completa: **1162/1162 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.

## 134. Limpieza de coroutine obsoleta y guard de WorldLighting alineado al Presenter (26-12-2026)

- Se eliminó `MapManager.MoveUp`, coroutine privada sin referencias/callsites en `Assets`, y el `using System.Collections` que solo la soportaba. No se cambiaron APIs públicas ni comportamiento de gameplay activo.
- Se corrigió `WorldLightingSceneMigration`: `MapBase` debe resolver `GlobalLightContextRegistry.Current` y delegar `MapLights` + capability a `MapLightPresenter`; la lectura de `Intensity` pertenece al presenter, no a MapBase. Los tests Python reflejan el ownership actual.
- Unity 2022.3.62f3 batch: Tundra build success (4.99 s; 1199 evaluados), `CompileScripts` 5.98 s, `WorldLightingSceneMigration` PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- `SCRIPT_MAP.csv`: 889 scripts, 0 GUID `.meta` faltantes, 0 filas de catálogo faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas. Suite Python completa pendiente de repetición tras sincronizar los guards.

## 135. Extracción de política de clima de SkyManager (26-12-2026)

- `SkyWeatherPolicy` contiene la contribución de temperatura por lluvia/nieve/granizo, el límite horario día/noche y el número de sombras. `SkyManager` conserva estado, coroutines, ciclo de clima y APIs públicas.
- Se preservan prioridad lluvia→nieve→granizo, nieve `-scale-10`, división entera de granizo, día con límites estrictos `(360, 1110)`, lluvia intensa `>6` y acumulación de sombras nocturnas/grid sombreado.
- `SkyWeatherPolicyMigration` verifica fixtures de prioridad, aritmética, límites y sombras. Unity 2022.3.62f3 batch: Tundra build success (7.41 s), `CompileScripts` 12.36 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Suite Python: **1169/1169 PASS** (`-W error`), `compileall Tools`, `test_generate_script_map.py` 14/14 y diff check focalizado PASS. `SCRIPT_MAP.csv`: 891 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.

## 136. Separación física del ciclo de vida de soles de SkyManager (26-12-2026)

- Los siete métodos de ciclo de vida/colección/spawn de soles se agruparon en `SkyManager.Suns.cs` como partial del mismo `SkyManager`; no se creó otro componente ni se movieron los campos/estado/serialización.
- Comparación previa contra `HEAD`: bloque de los siete métodos idéntico byte por byte, SHA-256 `9f1956207349219d95097c4cf49fb3b6435596398349dde4736943faba59a1c5`.
- `SkyManagerSunPartialMigration` verifica firmas públicas por reflexión y ownership del estado; el guard de `GameplayManagersInspectorMigration` busca el parentado de soles en el nuevo archivo partial.
- Unity 2022.3.62f3 batch: Tundra build success (4.17 s), `CompileScripts` 5.19 s, ambas migraciones PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- `SCRIPT_MAP.csv`: 893 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas. Suite Python completa **1172/1172 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS.

## 137. Extracción de consultas espaciales de zombies (26-12-2026)

- `ZombieSpatialQueryService` concentra consultas por línea/dirección, distancia, mapa, collider, HP y zombies hipnotizados. `ZombieManager` mantiene ownership de las listas y compatibilidad de las APIs públicas.
- El servicio es stateless y recibe listas/mapa como argumentos; no resuelve singletons. Se preservan orden de iteración, filtros, distancias, límites y comparadores originales.
- `ZombieSpatialQueryServiceMigration` valida facades, reflexión, ownership, ausencia de singletons y casos vacíos. Unity 2022.3.62f3 batch: Tundra build success (6.41 s), `CompileScripts` 11.60 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Suite Python **1175/1175 PASS** (`-W error`), `compileall Tools`, `test_generate_script_map.py` 14/14 y diff check focalizado PASS. `SCRIPT_MAP.csv`: 895 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.

## 138. Extracción de reglas de comportamiento de plantas (26-12-2026)

- `PlantBehaviorPolicy` concentra los gates puros de producción/ataque y los cálculos enteros de sorting/daño. `PlantBase` mantiene los métodos protegidos de compatibilidad y resuelve el estado runtime del nivel.
- Se preservan seis gates de producción, cuatro gates de bloqueo de ataque, división entera/truncación C# y conversión del valor de ataque.
- `PlantBehaviorPolicyMigration` prueba 64 combinaciones de producción, 16 de bloqueo de ataque y límites numéricos. Unity 2022.3.62f3 batch: Tundra build success (10.04 s), `CompileScripts` 13.14 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Suite Python **1178/1178 PASS** (`-W error`), `compileall Tools`, `test_generate_script_map.py` 14/14 y diff check focalizado PASS. `SCRIPT_MAP.csv`: 897 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.

## 139. Extracción del registro de zombies activos/hipnotizados (26-12-2026)

- `ZombieRegistryService` centraliza altas, bajas y transiciones entre listas activas/hipnotizadas; `ZombieManager` retiene ambos campos serializados y conserva los callbacks de conteo/último zombie.
- Se preservan null/duplicados, orden, rama `isHypno`, movimientos en ambos sentidos y no-op cuando la pertenencia no existe.
- `ZombieRegistryServiceMigration` valida con componentes `Zombie` temporales la inserción, duplicados, orden, transiciones y eliminación. Unity 2022.3.62f3 batch: Tundra build success (4.27 s), `CompileScripts` 5.37 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Suite Python **1181/1181 PASS** (`-W error`), `compileall Tools`, `test_generate_script_map.py` 14/14 y diff check focalizado PASS. `SCRIPT_MAP.csv`: 899 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.

## 140. Extracción de la factoría de zombies pooled (26-12-2026)

- `ZombieFactory` posee la construcción pooled y configuración de 80+ variantes, el preflight de prefab/componente, las restricciones de spawn por agua y la finalización del componente. `ZombieManager` conserva su fachada y pasa explícitamente los managers/contexto requeridos.
- Los dos overloads `CreateOneZombie` también delegan la adquisición pooled y validación de `ZombieBase` a `ZombieFactory.CreateFromPrefab`; registro, parentado e inicialización siguen en el manager.
- La factoría no resuelve singletons; consume los 86 mappings de `ZombieCatalog`. Las ramas de variante y sus asignaciones se conservaron al mover el método; el único cambio estructural fue la inyección de dependencias.
- `ZombieCatalogMigration`, `ZombieFactoryMigration` y `GameplayManagersInspectorMigration` verifican mappings, preflight, firma, fail-closed y parentado 9+1. Unity 2022.3.62f3 batch: Tundra build success (3.24 s), `CompileScripts` 3.84 s, las tres migraciones PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Suite Python **1184/1184 PASS** (`-W error`), `compileall Tools`, `test_generate_script_map.py` 14/14 y diff check focalizado PASS. `SCRIPT_MAP.csv`: 901 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.

## 141. Extracción del adaptador de red para spawns de zombies (26-12-2026)

- `ZombieNetworkAdapter` posee la serialización/envío de `ZombieSpawn`; `ZombieManager.ServerSendZombie` sigue siendo la fachada que resuelve y entrega el contexto.
- Se preservan autoridad de servidor, fallback PvP sin selector, mirror X por equipo, reserva de IDs consecutivos por `OnlineIdNum`, `OnlineId` del zombie, campos de paquete, envío y `ServerInitInfo` posterior. El transporte y protocolo permanecen intactos.
- `ZombieNetworkAdapterMigration` valida el contrato, PvP, IDs y dependencias. Unity 2022.3.62f3 batch: Tundra build success (6.61 s), `CompileScripts` 11.34 s, migración PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Suite Python **1187/1187 PASS** (`-W error`), `compileall Tools`, `test_generate_script_map.py` 14/14 y diff check focalizado PASS. `SCRIPT_MAP.csv`: 903 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.

## 142. Extracción de la factoría de plantas (26-12-2026)

- `PlantFactory` centraliza prefab catalog, adquisición runtime pooled, validación `PlantBase`, configuración especial de WallNut/ExplodeNut/HugeNut y Repeater/RepeaterReverse, reset de `PlacePlayer`, parentado y `SetPlantType`.
- `PlantManager.GetNewPlant` conserva la API y pasa explícitamente configuración/pool/root; listas y contextos siguen bajo el manager. `GetPlantByType` permanece para devolver objetos al pool.
- `PlantFactoryMigration` y `GameplayManagersInspectorMigration` verifican variantes, null guards y ownership del parentado 0+1. Unity 2022.3.62f3 batch: Tundra build success (5.55 s), `CompileScripts` 7.28 s, ambas migraciones PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- Suite Python **1190/1190 PASS** (`-W error`), `compileall Tools`, `test_generate_script_map.py` 14/14 y diff check focalizado PASS. `SCRIPT_MAP.csv`: 907 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.

## 124. Extracción de consultas de grillas para portales (26-12-2026)

- `PortalGridQueryService` concentra el filtrado de grillas host y la resolución de posiciones remotas de cliente. `PortalController` conserva creación, inicialización, sincronización de red y ciclo de puertas.
- Se preservan el filtro host `x >= 3` y no agua; para cliente, coordenadas finitas, resolución en orden, rechazo de agua y deduplicación por instancia de `Grid`.
- La consulta de cliente es lazy para intercalar cada resolución con la creación del portal; `PortalGridQueryServiceMigration` verifica el orden y la cantidad de llamadas al resolver.
- Unity 2022.3.62f3 batch: Tundra build success (5.16 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- `SCRIPT_MAP.csv`: 868 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1139/1139 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 123. Extracción de selección de jarrones especiales en Vase Breaker (26-12-2026)

- `VaseBreakerPlacementService` también enumera los jarrones seleccionados para tipo planta/zombi; `MapManager` conserva `SetVaseType` y la secuencia de side effects.
- Se preservan shuffle in-place, límite por contador, no consumir aleatoriedad si el contador no es positivo y enumeración lazy para intercalar `SetVaseType` con el flujo aleatorio original.
- `VaseBreakerPlacementServiceMigration` verifica el orden seeded contra el algoritmo legacy, el estado de la lista y la ausencia de consumo aleatorio en la ruta vacía.
- Unity 2022.3.62f3 batch: Tundra build success (6.48 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- Inventario: 866 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1136/1136 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 122. Extracción de enumeración de grillas para IZombie Brain (26-12-2026)

- `GridSpatialQueryService.GetGridsAtX` enumera de forma diferida las grillas de una columna entre mapas. `MapManager.CreateAllBrain` conserva las comprobaciones de autoridad, instanciación de zombies, inicialización y registro de brains.
- Se preservan orden de mapas/grillas, filtros null y el comportamiento lazy para mantener las operaciones de spawn intercaladas con la enumeración original.
- `GridSpatialQueryServiceMigration` verifica la columna x=0 en varios mapas y el orden de salida.
- Unity 2022.3.62f3 batch: Tundra build success (7.24 s; 1199 evaluados), migración PASS y `ProjectAuditRunner` exit 0; Unity GUI no se abrió.
- Inventario: 866 scripts, 0 GUID `.meta` faltantes, 0 filas semánticas faltantes/obsoletas. Suite Python completa posterior: **1136/1136 PASS** (`-W error`), `compileall Tools` y diff check focalizado PASS. Play Mode se reserva para la fase final.

## 142. Extracción de la factoría pooled de plantas (26-12-2026)

- `PlantFactory` concentra la obtención pooled desde `PlantCatalog`, validación `PlantBase`, variantes especiales `WallNut`/`Repeater`, limpieza de componentes inválidos, reset de `PlacePlayer`, asignación de tipo y parentado. `PlantManager.GetNewPlant` mantiene su API y pasa config/pool/root.
- `PlantFactoryMigration` comprueba fachada, frontera catálogo/pool, variantes, parentado y fail-closed. Unity 2022.3.62f3 batch: Tundra build success (5.55 s), `CompileScripts` 7.28 s, `PlantBehaviorPolicyMigration` y `PlantFactoryMigration` PASS y `ProjectAuditRunner` exit 0. No se abrió Unity GUI.
- `test_runtime_pool_scene_ownership.py` refleja ambos límites manager→factory para plantas y zombis. Suite Python completa **1190/1190 PASS** (`-W error`), `compileall Tools` y `test_generate_script_map.py` 14/14 PASS. `SCRIPT_MAP.csv`: 905 scripts, 0 GUID `.meta` faltantes, 0 filas faltantes/obsoletas; colisión conocida `SwampStone.cs` en dos rutas.
- El diff global incluye serialización de metadatos de audio por Unity/importer, fuera de este lote; se preserva localmente y no se stagea como parte de esta extracción.

## 143. Extracción de la política de daño de zombis (26-12-2026)

- `ZombieDamagePolicy` centraliza la aritmética pura de ataque, mareo, absorción de armadura y umbrales de martillo para cuerpo/puerta. `ZombieBase` conserva efectos y hooks de subclases. Se preservaron casts, orden, fallback 500 y comportamiento de armadura con entradas negativas.
- `ZombieDamagePolicyMigration` cubre truncamiento, negativos, absorción parcial/total y umbrales. Unity 2022.3.62f3 batch exit 0; `ZombieMovementPolicyMigration` y `ZombieDamagePolicyMigration` PASS; no se abrió Unity GUI.
- Suite Python **1196/1196 PASS** (`-W error`), `compileall Tools` y mapa 14/14 PASS. `SCRIPT_MAP.csv`: 909 filas. `git diff --check` focalizado PASS.
- Los cambios de `saves/` y metadatos `.ogg.meta` generados por Unity se mantienen locales y fuera del commit.


## 144. Extracci?n de las rutinas de oleadas de LVManager a clase parcial (26-12-2026)

- Se trasladaron 20 m?todos de oleadas/subniveles a `LVManager.Waves.cs`, conservando `LVManager` como ?nico `MonoBehaviour`; no se cre? un segundo componente ni se cambiaron los campos serializados o callsites.
- Se compararon los cuerpos de los 20 m?todos contra el commit anterior: **20/20 id?nticos**. Se ajustaron los validadores de WaveTiming, WaveWeight, WaveDuration y BattleEntry para inspeccionar el tipo parcial completo.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts` 5.16 s, validadores de wave y BattleEntry PASS, `LVManagerWavesPartialMigration` PASS y `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python **1198/1198 PASS** (`-W error`), `compileall Tools`, mapa 14/14 y diff check focalizado PASS. Inventario: 911 scripts, 0 GUID `.meta` faltantes y 0 filas sem?nticas faltantes/obsoletas; colisi?n conocida `SwampStone.cs`.


## 145. Extracci?n de PoolRegistry y PoolSceneParenting (26-12-2026)

- `PoolRegistry` posee buckets por referencia de prefab, deduplicaci?n, guard de reentrada, LIFO, adquisici?n, retorno y clear. `PoolSceneParenting` contiene el detach ? MoveGameObjectToScene ? parent. `PoolManager` conserva el singleton, la API p?blica y el campo `poolDataDic` como referencia al diccionario vivo del registry.
- Se mantiene el orden parentado ? activaci?n ? `PerformanceMode.ApplyTo`, y el comportamiento de prefab destruido/duplicado. `ClearPool` conserva Destroy en runtime y usa DestroyImmediate en Edit Mode para los fixtures del Editor.
- `PoolRegistryMigration` PASS con fixtures de identidad, LIFO, duplicados, destroyed entries, parentado, compatibilidad de la fachada y clear. Unity 2022.3.62f3 batch exit 0; `CompileScripts` 4.90 s y `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Pruebas focalizadas pool/ownership/performance/Inspector y mapa: 31/31 PASS. Inventario: 914 scripts, 0 GUID `.meta` ausentes, 0 filas sem?nticas faltantes/obsoletas; colisi?n conocida `SwampStone.cs`.


## 146. Extracci?n de PlayerResourceLedger (26-12-2026)

- `PlayerResourceLedger` posee el almacenamiento de saldos de sol/luna de ambos equipos, bandera `SunInfinite` y dinero. `PlayerManager` conserva los nombres privados usados por su l?gica como propiedades sobre el ledger; conserva host/client guards, boosts, HUD, listeners, RPC y estad?sticas.
- Se preservan el sentinel raw 1.000.000, query cap 10.000, clamp 0?10.000 para balances normales, pools PvP independientes y l?mite monetario 9.999.999. Sin cambios a saves ni DTO/protocolo.
- `PlayerResourceLedgerMigration` PASS. Unity 2022.3.62f3 batch exit 0, Tundra build success, `CompileScripts` 18.30 s y `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Pruebas focalizadas ledger/PlayerManager/SeedBank/Store/chat/mapa: 29/29 PASS. Inventario: 916 scripts, 0 GUID `.meta` ausentes y 0 filas sem?nticas faltantes/obsoletas; colisi?n conocida `SwampStone.cs`.


## 147. Extracci?n de PlantDamagePolicy (26-12-2026)

- `PlantDamagePolicy` centraliza la aritm?tica ambiental de da?o y el multiplicador por mareo. `PlantBase` conserva routing entre plantas, invencibilidad, virtual `HandleHurt`, HP, audio, muerte y callbacks.
- Se preservan los overrides de `Pumpkin`, `SpikeRock`, `Tallnut` y `WallNut`, el orden de los multiplicadores, float operations y cast entero hacia cero.
- `PlantDamagePolicyMigration` PASS. Unity 2022.3.62f3 batch exit 0, Tundra build success, `CompileScripts` 11.17 s y `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Pruebas focalizadas PlantDamagePolicy/PlantBehaviorPolicy/PlantFactory/mapa: 23/23 PASS. Inventario: 918 scripts, 0 GUID `.meta` faltantes y 0 filas sem?nticas faltantes/obsoletas; colisi?n conocida `SwampStone.cs`.


## 148. Extracci?n del arranque de GameManager a clase parcial (26-12-2026)

- Se trasladaron 10 m?todos de lifecycle/startup a `GameManager.Startup.cs`, conservando `GameManager` como el mismo `MonoBehaviour` y sin mover campos serializados.
- Comparaci?n con el commit anterior: **10/10 cuerpos de m?todo id?nticos**. Se actualizaron verificadores que inspeccionan el barrier FrontendCatalog, ajustes, FPS, stats/achievements, progreso, multiplayer y Boot para combinar las dos partes del mismo tipo.
- Unity 2022.3.62f3 batch: `GameManagerStartupPartialMigration` PASS, FpsDisplay y GameManagerBoot migrations PASS, `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Pruebas focalizadas startup/FrontendCatalog/Boot/multiplayer/WorldLighting/gameplay-world/FPS/stats/progreso/save/mapa: 76/76 PASS. Inventario: 920 scripts, 0 GUID `.meta` faltantes y 0 filas sem?nticas faltantes/obsoletas; colisi?n conocida `SwampStone.cs`.


## 149. Extracci?n de estados y efectos de PlantBase (26-12-2026)

- Se movieron 22 m?todos de estados/efectos a `PlantBase.StatusEffects.cs`, manteniendo la identidad de `PlantBase` como el mismo `MonoBehaviour` abstracto. No se movieron campos ni referencias serializadas. `Frozen` permanece en el archivo principal porque implementa la evoluci?n/reemplazo de plantas y debe conservar su contrato transaccional.
- Validador Editor verifica declaraci?n ?nica en la clase parcial y presencia de los 22 m?todos en el tipo compilado.
- Unity 2022.3.62f3 batch: `Tundra build success`, `CompileScripts`, `PlantBaseStatusEffectsPartialMigration` PASS, `GameManagerStartupPartialMigration` PASS y exit 0. No se abri? Unity GUI.
- Pruebas focalizadas: 53 PASS; suite Python completa: 1213 PASS; `compileall Tools` PASS.


## 150. Extracci?n de estados y efectos de ZombieBase (26-12-2026)

- Se movieron 16 m?todos de estados/efectos a `ZombieBase.StatusEffects.cs`, manteniendo `ZombieBase` como el mismo `MonoBehaviour` abstracto y sin mover campos ni referencias serializadas.
- Validador Editor comprueba declaraci?n ?nica y presencia de los 16 m?todos en el tipo compilado. Se actualizaron los contratos de Cornpult/Butter para leer la parte parcial, sin alterar los requisitos de 4 segundos.
- Unity 2022.3.62f3 batch: `Tundra build success`, `CompileScripts`, validadores PlantBase/ZombieBase PASS y exit 0. No se abri? Unity GUI.
- Pruebas espec?ficas: 53/53 combinadas entre la nueva extracci?n, Cornpult/Butter/Kernal, mapa y contratos de movimiento/da?o/spatial/registry/factory/network/placement.


## 151. Extracci?n del arranque de nivel de LVManager (26-12-2026)

- Se trasladaron 14 m?todos de inicio y preparaci?n de nivel a `LVManager.Startup.cs`; `LVManager` permanece como el mismo `MonoBehaviour`, sin mover campos serializados. `LVManager.Waves.cs` conserva la responsabilidad de ciclo de oleadas.
- Se ajustaron los validadores Editor de `CardDistributionService` y `BattleEntryPresentation` para incluir el nuevo archivo parcial.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `LVManagerStartupPartialMigration`, `CardDistributionServiceMigration` y `BattleEntryPresentationMigration` PASS; exit 0. No se abri? Unity GUI.
- Pruebas focalizadas de inicio, UI de batalla, LoadLVBag, SeedBank, distribuci?n de cartas, waves y mapa: todas PASS.


## 152. Extracci?n del movimiento de ZombieBase (26-12-2026)

- Se movieron 13 m?todos de movimiento a `ZombieBase.Movement.cs` (cambio de carril, Move, mordida, agua, escalera y teletransporte), manteniendo la misma clase abstracta `MonoBehaviour`, campos, callbacks y API heredada.
- Se actualiz? el test de derrota natural para inspeccionar la clase parcial completa. No se cambi? el contenido de los cuerpos de los m?todos ni el comportamiento de las variantes.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `ZombieBaseMovementPartialMigration` PASS y `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Pruebas focalizadas de movimiento, derrota natural, da?o, consultas, pooling, red, placement, estados y Cornpult PASS.


## 153. Extracci?n de combate y muerte de ZombieBase (26-12-2026)

- Se trasladaron 24 m?todos de ataque/da?o/muerte a `ZombieBase.Combat.cs`, manteniendo la clase base abstracta, los mismos m?todos virtuales/protected/public y el mismo `MonoBehaviour`. No se movieron campos ni referencias serializadas.
- Se actualiz? `ZombieDamagePolicyMigration` para leer el partial; los fixtures de ataque, truncamiento, mareo, armadura y martillo siguen PASS.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `ZombieDamagePolicyMigration`, validadores ZombieBase status/movement/combat PASS y `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa pendiente de cierre para este lote.


## 154. Extracci?n de presentaci?n/animaci?n de PlantBase (26-12-2026)

- Se trasladaron 22 m?todos de presentaci?n, sprites, color, Animator, flash, ojos y efectos visuales a `PlantBase.Presentation.cs`, manteniendo el mismo `MonoBehaviour` abstracto y todos los campos serializados en la clase principal.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `PlantBasePresentationPartialMigration` y `PlantBaseStatusEffectsPartialMigration` PASS; `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa pendiente de cierre para este lote.
- Suite Python completa final: **1223/1223 PASS** (`-W error`); `compileall Tools` PASS. El test de ownership pooled sigue verificando el uso de `GetRuntimeObj` en la nueva parte de presentaci?n.


## 155. Extracci?n de inicializaci?n y colocaci?n de PlantBase (26-12-2026)

- Se movieron 9 m?todos de inicializaci?n/placement a `PlantBase.Placement.cs`; se mantiene el mismo `MonoBehaviour` y no se movieron campos serializados. `Frozen` y `MoveToGrid` quedan en la clase principal.
- Se ajust? el helper de validaci?n FrozenEvolution para leer la parte parcial de placement cuando comprueba `InitForPlace` e `InitForAll`.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `PlantBasePlacementPartialMigration`, `PlantBasePresentationPartialMigration` y `PlantBaseStatusEffectsPartialMigration` PASS; `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa final: **1225/1225 PASS** (`-W error`); `compileall Tools` PASS.


## 156. Extracci?n de da?o y muerte de PlantBase (26-12-2026)

- Se trasladaron 11 m?todos de da?o/muerte a `PlantBase.Combat.cs`, manteniendo los m?todos p?blicos/protected/virtual en el mismo `MonoBehaviour` y sin mover campos serializados. `Frozen` y `MoveToGrid` permanecen en la clase principal.
- `PlantDamagePolicyMigration` y su test ahora inspeccionan tambi?n el partial; los c?lculos de da?o ambiental, mareo y overrides siguen PASS.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `PlantDamagePolicyMigration` y `PlantBaseCombatPartialMigration` PASS; `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa final: **1227/1227 PASS** (`-W error`); `compileall Tools` PASS.


## 157. Extracci?n de sincronizaci?n de red de PlantBase (26-12-2026)

- Se movieron siete declaraciones de sincronizaci?n y estado personalizado a `PlantBase.Network.cs`: los dos overloads de `ServerSendSyn`, `OnlineSyn`, `OnlineSynPlant` y setters sincronizados de HP/velocidad/ataque. No se alteraron DTO, c?digos, arrays, autoridad ni serializaci?n.
- `PlantBaseNetworkPartialMigration` valida las siete declaraciones y ambas sobrecargas sobre el tipo compilado.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, validadores de da?o/combat/network PASS y `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa final: **1229/1229 PASS** (`-W error`); `compileall Tools` PASS.


## 158. Extracci?n de presentaci?n/animaci?n de ZombieBase (26-12-2026)

- Se trasladaron 25 declaraciones de presentaci?n y eventos de animaci?n a `ZombieBase.Presentation.cs`, incluidos los dos overloads `SpriteChangeEvent`, sin alterar los m?todos heredados/virtuales ni los campos serializados.
- `ZombieMovementPolicyMigration` y su test inspeccionan la parte parcial para asegurar que el reset de velocidad de animaci?n sigue ocurriendo tras el c?lculo de velocidad.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `ZombieMovementPolicyMigration` y `ZombieBasePresentationPartialMigration` PASS; `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa final: **1231/1231 PASS** (`-W error`); `compileall Tools` PASS.


## 159. Extracci?n de sincronizaci?n de red de ZombieBase (26-12-2026)

- Se movieron siete declaraciones de sincronizaci?n a `ZombieBase.Network.cs`: los dos overloads `ServerSendSyn`, `OnlineSyn`, `OnlineSynZombie` y los setters sincronizados de HP/velocidad/ataque. No se modificaron DTO, c?digos/?ndices, autoridad ni serializaci?n.
- `ZombieBaseNetworkPartialMigration` valida las siete declaraciones y ambas sobrecargas sobre el tipo compilado.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `ZombieDamagePolicyMigration` y `ZombieBaseNetworkPartialMigration` PASS; `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa final: **1233/1233 PASS** (`-W error`); `compileall Tools` PASS.


## 160. Extracci?n de la fachada de contenido personalizado de GameManager (26-12-2026)

- Se movieron 16 declaraciones de rutas y operaciones de contenido personalizado a `GameManager.CustomContent.cs`; `GameManager` mantiene su identidad, campos y firmas p?blicas. El almacenamiento y las transacciones de filesystem siguen delegados a `CustomContentStore`.
- Se actualizaron los validadores/test de `CustomContentStore` y Windows storage para incluir el partial. Se conservan path containment, referencia cruzada, backup/recovery y creaci?n de valores por defecto.
- Unity 2022.3.62f3 batch: Tundra build success, `CompileScripts`, `CustomContentStoreMigration` y `GameManagerCustomContentPartialMigration` PASS; `ProjectAuditRunner` exit 0. No se abri? Unity GUI.
- Suite Python completa final: **1235/1235 PASS** (`-W error`); `compileall Tools` PASS.


## 161. Extraccion de las fachadas de progresion de GameManager (26-12-2026)

- Se agruparon cinco declaraciones en `GameManager.Progress.cs`: desbloqueo de plantas, lookup/carga/guardado de progreso y conteos de la serie seleccionada. `GameManager` mantiene el mismo MonoBehaviour y las API publicas; las reglas siguen delegadas a `PlantUnlockService` y `LevelProgressStore`, y la seleccion a `IMapSeriesSelectionContext`.
- Validacion estatica: 47 tests focalizados PASS; suite Python completa **1237/1237 PASS** (`-W error`); `compileall Tools` PASS.
- Los cinco cuerpos se compararon contra el HEAD anterior: **5/5 identicos**; los otros 28 metodos que permanecen en `GameManager.cs` tambien son identicos. La clase principal se limpio de huecos en blanco dejados por extracciones anteriores.
- Pendiente de validacion compilada local: Unity batch se difiere por 26.8 GB libres en C: (minimo de 30 GB). No se abrio Unity GUI. La validacion Unity se solicitara en GitHub Actions al publicar este lote y se comprobara antes de darlo por verificado.

## 162. Correccion del validador StatsRecorder tras la extraccion de GameManager.Startup (26-12-2026)

- El run GitHub Actions `52024797009` fallo porque `centralize_stats_recording.py` buscaba `StatsRecorder.EnsureStatsCapacity()` solo en `GameManager.cs`, aunque la llamada fue trasladada sin cambios a `GameManager.Startup.cs`. La migracion productiva estaba intacta; el verificador no habia seguido el partial.
- El validador ahora combina todas las fuentes `GameManager*.cs`; pruebas nuevas comprueban la presencia en un partial y el rechazo si falta en todos. Local: 7/7 pruebas PASS y 22 callsites de gameplay confirmados.

## 163. Correccion del grafo de dependencias de Managers tras la extraccion parcial (26-12-2026)

- El run estatico `52027858780` llego al inventario de dependencias y fallo porque el generador filtraba solo los nombres de archivo iguales al tipo; excluia `LVManager.Startup.cs`, `LVManager.Waves.cs` y `SkyManager.Suns.cs`.
- El generador ahora incluye esas partes de Manager y excluye `LVLevels_*`, que contienen definiciones de niveles. Tras agregar `LVManager.GameOver`, el grafo actual registra **474 edges** para los nueve Managers, incluyendo cuatro archivos parciales de manager. Pruebas del reporte 4/4 PASS.
- `audit_static.py` tambien preserva las clasificaciones semanticas existentes de `28-script-migration-catalog.csv` (`area`, `risk_tags`, `refactor_direction`) al regenerar metricas y adjuntos. Se valido el ciclo completo scan -> reportes de escena -> script map: 14/14 y 4/4 PASS.
- Suite Python completa despues de las correcciones: **1239/1239 PASS** (`-W error`); `compileall Tools` y validador StatsRecorder PASS.
- La auditoria Unity remota `52027858833` no compilo: el job fue omitido al no existir el secreto `UNITY_LICENSE`. La validacion C# sigue pendiente; no se abrio Unity GUI.
- Re-ejecucion `52029190401`: static full-project audit y `Reconnect credential store behavior` SUCCESS; se completaron los 55 pasos de auditoria estatica. Run `52029190283` reporta SUCCESS con el job de Unity Editor SKIPPED por falta de `UNITY_LICENSE`; no se considera compilacion C#.

## 164. Extraccion de perfil y persistencia de GameManager (26-12-2026)

- Se movieron 16 fachadas a `GameManager.Profile.cs`: perfil gestionado, migracion Windows legacy, resolucion de rutas, cifrado, carga/cambio de perfil, guardado de UserSave y estadisticas, y forwarding de cartas seleccionadas. Se conserva la misma identidad del MonoBehaviour, campos serializados y firmas publicas.
- Los 16 cuerpos se compararon con HEAD anterior y son identicos; la parte importa `StartScene` para conservar la resolucion de `StartSceneManager` usada por la carga de perfil.
- Se actualizaron validadores y tests de `ProfileStorageService`, `StatsAndAchievementStore`, QuickChat/MoreOption, SeedBank y Windows storage. El nuevo validador Editor comprueba los 16 metodos en el tipo compilado.
- Tambien se actualizaron los validadores Editor de `LevelDisplay` y `StartSceneManager` para inspeccionar el partial correcto.
- Suite Python completa: **1241/1241 PASS** (`-W error`); `compileall Tools`, validador StatsRecorder y auditoria estatica completa PASS (948 scripts, 250 prefabs, 13 escenas; 0 GUID `.meta` faltantes; una colision conocida `SwampStone.cs`).
- GitHub Actions `52031296999` confirmo SUCCESS en los 55 pasos de auditoria estatica y en el test de credenciales. El run Unity `52031296986` no compilo porque el job Editor fue SKIPPED por falta de `UNITY_LICENSE`.

## 165. Extraccion del flujo de fin de nivel de LVManager (26-12-2026)

- Se agruparon cinco metodos en `LVManager.GameOver.cs`: derrota normal, derrota PvP, transicion/animacion de OverPanel y victoria/recompensa. Se conserva la misma identidad de MonoBehaviour, callbacks, firmas publicas y orden de side-effects.
- Los cinco cuerpos son identicos al HEAD anterior; los otros 22 metodos permanecen sin cambios en el archivo principal.
- Se actualizaron los validadores Editor y tests de derrota natural, OverPanel/LogPanel, recompensas y entrada de batalla. El nuevo validador Editor verifica las cinco declaraciones en el tipo compilado.
- Pruebas focalizadas: 59/59 PASS; suite Python completa **1243/1243 PASS** (`-W error`, 66.41 s), `compileall Tools` y validador StatsRecorder PASS. Inventario actualizado: 950 scripts, 250 prefabs, 13 escenas, 0 GUID `.meta` faltantes, 0 filas de catalogo faltantes/obsoletas, una colision conocida `SwampStone.cs` y 474 edges de Managers.
- Unity C# compile sigue pendiente por 26.7 GB libres y falta del secreto remoto `UNITY_LICENSE`; no se abrio Unity GUI.
- Pendiente la compilacion Unity real: 26.7 GB libres localmente (minimo 30 GB) y el job remoto se omite por falta del secreto `UNITY_LICENSE`; no se abrio Unity GUI.

## 166. Extraccion del ciclo de vida/reset de LVManager (26-12-2026)

- Seis metodos de salida/reinicio/reset ahora viven en `LVManager.Lifecycle.cs`, manteniendo la identidad del MonoBehaviour y el orden de limpieza, callbacks, estado de SeedBank, luz global, guardado y transiciones.
- Comparacion contra HEAD previo: 6/6 cuerpos identicos; los otros 16 metodos permanecen identicos en `LVManager.cs`. Sin cambios de escenas, prefabs ni componentes serializados.
- Se actualizaron pruebas y validadores para los consumidores de lifecycle, la clase parcial compilada y el indice/catalogo de scripts. Auditoria estatica en esta etapa: 952 scripts, 0 GUID faltantes/duplicados, 0 filas de catalogo faltantes/obsoletas; 501 edges entre los nueve Managers.
- La compilacion Unity y Play Mode siguen pendientes; no se abrio GUI por debajo del umbral de espacio y falta de `UNITY_LICENSE` remoto.

## 167. Extraccion de callbacks de transicion de inicio de LVManager (26-12-2026)

- Se integraron seis callbacks/helpers de entrada de partida en `LVManager.Startup.cs`, ampliando el partial de 14 a 20 metodos. Se mantiene el mismo MonoBehaviour y las llamadas publicas de UI, animacion y multiplayer.
- Los seis cuerpos se compararon con HEAD previo y son identicos. `SetChoosers` permanece accesible desde el partial de reset/lifecycle. Sin cambios de escenas, prefabs, GUID de componente ni campos serializados.
- Se actualizaron las validaciones de clase parcial compilada y los consumidores de OverPanel/LogPanel/BattleEntry. Auditoria: 952 scripts, 0 GUID faltantes/duplicados, 0 filas de catalogo faltantes/obsoletas; grafo Managers 488 edges.
- Suite Python completa posterior a los cambios: **1245/1245 PASS** (`-W error`, 69.5 s); `compileall Tools` y validador StatsRecorder PASS.

## 168. Extraccion de fachadas de consulta espacial de ZombieManager (26-12-2026)

- Nueve declaraciones de consulta espacial se agruparon en `ZombieManager.SpatialQueries.cs`, manteniendo la identidad del MonoBehaviour, las colecciones activas/hipnotizadas y todos los overloads publicos.
- Los nueve cuerpos son identicos al HEAD previo. La logica de filtros/distancias sigue en `ZombieSpatialQueryService`; el partial solo conserva los wrappers y la resolucion del mapa actual.
- El validador Editor comprueba la parte, el tipo compilado y las cantidades exactas de overloads. Se actualizo el grafo para agrupar este archivo bajo ZombieManager.
- Auditoria: 953 scripts, 0 GUID `.meta` faltantes/duplicados, 0 filas de catalogo faltantes/obsoletas; 490 edges entre los nueve Managers. Tests focalizados de query, catalogo, factory, registry y network PASS.
- Unity Editor/Play Mode no se abrieron; se reservan para el cierre completo.

## 171. Extraccion de display/performance settings de SetPanel (26-12-2026)

- Dieciocho metodos y dos propiedades de resolucion se agruparon en `SetPanel.DisplaySettings.cs`, manteniendo la identidad del MonoBehaviour y el estado/campos existentes en el componente original.
- Los cuerpos de los metodos son identicos al HEAD previo. Se preservaron las 31 llamadas persistentes de `GameplayUI.unity` y los flujos de fullscreen, resolucion, render scale mobile, frame rate, VSync y maximo rendimiento.
- Los validadores Editor y pruebas de GameSettingsStore, MobileDisplay, FrameRateCatalog, DisplayResolutionOptionsCatalog, FPS y SetPanel se actualizaron para la clase parcial.
- `audit_static.py` reconoce metodos en partials como miembros del componente principal: UnityEvent target resolution ahora reporta **0/186** metodos faltantes (antes 7 falsos negativos por el corte de archivos). Inventario: 958 scripts, 0 GUID duplicados/faltantes, 0 filas de catalogo faltantes/obsoletas.
- Suite Python completa posterior a esta extraccion: **1251/1251 PASS** (`-W error`, 69.85 s); `compileall Tools` y validador StatsRecorder PASS.
- Unity Editor/Play Mode siguen pendientes del cierre total.

## 172. Extraccion de navegacion y opciones de SetPanel (26-12-2026)

- Dieciseis metodos de navegacion/opciones y `AllMoreOptionPage` se agruparon en `SetPanel.MoreOptions.cs`, manteniendo el mismo componente y el proveedor `IMoreOptionPresentation`.
- Los 16 cuerpos se compararon con HEAD previo y son identicos. Se preservan los callbacks publicos de UI y el acceso a GlobalLight, SeedBank, PlayerManager y SkyManager.
- Se actualizaron validadores Editor y pruebas de MoreOptionPresentation, SetPanel, GlobalLight, SeedBank y StatsManager. La auditoria de partials sigue resolviendo los eventos contra el GUID del script principal.
- Inventario: 960 scripts, 0 GUID `.meta` faltantes/duplicados, 0 filas de catalogo faltantes/obsoletas y 0/186 UnityEvents sin metodo.
- Suite Python completa posterior a esta extraccion: **1253/1253 PASS** (`-W error`, 65.5 s); `compileall Tools` y validador StatsRecorder PASS.
- Unity Editor/Play Mode siguen pendientes del cierre total.

## 169. Extraccion de orquestacion de spawn de ZombieManager (26-12-2026)

- Diecinueve declaraciones de spawn se agruparon en `ZombieManager.Spawning.cs`, conservando el mismo MonoBehaviour y todas las firmas/overloads publicos, privados y callbacks de animacion.
- Los 19 cuerpos son identicos al HEAD previo. Se preservan la secuencia de pooling, `RuntimeObjectsRoot`, inicializacion, entrada al agua, transformaciones PvP, IDs reservados de Bungee compuesto y handoff de paquetes.
- Se actualizaron validadores Editor de factory/network y el chequeo de parenting, ademas de pruebas de pooling, factory, network y el grafo de dependencias.
- Auditoria: 954 scripts, 0 GUID `.meta` faltantes/duplicados, 0 filas de catalogo faltantes/obsoletas; grafo de los nueve Managers 502 edges. Tests focalizados PASS.
- Unity Editor/Play Mode siguen pendientes hasta el cierre total.

## 170. Extraccion de lifecycle y eventos de muerte de ZombieManager (26-12-2026)

- Doce metodos de lifecycle/death-events se agruparon en `ZombieManager.Lifecycle.cs`; el archivo principal conserva singleton, callbacks Unity, colecciones y propiedad del registro activo/hipnotizado.
- Los 12 cuerpos son identicos al HEAD previo. Se mantienen la secuencia de limpieza, settlement, callback de nivel, eventos de mapa y temporizacion de coroutine.
- Se agrego un validador Editor para fuente y tipo compilado, y se actualizo la prueba de finalizacion IZombie/SeedBank y el inventario de partials.
- Auditoria: 956 scripts, 0 GUID `.meta` faltantes/duplicados, 0 filas de catalogo faltantes/obsoletas; grafo Managers 505 edges. Tests focalizados PASS.
- Unity Editor/Play Mode no se abrieron; se reservan para el cierre completo.
- Unity Editor/Play Mode siguen pendientes hasta terminar la refactorizacion; no se abrio GUI.


## 173. UIManager provider-resolution partial (2026-12-28)

Se movieron los 13 metodos `Resolve*Presentation`/`ResolveSetPanel` a `UIManager.PresentationResolution.cs`, conservando el tipo parcial original, campos serializados, singleton y orden de `Awake`. Los cuerpos se compararon exactamente. Validacion: suite Python 1291/1291 y Unity 2022.3.62f3 batch exit 0; `UIManagerPartialMigration` PASS. No se modificaron escenas ni prefabs.

## 174. SetPanel battle-flow callbacks partial (2026-12-28)

Se separaron los seis callbacks de flujo de batalla/pausa/confirmacion en `SetPanel.BattleFlow.cs`, manteniendo la autoridad de juego, el componente original y los eventos persistentes. Validacion batch y pruebas de contrato del componente.

## 175. SetPanel quick-chat actions partial (2026-12-28)

Se movieron seis acciones de chat rapido a `SetPanel.QuickChat.cs`; se conservaron estado, throttling, dispatch, bridges de presentacion y los 31 UnityEvents del controlador. Suite Python 1299/1299 y Unity batch exit 0; `SetPanelQuickChatPartialMigration` PASS.

## 176. SetPanel settings-actions partial (2026-12-28)

Se movieron cinco helpers de sonido, activacion, checkbox y volumen a `SetPanel.SettingsActions.cs`, incluidos los dos overloads de `SetActive` y el callback publico `VolumeChange`. Se conservaron `SaveInit`, `Awake`, `Start` y el componente. Suite Python 1303/1303 y Unity batch exit 0; `SetPanelSettingsActionsPartialMigration` PASS.

## 177. GuestPlayerManager auto-assignment partial (2026-12-28)

Se movieron ocho metodos de asignacion automatica de teclado/gamepad a `GuestPlayerManager.AutoAssignment.cs`, manteniendo bindings, estado de slots, prioridad de entrada y `BuildPlayers`. Suite Python 1307/1307 y Unity batch exit 0; `GuestPlayerManagerAutoAssignmentPartialMigration` PASS.

## 178. GuestPlayerManager placement and collection partials (2026-12-28)

Se movieron `OnPlayerConfirm` y `PlaceGuestPlant` a `GuestPlayerManager.Placement.cs`, y `CollectObjectsForPlayer` a `GuestPlayerManager.Collection.cs`. Se conservaron el contexto SeedBank, imitater, conveyor, consulta `OverlapSphereNonAlloc`, politica de triggers y limpieza del buffer. Suite Python 1313/1313 y Unity batch exit 0; `GuestPlayerManagerGameplayPartialsMigration` PASS.

## 179. GuestPlayerManager slot configuration and roster partials (2026-12-28)

Se movieron 14 metodos de configuracion de slots a `GuestPlayerManager.SlotConfiguration.cs` y tres metodos de roster a `GuestPlayerManager.PlayerRoster.cs`. Se conservaron los defaults serializados, firmas publicas, callbacks, identidad del componente y orden de reconstruccion. Suite Python 1319/1319 y Unity batch exit 0; `GuestPlayerManagerRosterPartialsMigration` PASS.

## 180. ChatInput command-handler partials (2026-12-28)

Se movieron 15 handlers de gameplay a `ChatInput.GameplayCommands.cs` y los dos handlers de mensajes privados/kick a `ChatInput.MultiplayerCommands.cs`. Se conservaron el dispatch del parser, error boundary, transporte, contexto SeedBank, permisos y routing server/client. Suite Python 1325/1325 y Unity batch exit 0; `ChatInputCommandPartialsMigration` PASS.

## 181. BattlePlayerList presentation partial (2026-12-28)

- Se movieron las responsabilidades de presentacion de `BattlePlayerList` a `BattlePlayerList.Presentation.cs`, conservando el mismo MonoBehaviour, campos serializados y API publica. El validador Editor comprueba 17 firmas compiladas; las pruebas verifican los cuerpos extraidos contra el origen previo.
- Suite Python completa: 1345/1345 PASS; Unity Batch exit 0; la copia funcional aislada paso 55/55 EditMode. Sin cambios de escenas ni prefabs. Commit `0589e14c`.

## 182. OnlineNetworkServer UDP discovery partial (2026-12-28)

- Se movieron `StartDiscovery`, `DiscoveryLoop`, `EscapeJson` y `StopDiscovery` a `OnlineNetworkServer.Discovery.cs`. El socket, hilo y puntos de entrada permanecen en el mismo componente; no se cambio el protocolo UDP ni el transporte LAN/Relay.
- `OnlineNetworkServerDiscoveryPartialMigration` valida el tipo compilado. La validacion batch del bloque 181/182 termino exit 0 y EditMode aislado 55/55 PASS. Commit `0589e14c`.

## 183. OnlineNetworkServer outbound-message API partial (2026-12-28)

- Se movieron 43 metodos publicos de envio server-to-client a `OnlineNetworkServer.OutboundMessages.cs`, conservando el mismo `OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands`. Se preservaron firmas, IDs, DTOs, client targeting, host loopback y entrega privada de reconnect tokens.
- El bloque extraido coincide byte-por-byte con HEAD previo (SHA-256 `c0327706d72f439533ea6a002701d2de5469de5364eff6c63d3a6463b72196db`). El validador Editor confirma las 43 firmas compiladas.
- Suite Python 1351/1351 PASS; auditoria 1026 scripts, 7166 metas, 0 GUID duplicados, 0 AnimationEvent candidatos sin metodo y 0 UnityEvents sin metodo. Unity Batch exit 0 y EditMode aislado 55/55 PASS.
- Commit `ec8e1207`. `OnlineNetworkServer.cs` aun conserva 2827 lineas y otros dominios pendientes; esto no cierra la refactorizacion integral.

## 184. OnlineNetworkServer gameplay-message handlers partial (28-12-2026)

- Se movieron 11 handlers privados de gameplay (`ProcessGameMessage`, colocacion autoritativa de plantas/zombis, herramientas, chat y seleccion de cartas) a `OnlineNetworkServer.GameplayMessages.cs`, manteniendo el mismo `OnlineNetworkServer : NetworkBehaviour` y todas las firmas privadas.
- Los cuerpos extraidos se verifican con hash; se conserva el orden de validacion, ownership autenticado, coordenadas finitas, confirmacion de placement, cooldowns, chat y handoff a los managers. No se modificaron IDs, DTO, serializacion ni transporte.
- Suite Python completa: **1358/1358 PASS**; Unity 2022.3.62f3 batch exit 0; `OnlineNetworkServerGameplayMessagesPartialMigration` PASS. Commit `8ad5012b`.

## 185. OnlineNetworkServer ingress/authentication partial (28-12-2026)

- Se movieron `HandleClientMessage`, `ConsumeMessageRate`, `HandleConnectionMessage` y `ValidatePlayer` a `OnlineNetworkServer.Ingress.cs`. El mismo componente conserva callbacks/transportes NGO, UDP y Relay, roster, lifecycle y token store.
- Se preservan limites, orden de dispatch, protocol-version gate, validacion de nombre/contraseña y compuerta de token de reconexion. El validador Editor confirma las cuatro firmas privadas compiladas en el componente original.
- Suite Python completa: **1364/1364 PASS**; Unity Batch exit 0; `OnlineNetworkServerIngressPartialMigration` PASS. Commit `5f9668ef`.

## 186. NetworkMessageRateService extrae el estado de rate limits (28-12-2026)

- Se creo `NetworkMessageRateService`, servicio C# puro sin dependencia de Unity, que posee ventanas fijas independientes por cliente y canal (`Connection`, `Game`, `Chat`, `Tool`, `Item`). `OnlineNetworkServer` conserva una fachada fina que suministra `Time.unscaledTime`.
- Se conservaron exactamente los limites: conexion 30/10 s, juego 90/1 s, chat 8/10 s, herramienta 6/1 s e item 6/1 s. Se mantiene refill en el limite exacto, reset ante retroceso de reloj, rechazo antes de incrementar y limpieza de todos los canales al desconectar/reiniciar.
- `NetworkMessageRateServiceMigration` ejecuta pruebas C# de canales independientes, clientes, limites temporales, rollback, `RemoveClient` y `Clear`; el validador queda registrado en `ProjectAuditRunner`.
- Suite Python completa: **1371/1371 PASS** con `-W error`; `compileall Tools`: PASS. Auditoria estatica: **1032 scripts**, 7172 archivos `.meta`, 0 GUID faltantes/duplicados y 0 filas faltantes/obsoletas de catalogo/script map. Se mantiene la colision conocida `SwampStone.cs` en dos rutas.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0; `NetworkMessageRateServiceMigration`, los cuatro validadores parciales del servidor y `[PvZ Audit] Completed` PASS. Log: `AuditReports/UnityEditor/2026-12-28-network-rate-service-batch-final.log`.
- No se modificaron escenas, prefabs, UnityEvents ni partidas. Este bloque extrae RateLimitService, pero ServerMessageRouter, PlayerAuthenticator, AuthoritativePlant/ZombieHandlers y ReconnectService siguen pendientes; no se declara completa la refactorizacion de red ni la refactorizacion integral.


## 187. PlayerAuthenticator pure service (28-12-2026)

- Se extrajo la politica de autenticacion de jugadores de `OnlineNetworkServer.Ingress.cs` a `PlayerAuthenticator.TryValidate`, servicio C# puro sin `UnityEngine`, `GameManager` ni `LVManager`. El servidor conserva el adapter `ValidatePlayer`, entrega estado por parametros/delegates y mantiene el envio de errores por su API de red.
- Se conserva el orden de validacion: null/availability de GameManager, version, rango de protocolo, nombre/control chars, colisiones host/players/clientes, rama de reconexion con token, password ordinal, capacidad, partida iniciada, save local y permisos de comandos. Los delegates de estado Unity se evaluan de forma diferida en el punto original de cada guard.
- `PlayerAuthenticatorMigration` comprueba la composicion compilada y ejecuta casos C# para null/GameManager, version/protocolo, identidad, exclusion del mismo cliente, token valido/invalido, password, capacidad, partida/save/comandos y orden de evaluacion.
- Suite Python completa: **1379/1379 PASS** con `-W error` (139.539 s); `compileall Tools`: PASS. Auditoria estatica: **1034 scripts**, 7174 `.meta`, 0 GUID duplicados, 0 filas faltantes/obsoletas de catalogo/script map; 111 GUID no-built-in unicos siguen sin resolver dentro de Assets (inventario existente, no se borraron ni sustituyeron).
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0; `PlayerAuthenticatorMigration` y `NetworkMessageRateServiceMigration` PASS, junto con los cuatro validadores parciales del servidor; `[PvZ Audit] Completed`. Log: `AuditReports/UnityEditor/2026-12-28-player-authenticator-batch.log`.
- No se modificaron escenas, prefabs, UnityEvents ni partidas. Quedan pendientes `ServerMessageRouter`, servicios de handlers autoritativos y `ReconnectService`; por tanto la refactorizacion de red y la integral siguen abiertas.


## 188. ServerMessageRouter pure envelope routing service (28-12-2026)

- Se extrajo el despacho de categorias de mensaje a `ServerMessageRouter.TryRoute`: connection=0, gameplay=1 y chat=2. El servicio es C# puro; `OnlineNetworkServer` conserva los handlers, los callbacks y las fronteras de excepcion.
- Se preservo el orden: connection se limita y enruta antes de buscar un jugador; gameplay/chat requieren jugador autenticado; gameplay se limita antes de ejecutar el handler; chat conserva el limite de bytes y su rate limit antes del handler. Las categorias desconocidas y rutas sin identidad/handler fallan cerradas.
- `ServerMessageRouterMigration` valida el tipo compilado y ejecuta callbacks reales para las tres categorias, identidad, payload, clientId, rutas desconocidas y rutas no autenticadas. Valida tambien el orden de guardas del ingress.
- Suite Python completa: **1386/1386 PASS** con `-W error` (150.482 s); `compileall Tools`: PASS. Auditoria estatica: **1036 scripts**, 7176 `.meta`, 0 GUID faltantes/duplicados y 0 filas faltantes/obsoletas del catalogo/script map; 111 GUID no-built-in unicos siguen sin resolver y se conservan.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0; `ServerMessageRouterMigration`, `PlayerAuthenticatorMigration`, `NetworkMessageRateServiceMigration`, Discovery/Outbound/Gameplay/Ingress y `[PvZ Audit] Completed` PASS. Log: `AuditReports/UnityEditor/2026-12-28-server-message-router-batch.log`.
- No se modificaron escenas, prefabs, UnityEvents ni partidas. Permanecen pendientes los handlers autoritativos como servicios y `ReconnectService`; la refactorizacion de red y la integral siguen abiertas.


## 189. ReconnectService player-facing credential orchestration (28-12-2026)

- Se creo `ReconnectService` como capa pura de orquestacion sobre el `ReconnectCredentialStore` hash-only ya existente. El servidor ya no posee ni invoca directamente el store; conserva wrappers privados de compatibilidad y el ciclo de vida de la lista de jugadores.
- El servicio mapea `PlayerInfo.Name`, `AuthProtocolVersion` y `ReconnectToken` a la credencial, y centraliza issue, expiry, validation, consume/rotation, remove y clear. Se mantiene el reloj `Time.realtimeSinceStartup`, protocolo actual, ventana de desconexion de 300 s y rotacion single-use.
- Los wrappers del servidor conservan los catch/log de `CryptographicException`, `PlatformNotSupportedException` e `InvalidOperationException`; el cleanup de disconnect y reset se delega al servicio. No se cambiaron mensajes wire ni el flujo de reconexion.
- Suite Python completa: **1393/1393 PASS** con `-W error` (102.623 s); `compileall Tools`: PASS. Auditoria estatica: **1038 scripts**, 7178 `.meta`, 0 GUID faltantes/duplicados y 0 filas faltantes/obsoletas; 111 GUID no-built-in unicos sin resolver permanecen inventariados.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0; `ReconnectServiceMigration`, `ServerMessageRouterMigration`, `PlayerAuthenticatorMigration`, `NetworkMessageRateServiceMigration`, Discovery/Outbound/Gameplay/Ingress y `[PvZ Audit] Completed` PASS. Log: `AuditReports/UnityEditor/2026-12-28-reconnect-service-batch.log`.
- No se modificaron escenas, prefabs, UnityEvents ni partidas. Permanecen pendientes los servicios de handlers autoritativos de plantas/zombis; la refactorizacion integral no se declara terminada.

## 202. ClientMessageRouter pure wire-category resolution (28-12-2026)

- `ClientMessageRouter.TryResolve` convierte las categorias wire 0-4 en `ClientMessageRoute` tipado; no depende de Unity ni de transporte. `OnlineNetworkClient.ProcessMessage` mantiene los cinco handlers y la frontera catch/log para payloads malformados. Los bytes desconocidos siguen sin ejecutar handlers.
- Se preservan los valores de categoria Connection=0, Gameplay=1, Spawn=2, World=3 y Command=4; no cambian subtipos, DTO, serializacion JSON, named message, NGO/UDP/Relay ni autenticacion.
- `ClientMessageRouterMigration` valida los 256 bytes posibles y el dispatch de los cinco handlers compilados. Suite Python completa **1458/1458 PASS** con `-W error`; `compileall Tools` PASS. Auditoria: 1064 scripts, 7204 `.meta`, 0 GUID duplicados y 0 filas faltantes/obsoletas de catalogo/script map.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0; `[ClientMessageRouterMigration] PASS`, `[OnlineNetworkClientGameplayMessagesPartialMigration] PASS` y `[PvZ Audit] Completed`. Log: `AuditReports/UnityEditor/2026-12-28-client-message-router-batch.log`.
- No se modificaron escenas, prefabs, DTO, datos guardados ni transporte. Quedan inventariados 111 GUID no-built-in sin resolver (incluidos los dos SwfClipAsset originales no recuperables del historial local); no se fabricaron sustitutos.

## 203. CameraScrollPolicy pure input policy (28-12-2026)

- `CameraScrollPolicy` owns pure mouse-wheel/mobile one-finger drag interpretation and scroll-target clamping. `CameraControl` keeps Unity input acquisition, SmoothDamp movement, coroutine/shake lifecycle and map-focus ownership.
- Preserved mobile single-touch begin/move/end/cancel, original 0.002 drag scale, desktop wheel fallback and target range -65..-42. No serialized fields, scene/prefab hierarchy or camera GameObject identity changed.
- `CameraScrollPolicyMigration` exercises desktop, multi-touch, drag lifecycle, consecutive movement and clamp boundaries through compiled C#. Python suite **1463/1463 PASS** with `-W error`; `compileall Tools` PASS; static audit 1066 scripts, 7206 `.meta`, zero duplicate GUIDs and zero missing/stale catalog or script-map rows.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: final retry exit 0; `[CameraScrollPolicyMigration] PASS`, `[ClientMessageRouterMigration] PASS` and `[PvZ Audit] Completed`. The first attempt exposed an incorrect test expectation outside the clamp; the assertion was corrected and the complete batch rerun successfully. Final log: `AuditReports/UnityEditor/2026-12-28-camera-scroll-policy-batch-retry.log`.

## 204. FadeEffectPresentation inactive-safe ownership (28-12-2026)

- Removed the `FadeEffPanel.Instance` singleton. The existing component implements `IFadeEffectPresentation`; `UIManager` resolves the unique provider with `GetComponentsInChildren<MonoBehaviour>(true)`, including the existing inactive Canvas child.
- The view activates only when a fade begins and deactivates after its coroutine completes. The original `GameplayUI` GameObject remains inactive at startup and retains its Image/component identity. `GoOtherMap` and `LVManager.Waves` use the presentation capability with null-safe access.
- Regenerated exact scene/component dependency reports; the nine-manager dependency graph now has 511 edges (two fewer concrete FadeEffPanel references). Python suite **1469/1469 PASS** with `-W error`; `compileall Tools` PASS; static audit 1068 scripts, 7208 `.meta`, zero duplicate GUIDs and zero missing/stale catalog/script-map rows.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0; `[FadeEffectPresentationMigration] PASS`, `[CameraScrollPolicyMigration] PASS`, `[ClientMessageRouterMigration] PASS` and `[PvZ Audit] Completed`. The validator opened GameplayUI additively, verified the inactive provider and original Image, and closed the scene without saving. Log: `AuditReports/UnityEditor/2026-12-28-fade-effect-presentation-batch.log`.

## 205. Intentional empty Animator default states (28-12-2026)

- The six `m_Motion: {fileID: 0}` nodes are all default `New State` nodes, not missing animation assets. `BackYardLeaf` and `FrontYardLeaf` have outgoing transitions; `Cage`, `ScaredyShroom`, `SlotMachine` and `Squash` enter their clip-backed states through explicit code calls. `EmptyAnimatorDefaultStateMigration` validates all six controllers, the default state, retained motions and the appropriate transition/direct-call entry point. No AnimatorController or AnimationClip was modified.
- Python suite **1474/1474 PASS** with `-W error`; `compileall Tools` PASS. Static audit: 1069 scripts, 7209 `.meta`, zero duplicate GUIDs, zero missing/stale catalog/script-map rows, zero AnimationEvent/UnityEvent unresolved method candidates.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: final retry exit 0; `[EmptyAnimatorDefaultStateMigration] PASS`, `[FadeEffectPresentationMigration] PASS` and `[PvZ Audit] Completed`. The first validator attempt incorrectly required an outgoing transition from the Cage default state; its explicit `Animator.Play("CageSplit")` entry was then verified and the complete batch passed. Log: `AuditReports/UnityEditor/2026-12-28-empty-animator-default-states-retry.log`.
- Isolated Unity test suite: **55/55 PASS**, 0 failed, 0 skipped. This includes the real-level plant/projectile/combat test, wave/big-wave progression, mower defeat/restart, Boot/GameplayWorld scene readiness and Canvas geometry, plus chat-history and OutChat PlayMode presentation smoke tests. The suite ran in a disposable Git worktree with separate `PavoAuditSandbox/CanvasReadiness` company/product identity and no `saves`/`custom`; the worktree was removed afterwards and main-project data remained intact.
- Two original FTRuntime.SwfClip references remain unavailable in the local Git history; no substitute assets were invented. Broader gameplay parity, LAN/Relay end-to-end validation, Windows Player build and visual parity remain pending. The test log contains 54 shader fallback warnings across 20 unique shader names; fallback shader files are present in package cache, so this is recorded for target-build/TV investigation rather than treated as a test failure.
