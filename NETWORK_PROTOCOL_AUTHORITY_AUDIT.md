# Auditoría del protocolo multijugador y autoridad

Fecha: 2026-12-12  
Rama: `refactor/architecture-audit`  
Fuente: `OnlineMessage.cs`, `OnlineNetworkServer.cs`, `OnlineNetworkClient.cs` y DTO de `Assets/Scripts/03_Multiplayer/Messages/`.

## 1. Sobre de transporte

El transporte usa el mensaje nombrado `PVZ_ONLINE_MESSAGE` de Unity Netcode. El contenido lógico son tres valores serializados: `byte type1`, `byte type2` y `string content`. `OnlineMessage` representa el mismo sobre con campos `Type1`, `Type2`, `Content`, pero el flujo de handlers inspeccionado escribe/lee los tres valores directamente en FastBufferWriter/Reader.

- El servidor limita el contenido recibido por cliente a 1 MiB medido en bytes UTF-8.
- El cliente también comprueba el límite de 1 MiB al recibir.
- Los payloads tipados se convierten con `JsonUtility.FromJson<T>` / `JsonUtility.ToJson`.
- El servidor separa ventanas de rate limit para conexión, gameplay, chat, herramientas e ítems.
- El canal de chat tiene además un máximo de 8.192 caracteres por payload y su propia cuota.
- El handler del servidor atrapa payloads malformados en los canales de juego/chat para evitar que una excepción salga del dispatcher.

El protocolo está versionado de manera implícita por pares de bytes; no se encontró un DTO de envelope con versión explícita en el código inspeccionado. No cambiar estos valores durante la refactorización.

## 2. Canales de entrada cliente → servidor

El servidor interpreta `type1` así:

| type1 | Canal | Protección observada |
|---:|---|---|
| 0 | Conexión/autenticación | Cuota propia: 30 mensajes / 10 s |
| 1 | Solicitudes de juego | Cuota propia: 90 mensajes / 1 s; requiere jugador autenticado |
| 2 | Chat | Payload ≤ 8.192 caracteres y cuota 8 / 10 s |
| otros | No procesados por este dispatcher | No agregar compatibilidad implícita |

En conexión, `type2=1` presenta PlayerInfo y valida identidad; `type2=2` indica salida; `type2=255` heartbeat/ping con respuesta.

En solicitudes de juego, `type2` es:

| type2 | DTO / operación | Regla de autoridad observada |
|---:|---|---|
| 0 | `PlantSpawn` → PlacePlant | Validar jugador/solicitud en servidor |
| 1 | `ToolApply` → ApplyTool | Servidor ejecuta/aplica herramienta |
| 2 | `ClickedSun` | Rechaza FlyPos y OnlineSunId ≤ 0; servidor cobra/recoge |
| 3 | `PlayerMap` → ChangeMap | Cambiar mapa del jugador autenticado |
| 4 | `SelectCard` | Selección de lobby vinculada al jugador |
| 5 | `SelectPrepare` | Estado de preparación |
| 6 | `SynItem` | Solo permite recoger/use de carta caída; rechaza otros tipos/códigos |
| 7 | `PlantPreview` | Sobrescribe PlayerName con identidad autenticada |
| 8 | solicitud legacy de cooldown | Rechazado: cliente no puede declarar cooldown listo; no se encontró un emisor actual en `OnlineNetworkClient` ni en los callsites de `SendMsg` |
| 9 | `ShovelPreview` | PlayerName se fuerza a identidad autenticada |
| 10 | `ZombieSpawnApply` | Validación/creación en servidor |
| 11 | `ZombiePreview` | PlayerName se fuerza a identidad autenticada |
| 12 | `JoinTeamApply` | Solo lobby; bloquea cambio con partida iniciada |
| 13 | `JoinSpecApply` | Controla transición a espectador; restringe salida durante partida |
| 14 | solicitud legacy de slot machine | Rechazado: resultado de slot machine controlado por cliente; no se encontró un emisor actual |

