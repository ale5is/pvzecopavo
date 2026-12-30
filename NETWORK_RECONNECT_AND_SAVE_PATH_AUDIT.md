# Auditoría de reconexión, versionado de protocolo y rutas de guardado Windows

Fecha: 13-12-2026
Repositorio: `ale5is/pvzecopavo`
Rama: `refactor/architecture-audit`
HEAD de entrada: `054aad1091980b102c75b7eadd98b0dcb5581fcf`

Esta nota audita la implementación que ya existe en la rama para `LoadLVBag`, `PlayerInfo`, los routers NGO y `GameManager`. Durante esta revisión no se modificaron esos flujos. Las pruebas Python actuales son comprobaciones estáticas de fuente; la compatibilidad real requiere EditMode/PlayMode y pruebas de archivos en disco.

## 1. VersionCode: consumidores y semántica actual

La búsqueda completa de `VersionCode` encontró estos consumidores:

| Archivo / sitio | Uso |
|---|---|
| `Assets/Scripts/00_Core/GameManager.cs:16` | Valor de juego actual: `"0.7"` |
| `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs:425` | El cliente incluye `GameManager.VersionCode` en `PlayerInfo` al conectar |
| `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs:237` | El host crea su `PlayerInfo` con el mismo valor |
| `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs:957-965` | El servidor exige igualdad estricta con su versión antes de aceptar la conexión |
| `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs:330-332,538-549` | Discovery UDP publica el valor como metadato de versión |
| `Assets/Scripts/00_Core/GameManager.cs:1170-1171` | Se escribe `LocalPlayerSave.VersionCode` antes de guardar |
| `Assets/Scripts/03_Multiplayer/Messages/PlayerInfo.cs:22` | Campo nuevo `AuthProtocolVersion` |
| `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs:430` | El cliente nuevo envía `AuthProtocolVersion = 1` |
| `Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs:2622` | El servidor exige protocolo 1 únicamente al validar una reconexión |

`VersionCode` sigue siendo una etiqueta de build (`0.7`) y el servidor exige igualdad estricta en el handshake normal. `UserSave.VersionCode` se escribe, pero no se encontró un consumidor que lo use para migrar o bloquear un save antiguo. `AuthProtocolVersion` existe, pero el servidor solo lo comprueba dentro de `HasValidReconnectToken`; un cliente antiguo con `AuthProtocolVersion=0` todavía puede pasar el handshake normal si su `VersionCode` coincide. Se mezclan así versión de juego, protocolo de reconexión y esquema de guardado. Deben tener gates separados.

## 2. Flujo actual de PlayerInfo y reconexión

`PlayerInfo` (`Assets/Scripts/03_Multiplayer/Messages/PlayerInfo.cs:5-24`) contiene los campos originales y añade `AuthProtocolVersion` y `ReconnectToken`. El cliente los envía después de conectar NGO (`OnlineNetworkClient.cs:423-437`). El servidor valida la identidad en `OnlineNetworkServer.cs:965-1097`.

El handshake normal exige versión idéntica, nombre no vacío de hasta 64 caracteres sin controles, ausencia de nombre duplicado, contraseña correcta, capacidad disponible (máximo de tres jugadores), lobby sin partida iniciada y coincidencia de `CmdEnable`. La ruta de reconexión se evalúa antes de la contraseña, capacidad, fase de lobby y paridad de comandos. Esto permite a un jugador ya autorizado volver a una partida activa; esa excepción debe mantenerse limitada a una identidad que el servidor ya haya puesto en la lista de espera.

La implementación actual genera 32 bytes con `RandomNumberGenerator`, los codifica Base64URL y conserva solo SHA-256 en `reconnectTokens` (`OnlineNetworkServer.cs:2560-2593`). El token vence a los 300 segundos (`OnlineNetworkServer.cs:31-32,2577-2581`) y se compara con un bucle de tiempo constante (`2595-2604`). `LoadLv` clona el `LoadLVBag`, pone `ReCntCode=0`, emite un token por jugador y lo entrega por `SendJsonToClient` (`2753-2783`). El cliente guarda el token recibido (`OnlineNetworkClient.cs:794-805`) y lo devuelve con `AuthProtocolVersion=1` en `PlayerInfo`.

