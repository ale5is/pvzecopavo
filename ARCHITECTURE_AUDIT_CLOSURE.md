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

El workflow está ampliado para compilar el analizador, recorrer el árbol completo y exigir que existan los informes 01–26. La ejecución corregida terminó correctamente: [run 49034940936](https://github.com/ale5is/pvzecopavo/actions/runs/49034940936), con el artefacto [pvz-static-full-project-audit, ID 16642406865](https://github.com/ale5is/pvzecopavo/actions/runs/49034940936/artifacts/16642406865). El job validó la existencia de los 26 informes y subió el artefacto. Los conteos detallados de los informes nuevos se imprimen en el run de seguimiento que añade la salida explícita al log.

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