Los espectadores PvP no pueden enviar operaciones de gameplay/preview/team/cooldown; el tipo 13 es la excepción para gestionar su modo espectador. La comprobación está en el dispatcher antes de procesar el tipo.

El servidor no confía en el nombre de jugador incluido en payloads de preview/item cuando la identidad puede obtenerse de la conexión. Esa política debe conservarse.

## 3. Canales de salida servidor → cliente

El cliente interpreta `type1` así:

| type1 | Canal | Responsabilidad cliente |
|---:|---|---|
| 0 | Conexión | Mensajes de rechazo, entrada exitosa, reconexión y heartbeat |
| 1 | Estado/flujo de partida | Inicio/carga, preparación, oleadas, recursos, cartas, mapas de jugador, fin de partida, equipos, espectadores, HUD |
| 2 | Spawns/acciones de interacción | Planta, sol, recogida de sol, previews, cooldown visual, pala/herramientas |
| 3 | Mundo | Zombis, tumbas, charcos, rayos, mapas, previews, portales, grids, booty, jarrones, cartas caídas, nieve/granizo |
| 4 | Comandos/avisos | Chat, avisos, chat privado, configuración de comandos, clima, hora, logros |

### 3.1 type1=0, conexión

- `type2=255`: heartbeat.
- `type2=1`: conexión rechazada / mensaje informativo `ConnectInfo`.
- `type2=2`: conexión exitosa `OnlinePlayerInfo`.
- `type2=3`: estado de reconexión `ReConnectInfo`.

### 3.2 type1=1, estado de partida

| type2 | DTO/acción |
|---:|---|
| 0 | `LoadLVBag`: inicia, reinicia o abandona partida según LoadType |
| 1 | Iniciar ejecución de SeedChooser/ZombieChooser |
| 2 | `WaveComing` |
| 3 | `SunNumBag` |
| 4 | `SelectCard` |
| 5 | `SelectPrepare` |
| 6 | `SynItem` |
| 7 | `PlayerMap` |
| 8 | `GameOver` |
| 9 | `PvPTeamList` |
| 10 | `PvPModeSyn` |
| 11 | `SpectList` |
| 12 | `AddCardBag` |
| 13 | `FlagMeterSyn` |
| 14 | `TimetableSyn` |

### 3.3 type1=2, spawns/acciones

| type2 | DTO/acción |
|---:|---|
| 0 | `PlantSpawn`: crea planta, valida grid y llama SeedBank.PlantConfirm |
| 1 | `SunSpawn` |
| 2 | `ClickedSun` |
| 3 | `PlantPreview` |
| 4 | `UpdateCardCD` |
| 5 | `ShovelPreview` |
| 6 | `ToolApply`: animación/feedback de herramienta |

### 3.4 type1=3, mundo

| type2 | DTO/acción |
|---:|---|
| 0 | `ZombieSpawn` |
| 1 | `GraveStoneSpawn` |
| 2 | `PuddleSpawn` |
| 3 | `LightingSpawn` |
| 4 | `SynMap` |
| 5 | `ZombiePreview` |
| 6 | `PortalSpawn` |
| 7 | `SynGrid` |
| 8 | `SynBooty` |
| 9 | `VaseSpawn` |
| 10 | `CardSpawn` |
| 11 | `MeltSpawn` |
| 12 | `FallHailSpawn` |

### 3.5 type1=4, comandos

| type2 | DTO/acción |
|---:|---|
| 0 | Mensaje de chat |
| 1 | Aviso resaltado |
| 2 | `PrivateChatMsg` |
| 3 | `CommandBag` |
| 4 | `WeatherChange` |
| 5 | `TimeCmd` |
| 6 | `GetAcvment` |
| 99 | Log de diagnóstico |

## 4. Contratos que la refactorización debe preservar