La lista `reConnectPlayer` sigue siendo una condición necesaria (`CanReConnect`, `OnlineNetworkServer.cs:3139-3145`). Tras validar el token, `TryConsumeReconnectToken` lo elimina y emite otro; el servidor entrega el nuevo token en el mensaje privado `OnlinePlayerInfo` (`1107-1132`, `2645-2655`). Los broadcasts de listas usan `CreatePublicPlayerInfo`, que limpia Password y ReCntCode, y no incluyen credenciales en `players` (`2529-2557`). `GiveUpReConnect` llama `RemoveDone` para cada jugador, y `RemoveDone` elimina su token; `ClearServerState` limpia el diccionario completo (`255-282`, `2490-2497`, `3147-3155`).

La implementación mejora sustancialmente la entropía, el almacenamiento server-side y la protección contra replay. Aún quedan estos riesgos:

- **Expiración demasiado corta:** 300 segundos se cuentan desde `LoadLv`, que se llama al iniciar una partida (`LVManager.cs:701-712`), reiniciarla (`1328-1334`) o salir (`1295-1301`). No hay refresh periódico durante una partida larga. Tras cinco minutos desde el último `LoadLv`, una desconexión válida ya no puede reconectar aunque el jugador siga en la lista de espera.
- El diccionario se indexa por nombre visible (`reconnectTokens[playerName]`), no por un ID de sesión aleatorio. La lista de espera y el rechazo de nombres duplicados reducen colisiones, pero una identidad inmutable asociada al token sería más sólida.
- `TryConsumeReconnectToken` elimina el token vigente antes de pedir el nuevo (`2651-2655`). Si la generación criptográfica falla, el token anterior ya se perdió y el jugador puede quedar en la lista sin credencial válida.
- El campo `ReCntCode` se conserva para que un cliente nuevo pueda hablar con un servidor antiguo, pero el servidor nuevo siempre lo envía en cero (`2774`). Por tanto, un cliente antiguo puede entrar si el `VersionCode` coincide, pero no podrá reconectar con un servidor nuevo. El servidor no rechaza explícitamente `AuthProtocolVersion=0` en el handshake normal.
- `LoadLVBag` y `PlayerInfo` llevan la credencial en el payload normal de NGO. El hash en servidor no protege el token ni `Password` durante el transporte.

### Transporte y exposición de secretos

El host/cliente LAN usa `UnityTransport.SetConnectionData` (`OnlineNetworkServer.cs:350-353`, `OnlineNetworkClient.cs:165-168`) sin configurar certificados ni una etapa de cifrado. Relay usa `RelayConnectionType = "udp"` (`OnlineNetworkServer.cs:30,435-438`, cliente `329-332`). En UTP 1.5.0, `RelayServerData(Allocation, connectionType)` toma `IsSecure` del endpoint; `udp` no selecciona el endpoint DTLS, mientras que `dtls` es el endpoint seguro. La implementación actual no solicita DTLS.

Así, el hash SHA-256 protege el token almacenado en memoria del servidor, pero el token bearer y la contraseña de `PlayerInfo.Password` viajan en el payload de aplicación sin cifrado configurado por el proyecto. Para Relay debe seleccionarse y probarse `dtls`; para LAN directa hace falta una capa autenticada/cifrada compatible con la versión de UTP/NGO instalada o un protocolo de challenge-response que no envíe la contraseña reutilizable. Un challenge-response por sí solo no cifra el token de reconexión: también necesita canal seguro o un esquema de prueba de posesión ligado a nonces.

La limitación principal no es solo la entropía: el token debe representar una autorización temporal emitida por el servidor para una plaza de reconexión pendiente, no una contraseña persistente asociada al nombre.

## 3. Evolución compatible del protocolo

Los campos nuevos ya están añadidos. La compatibilidad efectiva actual es asimétrica: cliente nuevo → servidor antiguo puede seguir usando `ReCntCode`; cliente antiguo → servidor nuevo puede completar el handshake normal si `VersionCode` coincide, pero no obtiene una credencial de reconexión válida porque el servidor nuevo emite `ReCntCode=0` y exige protocolo 1 para reconectar. Hay que decidir explícitamente entre dos políticas:

1. **Compatibilidad estricta:** comprobar `AuthProtocolVersion` durante el handshake normal y rechazar protocolos no soportados con un mensaje explícito. Mantener `VersionCode` como versión del juego y no permitir que dos builds distintos con `0.7` se traten como el mismo protocolo.
2. **Compatibilidad legacy temporal:** si se necesita aceptar clientes antiguos, emitir también un `ReCntCode` legado por jugador y aceptar ese campo solo cuando `AuthProtocolVersion==0`, el nombre siga en `reConnectPlayer`, la cuota de intentos esté limitada y la ventana legacy esté documentada. No degradar silenciosamente un peer nuevo a legacy.
3. Mantener el token v1 de 256 bits, hash SHA-256 en servidor, comparación de tiempo constante, rotación de un solo uso e invalidación en salida voluntaria, kick, GiveUp, fin de partida y cierre.
4. Cambiar la expiración de cinco minutos por una política que cubra la duración real de la sesión: token válido mientras el jugador esté en la lista de reconexión y el servidor conserve la partida, con un máximo de sesión razonable; o refresh autenticado y confirmado mientras siga conectado. No expirar el token cinco minutos después de iniciar una partida que puede durar mucho más.
5. Crear el nuevo token antes de sustituir el anterior y confirmar la nueva credencial antes de consumir definitivamente la antigua, para que un fallo de RNG no deje al jugador sin token.
6. Vincular el token a un ID aleatorio de sesión y un ID de jugador, además del nombre visible. Mantener la identidad de red derivada de `clientId` y no del payload.
7. Seleccionar DTLS para Relay y diseñar cifrado autenticado para conexión LAN directa. No registrar tokens ni contraseñas.

La igualdad estricta de `VersionCode` protege el build, pero no sustituye el gate de `AuthProtocolVersion`. La ruta de reconexión sigue saltándose contraseña, capacidad y fase de lobby solo después de comprobar que el jugador está en la lista y su token es válido; conservar ese orden de autoridad.

## 4. Validación de LoadLVBag antes de cambiar el estado de partida

El productor es `LVManager.CreateLoadLVBag` (`Assets/Scripts/01_Gameplay/World/LVManager.cs:1196-1224` y líneas siguientes para splits/modos especiales). El servidor emite `LoadLVBag` desde `OnlineNetworkServer.LoadLv`. El cliente asigna primero `ReCntCode` y después despacha `LoadType` (`OnlineNetworkClient.cs:782-820`).

`LVManager.StartLv` valida estructura y cardinalidad del payload en `LVManager.cs:432-580`; `LV.ClientLoadLv` repite parte de las comprobaciones (`LV.cs:311-345`). Entre las invariantes observadas están listas de jugadores/cartas no nulas y alineadas, al menos cuatro `BoolTypes`, arrays de mapas/zombis disponibles, cantidad de splits coherente con mapas (con excepción explícita para modos especiales), longitudes de split no negativas y dentro del rango, y suma de splits igual a la cantidad de zombies.

Riesgo de orden: `LVManager.StartGame` cambia UI/estado y arranca la coroutine antes de que `StartLv` ejecute toda la validación profunda. Un payload malformado puede iniciar una transición parcial antes de ser rechazado. La solución es extraer una validación pura `TryValidateLoadLVBag` que no toque escena, UI, singletons ni coroutines, ejecutarla antes de `StartGame` y pasar el resultado validado a la fase de aplicación. Un `LoadType` desconocido debe rechazarse explícitamente antes de asignar credenciales o cambiar estado.