1. Dirección del mensaje: el significado de `type1/type2` cambia por dirección; no convertirlos en un único enum plano sin incluir dirección/canal.
2. Autoridad: los mensajes cliente→servidor son solicitudes, no hechos. El servidor valida identidad, estado de partida, permisos, cooldowns, límites y coordenadas antes de mutar el mundo.
3. Replicación: el cliente aplica eventos autorizados; en el spawn de plantas aún valida ID, código, coordenadas, referencias y grid antes de confirmar.
4. Compatibilidad de DTO: conservar nombres serializados, campos, tipos, valores por defecto y semántica de `JsonUtility`. No renombrar campos de DTO sin migración/versionado.
5. Límites: mantener límite de paquete, límites por canal y manejo de JSON malformado.
6. Reconexión: conservar el orden de `OnlinePlayerInfo`, listas de jugador/battle y estado de reconexión; el cliente mantiene una cola temporal hasta que ambas vistas existan.
7. PvP: conservar inversión de coordenadas por equipo, reglas de espectador y bloqueo de cambios de equipo una vez iniciada la partida.
8. Host local: `OnlineNetworkClient.SendMsg` puede derivar mensajes al handler del servidor cuando `NetworkManager.IsServer`; no asumir que cliente y servidor siempre son procesos distintos.

## 5. Diseño de extracción recomendado

No crear todavía un dispatcher genérico configurable por reflection. La primera extracción segura debe ser:

- `NetworkEnvelope`: representa type1/type2/content y dirección.
- `MessageCodec`: parseo/serialización JSON con comprobación de tamaño y errores.
- `ConnectionLifecycleService`: host/join/Relay/heartbeat/reconnect.
- `ServerInboundRouter`: mantiene los canales 0/1/2 y sus rate limits.
- `ServerGameRequestHandlers`: handlers explícitos por operación, manteniendo las validaciones en servidor.
- `ClientReplicationRouter`: mantiene los cinco canales y aplica estado/spawns/mundo/comandos.
- DTOs actuales en una carpeta/assembly de protocolo sin cambiar namespace, nombres ni serialización inicialmente.

Antes de mover handlers, generar una tabla exhaustiva de todos los emisores `SendJson`, `SendJsonToClient`, `SendJsonExcept`, `SendMsg` y comparar cada par con los receptores. Las tablas anteriores documentan los receptores visibles; no prueban que cada tipo tenga un emisor activo o viceversa.

## 6. Riesgos / preguntas que quedan abiertas

- `OnlineMessage` existe como struct, pero el transporte observado serializa los campos directamente. Determinar si el struct se usa en otra ruta antes de eliminarlo o convertirlo en el envelope oficial.
- Los mensajes de tipo 8 (cooldown) y 14 (slot machine) se rechazan en servidor; localizar emisores restantes y decidir si se eliminan solo tras confirmar compatibilidad.
- `SynItem` tiene reglas de seguridad especiales; no agruparlo con spawn genérico.
- Los mensajes de comandos modifican múltiples managers en cliente; separar Chat/Moderation/Debug sin permitir que comandos de cliente muten autoridad.
- La ruta host local reusa el handler servidor; debe tener prueba independiente de cliente remoto.
- Se debe revisar que todas las operaciones de mutación tengan validación de finite position, ownership, grid válida, tipo permitido y fase adecuada.

**Estado:** mapa de recepción y autoridad documentado desde código fuente. No se alteró el protocolo, DTO, red ni gameplay; no se ejecutó una prueba de red o build.


## 7. Emisores verificados y asimetrías

Se inspeccionaron los métodos de emisión pública del servidor y cliente. Esto permite cruzar varios pares dirección/tipo:

### Cliente → servidor