## 5. Rutas de guardado y contenido personalizado en Windows

`GameManager.SaveRootPath` (`Assets/Scripts/00_Core/GameManager.cs:264-285`) usa `Application.persistentDataPath/saves` en Windows Player y móvil; macOS/Linux desktop conserva `<parent(Application.dataPath)>/saves`. `GetCustomContentPath` hace la misma selección para `custom/maps` y `custom/levels` (`287-303`). Esto resuelve el destino de escritura bajo una instalación protegida en Windows.

`Awake` ejecuta `MigrateLegacyWindowsStorage()` antes de asignar `SavePath = SaveRootPath` (`GameManager.cs:543-555`); `InitializeStartup` carga settings después (`601-638`). `ResolveSavedProfilePath` remapea `lastLoadSavePath` del root legacy al perfil migrado (`483-519`, `LoadSetting` 1780). `IsValidProfileDirectory` exige que el perfil sea hijo directo del root y exista (`1637-1673`), pero no prueba permisos de escritura.

`TryWriteSaveFile` (`GameManager.cs:42-107`) escribe `.tmp`, usa `File.Replace` o una ruta de fallback con `.bak`, y los lectores conservan rutas canónicas/legacy. La migración legacy ya está implementada, pero todavía no tiene una prueba real de filesystem ni una comprobación de ACL bajo `Program Files`.

## 6. Migración legacy sin pérdida

La implementación actual copia desde:

- legacy: `<parent(Application.dataPath)>/saves`;
- legacy: `<parent(Application.dataPath)>/custom`;
- destino: `Application.persistentDataPath/saves` y `.../custom`.

`MigrateLegacyWindowsStorage` es copy-first y no borra el origen (`GameManager.cs:432-481`). `CopyLegacyDirectoryPreservingConflicts` recorre recursivamente y `CopyLegacyFilePreservingConflicts` copia archivos que faltan, omite archivos idénticos y conserva los conflictos con sufijo `.legacy-conflict` (`357-430`). `RecordLegacyMigrationConflict` escribe un manifiesto en persistentDataPath (`340-355`). La política evita sobrescribir un archivo destino distinto, pero hay riesgos pendientes:

1. La migración se ejecuta en `Awake` antes de `LoadSetting`, y copia `saves` y `custom` completos, incluidos `.bak` y `.tmp`.
2. **Copia no atómica:** `File.Copy(source, destination, false)` escribe directamente al destino. Si el proceso se interrumpe a mitad, el archivo parcial queda en la ruta canónica; el siguiente arranque lo detecta como distinto y conserva el origen en `.legacy-conflict`, pero los lectores normales no buscan ese sufijo. Debe copiarse primero a un temporal de migración, verificarse y luego moverse atómicamente.
3. **Conflictos repetidos:** cada inicio vuelve a recorrer todo el árbol. Si ya existe el mismo `.legacy-conflict`, el código vuelve a añadir una línea al manifiesto; no hay deduplicación ni marker de completitud. Esto puede crecer indefinidamente.
4. **Reparse points:** la recursión usa `Directory.GetDirectories` sin excluir junctions/symlinks ni detectar ciclos. Debe ignorar reparse points o llevar un conjunto de rutas visitadas.
5. **Recuperación manual:** los archivos `.legacy-conflict` se preservan, pero no se ofrecen al selector de perfiles ni a los lectores. Hace falta un reporte de conflicto y una ruta explícita de restauración/selección.
6. **Bloqueo de arranque:** el árbol completo se copia sincrónicamente desde `Awake`; una carpeta `custom` grande puede congelar la pantalla inicial. Conviene mostrar progreso y migrar de forma incremental sin permitir guardar antes de terminar.
7. `ResolveSavedProfilePath` solo mapea rutas de perfil cuyo padre es exactamente el root legacy y exige que el destino exista. No valida todavía que los archivos del perfil sean íntegros antes de aceptar la ruta.

El origen legacy se conserva, lo cual evita pérdida irreversible. La copia parcial canónica y la falta de recuperación automática de `.legacy-conflict` son los dos riesgos que deben cerrarse antes de declarar la migración sin pérdida.

## 7. Pruebas de aceptación necesarias

### Protocolo y reconexión

- Matriz de protocolo legacy/nuevo, `VersionCode` igual/distinto, `AuthProtocolVersion` 0/1, campos JSON opcionales ausentes y reconnect legacy/nuevo.
- Token: generación no predecible, token distinto por jugador, cross-player rechazado, expiración durante una partida larga, replay, rotación single-use, fallo RNG, invalidación por kick/voluntary leave/GiveUp/end/close y límite de intentos.
- Captura de paquetes LAN/Relay para confirmar cifrado real de Password y ReconnectToken; DTLS debe estar activo y negociado en Relay.
- Reconexión host local y cliente remoto; desconexión intencional frente a pérdida NGO; actualización de listas y restauración de `Time.timeScale`.
- LoadLVBag: payload válido normal y modos especiales; arrays/listas null; jugadores/cartas desalineados; `BoolTypes` corto; mapas/splits incoherentes; split negativo, overflow o suma incorrecta; LoadType desconocido. Afirmar que el rechazo ocurre antes de modificar UI/escena/coroutines.

### Windows protegido y migración

- Ejecutar instalado bajo `Program Files` con usuario estándar; comprobar escritura en `persistentDataPath` para saves y custom content.
- Varios perfiles, perfil activo, settings, stats, progreso de los tres modos, mapas y niveles custom.
- Interrupción a mitad de migración y reanudación; repetir dos veces; comprobar hashes y que el origen permanece intacto y que los archivos parciales no se convierten en destino canónico.
- Destino ausente, válido, corrupto y conflictivo; recuperar desde backup/legacy sin sobrescribir un archivo válido.
- `lastLoadSavePath` legacy, rutas no válidas, caracteres no ASCII, comparación case-insensitive de Windows, traversal y junction/symlink.

**Estado:** el token aleatorio de 256 bits y la migración Windows a `persistentDataPath` ya están integrados. Las pruebas `test_online_network_lifecycle.py` y `test_windows_save_migration.py` pasan, pero inspeccionan texto fuente y no ejecutan red ni filesystem. Hallazgos abiertos: expiración de token de 5 minutos durante partidas largas, handshake que no aplica `AuthProtocolVersion` a conexiones normales, incompatibilidad de reconexión old-client → new-server, transporte LAN/Relay usando UDP sin DTLS configurado, copia legacy no atómica, conflictos sin deduplicación y recursión sin protección de reparse points. Faltan Play Mode host/cliente, pruebas de interrupción/reanudación y ejecución instalada bajo `Program Files`.

## 8. Actualización de verificación e implementación (13-12-2026)

Esta sección supersede los estados históricos de las secciones 2, 5, 6 y el párrafo `Estado` anterior cuando describen la expiración, DTLS o atomicidad de copia.

### Reconexión actualmente integrada

- `ReconnectTokenLifetimeSeconds = 300f`. La credencial permanece válida durante la partida (`ExpiresAt = PositiveInfinity`) y `RemovePlayer` inicia los cinco minutos solo cuando NGO desconecta a un jugador durante una partida. Si el jugador sale voluntariamente o es expulsado, `RemoveDone` invalida el token; `GiveUpReConnect` invalida los tokens de todos los pendientes; `ClearServerState` limpia el diccionario al cerrar/reiniciar el servidor.
- El token tiene 32 bytes aleatorios, se entrega en Base64URL y solo se almacena su SHA-256. La comparación es de tiempo constante y la reconexión requiere `AuthProtocolVersion == 1`; el código legacy `ReCntCode` no autentica.
- La rotación es de un solo uso: `TryConsumeReconnectToken` valida y emite una nueva credencial. La asignación al diccionario ocurre al final de `IssueReconnectToken`, después de obtener RNG y hash. Se corrigió el orden para no eliminar la credencial anterior antes de crear la nueva; un fallo de generación no deja al jugador sin una credencial válida.
- La credencial nueva se envía en la respuesta unicast del cliente que reconecta. `CreatePublicPlayerInfo` omite Password y ReconnectToken; las listas públicas no serializan secretos.
- `CloseServer`, `OnApplicationQuit` y `OnDestroy` pasan por `ClearServerState`, que limpia credenciales, listas de reconexión y rate limits.
- Relay ahora configura `RelayConnectionType = "dtls"` en cliente y servidor. La prueba inspecciona además `UnityTransport 1.5.0` y su selección de endpoint seguro.