| Operación del cliente | Par emitido | Receptor |
|---|---:|---|
| Enviar información de jugador | (0,1) | Connection: PlayerInfo |
| Heartbeat | (0,255) | Connection: heartbeat |
| Salir/desconectar de sesión | (0,2) | Connection: salida |
| Cambiar mapa de jugador | (1,3) | Game: PlayerMap |
| Seleccionar/cancelar carta | (1,4) | Game: SelectCard |
| Marcar preparación | (1,5) | Game: SelectPrepare |
| Aplicar herramienta | (1,1) | Game: ToolApply |
| Solicitud legacy de cooldown | (1,8) | No hay emisor actual; el servidor la rechaza. `UpdateCardCD` real es servidor→cliente `(2,4)`. |
| Recoger sol | (1,2) | Game: ClickedSun |
| Solicitar planta | (1,0) | Game: PlantSpawn |
| Solicitar zombi | (1,10) | Game: ZombieSpawnApply |
| Preview planta | (1,7) | Game: PlantPreview |
| Preview pala | (1,9) | Game: ShovelPreview |
| Preview zombi | (1,11) | Game: ZombiePreview |
| Unirse/cambiar equipo | (1,12) | Game: JoinTeamApply |
| Solicitud de espectador | (1,13) | Game: JoinSpecApply |
| Sincronización de item | (1,6) | Game: SynItem |
| Enviar chat público | (2,0) | Chat |
| Enviar chat privado | (2,1) | Chat |

**Corrección de callsites:** la búsqueda recursiva de todos los `SendMsg` confirmó que no existe un emisor actual para `(1,8)` ni `(1,14)`. Ambos son handlers legacy/rechazados en servidor. `SlotMchBag` y `WaitReconnectBag` tampoco tienen callsites activos en los routers actuales. La política de rechazo de cooldown sigue siendo necesaria para clientes antiguos o paquetes construidos manualmente; `UpdateCardCD` de servidor→cliente es `(2,4)`. También existe solicitud cliente de zombi; su autorización depende del handler servidor y del modo/fase.

### Servidor → cliente

Los métodos públicos de servidor emiten los pares siguientes (además de mensajes puntuales por jugador):

- Partida: (1,0) LoadLVBag; (1,2) WaveComing; (1,3) SunNumBag; (1,4) SelectCard; (1,5) SelectPrepare; (1,6) SynItem; (1,7) PlayerMap; (1,8) GameOver; (1,9) PvPTeamList; (1,10) PvPModeSyn; (1,11) SpectList; (1,12) AddCardBag; (1,13) FlagMeterSyn; (1,14) TimetableSyn.
- Spawns/interacción: (2,0) PlantSpawn; (2,1) SunSpawn; (2,2) ClickedSun; (2,3) PlantPreview; (2,4) UpdateCardCD; (2,5) ShovelPreview; (2,6) ToolApply.
- Mundo: (3,0) ZombieSpawn; (3,1) GraveStoneSpawn; (3,2) PuddleSpawn; (3,3) LightingSpawn; (3,4) SynMap; (3,5) ZombiePreview; (3,6) PortalSpawn; (3,7) SynGrid; (3,8) SynBooty; (3,9) VaseSpawn; (3,10) CardSpawn; (3,11) MeltSpawn; (3,12) FallHailSpawn.
- Comandos: (4,2) PrivateChatMsg; (4,3) CommandBag; (4,4) WeatherChange; (4,5) TimeCmd; (4,6) GetAcvment; chat/avisos también se emiten como contenido de texto en los tipos 0 y 1.
- Conexión: (0,1) ConnectInfo, (0,2) OnlinePlayerInfo, (0,3) ReConnectInfo y (0,255) heartbeat.

Los pares se deben leer con su dirección: por ejemplo (1,0) cliente→servidor significa solicitud PlantSpawn, mientras (1,0) servidor→cliente significa LoadLVBag. No existe un significado global único para (type1,type2).

## 8. Reglas concretas para migrar el protocolo

La tabla exhaustiva actual de emisores, receptores, DTO, autoridad y host loopback está en `NETWORK_MESSAGE_FLOW_MATRIX.md`. Incluye los 18 pares cliente→servidor activos, los 46 pares servidor→cliente activos, y los handlers legacy sin emisor. La matriz no autoriza cambios de protocolo.

La revisión del chat confirmó que `ChatText.prefab` tenía `m_RichText: 1` y `ChatText.GetContent` asignaba contenido remoto sin escape a `UnityEngine.UI.Text`. Se deshabilitó rich text en el prefab y en ambos overloads de `GetContent`; el transporte y los DTO no cambiaron. `Tools/test_chat_text_rich_text_safety.py` cubre la regresión.