### Compatibilidad y seguridad aún abiertas

- `ValidatePlayer` rechaza `AuthProtocolVersion` negativo o superior a la versión soportada, pero permite `0` para una conexión normal. La reconexión exige `1`. Esto conserva la unión de clientes legacy, pero un cliente antiguo no puede recuperar una sesión después de desconectarse. Debe decidirse si esta compatibilidad parcial es la política deseada o si el servidor debe exigir v1 para toda conexión.
- El token está indexado por nombre visible y vive en memoria del proceso; reiniciar el servidor invalida todas las sesiones de reconexión. No hay persistencia de credenciales ni identificador estable de sesión independiente del nombre.
- Relay usa DTLS; el transporte directo LAN no tiene cifrado autenticado configurado. `Password` y `ReconnectToken` se transportan en el protocolo de mensajes personalizado. No declarar el camino LAN seguro ni probar credenciales reales sobre una red no confiable hasta resolver cifrado/challenge-response.
- La suite Python cubre contratos de fuente, no replay real, RNG fallido, expiración con reloj real, desconexión NGO, identidad cruzada, carrera de reconexiones ni captura de paquetes. Se requiere Play Mode con host y cliente.

### Validación de LoadLVBag pendiente antes de mutar UI

`LVManager.StartGame` marca `levelStarting`, detiene coroutines, cierra selectores/paneles, activa `BattleUI` y arranca `StartGameRoutine` antes de que `StartLv` compruebe la estructura de `LoadLVBag`. `StartLv` valida listas de jugadores/cartas, cuatro `BoolTypes`, mapas, splits y cantidad total de zombis, pero lo hace después de la transición inicial de UI y de esperar a `BattleUI`. `LV.ClientLoadLv` repite parte de esas validaciones antes de `ResetData`, aunque no evita la mutación previa de `StartGame`.

Debe extraerse `TryValidateLoadLVBag` puro (sin `GameObject`, UI, singleton, escena ni coroutine), incluyendo los modos especiales válidos, `LoadType` conocido, límites de arrays/splits y enum/rangos. `StartGame` debe ejecutar esa validación antes de cambiar `levelStarting`, cerrar UI o iniciar coroutines y pasar un resultado validado a la fase de aplicación. La suite actual no prueba este orden en runtime.

### Migración Windows actualmente integrada

- `SaveRootPath` y `GetCustomContentPath` usan `Application.persistentDataPath` para Windows Player y móvil.
- `Awake` llama `MigrateLegacyWindowsStorage()` antes de asignar `SavePath` y antes de cargar settings.
- La migración copia `saves` y `custom` sin borrar los originales. Copia cada archivo a un temporal junto al destino, hace `Flush(true)`, compara byte a byte, mueve el temporal y vuelve a verificar el destino. No usa `File.Copy` directo a la ruta canónica.
- Si el destino ya existe y difiere, conserva una copia `.legacy-conflict` (con sufijo incremental si es necesario) y registra el conflicto.
- Los tests `test_windows_save_migration.py` comprueban el contrato de código, pero no ejecutan un filesystem real ni ACL bajo `Program Files`.

### Riesgos de migración todavía abiertos