La matriz también encontró que `PlayerMap.Pos` y los tres DTO de preview aceptaban coordenadas no finitas en el dispatcher. El servidor ahora aplica `IsFinitePosition` antes de actualizar el roster/map marker o ejecutar/reenviar previews. No se añadió un límite de tablero para previews porque el cursor puede estar fuera de una celda válida; tampoco se cambiaron los pares de mensajes.

- Mantener temporalmente los bytes y los DTO actuales. Si se incorpora un enum, que sea doble (dirección + canal + código), con valores explícitos y pruebas de serialización.
- Registrar una tabla de cobertura bidireccional para cada par: emisor, receptor, DTO, validación, efecto, réplica y modo (host/cliente).
- No convertir previews en comandos de mutación; no permitir que un preview cree entidad real.
- Mantener la identidad del jugador derivada de `clientId`; nunca aceptar PlayerName/PlacePlayer de payload como autoridad.
- Los pares que no tienen emisor conocido deben permanecer como legacy/unknown hasta completar búsqueda de referencias; no borrarlos solo porque no aparecen en la API pública.
- El handler host local debe probarse porque `SendMsg` reenvía a `ReceiveClientMessage` cuando el NetworkManager local es servidor.


## Reconnect lifecycle dependency (12-12-2026)

The wire contract `ReConnectInfo` is present. Scene inspection finds two `ReConnect` components: `Canvas/ReConnect` is active at startup and its `Awake` assigns `ReConnect.Instance`; this is the instance consumed by `OnlineNetworkClient` and `OnlineNetworkServer`. `Canvas/HostPassword` is a separate inactive duplicate with an old `InputField` and `Confirm` button; it does not initialize the singleton while inactive. The `Confirm` button retains an unresolved `UIManager.ConfirmPassword` UnityEvent. Current `MultiplayerUI` has separate local-host, local-join and Relay password fields, and the current `ReConnect` script does not handle passwords. This is not evidence of a broken reconnect singleton; it is a likely legacy duplicate UI and dangling event that require a no-activation regression check before cleanup.

Migration requirement: preserve the active `Canvas/ReConnect` lifecycle and the existing `(0,3) ReConnectInfo` semantics. The long-term architecture may separate an always-active reconnect coordinator from its overlay view, but must not disable the only initialized coordinator. Verify that `Canvas/HostPassword` is never activated by any host/join path before retiring it. Validate host and client disconnect/rejoin, waiting-list updates, give-up paths, and `Time.timeScale` restoration in Play Mode. Do not repurpose the inactive `Confirm` button without determining its intended behavior.


## Creative/editor CommandBag contract

`OnlineNetworkServer.SendCommandBag` emits only these seven fields: `Pinv`, `Zinv`, `DLiCy`, `SnInf`, `CdCle`, `ZomStop`, `VaseXray`. The client handler applies them to plant invincibility, zombie invincibility/movement, day-light cycle, infinite sun, no cooldown and vase reveal. `CreatePanel` calls `SendCommandBag` from the matching buttons except `PlantDontSleepBtnEvent` and `StopSpawnBtnEvent`; those flags are intentionally absent from the DTO today. Keep `StopSpawn` server-authoritative (host stops emitting spawns). For `PlantDontSleep`, validate client sleep/animation/attack parity because the flag is not explicitly replicated; do not silently add a new field without protocol version/compatibility review.


## TimeCmd sentinel contract

`SkyManager.DirectSetTime(time)` on the host sends `TimeCmd.time = 10000 + normalizedTime`; the client handler for message type `4/5` treats values `>=10000` as a direct set and calls `DirectSetTime(time - 10000, synClient:true)`. Values below 10000 update `SkyManager.Time` as a normal tick. `CreatePanel.TimeSetDay/Noon/Night/Midnight` relies on this path. Preserve the sentinel during protocol-compatible migration, or replace it only with an explicit versioned `TimeCmd` field such as `mode=Tick|DirectSet` plus normalized `time`; test 0, 360, 720, 1080, 1439, and wraparound values.


## Chat command authority boundary

The command parser in `ChatInput` is not the authority boundary by itself. Gameplay commands `sun/time/cd/weather/fill/win/kill/gamerule/money/unlock/create` reject clients and require the save's `CmdEnable` flag (with per-command game/custom-mode checks); `card` is offline-only; `kick` is host-only but currently does not require `CmdEnable`; `msg` is valid from both host and client; `open` is offline-only and permanently enables command mode after two confirmations; `test` checks only `PlayerManager.IsDebug`. Preserve these distinctions or intentionally version the policy. Every state-changing command must be revalidated in the server handler; client-side checks are UX only.


## UDP discovery thread lifecycle

`OnlineNetworkServer.StartDiscovery` creates a background `Thread` running `DiscoveryLoop`; it binds `UdpClient(47777)`, sets `ReceiveTimeout=500`, and answers `PVZ_DISCOVERY_REQUEST` with name/version/port/passwordRequired JSON. `discoveryRunning` is `volatile`; `StopDiscovery` sets it false, closes `discoverySocket`, then calls `Join(150)` and nulls the thread reference. The 150 ms join is shorter than the 500 ms receive timeout; socket close should unblock Receive, but this must be tested under rapid StartHost/CloseServer/Relay transitions and app quit to rule out an old thread still holding port 47777 when a new one starts. `discoverySocket` is shared without a lock/volatile field; keep all Unity object access off the worker thread (currently it performs socket/JSON work and only logs on outer failure). Prefer an explicit cancellation/closed-socket signal and wait for confirmed thread termination before rebinding.


## SynGrid serialization finding

`SocketSave.SynGrid` is a public class with `Vector2 GridPos`, `bool isHave`, and `int[4] SynCode`, but its source has no `[Serializable]` attribute. It is sent by `OnlineNetworkServer.SendGridState` through `JsonUtility.ToJson` (message `3/7`) and received by `OnlineNetworkClient` through `JsonUtility.FromJson<SynGrid>` (message `3/7`). `Grid.HaveLeftLadder/HaveRightLadder` construct it with `SynCode[0]=2`, `SynCode[1]=1|2` and `isHave`; `Snow.DirctClear` also sends `SynCode[0]=1`, `SynCode[1]=lvl`. The client `Grid.ClientSynState` applies snow clear or ladder create/remove and reverses left/right for the opposing PvP team. This is a confirmed missing-attribute/callsite combination; the exact JSON payload and round-trip behavior still need to be captured in Unity Editor because the static check is source-based. Prepared fix: add `[System.Serializable]` to `SynGrid`, then round-trip test `GridPos`, `isHave`, and all four `SynCode` values and verify left/right ladder create/remove on host and client. Do not change message IDs or array code semantics.


## 12. Desajuste productor/receptor en spawn de FrozenEvolution (13-12-2026)

Se rastreó el camino completo de evolución:
- `PlantBase.Frozen` activa `SeedBank.ReplacePlant`.
- `ReplacePlant` confirma la nueva planta con `SPcode=3` y `NeedSun=-2`.
- `PlantConfirm` publica ese valor en `PlantSpawn` y omite el efecto de colocación cuando el código es 3.
- `OnlineNetworkClient.ProcessSpawn` solo acepta códigos 0 y 2; descarta 3 antes de crear la instancia.

El servidor, por tanto, publica un código que el cliente rechaza. El cliente procesa la muerte de la instancia antigua, pero no recibe la nueva evolución. La corrección de receptor propuesta es permitir exactamente `0, 2, 3` y pasar `NeedSun=-2` al `PlantConfirm` del cliente cuando el código sea 3; no abrir el filtro a códigos desconocidos.

La evidencia y el parche exacto están en R-19 de `STATIC_REGRESSION_RISK_MATRIX.md`. Falta prueba host/cliente en Play Mode. No se modificó runtime.


## 21-12-2026 — ingress, reconnect y cobertura real pendiente