1. `CopyLegacyDirectoryPreservingConflicts` recorre directorios sin excluir `FileAttributes.ReparsePoint`; una junction/symlink puede escapar del árbol esperado o crear un ciclo.
2. `RecordLegacyMigrationConflict` añade una línea cada vez que arranca, aunque el mismo conflicto ya exista; falta deduplicación/marker de conflicto ya reportado.
3. Si falla una copia, el error se registra y el arranque sigue asignando `SavePath` al destino nuevo. Los originales se conservan, pero la sesión puede arrancar sin mostrar todos los perfiles legacy; falta estado explícito de migración incompleta y recuperación/selección.
4. Los archivos `.legacy-conflict` se conservan fuera de los lectores/selector de perfiles; falta una herramienta explícita para inspeccionarlos y restaurarlos sin sobrescribir el destino válido.
5. La migración recorre el árbol sincrónicamente en `Awake`, no tiene marcador de árbol completado y no se ha probado con dos procesos de juego simultáneos.
6. Faltan pruebas reales de interrupción, reanudación, hashes, backups, permisos de usuario estándar, múltiples perfiles, custom maps/levels y ejecución instalada en `Program Files`.

**Resultado actual:** las mejoras de token, DTLS Relay y copia atómica por archivo están integradas y cubiertas por tests estáticos. La reconexión funcional completa, seguridad LAN y migración Windows sin pérdida todavía no están cerradas por pruebas runtime/filesystem.

## Addendum de implementación y evidencia (13-12-2026)

### LoadLVBag preflight

`LoadLVBagValidator.TryValidate` se extrajo a `Assets/Scripts/03_Multiplayer/Validation/LoadLVBagValidator.cs` como servicio estático/puro sin dependencia de UnityEngine. `LVManager.TryValidateLoadLVBag` queda como fachada de compatibilidad. La validación se conecta en tres fronteras: `OnlineNetworkClient.ProcessGame` (antes de guardar credenciales nuevas), `LVManager.StartGame` (antes de cualquier mutación de estado/UI/coroutines) y `LV.ClientLoadLv` (antes de resetear y aplicar el nivel). Rechaza `LoadType` inesperado, `LvName` null/excesivo, token con alfabeto inválido o longitud excesiva, listas de jugadores ausentes, vacías, mayores de tres, con nombres duplicados/vacíos/excesivos o controles, desajuste de listas, cantidades de cartas negativas, `BoolTypes` incompleto, enums desconocidos, mapa `Nope`, y splits de zombis negativos/inconsistentes. Los IDs de nivel no reciben rango numérico porque el catálogo de contenido custom puede usar sentinels; se probó `LvId=-1` como caso válido. Los splits vacíos se conservan para modos especiales.

El Editor auditó 15 fixtures con 15 PASS y 0 fallos. La evidencia se guarda en `AuditReports/UnityEditor/00-summary.md`, sin sobrescribir los CSV de auditoría estática. La suite Python vigente quedó en 120/120 PASS. Esto demuestra compilación y validación de contratos de datos, no una sesión host/cliente real.

### Migración Windows: protecciones añadidas

- La copia recursiva rechaza junctions/symlinks/reparse points tanto en árbol fuente como en destinos recursivos y archivos fuente.
- Un archivo `.legacy-migration.lock` abierto con `FileShare.None` serializa procesos migradores.
- Cada temporal es único, se crea con `CreateNew` junto al destino, se vacía con `Flush(true)`, se verifica byte a byte y se mueve sin reemplazo. Un temporal abandonado por interrupción no se trunca en el siguiente intento.
- El manifiesto deduplica entradas. Si alguna rama falla, el estado queda incompleto, se escribe `legacy-migration-incomplete.txt` y `InitializeStartup` se detiene antes de cargar/crear perfiles en el destino.
- `Tools/restore_legacy_conflict.ps1` restaura conflictos por copia temporal + SHA-256 y no pisa contenido diferente. Se ejecutó un test temporal que restauró un archivo y rechazó un overwrite distinto: PASS.

`Tools/test_windows_save_migration.py` pasa 11/11. Falta ejecutar el binario Windows bajo instalación protegida, ACL reales y dos procesos Player concurrentes; las pruebas fuente y los fixtures temporales del Editor no simulan esos escenarios de Player.