Auditoría read-only del código actual (`OnlineNetworkServer`, `OnlineNetworkClient`, `LanTransportSecurity`, `OnlineSeedBank` y harness de dos Players):

- `ReceiveNamedMessage` limita el sobre a 1 MiB UTF-8 antes del dispatch. `HandleClientMessage` aplica cuotas separadas por conexión (30/10 s), gameplay (90/1 s) y chat (8/10 s); chat también limita el payload a 8.192 caracteres. `ApplyTool` y `SynItem` tienen cuota adicional de 6/1 s. Las ventanas se limpian al desconectar y al reiniciar el servidor.
- Estas cuotas son anti-flood, no protección general contra replay. El sobre actual sigue siendo `type1`, `type2`, `content`; no contiene sequence/request ID ni nonce, y no existe una caché general de acciones consumidas. La protección de replay de los tokens de reconexión es independiente y no protege las acciones de gameplay.
- Reconexión: `IssueReconnectToken` genera 32 bytes aleatorios, codifica Base64URL y almacena SHA-256; la comparación usa tiempo constante y `TryConsumeReconnectToken` rota el token tras consumo. Una desconexión durante partida abre una ventana de 300 s; `RemoveDone`, `GiveUpReConnect` y `ClearServerState` invalidan estado. La cobertura existente no prueba sustitución entre jugadores, replay del token anterior, todos los caminos de invalidación, el límite exacto de expiración ni una reconexión viva de dos Players.
- Colocación: el dispatcher enlaza la solicitud a la identidad autenticada y deriva a `PlacePlant`/`PlaceZombie`. El host valida la tarjeta seleccionada y su slot remoto, tipo/Imitater/cooldown, coordenadas finitas, equipo PvP, mapa/cuadrícula y reglas de colocación antes de confirmar y emitir el cooldown autoritativo. `SynItem` solo permite la ruta de carta caída con ID activo, código esperado, posición finita e identidad autenticada. Los tests existentes protegen piezas separadas, no toda la cadena dispatcher → slot remoto → validación → commit/replicación.
- `SPcode=3` es intencionalmente asimétrico: `OnlineNetworkClient.ProcessSpawn` acepta 0/2/3 para eventos originados por el host; `OnlineNetworkServer.PlacePlant` acepta solo 0/2 para solicitudes del cliente. No ampliar el request del cliente a 3.
- `Run-LanNetworkSmoke.ps1` y `LanNetworkSmokeRunner` prueban dos Windows Players en loopback, handshake NGO, `isOnline`, reutilización de escenas aditivas y DTLS activo después del inicio. No envían chat/acciones de juego, ni fuerzan desconexión/reconexión. El smoke positivo usa el certificado correcto; falta un handshake negativo con certificado incorrecto y otro con Common Name incorrecto.
- Se añadió `Tools/test_network_ingress_card_authority_contract.py` y se incorporó al workflow estático: 12 contratos fuente cubren límite de bytes, orden de cuotas, reset de ventanas, autenticación del owner en dropped-card, selección/slot/cooldown, confirmación de plant/zombie antes de broadcast, herramientas, chat, rechazo del resultado de slot-machine y rotación/hash de token. Son pruebas estructurales del código, no simulaciones NGO ni validación de red en tiempo real. Una mutación 90 → 91 en la cuota gameplay queda detectada por el test.
- LAN loopback no necesita Unity Services. LAN entre equipos requiere un segundo dispositivo/subred y revisar firewall. Relay real sigue bloqueado porque el proyecto no tiene `cloudProjectId`/link de Unity Services.

No se cambió el protocolo ni el runtime en esta revisión. Añadir identificadores de petición/secuencia para anti-replay sería un cambio wire-compatible solo si se diseña explícitamente la compatibilidad de clientes viejos, host-loopback, reintentos y ventanas por conexión; requiere un diseño/versionado aprobado antes de implementarlo. Los límites y faltantes anteriores son hallazgos de auditoría, no una afirmación de que el protocolo ya esté protegido contra replay.