La implementación filesystem fue extraída a `LegacyWindowsStorageMigrator`, independiente de `GameManager`/UnityEngine. El Editor ejecutó seis pruebas sobre directorios temporales reales: copia y retención de origen; conflicto y deduplicación de manifest; recuperación tras una copia fallida; preservación de temporal huérfano; lock exclusivo; y rechazo de junction real. Resultado: 6 PASS, 0 fallos, 0 skips. La prueba de junction sí pudo crear `mklink /J` en el entorno actual. El despliegue Windows protegido y la concurrencia de dos procesos Player siguen pendientes.

### Seguridad LAN/Relay: UTP 2.1.0 y DTLS autenticado

La inspección del código instalado reveló que `com.unity.transport@1.5.0` no expone `UnityTransport.UseEncryption`: la propiedad y los métodos `SetServerSecrets`/`SetClientSecrets` están detrás del define `UTP_TRANSPORT_2_0_ABOVE`. La configuración anterior de `RelayConnectionType = "dtls"` por sí sola no habilitaba DTLS si `m_UseEncryption` era falso. Se corrigió la raíz del problema actualizando el proyecto a `com.unity.transport@2.1.0`; NGO 1.12.2 declara el version define `UTP_TRANSPORT_2_1_ABOVE` y Unity Transport 2.x es compatible con Unity Editor 2022.2/LTS. Referencias oficiales: [compatibilidad de Unity Transport 2.x](https://mp-docs.dl.it.unity3d.com/transport/2.0.0/about/index.html) y [changelog 2.1.0](https://docs.unity.cn/Packages/com.unity.transport%402.1/changelog/CHANGELOG.html).

`LanTransportSecurity` aplica `UseEncryption=true` en ambos extremos. El host carga `lan-server-cert.pem` + `lan-server-key.pem` y llama `SetServerSecrets`; el cliente carga solo el certificado público y llama `SetClientSecrets("pavo-lan-host", certificate)`. Los archivos se guardan bajo `Application.persistentDataPath/lan-security/`. Si falta un archivo, es demasiado grande, es un reparse point o no contiene PEM, el inicio LAN falla cerrado antes de `StartHost`/`StartClient`; no hay fallback a UDP sin cifrar.

Para provisionar un host Windows: ejecutar con PowerShell 7+ `Tools/New-LanCertificate.ps1 -OutputDirectory "<persistentDataPath>\\lan-security"`. El script genera RSA 3072, certificado autofirmado con CN/SAN `pavo-lan-host`, y restringe la ACL del directorio al usuario actual. Mantener `lan-server-key.pem` solo en el host; copiar únicamente `lan-server-cert.pem` a cada cliente mediante un canal confiable y verificar la huella SHA-256 impresa. `Tools/test_lan_certificate.ps1` valida el par, CN/SAN, ACL y protección contra overwrite.

Relay también llama `UseEncryption=true` antes de `SetRelayServerData`, conservando `RelayConnectionType = "dtls"`; UTP usa los parámetros seguros de Relay sin cargar el certificado LAN. `AuditReports/UnityEditor/00-summary.md` registra cuatro casos de configuración (host sin certificado rechazado, host con PEM configurado, cliente pinning, Relay encryption): 4 PASS, 0 fallos. Estas pruebas usan PEM sintético para verificar el wiring, no un handshake criptográfico real.

**Validación pendiente:** el entorno de herramientas actual solo dispone de Windows PowerShell 5.1, por lo que los scripts de certificado (que requieren PowerShell 7+) se parsearon pero no se ejecutaron. Tampoco se hizo un handshake host/cliente LAN real ni un test de MITM/certificado incorrecto. No declarar la conexión funcional autenticada hasta ejecutar `Tools/test_lan_certificate.ps1` en PowerShell 7 y probar dos builds reales; mientras tanto, LAN falla cerrado si el provisioning no está presente. Relay DTLS ya queda activado por código, pero requiere prueba real de conexión.
