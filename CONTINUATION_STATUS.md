# Estado de continuación — PR #4

Fecha de trabajo: 13-12-2026
Repositorio: `ale5is/pvzecopavo`
Rama: `refactor/architecture-audit`
HEAD de entrada verificado: `d91c07d701e99bff48bb4a9663ac7ba235169169`

Este documento conserva el historial de continuidad de las pasadas anteriores. El estado vigente y las pruebas de la primera migración aditiva se registran al final; no usar los pendientes históricos como estado actual sin aplicar las actualizaciones posteriores.

## Integrado en el checkout

- Los 28 DTO de red incluidos en el inventario de `ProjectAuditRunner` tienen `[Serializable]`; el Editor valida round-trip de los 28 mediante `JsonUtility` con fixtures no-default, listas/arrays y datos anidados.
- Se remapearon 195 referencias DebugUI y seis referencias Light2D. `Tools/debugui-script-remap-inventory.json` identifica los component fileIDs exactos. `Tools/apply_unity_script_remaps.py` valida inventario y GUIDs y es idempotente.
- Se creó `Assets/Settings/PvZ_Renderer2DData.asset`, compartido en renderer index 1 por los seis perfiles URP. `UniversalRenderer` permanece en index 0. La cámara de `level0` usa index 1. `ConfigurePvZRenderer2D.Apply` permite repetir la configuración.
- `ProjectAuditRunner` valida la configuración Renderer2D y crea/destruye un `SwfClipAsset` temporal para probar que `OnDestroy` libera el mesh generado.
- `SwfClip.Internal_UpdateMesh` enlaza el mesh y los materiales de cada frame y vacía ambos al no existir frame activo. `SwfClipAsset.OnDestroy` libera meshes cacheados.
- `OnlineNetworkServer.OnDestroy` sobrescribe y llama a `base.OnDestroy()`.
- `StartServer`/`StartLocalServer` devuelven `Task<bool>`; `MultiplayerUI.CreateGame` espera el resultado antes de confirmar que el servidor inició.
- Relay usa endpoints DTLS (`RelayConnectionType = "dtls"`), generación para invalidar inicios cancelados y bloqueo de llamadas simultáneas. `UnityServicesInitializer` comparte una tarea durante la inicialización concurrente.
- Los tokens de reconexión son aleatorios de 256 bits, se guardan como hash, rotan al consumirse y vencen cinco minutos después de una desconexión durante partida. La rotación ahora genera primero la nueva credencial y reemplaza la anterior solo cuando RNG/hash termina; un fallo al generar no deja al jugador sin token.
- Windows Player usa `persistentDataPath` para saves y custom content. La migración copia sin borrar el origen, verifica byte a byte y renombra desde un temporal del mismo volumen; conserva conflictos por separado.
- Se integraron los reemplazos FrozenEvolution (incluido `SPcode=3` en cliente), resultado explícito de reemplazo, loopback local del host y resolución de Grid dentro del mapa en `PlacePlant`/`PlaceZombie`.
- Los generadores de esos reemplazos reconocen el estado aplicado y no vuelven a parchear el código.

## Validación Unity y estática vigente (13-12-2026)

Unity Editor 2022.3.62f3, `ProjectAuditRunner.RunBatch`:

- 28/28 DTO round-trip PASS; 0 fallos estrictos.
- Prueba de destrucción del mesh FTRuntime PASS.
- Renderer2D: seis perfiles comparten el mismo asset, UniversalRenderer default index 0, cámara de `level0` index 1; 0 fallos.
- 250/250 prefabs y 2/2 escenas inspeccionados; 0 Missing Scripts.
- Dos referencias serializadas SWF siguen rotas: `Zombie_digger/Digger_rising_dirt` y `level0/New/Zombie_boss.fla._Stage_`, ambas `FTRuntime.SwfClip._clip`.
- 2 referencias serializadas ausentes en total; 186 UnityEvents persistentes y 0 métodos públicos sin candidato coincidente. La nota histórica de `UIManager.ConfirmPassword` queda supersedida: el YAML actual no contiene ese listener persistente.
- 0 fallos de Renderer2D, TMP o cleanup de meshes FTRuntime; compilación C# de Editor correcta y `ProjectAuditRunner.RunBatch` termina con exit code 0.
- Suite Python completa: 95/95 tests PASS. `Tools/audit_static.py`: exit 0; 475 scripts, 416 clips, 155 controllers, 250 prefabs, 155 materiales, 55 shaders, 2 escenas, 6 estados Animator sin motion, 0 GUID duplicados y 38 operaciones candidatas de coste por frame.
- Índice estático: 17.331 referencias GUID; 1.983 GUID no built-in sin resolver dentro de `Assets` (113 GUID únicos; incluye referencias fuera de `Assets` que requieren clasificación, no equivale a 1.983 errores). 57 contratos save/network; 0 clases sin `[Serializable]` adyacente.

## Probe Android GLES2 vigente

`GLES2ShaderBuildProbe.Run` terminó con `Succeeded` en Unity 2022.3.62f3: siete shaders (cinco shaders de gameplay y TMP SDF/Sprite), `errors=0`, `warnings=17`, APK ZIP de 152.367.160 bytes, SHA-256 `396300F057FBBBF1913077BAF062C334852C81638EC4742363E2DB5033282845`. El único warning de shader identificado es la truncación implícita de vector en URP `CopyDepthPass.hlsl:55`; el resto son warnings del build/paquetes. El probe se corrigió para batchmode sin escena guardada, copiado del include `TMPro_Properties.cginc`, salida fuera de `Library` y limpieza segura. El APK y los assets temporales se eliminan tras registrar el hash. Esto valida compilación de las variantes incluidas, no su aspecto en dispositivo.

## Pendientes comprobables

1. Ejecutar Play Mode host LAN/Relay + cliente remoto para reconexión, chat, loopback, rate limits, FrozenEvolution, placement, mapas múltiples y PvP; comprobar que el replay se rechaza y que el fallo RNG no consume el token anterior. La matriz estática completa de mensajes (18 pares cliente→servidor y 46 servidor→cliente) ya está en `NETWORK_MESSAGE_FLOW_MATRIX.md`; no sustituye una partida real con dos Players.
2. **Cerrado 15-12-2026:** `LoadLVBagValidator.TryValidate` es puro y se ejecuta como preflight antes de cualquier mutación de UI/estado en `StartGame`, `LV.StartLv` y `OnlineNetworkClient.ProcessGame`; la fachada anterior se conserva.
3. **Cerrado 15-12-2026:** compatibilidad de `AuthProtocolVersion` documentada en `MULTIPLAYER_AUTH_PROTOCOL.md`; versión 0 permite solo joins frescos, versión 1 habilita reconexión por token y versiones negativas/futuras se rechazan.
4. **Cerrado estáticamente 13-12-2026:** `LanTransportSecurity` configura DTLS en UTP para LAN directa, el host carga certificado + clave privada local, los clientes fijan el certificado PEM y el Common Name `pavo-lan-host`, y ambos lados fallan antes de iniciar la red si falta material o no se puede configurar. Relay usa `RelayConnectionType = "dtls"` y `UseEncryption = true`. `Tools/test_lan_transport_security.py` protege estos contratos. Sigue pendiente probar el handshake/certificado en dos Players reales y verificar la configuración del firewall; no capturar ni registrar secretos.
5. **Cerrado en código y filesystem de prueba 15-12-2026:** la migración rechaza reparse points/junctions, usa lock exclusivo, copia atómicamente con verificación byte a byte, deduplica el manifiesto, conserva originales, escribe marcador incompleto y bloquea startup si falla. `Tools/test_windows_storage_acl.ps1` acaba de pasar con denegación ACL real de lectura del origen y escritura del destino. Pendiente únicamente la ejecución del Windows Player real bajo `Program Files`, interrupción del proceso Player y dos instancias Player completas.
6. Recuperar los dos clips SWF originales o su fuente verificable; no asignar atlas ni crear placeholders. Búsqueda recursiva en repo/workspace/Downloads no encontró `.swf`, `.fla` ni `.unitypackage`; el historial Git tampoco contiene `.swf`, solo las referencias rotas. Se necesita el source original o un paquete legítimo que lo incluya.
7. Validar Renderer2D/TMP/GLES2 visualmente en Play Mode y en dispositivo; ejecutar el build Android completo del juego (el probe no lo sustituye).
8. Continuar la migración de escenas por ownership. Ya se movieron `ChooseSave` a Canvas y los consumidores de `SkyManager`/`GameManager` a puertos; el grafo actual tiene 51 grupos de raíz, 19 pares cross-root/59 edges y 38 grupos de Canvas. Todavía no se dividieron escenas ni se completó la migración de todos los managers.
9. Revisar los seis Animator states con motion vacío y los 38 candidatos de coste por frame; medir rendimiento con Profiler antes de optimizar.
10. Revisar el diff completo y mantener logs temporales fuera de commits. El usuario autorizó commits/push de lotes verificados a `refactor/architecture-audit`; no hacer merge sin autorización explícita.

Los lotes verificados están publicados en `origin/refactor/architecture-audit`; commits recientes: `3218b3ff` (registries SeedBank), `0848a8b3` (ACL Windows) y `9cdfe18` (últimos consumidores recursivos). No hacer merge sin autorización explícita.

## Nueva pasada de ownership de escenas (13-12-2026)

Se generaron cuatro índices adicionales:
- `AuditReports/31-scene-component-path-index.csv`: 4.933 filas de componentes, 1.621 GameObjects con ruta y fileID.
- `AuditReports/32-scene-serialized-reference-index.csv`: pase inicial por ruta/nombre; sus ambigüedades quedan resueltas por el grafo exacto `42`.
- `AuditReports/33-scene-root-ownership-review.csv`: resumen de las 29 raíces con estados `activeSelf` y `activeInHierarchy`.
- `AuditReports/34-canvas-subtree-ownership-review.csv`: 134 grupos directos de Canvas y destinos candidatos provisionales.
- `AuditReports/35-singleton-lifecycle-review.csv`: 61 candidatos singleton con adjuntos y señales estáticas de lifetime.
- `AuditReports/36-script-migration-ownership-review.csv`: 474 scripts catalogados, con 470 runtime, cuatro Editor y destinos por área para revisión clase por clase.
- `AuditReports/37-persistent-root-scene-reference-audit.csv`: seis referencias serializadas desde el GameManager persistente hacia vistas/paneles de `level0` y el prefab de perfiles.
- `AuditReports/38-managers-component-reference-audit.csv`: 97 campos/referencias de los nueve componentes que comparten la raíz `Managers`, con candidatos de destino.
- `AuditReports/39-main-camera-component-reference-audit.csv`: 22 campos serializados de SeedBank, ConveyorBelt y SlotMachine con rutas candidatas.
- `AuditReports/40-canvas-script-field-dependency-audit.csv` y `41-canvas-cross-subtree-dependency-summary.csv`: 447 campos de scripts bajo Canvas y sus dependencias internas/externas candidatas.
- `AuditReports/42-scene-reference-graph.csv`: 12.960 referencias reales mediante GlobalObjectId; 9.157 objetos de escena, 3.799 assets, tres meshes built-in y una referencia ausente en escena.
- `AuditReports/43-scene-component-fileid-index.csv`: 1.633 GameObjects y 4.969 componentes de las dos escenas; cero Missing Scripts.
- `AuditReports/44-scene-unityevent-exact-index.csv`: 166 UnityEvents de escena, 166 métodos encontrados.
- `AuditReports/45-scene-object-reference-edges.csv` y `46-scene-root-dependency-summary.csv`: 9.157 edges a objetos y 21 pares de raíces con dependencias cruzadas.
- `AuditReports/47-canvas-subtree-exact-dependency-summary.csv`: 12 cruces entre subárboles de Canvas y otras raíces.
- `AuditReports/48-missing-swf-reference-audit.csv`: dos clips SWF ausentes, uno en `level0` y otro en `Zombie_digger.prefab`, con GUID/fileID exactos.

La documentación detallada está en `SCENE_INSTANCE_OWNERSHIP_AUDIT.md`. La asignación semántica de ownership sigue incompleta; no se movieron escenas, prefabs ni scripts en esta pasada y la migración todavía no comenzó.

## Hallazgos adicionales de organización (13-12-2026)

- `Assets/README.md` y `Assets/SCRIPT_MAP.csv` describen un árbol anterior generado desde `Scripts.zip`; no coinciden con las carpetas actuales de `Assets/Scripts`. El CSV tiene 454 filas, solo 79 destinos literales presentes, 375 destinos con estructura obsoleta y una colisión de destino `SwampStone.cs` entre dos orígenes. Hay 19 scripts runtime actuales que no están representados por basename. No usar ese mapa para mover archivos.
- Antes de migrar scripts se debe generar un mapa actual con ruta, clase/namespace, GUID `.meta`, herencia, campos serializados, UnityEvents/AnimationEvents, callers y dependencias de escena. Resolver primero la colisión `SwampStone`.
- No se encontraron referencias `wgpu`/`webgpu` en `Assets`, `Packages`, `ProjectSettings` ni `Tools`; no hay dependencia WGPU que modificar en este repo Unity.

## Continuación: validación de nivel, almacenamiento y mapa de migración (13-12-2026)

Los puntos 2 y 5 anteriores quedan actualizados por esta sección; el resto de pendientes conserva su estado.

### LoadLVBag: preflight antes de mutar la escena

- `LoadLVBagValidator.TryValidate` es un servicio estático/puro en `Assets/Scripts/03_Multiplayer/Validation/LoadLVBagValidator.cs`: no depende de UnityEngine, singletons ni objetos de escena y no modifica el payload. `LVManager.TryValidateLoadLVBag` queda como fachada de compatibilidad.
- `OnlineNetworkClient.ProcessGame` valida el paquete de inicio antes de cambiar `reconnectCode`/`reconnectToken` y antes de llamar `StartGame`.
- `LVManager.StartGame` valida de nuevo antes de `levelStarting`, coroutines, selectores, paneles y BattleUI.
- `LV.ClientLoadLv` vuelve a validar antes de resetear y aplicar los datos de nivel.
- Se validan tipo de operación, nombre/tamaño del nivel, token, cantidad y unicidad de jugadores, longitudes/nombres de jugador, cantidades de cartas no negativas, cuatro opciones, enums de música/banco/mapa/estados/zombis y consistencia de splits. Los IDs de nivel se dejan definidos por catálogo: `-1` es un sentinel válido para contenido custom. Los splits vacíos siguen permitidos para modos especiales.
- `ProjectAuditRunner` ejecutó 15 fixtures (válido normal, válido especial y 13 inválidos/límites): 15 PASS, 0 fallos. Unity 2022.3.62f3 compiló scripts y el batch audit terminó con exit code 0. La evidencia Unity se conserva en `AuditReports/UnityEditor/00-summary.md`, separada de los CSV estáticos para evitar que una auditoría sobrescriba a la otra. `Tools/test_load_lv_bag_validation.py` protege pureza, orden y campos consumidos.

### Migración de almacenamiento Windows

- La copia recursiva rechaza directorios origen/destino con `FileAttributes.ReparsePoint` y archivos origen que sean reparse points; no sigue junctions ni symlinks.
- Se usa un lock exclusivo `.legacy-migration.lock` para impedir que dos procesos migren el árbol simultáneamente.
- Los temporales son únicos, se crean con `CreateNew` en el mismo directorio, se vacían con `Flush(true)`, se verifican byte a byte y se renombran sin sobrescribir destinos.
- El manifiesto de conflictos deduplica pares origen/destino. Un árbol incompleto escribe `legacy-migration-incomplete.txt` y bloquea el inicio/carga de perfiles para no crear un árbol nuevo parcial mientras conserva intactos los originales.
- `Tools/restore_legacy_conflict.ps1` permite recuperar un `.legacy-conflict` o `.legacy-conflict-N` solo si el destino no existe o ya coincide; verifica SHA-256 y nunca sobrescribe datos distintos. Prueba reproducible temporal: restauración correcta y bloqueo de overwrite, PASS.
- `Tools/test_restore_legacy_conflict.ps1` reproduce restauración, reintento idempotente y rechazo de overwrite diferente; PASS.
- `Tools/test_windows_save_migration.py`: **12/12 PASS**. `Tools/test_windows_storage_acl.ps1`: **2/2 PASS** con ACL Windows real; al denegar lectura del origen el migrador falla, escribe marcador incompleto y conserva el archivo original; al denegar escritura del destino falla antes de copiar y conserva el origen. Las ACL temporales se restauraron y los directorios de prueba se eliminaron.
- La lógica de filesystem se extrajo de `GameManager` a `LegacyWindowsStorageMigrator`, sin dependencia de Unity. El Editor ejecutó seis fixtures con filesystem temporal real: copia saves/custom preservando origen, conflicto + manifest idempotente, migración incompleta + retry, temporal huérfano por interrupción, lock exclusivo y junction real rechazada; 6 PASS, 0 fallos, 0 skips. El binario bajo `Program Files`, interrupción de un Player y dos procesos Player completos siguen pendientes.

### Mapa vigente para reconstruir la escena

- `Assets/SCRIPT_MAP.csv` se regeneró desde los 478 `.cs` actuales y los índices de auditoría. `Tools/generate_script_map.py` reproduce el CSV y `Tools/test_generate_script_map.py` valida cobertura, GUIDs y colisiones.
- Resultado: 478/478 scripts, 0 `.meta`/GUID ausentes, 0 filas obsoletas del catálogo y 0 scripts actuales sin fila. La colisión de basename `SwampStone.cs` queda preservada como dos rutas y GUIDs distintos; no se fusionan ni se elige un destino por nombre.
- Cada fila incluye ruta, GUID, namespace, declaraciones/herencia, área y destino candidato, riesgo, adjuntos de escena/prefab, IDs de GameObject/componente, campos serializados candidatos, firmas/métodos, callers textuales candidatos y aristas de dependencias entrantes/salientes. Las referencias serializadas asociadas solo a ruta de GameObject se marcan explícitamente como candidatas ambiguas, no como binding exacto a un componente.
- La asignación semántica final de ownership de los 21 pares entre raíces y 17 cruces Canvas sigue abierta; el mapa evita perder información, pero no autoriza movimientos automáticos. Los 19 basenames no representados por el CSV antiguo quedan cubiertos por el mapa del árbol actual.
- `SCENE_REBUILD_DEPENDENCY_MATRIX.md` detalla los 21 pares de raíces (75 aristas) y el recálculo por propiedades de 17 pares Canvas (48 aristas, incluyendo `<CanvasRoot>` como owner); resuelve la discrepancia con el recuento previo de 12. Incluye las ambigüedades de TMP/input/player labels y contratos de extracción por dominio.
- Suite Python completa tras estos cambios: 120/120 PASS.

### Seguridad de transporte: UTP 2.1.0, DTLS LAN y Relay

- La auditoría confirmó que UTP 1.5.0 no expone `UseEncryption` ni `SetServerSecrets`/`SetClientSecrets`; esas APIs aparecen con `UTP_TRANSPORT_2_0_ABOVE`. Se actualizó `com.unity.transport` a 2.1.0, compatible con Unity 2022.2/LTS y con el version define `UTP_TRANSPORT_2_1_ABOVE` de NGO 1.12.2. Unity 2022.3.62f3 resolvió el paquete y compiló el proyecto.
- `LanTransportSecurity` configura `UseEncryption=true` y secrets en host/cliente directos. Host carga certificado + clave; cliente pinnea el certificado público y common name `pavo-lan-host`. Si falta PEM, el archivo supera 64 KiB o es reparse point, LAN falla cerrado antes de StartHost/StartClient.
- `Tools/New-LanCertificate.ps1` crea certificado autofirmado RSA-3072 con CN/SAN `pavo-lan-host`, ACL restringida al usuario y PEM separados. Solo el certificado público se copia a clientes; la clave privada permanece en host. `Tools/test_lan_certificate.ps1` valida el par y ACL.
- Relay ahora activa también `UseEncryption=true` antes de `SetRelayServerData`; conserva `RelayConnectionType="dtls"`. Cuatro fixtures Unity verificaron fail-closed, configuración host, pinning cliente y Relay encryption: 4 PASS, 0 fallos.
- El runtime PowerShell disponible para esta ejecución fue 5.1: ambos scripts PS7 se parsearon, pero el generador/test de certificado no se ejecutó. Tampoco se ejecutó handshake LAN real, prueba MITM o sesión Relay remota; no declarar el cifrado funcional end-to-end hasta validar esos escenarios con dos builds.
- El probe GLES2 usa temporalmente Gamma/OpenGLES2, pero el baseline del proyecto debe seguir en Linear con Auto Graphics API y Vulkan/OpenGLES3. Se ejecutó `ProjectAuditRunner.RestoreAndroidGraphicsProjectBaseline`; `ProjectSettings/ProjectSettings.asset` volvió a coincidir con HEAD y ya no tiene diff.

### Pendiente que no se debe marcar como resuelto (estado previo a la primera migración)

- No se han movido aún escenas, prefabs ni scripts. La nueva escena requiere completar la resolución de ownership por instancia, definir contratos entre CoreServices/Frontend/GameplayWorld/GameplayHUD/MultiplayerSession y migrar en lotes con verificación GUID/fileID/UnityEvents/AnimationEvents.
- Los seis estados Animator `New State` con `m_Motion: {fileID: 0}` y las dos referencias SWF ausentes no se rellenan ni eliminan sin recursos/fuentes verificables.
- Los artefactos de auditoría generados se respaldaron antes de las ejecuciones Unity. Los logs de ejecución se mantienen fuera del conjunto de publicación.

## Primera migración real de escena: FrontendCatalog (13-12-2026)

Esta sección supersede únicamente las afirmaciones históricas anteriores que indicaban que todavía no se había movido ninguna escena. No significa que la reconstrucción arquitectónica completa esté terminada.

- Se creó `Assets/Scenes/FrontendCatalog.unity` como escena aditiva y se trasladaron desde `level0.unity` cuatro raíces autocontenidas: `AcvmentScence`, `AlmanacScence`, `AwardScene` y `StoreScence`.
- La evidencia de ownership previa al movimiento (`AuditReports/46-scene-root-dependency-summary.csv` y `44-scene-unityevent-exact-index.csv`) no encontró aristas serializadas entre esas raíces y raíces externas, ni UnityEvents persistentes externos que apuntaran a ellas. El migrador vuelve a exigir esos informes y rechaza el movimiento si encuentra una dependencia externa.
- `FrontendCatalogSceneMigration` inspeccionó y mapeó 901 GameObjects/componentes persistentes. Conservó los local fileIDs, GUIDs de scripts y propietarios; registró el remapeo del GUID de escena en `AuditReports/UnityEditor/FrontendCatalog-migration-map.csv`. Tres `MeshFilter` transitorios sin identidad persistente se excluyeron explícitamente y se comprobó que el recuento no cambiara tras recargar la escena desde disco.
- Se capturaron y verificaron 1.099 referencias serializadas no nulas antes/después de guardar, cerrar y volver a abrir `FrontendCatalog.unity`. No se movieron prefabs ni scripts y no se reescribieron GUID de `.meta`.
- Unity Editor 2022.3.62f3: 656 componentes inspeccionados en las cuatro raíces, 0 Missing Scripts; cuatro raíces presentes solo en la escena nueva; Build Settings habilitado; migración 0 fallos. `ProjectAuditRunner.RunBatch` terminó con exit code 0.
- `FrontendCatalogSceneBootstrap` carga la escena aditivamente al cargar `level0`; `GameManager` espera a que la escena esté lista antes de cargar ajustes/perfil y bloquea el inicio si el loader informa un error.
- `Assets/SCRIPT_MAP.csv` se regeneró desde el árbol actual: 480/480 scripts, 0 GUID `.meta` ausentes, 0 filas obsoletas y 0 scripts sin fila. La coincidencia de basename `SwampStone.cs` se conserva como dos rutas/GUID y dos tipos distintos (`SwampStone` y `StartScene.SwampStone`); no se fusiona ni se mueve por nombre.
- Pruebas Python vigentes: 121/121 PASS, incluida `Tools/test_frontend_catalog_migration.py` y el gate de shaders TMP activos. `git diff --check`: PASS; solo advertencias de conversión LF/CRLF de Git.

### Límites de esta primera migración

- No se ha ejecutado Play Mode ni una validación visual del frontend; la carga aditiva está verificada por Editor batch, no funcionalmente en runtime.
- `Canvas`, `Managers`, `GameManager`, Multiplayer, cámara, mundo y los subárboles con dependencias cruzadas siguen sin migrarse. La matriz de contratos sigue siendo una guía de migración, no una autorización para moverlos sin resolver bindings exactos.
- Los seis Animator states sin motion y las dos referencias SWF ausentes siguen sin recurso fuente verificable; no se inventaron clips.
- Los handshakes LAN/Relay reales, replay/RNG/TTL/carreras de reconexión y Player bajo `Program Files`/ACL siguen requiriendo infraestructura externa.
- La auditoría y esta migración se deben publicar como commits de la rama `refactor/architecture-audit`; no se debe fusionar PR #4 como parte de esta publicación.

## Continuación: refresco exacto del grafo después de FrontendCatalog (13-12-2026)

- Checkout de entrada verificado: `eea26d2a7f39c9ddfd03910ec89a129ba97126f9`, rama `refactor/architecture-audit`, sincronizado con origin y limpio.
- Se reejecutó `Pavo.EditorAudit.SceneOwnershipReferenceAudit.Run` con Unity 2022.3.62f3. Salida confirmada exit code 0. Se regeneraron los índices exactos 42–44 para `Boot`, `level0` y `FrontendCatalog`.
- Composición actual: 32 raíces (Boot 3, level0 25, FrontendCatalog 4), 1.633 GameObjects y 4.969 componentes; cero Missing Scripts. 166/166 UnityEvents persistentes resueltos. El grafo tiene 12.960 referencias (9.157 scene-object, 3.799 assets, 3 built-in/no persistentes y 1 ausente); cero edges serializados entre escenas.
- Se añadió `Tools/generate_scene_dependency_reports.py` para reconstruir 45–47 determinísticamente desde el grafo exacto 42 y `Tools/test_generate_scene_dependency_reports.py` con 4 pruebas. Resultados: 9.157 edges, 53 grupos root-to-root, 21 pares cross-root/75 edges en level0 y 39 grupos Canvas/subtree (incluye Boot loader). Suite Python: 125/125 PASS.
- Se actualizó `SCENE_REBUILD_DEPENDENCY_MATRIX.md` para identificar las tres escenas y distinguir el subconjunto de campos Canvas (17 pares/48 edges) del índice exacto completo (39 grupos). Se añadió `AuditReports/49-current-scene-dependency-refresh.md` y addendum a `SCENE_INSTANCE_OWNERSHIP_AUDIT.md`.
- Siguiente pendiente de arquitectura: resolver por instancia los bindings de `Managers`/`GameManager` y los contratos entre HUD, mundo y MultiplayerSession. No mover esos roots como bloques. El Play Mode de arranque/navegación FrontendCatalog sigue pendiente; no se declara validado por el batch audit.

## Continuación: bindings exactos de Managers y GameManager (13-12-2026)

- Se añadieron `Tools/generate_scene_component_binding_reports.py` y `Tools/test_generate_scene_component_binding_reports.py`. Derivan informes 50–52 del grafo exacto 42 y de `18-script-dependency-edges.csv`.
- `Managers` GO local fileID 597: nueve scripts con component fileIDs `PlayerManager 5451`, `PlantManager 5452`, `ZombieManager 5453`, `LV 5455`, `LV2 5459`, `LVManager 5454`, `SkyManager 5456`, `NormalSprite 5457`, `LvItemManager 5458`. El orden actual difiere de la lista histórica y queda corregido en `SCENE_INSTANCE_OWNERSHIP_AUDIT.md`.
- En aquel estado del grafo se verificaron 97 bindings serializados exactos: LVManager 2, SkyManager 20 y NormalSprite 75. La migración del catálogo descrita abajo supersede el conteo de bindings.
- El índice anterior tenía 515 registros estáticos; el grafo actualizado incluye 516, incluido el tipo `NormalSpriteCatalog`. Estos números no son runtime call counts.
- Pruebas del bloque: 4/4 PASS; suite completa: 129/129 PASS. Documentación de ownership y contratos en `SCENE_REBUILD_COMPONENT_BINDINGS.md`; informes exactos en `AuditReports/50-manager-component-binding-inventory.csv`, `51-persistent-game-manager-binding-inventory.csv`, `52-manager-script-dependency-edges.csv`.
- No se movió ningún objeto de Managers/GameManager. El siguiente paso es implementar primero los puertos de HUD/estadísticas/audio/autoridad, con pruebas de comportamiento antes de mover componentes.

## Continuación: extracción de NormalSpriteCatalog (14-12-2026)

- Se creó `NormalSpriteCatalog : ScriptableObject` y el asset `Assets/Data/NormalSpriteCatalog.asset` (GUID `c931f6cb3e6eae740aa6d21bdaca7f24`, local fileID `11400000`). Contiene 38 campos y 75 referencias a assets (74 sprites, un prefab).
- Unity Editor `Pavo.EditorAudit.NormalSpriteCatalogMigration.RunBatch`: exit code 0; log `NormalSpriteCatalogMigration: PASS`. La herramienta comparó los 75 pares GUID/local fileID antes y después de guardar/reabrir y preservó el `GlobalObjectId` del componente `NormalSprite` (local fileID `5457`).
- `NormalSprite` conserva el singleton y los nombres de API de lectura, ahora como propiedades read-only respaldadas por el catálogo. La escena conserva únicamente la referencia `catalog`; se quitaron los 75 bindings duplicados del componente.
- Se comprobó que hay 69 referencias textuales a miembros del catálogo en código y no se encontraron asignaciones/mutaciones directas de esos miembros. Esto es análisis estático, no prueba de comportamiento runtime.
- Se volvió a ejecutar `SceneOwnershipReferenceAudit.Run`: exit code 0; 3 escenas, 1.633 GameObjects, 4.969 componentes, 12.885 referencias, 166 UnityEvents persistentes y 1 referencia ausente preexistente/no atribuida.
- Grafo 42 actualizado: 12.886 filas con cabecera. Managers ahora tiene 23 bindings directos (LVManager 2, SkyManager 20, NormalSprite 1); GameManager mantiene 6. El índice de código 18 queda en 516 edges.
- Nuevos checks `Tools/test_normal_sprite_catalog_migration.py` (4 casos); `Tools/test_generate_script_map.py` actualizado a 482 scripts. La suite completa debe repetirse después de los conteos corregidos.
- Aún pendiente: Play Mode y validación visual de los consumidores; no se declara funcionalmente validado el catálogo hasta ejecutar esas pruebas.

## Continuación: puerto de presentación del roster de batalla (14-12-2026)

- Se añadieron `IBattlePlayerRosterPresentation`, `BattlePlayerRosterPresentationRegistry` y `BattlePlayerListPresentationAdapter`. `LVManager` ya no mantiene referencias serializadas directas a `BattlePlayerList` ni a `FlagMeterui`; la primera dependencia se resuelve por el puerto y la segunda fue retirada por estar sin uso en código.
- El adaptador se instaló en el root activo `Canvas`, no en `Canvas/Battle` (que inicia inactivo), para que el registro exista antes de cargar el nivel. Mantiene la misma secuencia anterior: activar `BattlePlayerList.gameObject` y llamar `LoadAllSeedBank`.
- Migración Editor `Pavo.EditorAudit.LevelPresentationAdapterMigration.RunBatch`: exit code 0; `LevelPresentationAdapterMigration: PASS`. Preservó LVManager local fileID `5454`, BattlePlayerList `5914` y Canvas root `914`; adapter nuevo `196579828`. Guardado/reapertura verificó el binding y la ausencia de los campos legacy.
- Se volvió a ejecutar el ProjectAuditRunner, que ahora también regenera el grafo exacto 42–44: exit code 0, 3 escenas, 1.633 GameObjects, 4.970 componentes, 12.886 referencias y 166 UnityEvents persistentes; 1 missing reference conocida/no atribuida.
- Los reportes 45–47/50–52/53 se regeneraron: 21 pares cross-root/73 edges; Managers 21 bindings (LVManager 0, SkyManager 20, NormalSprite 1); GameManager 6; adapter 1 binding a BattlePlayerList; 517 edges estáticos entre los nueve scripts Managers.
- `Assets/SCRIPT_MAP.csv` actualizado a 486 scripts, 0 GUID ausentes, 0 filas faltantes/obsoletas. `Tools/test_battle_roster_presentation_port.py` añade seis checks sobre contrato, registro, lifecycle, secuencia de activación y binding exacto.
- Pendiente: Play Mode de activación/visibilidad, carga del roster y prueba PvP host/cliente. El batch de Editor confirma wiring/compilación, no comportamiento runtime.
- Validación final de este bloque: ProjectAuditRunner + SceneOwnershipReferenceAudit exit code 0; suite Python **139/139 PASS** en ese momento; `git diff --check` PASS. El bloque fue publicado en `556a2423`; el conteo posterior de pruebas incluye los tests nuevos de StatsRecorder.

## Continuación: extracción de StatsRecorder (14-12-2026)

- Se creó `StatsRecorder` como servicio estático para `EnsureStatsCapacity`, `AddStatsNum` y `ClearStatsNum`, usando `GameManager.Instance.StatsAcvSave`. Conserva saturación `int`, umbrales de logros `Money100w`/`ClickMoney100` y guardas de save/index.
- `StatsManager` sigue siendo la vista de estadísticas y mantiene métodos públicos compatibles que delegan en `StatsRecorder`; no se movió ni se eliminó el componente UI.
- Se migraron las 22 llamadas de escritura distribuidas por GameManager, Sun, StoreGoods, AcvmentManager, SeedBank, Shovel, Allcoin, PlayerManager, GoldMagnet, Magnetshroom, GoOtherMap, LawnMower, LVManager, Vase y SkyManager. No queda ninguna llamada `StatsManager.Instance.AddStatsNum` ni `GameManager.Instance.StatsManager` en `Assets/Scripts`.
- `GameManager` inicializa la capacidad de estadísticas directamente con `StatsRecorder`; ya no depende de que `StatsManager.Awake` haya ocurrido para registrar ni dimensionar los datos.
- `SkyManager` y `GameManager` ya no serializan `StatsManager`; las dos referencias al componente UI fueron eliminadas. Se preservaron SkyManager fileID `5456`, GameManager fileID `1776070181` y StatsManager UI fileID `5721`.
- Migración Editor `Pavo.EditorAudit.StatsRecorderMigration.RunBatch`: exit code 0; `StatsRecorderMigration: PASS`; guardado/reapertura de `level0` y GlobalObjectIds preservados. Evidencia: `AuditReports/UnityEditor/StatsRecorder-migration-map.csv` y `StatsRecorder-migration-summary.md`.
- ProjectAuditRunner + SceneOwnershipReferenceAudit posteriores: exit code 0; 3 escenas, 1.633 GameObjects, 4.970 componentes, 12.884 referencias y 166 UnityEvents persistentes; 1 missing reference conocida/no atribuida. Grafo 42: 12.885 filas incluyendo missing; 9.155 scene-object edges; 21 pares/71 edges cross-root.
- Managers queda en 20 bindings directos (LVManager 0, SkyManager 19, NormalSprite 1); GameManager conserva 5 bindings a ChooseSave. Los nueve scripts de Managers mantienen 517 edges estáticos de dependencia.
- El inventario actualizado contiene 488 scripts y 6.615 metas; 0 GUID meta ausentes, 0 filas faltantes/obsoletas.
- Pendiente: prueba funcional de persistencia de estadísticas en Play Mode, cambio de perfil y logro thresholds; la auditoría actual es estática/Editor, no una sesión runtime.
- Validación de cierre estático: suite Python completa **147/147 PASS** y `git diff --check` PASS. Unity ProjectAuditRunner + SceneOwnershipReferenceAudit terminaron con exit code 0 después de la migración.
- El validador histórico `Tools/centralize_stats_recording.py` fue convertido en verificación read-only del nuevo contrato: 22 callsites, cero dependencias de escritura en `StatsManager` y cero archivos escritos incluso con `--apply`.
- El código y la evidencia principal de StatsRecorder ya están publicados en `e01f80cd`; este addendum completa la guía de bindings/validación en `SCENE_REBUILD_COMPONENT_BINDINGS.md`.

## Continuación: puertos de estado y presentación del clima (14-12-2026)

- Se añadieron `IWeatherStateProvider`, `WeatherStateRegistry`, `IWeatherPresentation` y `WeatherPresentationAdapter`.
- `SkyManager` implementa el proveedor de estado y registra/desregistra su ciclo enabled. `Timetable` ya no serializa ni llama al tipo concreto `SkyManager`; consulta el estado por `WeatherStateRegistry`.
- `SkyManager` reemplazó el campo concreto `Timetable` por un `MonoBehaviour` serializado consumido como `IWeatherPresentation`. El adaptador del root activo `Canvas` conserva el binding al `Timetable` inactivo y delega `UpdateTime`, `UpdateWeather` y `UpdateWeatherReport`.
- `LV.cs` ya no accede a `SkyManager.Instance.timetable`; llama `SkyManager.Instance.UpdateWeatherReport()`.
- Se eliminó el ciclo serializado `SkyManager.timetable` ↔ `Timetable.skyManager`. Identidades preservadas: SkyManager `5456`, Timetable `6193`, Canvas root `914`; el adaptador nuevo es `196579829`. Los adapters previos permanecen intactos.
- Editor migration `Pavo.EditorAudit.WeatherPresentationPortMigration.RunBatch`: exit code 0, `WeatherPresentationPortMigration: PASS`, save/reopen e identidad GlobalObjectId verificados. Evidencia: `AuditReports/UnityEditor/WeatherPresentationPort-migration-map.csv`, resumen y `AuditReports/54-weather-presentation-port-bindings.csv`.
- ProjectAuditRunner posterior: exit code 0; 3 escenas, 1.633 GameObjects, 4.971 componentes, 12.886 referencias, 166 UnityEvents persistentes y 1 referencia missing conocida/no atribuida. Grafo 42: 12.887 filas, 9.156 scene-object edges, 21 pares/70 cross-root edges.
- Inventario estático: 493 scripts, 6.620 metas, 3.446 callsite records, 14.369 component records, 0 GUID duplicados y 0 meta GUID ausentes. Managers sigue con 20 bindings; GameManager con 5; los nueve scripts Managers tienen 520 edges de dependencia estática.
- Pendiente: Play Mode de iconos/indicadores de clima, activación del panel inactivo, cambios de escena y sincronización weather en host/cliente. El Editor audit verifica wiring/compilación, no comportamiento visual/runtime.
- Validación de cierre estático: suite Python **154/154 PASS**, `git diff --check` PASS, ProjectAuditRunner exit code 0 y los generadores 45–47/50–54 sincronizados con el grafo exacto.
- Este batch de puertos de clima está validado localmente y pendiente de commit/push; el Play Mode visual y la sincronización host/cliente siguen explícitamente abiertos.

## Implementación intermedia supersedida

La etapa que dejó dos referencias directas en `SkyManager` se consolidó en el adaptador único de `Canvas` y el registry de estado global documentados en la sección siguiente. Los conteos y el diseño de esta etapa no describen el head actual.

## Continuación: consolidación de gameplay ports en Canvas y estado de efectos (14-12-2026)

- Se consolidaron las dos referencias que el batch anterior había dejado directamente en `SkyManager`: ahora existe un único `gameplayPortsComponent` hacia `Canvas/SkyManagerGameplayPortsAdapter` (fileID `196579830`). El adaptador implementa `IGlobalEffectPresentation` e `IPvpTeamResolver` y es owner de las referencias concretas a `GobalEffManager` (`5086`) y `PvPSelector` (`6292`). `SkyManager` no contiene referencias a ninguno de esos tipos.
- Se mantuvieron los guards de disponibilidad PvP: `IPvpTeamResolver.IsReady` es false si no hay selector; `OnlineCollectSun` rechaza la solicitud no autorizada y `ClientSpawnSun` no crea soles de planta cuando faltan los servicios.
- Se preservan SkyManager `5456`, Canvas root `914`, GobalEffManager `5086`, PvPSelector `6292` y WeatherPresentationAdapter `196579829`; nuevo adapter `196579830`. El migrador Editor guarda/reabre `level0` y verifica los cuatro GlobalObjectIds de origen/destinos más el adapter.
- Se completó la extracción de consultas de estado global: `IGlobalEffectState` + `GlobalEffectStateRegistry` ofrecen lectura null-safe. Seis consultas de plantas/zombis dejaron de usar `GobalEffManager.Instance`; el provider registra OnEnable y desregistra OnDisable/OnDestroy. `GobalEffManager` sigue siendo owner de `CurrEffects` y presentador de iconos, por lo que el estado no se considera completamente extraído. Se eliminó un query en `PlantBase.ResetSpeedRate` cuyo resultado booleano se descartaba y no tenía efecto.
- ProjectAuditRunner + SceneOwnershipReferenceAudit: exit code 0; 3 escenas, 1.633 GameObjects, 4.972 componentes, 12.889 referencias no nulas + 1 missing conocida, 9.158 scene-object edges y 166 UnityEvents (166/166 targets/métodos encontrados). Grafo 42: 12.890 filas incluyendo missing; 21 pares/69 cross-root edges.
- Inventario estático: 499 scripts, 6.626 metas, 3.457 callsite records, 14.370 component records, 0 GUID duplicados, 0 meta GUID ausentes y 38 candidatos de coste por frame (sin Profiler, no son regresiones medidas). Managers: 19 bindings (SkyManager 18 + NormalSprite catálogo 1); GameManager: 5. El índice de nueve scripts Managers conserva 520 edges estáticos.
- Reportes actualizados: 45–47, 49–50, 52 y 55; 53–54 siguen registrando roster/clima. `SCENE_REBUILD_DEPENDENCY_MATRIX.md` y `SCENE_REBUILD_COMPONENT_BINDINGS.md` actualizados con el nuevo ownership.
- Editor migration `SkyManagerGameplayPortsMigration.RunBatch`: PASS; ProjectAuditRunner: PASS; tests enfocados de ports: 7/7 PASS y registry: 7/7 PASS; suite Python completa: **168/168 PASS**; `git diff --check`: PASS.
- Pendiente: Play Mode de PvP/efectos, activación/desactivación del Canvas, cambio de escena y transiciones; `GobalEffManager` sigue mezclando estado e iconos y debe separarse cuando exista un owner de GameplayWorld independiente.

## Continuación: contrato de overlay reutilizable para BackPanel (14-12-2026)

- Se extrajo `IUIFocusOverlay` y `UIFocusOverlayAdapter` en el root `Canvas`. `UIManager` ya no conserva `UIBackground` ni `UIBackgroundImage`; su único binding es `focusOverlayComponent` hacia el adaptador `196579831`.
- `UIManager.OpenAndFocusUI(bool)` y `CloseUI()` siguen existiendo como fachada compatible; `Adventure` continúa siendo el único caller de ambos métodos. El adaptador conserva `SetActive(true)`, la condición de color negro/alfa `0.4f` solo cuando `overlayImage` no es null, `SetActive(false)` y `SetSiblingIndex(0)`.
- BackPanel GO `1243`, RectTransform `4676`, CanvasRenderer `3666`, Image `4677`, Canvas root `914` y UIManager `5764` conservaron GlobalObjectIds. El parent sigue siendo Canvas transform `4458`; estado inactive, sibling index 0, localScale `(0,1,1)`, sprite BlockSprite GUID `46eff2bfa5ff457479bd977946ae1287`, alpha `0.4509804` y raycast target true verificados tras save/reopen. El antiguo `UIBackgroundImage` era null y sigue null en `overlayImage`.
- El subárbol BackPanel no tiene Animator ni UnityEvent persistente; los únicos componentes son RectTransform, CanvasRenderer e Image. No se cambió `Adventure` ni los eventos existentes de UIManager.
- Migrador `Pavo.EditorAudit.UIFocusOverlayMigration.RunBatch`: PASS en dos ejecuciones (primera transferencia y verificación idempotente tras retirar campos antiguos); ambos guardaron/reabrieron la escena y comprobaron los GlobalObjectIds.
- ProjectAuditRunner: exit code 0; 3 escenas, 1.633 GameObjects, 4.973 componentes, 12.892 referencias no nulas + 1 missing conocida, 9.160 scene-object edges, 3.729 asset refs y 166 UnityEvents. Grafo 42: 12.893 filas incluyendo missing; 21 pares/69 cross-root edges.
- Inventario estático: 502 scripts, 6.629 metas, 3.476 callsite records, 14.371 component records, 17.338 serialized GUID refs, 0 GUID duplicados, 0 metas GUID ausentes, 0 AnimationEvent names sin candidato y 38 frame-cost candidates (sin evidencia Profiler).
- Reporte nuevo: `AuditReports/56-ui-focus-overlay-port-bindings.csv`; mapa migración en `AuditReports/UnityEditor/UIFocusOverlay-migration-map.csv` y resumen correspondiente. La matriz mantiene 17 pares/48 campos script-owned Canvas; BackPanel sigue bajo Canvas y su ownership se aisló mediante contrato.
- `AuditReports/40-canvas-script-field-dependency-audit.csv` también se actualizó: el binding `<CanvasRoot> → BackPanel` ahora identifica `UIFocusOverlayAdapter.overlayRoot`. El nuevo `Tools/refresh_canvas_field_inventory.py` deriva esa fila desde el grafo 42 y es idempotente; la matriz 17/48 no cambia.
- Validación de cierre estático: suite Python **176/176 PASS**, `ProjectAuditRunner.RunBatch` exit code 0, migrador `UIFocusOverlayMigration.RunBatch` PASS e `git diff --check` PASS.
- Pendiente: Play Mode de transición Adventure, alpha cuando haya Image asignado, raycast/sibling ordering y activación/desactivación del overlay. No se afirma validación visual/runtime.

## Continuación: MultiplayerCodePresentation y arquitectura de conexión (14-12-2026)

### Estado de entrada y preservación

- Checkout: `ale5is/pvzecopavo`, rama `refactor/architecture-audit`, HEAD `c731f578`; `git fetch origin` confirma `0 ahead / 0 behind` respecto a `origin/refactor/architecture-audit`.
- Se conservaron todos los cambios locales existentes y el trabajo adicional de esta pasada. Estado final: 47 archivos tracked modificados, 34 archivos nuevos sin tracking, 0 staged. No se hizo commit, push ni merge.
- `CONTINUATION_RULES.md` se volvió a leer completo. No se usó reset, checkout, restore ni limpieza de archivos ajenos.

### Responsabilidades separadas

- `MultiplayerUI` (`level0` component fileID `196579827`) queda como coordinador/fachada compatible de los ocho UnityEvents persistentes; ya no accede directamente a `GameManager`, `OnlineNetworkServer`, `OnlineNetworkClient`, `NetworkManager`, TMP ni `UnityWebRequest`.
- Puertos consumidos por MultiplayerUI: `IMultiplayerConnectionForms`, `IMultiplayerSessionService`, `IMultiplayerConnectionFeedback` e `IMultiplayerCodePresentation`.
- Adaptadores/servicio en el Canvas root `914`: `MultiplayerCodePresentationAdapter` `196579832`, `MultiplayerSessionService` `196579833`, `MultiplayerConnectionFormsAdapter` `196579834` y `MultiplayerConnectionFeedbackAdapter` `196579835`.
- `MultiplayerConnectionFormsAdapter` es owner de los cuatro form roots originales y nueve TMP_InputFields; conserva default port `7777`, visibilidad/reset y escritura de IP pública solo cuando el campo está vacío.
- `MultiplayerSessionService` es owner de LAN/Relay start/join/leave, cancelación, validación IP/puerto y acceso a los servicios de red. `relayMaxConnections` vive como campo serializado del componente con default efectivo `3`; al coincidir con el inicializador Unity no escribe un override YAML redundante, pero el campo permanece editable en Inspector.
- `MultiplayerConnectionFeedbackAdapter` presenta errores mediante el `UIManager.LogPanel` existente. `OnlineNetworkClient` emite eventos sin depender de UIManager/MultiplayerUI; `MultiplayerSessionService` los reenvía y administra subscriptions idempotentes.
- `MultiplayerCodePresentationAdapter` conserva el `CodeUI` existente. Se mantienen las operaciones protegidas de creación/cierre Relay, navegación, cancelación por generación y restauración temporizada de “Copied”.

### Integridad de escena y UnityEvents

- No se movieron los cuatro form roots ni sus hijos; no se alteraron jerarquías, RectTransforms, Buttons, Images, TMP, sprites ni layouts. No se añadieron GameObjects visuales ni se modificaron prefabs.
- El migrador compara antes/después los GlobalObjectIds y el estado serializado completo de los cuatro form trees y del CodeButton: activeSelf, Transform/RectTransform, Button, Image, TMP, referencias a sprites y datos persistentes de UnityEvents.
- Los ocho UnityEvents mantienen source Button fileID, form root, listener index, target MultiplayerUI y método exactos. La migración verifica cada identidad y listener, además de comparar el snapshot previo/posterior.
- Los cuatro status TMP fields siguen null deliberadamente: el inventario de 39 TMP_Text bajo los cuatro roots no encontró un objeto dedicado status/error/message. Los errores usan el LogPanel existente, cuyo enlace UIManager `5764` → LogPanel `6016` → Text `2092101504` y Confirm Button `1554633400` se validó. El progreso/éxito no se muestra inline hasta que exista un diseño de status view; no se inventaron elementos visuales.
- La revisión de 250 prefabs no encontró los cuatro form roots ni referencias a los nuevos adapters; los formularios actuales son scene-owned y no justifican conversión a prefabs.
- La escena `level0.unity` tiene un diff de 96 líneas (75 inserciones/21 eliminaciones), solo por nuevos componentes/referencias y transferencia de bindings. La segunda ejecución del migrador preservó el SHA-256 exacto de la escena; no hubo normalización masiva YAML.

### Ciclo de vida y validación

- Relay host/client awaits tienen generación/cancelación; navegación invalida operaciones pendientes y evita iniciar un cliente obsoleto. Las subscriptions del servicio son idempotentes y se retiran en disable/destroy. Al destruir un cliente conectado se cierra el cliente-only session sin apagar un host/server.
- Preview Scene: PASS para reset/visibilidad/lectura de formularios, clicks duplicados, navegación durante operaciones asíncronas, cancelación LAN/Relay, errores de servicio, presentación fallida y cierre del host, destrucción/disable, forwarding de eventos exactamente una vez, re-suscripción y LogPanel Confirm/reconnect.
- `MultiplayerConnectionArchitectureMigration.RunBatch`: PASS; `MultiplayerCodePresentation` y `MultiplayerConnectionArchitecture` validation integradas en `ProjectAuditRunner.RunBatch`.
- Unity Editor `2022.3.62f3`: ProjectAuditRunner PASS, 3/3 escenas y 250/250 prefabs inspeccionados, 0 Missing Scripts, 186 UnityEvents persistentes con 0 métodos sin resolver, 427 AnimationEvents con 0 candidatos sin resolver. Persisten dos referencias FTRuntime.SwfClip `_clip` ajenas a este trabajo: `Zombie_digger/Digger_rising_dirt` y `level0/New/Zombie_boss.fla._Stage_`.
- Auditoría estática: 513 scripts, 416 clips, 155 controllers, 250 prefabs, 3 escenas, 6.640 metas, 0 GUID duplicados. Generadores de informes ejecutados y `Assets/SCRIPT_MAP.csv` actualizado.
- Suite Python completa: **205/205 PASS**; `py_compile` de herramientas afectadas PASS; `git diff --check` PASS (solo avisos Git de normalización LF/CRLF, sin errores de whitespace).

### Pendientes explícitos

1. Ejecutar Play Mode con host LAN, host Relay y cliente remoto para comprobar conexión real, timeout, desconexión, reconexión y presentación visual. No se ejecutó una conexión Relay real ni se construyó un Player standalone.
2. Si se desea mostrar progreso/éxito dentro de los formularios, diseñar primero un status view; no existen TMP targets actuales. Los errores ya usan el LogPanel existente.
3. Recuperar los dos clips SWF ausentes indicados arriba; no crear placeholders ni asignar assets inventados.
4. Revisar el diff completo y mantener los cambios locales sin publicar hasta autorización expresa.

## Actualización de integración de sesión y eventos (14-12-2026)

Esta actualización supersede el estado de validación y ciclo de vida descrito en las secciones inmediatamente anteriores; no altera los pendientes de Play Mode ni los hallazgos SWF ajenos al PR.

- `MultiplayerSessionService` implementa los tres eventos del contrato (`ConnectionEstablished`, `ConnectionMessageRequested`, `ConnectionConfirmRequested`) y reenvía los eventos del `OnlineNetworkClient` con payload y flag de reconexión intactos. No se añadieron accessors/eventos artificiales.
- `EnsureClientEventSubscription` solo suscribe mientras el servicio está activo, evita duplicados por identidad CLR, cambia correctamente de instancia cliente y limpia referencias de clientes destruidos. `OnlineNetworkClient.OnDestroy` libera sus tres listas de invocación; `MultiplayerUI` y el servicio retiran sus listeners en disable/destroy.
- El Preview Scene ejecuta los productores reales: `ConnectSuccess`, `ProcessConnection` con rechazo del servidor y `WaitLog` con timeout. Verifica forwarding exactamente una vez, estado online del productor de éxito, mensaje/flag de reconexión, confirmación de timeout, reemplazo de cliente y re-suscripción tras enable/disable.
- `MultiplayerSessionService.OnDisable` aborta únicamente operaciones pendientes: consulta HTTP de IP pública, asignación Relay y handshake de cliente-only. Los guards posteriores a cada `await` cierran un host o cancelan un cliente si el servicio quedó inactivo antes de completar. No apaga sesiones ya establecidas. `FetchPublicIpAddress` no inicia HTTP si el servicio está deshabilitado; la cancelación invalida la generación y ejecuta `UnityWebRequest.Abort()` cuando hay una solicitud activa. `MultiplayerUI` coordina la cancelación al invalidar la navegación y ya no posee acceso HTTP.
- El feedback sigue el recorrido real `OnlineNetworkClient` → `MultiplayerSessionService` → `MultiplayerUI` → `MultiplayerConnectionFeedbackAdapter` → `UIManager.LogPanel`. Los errores de formulario sin status TMP también usan LogPanel; progreso/éxito inline continúa sin mostrarse porque no existe un status view diseñado.
- `ProjectAuditRunner.RunBatch` se ejecutó de nuevo con Unity 2022.3.62f3: compilación de scripts sin errores, `MultiplayerCodePresentation validation: PASS`, `MultiplayerConnectionArchitecture validation: PASS`, auditoría completa finalizada y exit code 0. La escena permaneció byte por byte igual durante la auditoría: SHA-256 `98BD5BEF4484B6042FBB45F7C5D6705208933EB43209DCBAF277A1134F57E316` antes y después.
- La auditoría Editor inspeccionó 3/3 escenas y 250/250 prefabs, encontró 0 Missing Scripts, 186 UnityEvents persistentes sin métodos no resueltos y 427 AnimationEvents sin candidatos faltantes. Persisten dos referencias `_clip` de FTRuntime: sus GUID no tienen `.meta` en `Assets` y ambas referencias ya existen en `HEAD` (`Zombie_digger/Digger_rising_dirt` y `level0/New/Zombie_boss.fla._Stage_`); no se modificaron.
- La única advertencia de compilación observada es preexistente y ajena a este trabajo: `ZombieManager.cs(1629,7)`, CS0219 (`num` asignada pero no usada). No hubo errores C#.
- Generadores estáticos, inventarios, mapa de scripts e informes se regeneraron; `Assets/SCRIPT_MAP.csv` cubre 513 scripts, 0 metas/GUID faltantes, 0 filas obsoletas y conserva la única colisión histórica de basename `SwampStone.cs` sin fusionarla. Prefabs: no contienen los cuatro roots ni referencias a los adapters nuevos.
- `python -m py_compile` de herramientas afectadas: PASS. Suite Python completa: **205/205 PASS**. `git diff --check`: PASS; Git solo avisa de normalización LF/CRLF en archivos preexistentes, sin errores de whitespace.
- Estado Git final contrastado con `git fetch origin`: rama `refactor/architecture-audit`, HEAD `c731f578b994ec5c864a2f6d4b830e516f458b43`, upstream `origin/refactor/architecture-audit`, divergencia `0/0`, commits locales pendientes `0`, 47 archivos tracked modificados, 34 archivos nuevos, 0 eliminados y 0 staged. No se hizo commit, push ni merge; todo el trabajo local permanece sin publicar.
- Límite funcional: no se ejecutó Play Mode, una conexión LAN/Relay real ni un Player standalone. Las pruebas Preview Scene no sustituyen la verificación de transporte con peers reales ni el orden de callbacks en runtime.

## Continuación: DropCardSpawnService y protocolo CardSpawn (14-12-2026)

Esta sección actualiza el estado de la rama después del lote 24; las notas anteriores de HEAD, inventario y suite Python son históricas.

- Se añadió `DropCardSpawnService` como owner del contrato `CardSpawn`: fábricas para `Drop`, `FromSky` y `ConveyerBelt`, y routing de mensajes recibidos hacia un `IDropCardSpawnReceiver`. El servicio no accede a singletons, `OnlineNetworkServer`, `Instantiate`, prefabs ni presentación.
- `SeedBank.ClientSpawnCard` permanece como fachada pública y delega el dispatch. `SeedBank` implementa el puerto de recepción con adaptadores privados que conservan los tres creadores existentes; `SpawnBeltCard(..., true)` sigue siendo la ruta de cliente sincronizado.
- `PlantCard` implementa `IDropCardSpawnedCard` mediante un adaptador explícito a su campo público `OnlineId`; no se cambió el campo ni el DTO serializado.
- Los tres productores conservan la asignación de `OnlineNetworkServer.Instance.ItemId` antes de construir y publicar el mensaje. `OnlineNetworkServer.SpawnDropCard` y el consumidor `OnlineNetworkClient` no cambiaron; tampoco cambió `CardSpawn` ni su JSON. La fábrica Drop mantiene exactamente la codificación `TwoFloat.x` (0 = izquierda, 1 = derecha) y `TwoFloat.y` (offset); Sky conserva `SpaPos`; Conveyor conserva solo ID/tipo/carta.
- `DropCardSpawnServiceMigration` prueba las tres formas de payload, dirección/offset, dispatch, IDs, entrada nula, tipo no soportado y creación fallida. `ProjectAuditRunner.RunBatch` integra la migración. La primera compilación detectó que el test Editor necesitaba `using SocketSave`; se corrigió y la segunda ejecución compiló sin errores y registró PASS para `DropCardSpawnServiceMigration` y `DropCardRegistryServiceMigration`.
- Inventario tras regeneración: 543 scripts, 6.670 `.meta`, 0 GUID faltantes, 0 filas de catálogo ausentes/obsoletas; permanece la colisión preexistente `SwampStone.cs` de dos rutas distintas.
- Suite Python completa: **306/306 PASS**; `compileall Tools` y `git diff --check` PASS. Unity 2022.3.62f3: `Tundra build success`; `ProjectAuditRunner.RunBatch` completado. Persiste solo el warning CS0219 preexistente de `ZombieManager.cs(1629,7)`.
- Límite funcional: la validación de payload/dispatch es Editor y estática; no se ejecutó Play Mode ni una sesión host/cliente real para verificar el comportamiento de las tres variantes en red. No se movieron la autoridad, el transporte, las coroutines de lluvia/cinta, la instanciación ni los GameObjects.
- Estado de publicación de este lote: commit `4c5bfa21a942e361fbeaef7f0d588a9433572baf` publicado y sincronizado con `origin/refactor/architecture-audit`. PR #4 permanece Draft y sin merge.

## Continuación: SeedBankCardSelectionService (14-12-2026)

- Se añadió `SeedBankCardSelectionService` como owner de reglas puras de navegación y lookup de slots mediante `ISeedBankCardSelectionSlot`: guards de selector/pausa, wrapping, existencia de selección activa, primer slot libre, lookup inverso por tipo y búsqueda por `CardId`.
- `SeedBank.CurrSelectedId` conserva el estado serializado y las operaciones visuales (selector activo/inactivo, `WantPlaceThis`, posiciones). La selección de un slot libre, `GetSelectedCardId` y `ClearChoose(int,bool)` delegan solo sus búsquedas/reglas; animaciones, mutaciones `AddChoose`/`ClearChoose`, contadores y transporte siguen en sus owners originales. Se eliminó el helper privado `HaveSelect` que quedó sin consumidores.
- `PlantCard` adapta el puerto sin añadir campos serializados. `IsSelectionSlotAlive => this != null` mantiene el null semantics de Unity para referencias destruidas; las búsquedas ignoran esos objetos. Las propiedades de tipo consultan `MyPlantCard`, no los campos cacheados de `PlantCard`, para preservar la identidad UI actual de Imitater y el comportamiento previo de `GetSelectedCardId`.
- No se modificaron `currSelectedId`, la lista `slotList`, la jerarquía, prefabs, escena, animaciones ni APIs públicas de `SeedBank`.
- `SeedBankCardSelectionServiceMigration` valida guardas de selector/pausa, navegación con y sin selección, wrapping, slots nulos/destruidos, primer slot libre, búsqueda inversa y búsqueda por ID. Se integró en `ProjectAuditRunner.RunBatch`.
- Validación local: suite Python **313/313 PASS**, `compileall Tools` PASS, `git diff --check` PASS. Unity 2022.3.62f3 `Tundra build success`; `ProjectAuditRunner.RunBatch` completado; `SeedBankCardSelectionServiceMigration`, `DropCardSpawnServiceMigration` y `DropCardRegistryServiceMigration` PASS. Solo permanece el warning CS0219 preexistente de `ZombieManager.cs(1629,7)`.
- Inventario regenerado: 545 scripts, 6.672 `.meta`, 0 GUID faltantes, 0 filas de catálogo ausentes/obsoletas; sigue documentada la colisión preexistente `SwampStone.cs` entre dos rutas.
- Límite funcional: no se ejecutó Play Mode para navegación real con teclado/touch, transición de selección remota, PvP ni animaciones; las pruebas de Editor verifican reglas y contratos, no el input/render runtime.
- Estado de publicación: pendiente de commit/push de este lote. PR #4 debe permanecer Draft y sin merge.

## Continuación: SeedBankSelectionMessageFactory (14-12-2026)

- Se añadió `SeedBankSelectionMessageFactory` como owner único de construcción del DTO `SocketSave.SelectCard`, con rutas explícitas client/host. Se migraron todos los productores existentes: `SeedBank.SendSelect`, `UIPlantCardNC.ClickThis`, `PlantCard.ClearChoose`, `BattlePlayerList.SelectCard` y `BattlePlayerList.CancelCard`.
- Se conservaron exactamente los valores previos de cada productor: selección local/client con `PlayerName=null`, `noAnim` según el callsite y `cardId`; host con `PlayerName`; liberación PvP de `BattlePlayerList` mantiene los enum por defecto y usa `noAnim = !needAnim`; el host `SeedBank.SendSelect` mantiene `cardId=0` (antes campo no asignado). No se movieron checks de autoridad, `BattlePlayerList` ni los transportes `OnlineNetworkClient.SelectCard` / `OnlineNetworkServer.SelectCard`.
- `SelectCard.cs` y el JSON no cambiaron. La búsqueda global confirma que los únicos `new SelectCard` restantes están dentro de las dos fábricas.
- `SeedBankSelectionMessageFactoryMigration` prueba selección/liberación client/host y round-trip JSON; se integra en `ProjectAuditRunner.RunBatch`.
- Validación local: suite Python **324/324 PASS**, `compileall Tools` y `git diff --check` PASS. Unity 2022.3.62f3 `Tundra build success`; `SeedBankSelectionMessageFactoryMigration`, `SeedBankAuxiliaryPresentationMigration`, `SeedBankCardSelectionServiceMigration`, `DropCardSpawnServiceMigration` y `DropCardRegistryServiceMigration` PASS; `ProjectAuditRunner.RunBatch` completado. Solo permanece el warning CS0219 preexistente en `ZombieManager.cs(1629,7)`.
- Inventario: 548 scripts, 6.675 `.meta`, 0 GUID faltantes, 0 filas ausentes/obsoletas en `SCRIPT_MAP` y catálogo; la colisión `SwampStone.cs` sigue siendo la única colisión de basename conocida.
- Límite funcional: no se ejecutó una sesión multiplayer host/cliente real. La prueba verifica los DTOs y JSON, no el comportamiento de servidor, el orden de paquetes ni la sincronización de UI en vivo.
- Estado de publicación: pendiente de commit/push de este lote. PR #4 debe permanecer Draft y sin merge.

## Continuación: SeedBank card-selection presentation adapter (14-12-2026)

- Se añadió `ISeedBankCardSelectionPresentation` y se extendió el `SeedBankAuxiliaryPresentationAdapter` que ya estaba unido a `Main Camera/SeedBankOffline`. El mismo componente ahora presenta las animaciones de elegir y liberar cartas; no se añadió otro GameObject, componente, campo serializado ni binding.
- `SeedBank.ChooseCard` conserva la búsqueda de slot, `AddChoose`, `isChoosed`, `ChoosedNum` y el resultado público; solo delega la animación. Ambas fachadas `ClearChoose` conservan sus mutaciones/contadores y delegan la presentación. `SeedBank` ya no contiene las dependencias de `Camera.main`, `PoolManager`, `UIManager` ni la construcción de `UIPlantCardAnimation` dentro de esos métodos.
- El adapter conserva los guards de `needAnimation`, cámara, pool, configuración, UI, prefab de animación y componente; mantiene parent, `CreateInit` y dirección/posición de `PlayChooseAnimation` para elección (`false`) y liberación (`true`). Si falta la presentación, la selección/liberación de gameplay continúa sin animación.
- `SeedBankAuxiliaryPresentationMigration` verifica que el componente de escena existente implemente el contrato y prueba las rutas de early-out sin animación en Preview Scene; sus comprobaciones de GlobalObjectId, jerarquía y bindings serializados siguen pasando.
- La auditoría del ciclo de vida encontró que `OnlineSeedBank` llama intencionalmente `UIPlantCardAnimation.CreateInit(..., null)` para animaciones de cartas remotas. El guard anterior rechazaba ese `PlantCard` nulo y destruía la animación antes de iniciarla, aunque la coroutine ya admite `PlantCard == null` como animación solo visual. Se retiró únicamente esa condición del guard; el registro global en `SeedBank.uICardAnims` se conserva. La Preview Scene ahora inicializa una animación con `PlantCard` nulo y verifica que se registre correctamente.
- `SeedBank.uICardAnims` permanece como campo público serializado: `UIPlantCardAnimation` lo usa para registrar/quitar instancias y `ClearCardSlot` lo recorre; además, `OnlineSeedBank` comparte ese registro global. No se movió su propiedad al adapter para no romper el campo serializado ni el cleanup de animaciones remotas sin una migración explícita del contrato.
- `Tools/test_seedbank_card_selection_presentation.py` protege el contrato, la implementación, los guards, las llamadas y que el adapter conserve exactamente sus cuatro campos `[SerializeField]` previos.
- Validación local: suite Python **319/319 PASS**, `compileall Tools` y `git diff --check` PASS. Unity 2022.3.62f3 `Tundra build success`; `SeedBankAuxiliaryPresentationMigration` (incluida inicialización remota con target nulo), `SeedBankCardSelectionServiceMigration`, `DropCardSpawnServiceMigration` y `DropCardRegistryServiceMigration` PASS; `ProjectAuditRunner.RunBatch` completado. Solo persiste el warning CS0219 preexistente en `ZombieManager.cs(1629,7)`.
- Inventario: 546 scripts, 6.673 `.meta`, 0 GUID faltantes, 0 filas ausentes/obsoletas en `SCRIPT_MAP` y catálogo; se conserva la colisión conocida `SwampStone.cs`.
- Límite funcional: no se ejecutó Play Mode para comprobar animaciones visibles, comportamiento de pooling ni transiciones PvP/cliente remoto. La validación Editor verifica la integración del adapter y la inicialización remota, no el aspecto runtime ni la trayectoria de las coroutines.
- Estado de publicación: pendiente de commit/push de este lote. PR #4 debe permanecer Draft y sin merge.

## Continuación: registro de UIPlantCardAnimation detrás del adapter (14-12-2026)

- Se extendió `ISeedBankCardSelectionPresentation` con `RegisterAnimation`, `UnregisterAnimation` y `ClearAnimations`. El `SeedBankAuxiliaryPresentationAdapter` ahora ejecuta el registro idempotente, la retirada y el teardown de animaciones; `UIPlantCardAnimation` ya no toca directamente la lista global.
- `SeedBank` conserva el campo público/serializado `uICardAnims` y añade fachadas compatibles `RegisterCardAnimation`, `UnregisterCardAnimation` y `ClearCardAnimations`. Las fachadas delegan en el adapter existente y tienen fallback si no hay adapter. `ClearCardSlot` conserva el mismo punto/orden de limpieza, pero ya no recorre la lista directamente.
- `UIPlantCardAnimation.CreateInit` y `DestroyThis` usan las fachadas de SeedBank; `OnlineSeedBank` mantiene el registro global compartido y el caso `PlantCard=null`. No se renombró ni eliminó `uICardAnims`, no se añadieron campos serializados, componentes ni GameObjects.
- La Preview Scene verifica el mismo binding serializado del adapter, inicialización remota, registro idempotente, unregister y limpieza de entradas nulas. Las pruebas Python verifican que el adapter posee las operaciones y que el componente de animación ya no accede a `SeedBank.uICardAnims` directamente.
- Validación local: suite Python **325/325 PASS**, `compileall Tools` y `git diff --check` PASS. Unity 2022.3.62f3 `Tundra build success`; `SeedBankAuxiliaryPresentationMigration`, `SeedBankSelectionMessageFactoryMigration`, `SeedBankCardSelectionServiceMigration`, `DropCardSpawnServiceMigration` y `DropCardRegistryServiceMigration` PASS; `ProjectAuditRunner.RunBatch` completado. Solo persiste el warning CS0219 preexistente de `ZombieManager.cs(1629,7)`.
- Límite funcional: no se ejecutó Play Mode para observar animaciones pooled reales, ni una sesión PvP remota. La prueba Preview verifica registro/fachadas/teardown de referencias nulas; no mide el ciclo de vida visual en ejecución.
- Estado de publicación: pendiente de commit/push de este lote. PR #4 debe permanecer Draft y sin merge.

## Continuación: SeedBankCardSlotAllocationService (14-12-2026)

- Se añadió `SeedBankCardSlotAllocationService` con el puerto `ISeedBankCardSlotAvailability` para centralizar la búsqueda del primer slot vacío y la regla de capacidad máxima. `PlantCard` implementa `IsCardSlotEmpty` usando exactamente `CardPlantType == Nope && CardZombieType == Nope` y un guard Unity-aware `IsCardSlotAlive => this != null`.
- `SeedBank.AddCard` conserva la guard PvP, unlock/no-CD, `AddChoose`, cooldown, `CanUnChoose`, contadores, creación del prefab, cambio de tamaño, parent, posición, escala y `CardId`. Solo delega la búsqueda del slot vacío y el check `canAddSlot && slotList.Count < 15`. No se movió `Instantiate` ni se cambiaron los campos serializados o la jerarquía.
- `SeedBankCardSlotAllocationServiceMigration` valida orden del primer slot vacío, entradas nulas/destruidas, slots ocupados y los límites 14/15/16. Está integrada en `ProjectAuditRunner.RunBatch`.
- Validación local: suite Python **331/331 PASS**, `compileall Tools` y `git diff --check` PASS. Unity 2022.3.62f3 `Tundra build success`; `SeedBankCardSlotAllocationServiceMigration`, `SeedBankSelectionMessageFactoryMigration`, `SeedBankAuxiliaryPresentationMigration`, `SeedBankCardSelectionServiceMigration`, `DropCardSpawnServiceMigration` y `DropCardRegistryServiceMigration` PASS; `ProjectAuditRunner.RunBatch` completado. Solo permanece el warning CS0219 preexistente de `ZombieManager.cs(1629,7)`.
- Inventario: 550 scripts, 6.677 `.meta`, 0 GUID faltantes, 0 filas ausentes/obsoletas en `SCRIPT_MAP` y catálogo; la colisión histórica `SwampStone.cs` continúa siendo la única de basename.
- Límite funcional: no se ejecutó Play Mode para comprobar la animación/instanciación real de slots ni la ruta de `OnlineSeedBank` que restaura selecciones. La prueba Editor valida reglas y referencias, no el flujo visual de runtime.
- Estado de publicación: pendiente de commit/push de este lote. PR #4 debe permanecer Draft y sin merge.

## Continuacion: PlantCard usa los contextos de placement inyectados (14-12-2026)

- `PlantCard` ya no llama directamente a `SeedBank.Instance.CheckPlant`, `PlantConfirm`, `CheckZombie` ni `ZombieConfirm`. Sus helpers `CanPlacePlant`, `ConfirmPlant`, `CanPlaceZombie` y `ConfirmZombie` llaman a `PlantPlacementService`/`ZombiePlacementService` con los contextos existentes `IPlantPlacementContext` e `IZombiePlacementContext`.
- Se anadieron referencias runtime `[NonSerialized]` y `BindPlacementContexts`. `SeedBank` inyecta ambos puertos antes de inicializar PlantCard en los cinco caminos de creacion: slots iniciales, slots anadidos, Drop, FromSky y Conveyor. El contexto es el mismo `SeedBank` que ya implementa ambos contratos.
- Se mantienen las fachadas publicas `SeedBank.CheckPlant/PlantConfirm/CheckZombie/ZombieConfirm` para los demas consumidores. No se movieron validacion, autoridad, transacciones, grid mutation, costos, preview online ni transporte; solo `PlantCard` consume los servicios directamente.
- `PlantCardPlacementContextMigration` comprueba que ambos contextos se inyectan y conservan sin campos serializados; el test Python verifica el binding antes de `CardSlotInit`/`InitFor...` en los cinco caminos y que no queden llamadas de placement a SeedBank desde PlantCard.
- Validacion local: suite Python **335/335 PASS**, `compileall Tools` y `git diff --check` PASS. Unity 2022.3.62f3 `Tundra build success`; `PlantCardPlacementContextMigration`, `SeedBankCardSlotAllocationServiceMigration`, `SeedBankSelectionMessageFactoryMigration`, `SeedBankAuxiliaryPresentationMigration`, `SeedBankCardSelectionServiceMigration`, `DropCardSpawnServiceMigration` y `DropCardRegistryServiceMigration` PASS; `ProjectAuditRunner.RunBatch` completado. Solo permanece el warning CS0219 preexistente de `ZombieManager.cs(1629,7)`.
- Inventario: 551 scripts, 6.678 `.meta`, 0 GUID faltantes, 0 filas ausentes/obsoletas; colision de basename `SwampStone.cs` conocida.
- Limite funcional: no se ejecuto Play Mode para probar colocacion real de plantas/zombies en modo local, cliente y host; el test Editor verifica la inyeccion y los contratos, no una partida.
- Publicado en `refactor/architecture-audit`; PR #4 permanece Draft y sin merge.

## Continuacion: PlantCard desacoplado de SeedBank.Instance (14-12-2026)

- Se reemplazaron todas las referencias directas `SeedBank.Instance` de `PlantCard` por el puerto UI `IPlantCardSeedBankContext`. El contrato agrupa el estado del selector/cooldown/input, ciclo de vida de cartas Drop, seleccion, cancelacion, colocacion por columna, lookup de cartas y liberacion de seleccion; hereda `IPlantPlacementContext` e `IZombiePlacementContext` para mantener conectados los servicios de gameplay.
- `SeedBank` implementa el contrato mediante adaptadores explicitos hacia sus fachadas existentes. No se movieron autoridad, reglas, transporte, mutaciones de slots ni estado serializado; las fachadas publicas siguen disponibles para los demas consumidores.
- `PlantCard` conserva una sola referencia runtime `[NonSerialized]` y recibe el contexto antes de inicializarse en los cinco caminos: slots iniciales, slots dinamicos, Drop, FromSky y Conveyor. Una busqueda de fuente confirma cero referencias `SeedBank.Instance` y cero llamadas `BindPlacementContexts` restantes en `PlantCard`/`SeedBank`.
- El contrato se ubico en `Assets/Scripts/05_UI` (no en Core), porque su API contiene `PlantCard` y `UIPlantCardNC`. Se conserva el GUID de su `.meta` durante el movimiento; no se agregaron campos serializados, GameObjects ni bindings.
- `PlantCardPlacementContextMigration` verifica que SeedBank implemente el puerto, que la referencia inyectada sea la misma y que no se serialice. Los tests Python cubren el binding en los cinco caminos, la ausencia de singleton en PlantCard y la compatibilidad de las fachadas/contratos.
- Auditoria estatica y mapa regenerados: 552 scripts, 6.679 `.meta`, 0 GUID/meta faltantes, 0 filas ausentes/obsoletas en SCRIPT_MAP/catalogo, 0 GUID duplicados; permanece la colision conocida `SwampStone.cs`.
- Validacion local: suite Python **335/335 PASS**, `compileall Tools` PASS y `git diff --check` PASS. Unity 2022.3.62f3, ya con el contrato en `Assets/Scripts/05_UI`, compilo los assemblies con `Tundra build success`; `ProjectAuditRunner.RunBatch` y `PlantCardPlacementContextMigration` completaron PASS. Persiste solo el warning CS0219 preexistente de `ZombieManager.cs(1629,7)`. GitHub Actions: `PvZ static full-project audit` run 156 SUCCESS; `PvZ Unity Editor asset audit` run 56 SUCCESS, con el job Unity omitido por falta del secret de licencia.
- Limite funcional: no se ejecuto Play Mode para validar input, cooldown, seleccion Imitater, eliminacion Drop o colocacion por columna en partida local/host/cliente. Las pruebas verifican contratos, wiring y compilacion, no la partida.
- Estado de publicacion: commit `dd08a3e9` publicado y sincronizado con `origin/refactor/architecture-audit`. PR #4 permanece Draft y sin merge.

## Actualización de continuidad: GameManager y CreatePanel (15-12-2026)

- Se publicó `409137cd89d2273e2ee958ceb57a817c25b5fd0a` (`Decouple GameManager persistence from SeedBank`). `GameManager` usa `ISeedBankPersistenceContext` para `LastSelectCard`, `IsCooldownDown` y `CardSelector`; `SeedBank` enlaza/desenlaza por identidad y se conserva el formato de `LocalPlayerSave`, `MoreOptions` y `SettingSave`.
- Se publicó `39b2cab3edab7763695d468c9a27c804b4d32e55` (`Decouple CreatePanel from SeedBank singleton`). `CreatePanel` reutiliza `ISeedBankCommandContext` para cooldown y colocación; conserva los argumentos `-2`, `null`, `3` y el orden de validación/confirmación. Solo conserva referencias al singleton dentro de su punto de composición `Awake`.
- Validación local del lote CreatePanel: Unity 2022.3.62f3 `Tundra build success`; `ProjectAuditRunner.RunBatch` exit code 0 y las 18 migraciones Editor registraron `PASS`. Suite Python 372/372 PASS; `compileall Tools` y `git diff --check` PASS.
- Inventario regenerado: 565 scripts, 6.692 `.meta`, cero GUID duplicados, cero GUID/meta faltantes y cero filas ausentes/obsoletas en `Assets/SCRIPT_MAP.csv`. Se mantiene la colisión de basename `SwampStone.cs`.
- Checkout y `origin/refactor/architecture-audit` están sincronizados en `39b2cab3`; `git status` limpio. GitHub confirma PR #4 abierto, Draft, sin merge, con `head` `39b2cab3`.
- GitHub Actions del commit `39b2cab3`: `PvZ static full-project audit` run 165 y `PvZ Unity Editor asset audit` run 64 estaban en ejecución al registrar esta actualización; no anticipar sus conclusiones.
- Siguiente trabajo: inventariar todos los `SeedBank.Instance` restantes fuera de `PlantCard`, `GameManager` y `CreatePanel`, agrupar por responsabilidad/owner y reutilizar contratos existentes antes de introducir nuevos. Después continuar la reconstrucción de Gameplay y las pruebas funcionales LAN/Relay. El PR debe permanecer Draft y sin merge.

## Actualización de continuidad: PlantManager (15-12-2026)

- Se publicó `476a51aa3e09a7abad6ffb33e531e05acc9a98f1` (`Decouple PlantManager from SeedBank singleton`). `PlantManager.LoadLvStartPlant` consume `ISeedBankCommandContext` para `CheckPlant`/`PlantConfirm`; mantiene guards de autoridad, argumentos de coste/código, orden de validación y cleanup de plantas fallidas.
- `PlantManagerSeedBankCommandContextMigration` está integrado en `ProjectAuditRunner.RunBatch` y valida ambos órdenes de Awake más el unbind identity-safe.
- Validación local: Unity 2022.3.62f3 `Tundra build success` (2.91 s), Editor batch exit code 0, 19 migraciones con `PASS`; suite Python 376/376 PASS, `compileall Tools` y `git diff --check` PASS.
- Inventario regenerado: 566 scripts, 6.693 `.meta`, cero GUID duplicados y mapa completo. Se mantiene `SwampStone.cs` como única colisión de basename.
- Push verificado; `HEAD` y `origin/refactor/architecture-audit` coinciden en `476a51aa`. GitHub confirma PR #4 abierto, Draft, sin merge y con ese `head`.
- Actions del commit: auditoría estática run 167 en progreso y auditoría Unity run 65 en cola al registrar este estado; no asumir resultados.
- Siguiente paso: revisar los consumidores funcionales restantes, empezando por `Glove`, `UIPlantCardNC` y `GuestPlayerManager`; separar input/selección, autoridad de red, placement y lifecycle antes de extraer contratos. Continuar manteniendo el PR Draft y sin merge.

## Actualización de continuidad: Glove (15-12-2026)

- Se publicó `2ceb857c7f60b4f2686e11ecbcd676cff7489886` (`Decouple Glove from SeedBank singleton`). `Glove` consume `IGloveSeedBankContext` para cancelación, validación local de plantas y revalidación host de plantas/zombis. Se conservan el bool `NoSelect=true`, el protocolo `ToolApply`, las validaciones PvP y la autoridad del host.
- `GloveSeedBankContextMigration` está integrado en `ProjectAuditRunner.RunBatch`; comprueba ambos órdenes de Awake y el unbind identity-safe.
- Validación local: Unity 2022.3.62f3 `Tundra build success` (4.79 s), Editor batch exit code 0, 20 migraciones `PASS`; suite Python 381/381 PASS, `compileall Tools` y `git diff --check` PASS.
- Inventario: 568 scripts, 6.695 `.meta`, cero GUID duplicados/faltantes, `Assets/SCRIPT_MAP.csv` completo y la colisión única `SwampStone.cs` conservada.
- Quedan 78 apariciones de `SeedBank.Instance` en scripts; varias son puntos de composición ya aislados. Los siguientes consumidores funcionales de mayor tamaño son `UIPlantCardNC` y `GuestPlayerManager` (6 cada uno), luego `RottenImitater` (5), `Vase`, `UIPlantCardAnimation` y `UIPlantCard` (4 cada uno).
- Push verificado; `HEAD` y `origin/refactor/architecture-audit` coinciden en `2ceb857c`. GitHub confirma PR #4 abierto, Draft, sin merge y con ese `head`.
- Actions del commit: auditoría estática run 169 en progreso y auditoría Unity run 66 en cola al registrar este estado; no asumir resultados.
- Siguiente trabajo: auditar `UIPlantCardNC` y `GuestPlayerManager` por separado. `UIPlantCardNC` mezcla presentación y selección; `GuestPlayerManager` mezcla selección local, placement y lifecycle de cartas de cinta. Reutilizar contratos existentes solo cuando cubran exactamente cada responsabilidad.

## Actualización de continuidad: UIPlantCardNC (15-12-2026)

- Se publicó `03709f65f2982c2f49c330886bcdc271b35608e6` (`Decouple UIPlantCardNC from SeedBank singleton`). `UIPlantCardNC` usa `ISeedBankCardChooserContext` para sprite de carta bloqueada, capacidad, selección y `LastChosenCardId`.
- `SeedBank` enlaza las cartas existentes de ambos selectores y `SeedChooser`/`ZombieChooser` enlazan las cartas cuando aparecen después del banco. `SeedBank.OnDestroy` limpia ambas listas por identidad. La migración Editor comprueba ambos órdenes con cartas reales de planta y zombi.
- Validación local: Unity 2022.3.62f3 `Tundra build success` (5.33 s), Editor batch exit code 0, 22 migraciones `PASS`; suite Python 392/392 PASS, `compileall Tools` y `git diff --check` PASS.
- Inventario: 572 scripts, 6.699 `.meta`, cero GUID duplicados/faltantes y mapa de scripts completo. Quedan 72 apariciones de `SeedBank.Instance`, incluidas referencias de composición.
- Push verificado; `HEAD` y `origin/refactor/architecture-audit` coinciden en `03709f65`. GitHub confirma PR #4 abierto, Draft, sin merge y con ese `head`.
- GitHub Actions: auditoría estática run 172 en progreso. Unity run 68 terminó `success` a nivel de workflow, pero el job `Unity read-only asset and reference audit` quedó `skipped` por la compuerta de licencia; no contar ese workflow como ejecución de auditoría Unity. La validación Editor confirmada es la local.
- Siguiente consumidor: `RottenImitater` (5 referencias); después `UIPlantCardAnimation`, `UIPlantCard`, `ZombieChooser` y `Vase` (4 cada uno). Revisar los usos por responsabilidad antes de elegir contratos nuevos.

## Actualización de continuidad: ZombieChooser y posición del banco (15-12-2026)

- Se publicó `14a9b8f8c3d5a9d8c7906e19a0ec75dee64d3a83` (`Route ZombieChooser through card chooser context`). Se amplió `ISeedBankCardChooserContext` con `WorldPosition`; `ZombieChooser` mantiene el contexto, enlaza/desenlaza sus cartas por identidad y `StartMove` obtiene la posición del banco a través del contrato.
- `SeedBank` delega el binding/unbinding de las cartas zombi al propio `ZombieChooser`, mientras mantiene el recorrido de las cartas de `SeedChooser`. La migración Editor de UIPlantCardNC ahora también verifica el contexto y la limpieza de `ZombieChooser` en ambos órdenes.
- Validación local del árbol final de este lote: Unity 2022.3.62f3 `Tundra build success` (4.85 s), 22 migraciones `PASS`; suite Python 393/393 PASS, `compileall Tools` y `git diff --check` PASS.
- Inventario sigue en 572 scripts y 6.699 `.meta`, sin GUID duplicados/faltantes ni filas de mapa faltantes/obsoletas. Quedan 70 apariciones de `SeedBank.Instance`; las dos de `ZombieChooser` están confinadas al binding de `Awake`.
- Push verificado; `HEAD` y `origin/refactor/architecture-audit` coinciden en `14a9b8f8`. PR #4 sigue abierto, Draft, sin merge y con ese `head`.
- Actions: auditoría estática run 174 en progreso; Unity run 69 terminó `success` a nivel de workflow, pero el job de auditoría de assets quedó `skipped` por la compuerta de licencia. La validación Editor confirmada es la local.
- Siguiente consumidor: `RottenImitater` (5 referencias), que usa validación/confirmación de planta y zombi; revisar si puede recibir un contexto gameplay desde `PlantManager` o si requiere una interfaz de placement específica. Después `UIPlantCardAnimation`, `UIPlantCard` y `Vase` (4 cada uno).

## Actualización de continuidad: PlantManager y RottenImitater (15-12-2026)

- Se publicó `ccd589fe` (`Decouple plant transformations from SeedBank singleton`) y después `52f104ed` (`Restore PlantManager source encoding`). `PlantManager` usa `ISeedBankPlantTransformationContext` y expone la propiedad runtime para `RottenImitater`; `SeedBank` enlaza/desenlaza por identidad.
- `RottenImitater` ya no contiene `SeedBank.Instance`: `SpecialAnimEvent2` y `SpecialAnimEvent3` consumen el contexto del `PlantManager` para las cuatro operaciones de placement de planta/zombi. Se conservaron argumentos, RNG, comportamiento Hypno/Rat, `ratZombie=false` y autoridad del cliente/host; el contexto ausente termina el imitador sin una llamada nula.
- La migración Editor de PlantManager se renombró a `PlantManagerSeedBankContextMigration`; comprueba el contrato compartido y la propiedad pública en ambos órdenes de Awake y tras unbind.
- Validación local verificada: Unity 2022.3.62f3 `Tundra build success` (0.28 s incremental), `ProjectAuditRunner.RunBatch` exit code 0, 22 migraciones `PASS`; suite Python 398/398 PASS, `compileall Tools` y `git diff --check` PASS.
- Inventario regenerado: 573 scripts, 6.700 `.meta`, cero GUID duplicados/faltantes, mapa completo; permanece `SwampStone.cs` como única colisión de basename. Quedan 65 apariciones de `SeedBank.Instance`, varias son composición.
- Commit documental y de informes `fdabd225` publicado; `HEAD` y `origin/refactor/architecture-audit` están sincronizados en `fdabd225`. GitHub confirma PR #4 abierto, Draft, sin merge y con ese `head`.
- GitHub Actions: auditoría estática run 178 en progreso al registrar este estado. La validación Unity confirmada para este lote es la local; no contar un workflow cuyo job de Unity esté `skipped` por la compuerta de licencia.
- Siguiente consumidor: `UIPlantCardAnimation` (4 referencias) y `ISeedBankCardSelectionPresentation`, que ya centraliza el registro de animaciones. Después revisar `UIPlantCard` y `Vase` (4 cada uno). La escena Gameplay y las pruebas LAN/Relay siguen pendientes.

## Actualización de continuidad: UIPlantCardAnimation (15-12-2026)

- Se publicó `ec0afa6c07b80c1b95684c5fbc63a87f21d5930c` (`Decouple UIPlantCardAnimation from SeedBank singleton`). `UIPlantCardAnimation` recibe `ISeedBankCardAnimationRegistry` en `CreateInit` y se desregistra en `DestroyThis`; no contiene referencias a `SeedBank.Instance`.
- `SeedBankAuxiliaryPresentationAdapter` administra una lista runtime de animaciones activas, con registro idempotente y cleanup. `SeedBank` implementa la misma interfaz y delega en el adapter más su lista legacy; `UIPlantCardNC.CardAnimationRegistry` permite que `OnlineSeedBank` entregue el contexto para animaciones remotas con `PlantCard` local nulo.
- `ClearAnimations` limpia tanto la lista activa del adapter como la lista legacy de `SeedBank`. Las pruebas Editor cubren la ruta remota y la limpieza de ambos registros.
- Validación local: Unity 2022.3.62f3 `Tundra build success` (3.30 s), `ProjectAuditRunner.RunBatch` exit code 0 y 23 migraciones `PASS`; suite Python 405/405 PASS, `compileall Tools` y `git diff --check` PASS.
- Inventario: 575 scripts, 6.702 `.meta`, cero GUID duplicados/faltantes, mapa de scripts completo y una colisión de basename conocida (`SwampStone.cs`). Quedan 61 apariciones de `SeedBank.Instance`; `UIPlantCardAnimation` ya no tiene ninguna.
- Push verificado; `HEAD` y `origin/refactor/architecture-audit` coinciden en `ec0afa6c`. PR #4 sigue abierto, Draft y sin merge.
- GitHub Actions: Unity asset audit run 72 en progreso y auditoría estática run 180 en cola al registrar este estado; los resultados locales anteriores ya están confirmados, pero no anticipar resultados de Actions.
- Siguientes consumidores: `UIPlantCard` y `Vase` (4 referencias cada uno); después `PlantBase`, `Mint` y `BattlePlayerList` (3 cada uno). La escena Gameplay y las pruebas funcionales LAN/Relay siguen pendientes.

## Actualización de continuidad: RottenImitater y transformaciones de planta/zombi (15-12-2026)

- Se preparó el contrato acotado `ISeedBankPlantTransformationContext` con `CheckPlant`, `PlantConfirm`, `CheckZombie` y `ZombieConfirm`. `SeedBank` lo implementa explícitamente y enlaza/desenlaza `PlantManager` en su ciclo de vida.
- `PlantManager` reemplaza el contrato genérico `ISeedBankCommandContext` por el contrato de transformación y mantiene el binding bidireccional por identidad. `LoadLvStartPlant` conserva guards de host, validación de Grid, coste `-2`, código `3` y destrucción de plantas rechazadas.
- `RottenImitater.SpecialAnimEvent2/3` deja de acceder a `SeedBank.Instance`; consume el contexto compartido expuesto por `PlantManager` para comprobar y confirmar las transformaciones de planta/zombi. Se conserva la autoridad del host, coste `-2`, código de spawn `0`, player y comportamiento Hypno/Rat. El flag zombi se pasa posicionalmente para coincidir con la firma real del contrato.
- `PlantManagerSeedBankContextMigration` reemplaza la migración previa del contrato genérico y verifica ambos órdenes de Awake, exposición del contexto y unbind al destruir SeedBank. Está integrado en `ProjectAuditRunner.RunBatch`.
- Primera compilación encontró un error real de nombre de argumento (`ratZombie` no existe en la interfaz); se corrigió y se repitió la auditoría. Unity 2022.3.62f3: `Tundra build success` (3.65 s), 22 migraciones Editor `PASS`, batch termina con exit code 0.
- Suite Python: 398/398 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS. Inventario: 573 scripts, 6.700 `.meta`, cero GUID duplicados, cero GUID faltantes/filas obsoletas. `SwampStone.cs` sigue siendo la única colisión de basename.
- `SeedBank.Instance` bajó de 70 a 65 apariciones en scripts; las cinco de `RottenImitater` se eliminaron. Los consumidores con más apariciones ahora son `UIPlantCardAnimation`, `UIPlantCard` y `Vase` (4 cada uno), seguidos por `PlantBase`, `BattlePlayerList` y `Mint` (3 cada uno). `PlantManager` conserva únicamente composición del contexto en `Awake`.
- Los CSV/logs generados bajo `AuditReports` y `Temp` son artefactos de validación y no se agregan al commit. La evidencia resumida queda registrada aquí y en `ARCHITECTURE_AUDIT_CLOSURE.md`.
- Se publicó el lote de transformaciones en `ccd589fe` y la corrección de codificación en `52f104ed`; `fdabd225` registró los informes y `6c701f79` registró esta continuidad. `PlantManager.cs` conserva sus cadenas chinas originales; el diff funcional frente al estado anterior es de 15 inserciones y 12 eliminaciones.
- GitHub confirma PR #4 abierto, Draft, sin merge y con `head` `6c701f790c5c8a207dea013656b7acb334c0748a`. Auditoría estática run 179: success. Unity run 71 fue omitido por la compuerta de licencia; la validación Unity de este lote es la ejecución local confirmada.
- Siguiente consumidor: `UIPlantCard` y `Vase` (4 referencias cada uno). `UIPlantCardAnimation` quedó completado en la actualización siguiente.

## Actualización de continuidad: UIPlantCardAnimation (15-12-2026)

- `UIPlantCardAnimation` dejó de leer `SeedBank.Instance`. Nuevo `ISeedBankCardAnimationRegistry`; el adapter de presentación mantiene su lista runtime y registra/desregistra por identidad. `CreateInit` recibe explícitamente el registry y `DestroyThis` lo libera antes de devolver al pool o destruir el objeto.
- Las animaciones locales reciben el adapter desde `PlayChooseAnimation` y `PlayClearChooseAnimation`. `SeedBank` implementa el contrato para compatibilidad con animaciones remotas y mantiene `uICardAnims`; `UIPlantCardNC.CardAnimationRegistry` permite que `OnlineSeedBank` pase el contexto a animaciones remotas sin `PlantCard` local.
- `ClearAnimations` vacía tanto la lista runtime del adapter como la lista legacy de SeedBank. En Editor, `DestroyThis` usa `DestroyImmediate` fuera de Play Mode y `Destroy` durante el juego.
- `SeedBankAuxiliaryPresentationMigration` verifica la ruta remota y el cleanup de ambas listas. Nueva `UIPlantCardAnimationRegistryMigration` verifica registro idempotente, unregister, clear del adapter y limpieza legacy; integrada en `ProjectAuditRunner.RunBatch`.
- Unity 2022.3.62f3: `Tundra build success` (4.58 s), Editor batch exit code 0 y 23 migraciones `PASS`, sin warnings de `Destroy` en Edit Mode.
- Suite Python: 405/405 PASS; `compileall Tools` y `git diff --check` PASS. Inventario: 575 scripts, 6.702 `.meta`, cero GUID duplicados/faltantes, mapa completo; `SwampStone.cs` sigue como única colisión de basename.
- Las referencias `SeedBank.Instance` bajaron de 65 a 61; `UIPlantCardAnimation` quedó en cero. Restan 61 en total; mayores consumidores `UIPlantCard` y `Vase` (4 cada uno), seguidos por `PlantBase`, `Mint` y `BattlePlayerList` (3 cada uno).
- Se publicó el lote de código en `ec0afa6c` (`Decouple UIPlantCardAnimation from SeedBank singleton`) y el registro de continuidad en `2015dd54`. GitHub confirma PR #4 abierto, Draft, sin merge y con `head` `2015dd54e41d976a15b1ef80eeee18b22ebdeb1a`.
- Auditoría estática GitHub run 181: success. El workflow Unity no se ejecutó en este commit; la validación Unity confirmada es la local descrita arriba (batch exit 0, 23 migraciones PASS).
- Siguiente consumidor: `UIPlantCard` y `Vase`; separar presentación, composición y placement antes de escoger el siguiente contrato.

## Actualización de continuidad: UIPlantCard y Vase (15-12-2026)

- `UIPlantCard` ya no consulta `SeedBank.Instance`; resuelve la carta de Imitater mediante `SeedChooser.GetCardInfo` y fallback a `ZombieChooser.GetCardInfo`, en el mismo orden de `SeedBank.GetPlantNc`.
- Nuevo `ISeedBankVaseContext` para lookup de carta y spawn de drop card. `SeedBank` implementa el contrato; `LvItemManager` es el composition root y enlaza/desenlaza en ambos órdenes de Awake, propaga el contexto a las vasijas existentes y limpia referencias en `OnDestroy`.
- `LvItemManager.CreateVase` pasa el contexto runtime a `Vase.CreateInit`. `Vase` utiliza el contexto para el sprite de planta y para generar la carta al romperse; no contiene `SeedBank.Instance`.
- `VaseSeedBankContextMigration` prueba ambos órdenes de Awake, binding de vasijas existentes y unbind al destruir SeedBank. Está integrada en `ProjectAuditRunner.RunBatch`.
- Unity 2022.3.62f3: `Tundra build success` (4.63 s), batch exit code 0 y 24 migraciones Editor `PASS`, incluida `VaseSeedBankContextMigration`.
- Suite Python: 410/410 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS. Inventario: 577 scripts, 6.704 `.meta`, cero GUID duplicados/faltantes, mapa completo; `SwampStone.cs` sigue como única colisión de basename.
- `SeedBank.Instance` bajó de 61 a 55 apariciones; `UIPlantCard` y `Vase` quedaron en cero. `LvItemManager` conserva dos apariciones en un solo punto de composición para cubrir ambos órdenes de Awake.
- Se publicó el lote en `66a2dba2304a143f4068fa320b72c6efcbe3aa8d` (`Decouple vase and remote card views from SeedBank singleton`). GitHub confirma PR #4 abierto, Draft, sin merge y con ese `head`; las auditorías Actions 183 (estática) y 74 (Unity) están en ejecución al registrar esta nota.
- Siguiente consumidor: `Mint` y `BattlePlayerList` (3 referencias cada uno). Ambos quedaron completados en la actualización siguiente.

## Actualización de continuidad: PlantBase y contexto de placement (15-12-2026)

- `ISeedBankPlantTransformationContext` hereda ahora `IPlantPlacementContext`. `PlantManager` ya expone ese contexto; `PlantBase.Frozen` usa `PlantPlacementService.TryReplacePlant` y `MoveToGrid` usa `PlantPlacementService.CanPlacePlant` con el mismo coste `-2`, `PlacePlayer`, contexto y bypass cliente.
- `PlantBase` no contiene referencias a `SeedBank.Instance`. Se mantiene el resultado `NotStarted` antes de sincronizar FrozenLevel y no se modifican `SynCode`, SPcode, autoridad host/cliente ni datos serializados.
- Se actualizaron `prepare_frozen_evolution_spawn_fix.py` y `prepare_frozen_replace_result_fix.py` para reconocer el contrato de contexto nuevo sin perder validaciones de SPcode 3, autoridad y reemplazo result-aware.
- Unity 2022.3.62f3: `Tundra build success` (5.51 s), batch exit code 0 y 24 migraciones Editor `PASS`.
- Suite Python: 415/415 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS. Inventario: 577 scripts, 6.704 `.meta`, cero GUID duplicados/faltantes y mapa completo.
- `SeedBank.Instance` bajó de 55 a 52 apariciones; `PlantBase` quedó en cero. Los mayores consumidores restantes son `Mint` y `BattlePlayerList` (3 cada uno).
- Se publicó el lote en `ceb9be16c7af5d7df57fc72a03d4123b0a60ff62` (`Route PlantBase placement through shared context`). GitHub confirma PR #4 abierto, Draft y sin merge. Actions run 184 (estática) terminó `success`; run 75 omitió el job Unity por la compuerta de licencia. La validación Unity confirmada es la ejecución local descrita arriba.
- Siguiente: `Mint` y `BattlePlayerList`, completados en la actualización siguiente.

## Actualización de continuidad: Mint y BattlePlayerList (15-12-2026)

- Nuevo `ISeedBankCooldownContext.ClearCooldown(PlantType)`. `SeedBank` lo adapta a `ClearCD`, manteniendo `SeedBankCooldownService`, validación de autoridad y `SendHostCD`.
- `PlantManager` enlaza el contexto de cooldown junto al de transformación en el mismo punto de composición; `SeedBank.Awake`/`OnDestroy` cubren el orden inverso y limpian ambos contratos por identidad. La migración Editor comprueba los dos contextos, propiedades y órdenes de Awake.
- `Mint.OverAwake` consume el contexto para `CarryPlant`, planta principal y `ProtectPlant`, manteniendo prioridad, resultado de `ClearCD` y audio.
- `BattlePlayerList` resuelve el preview mediante `SeedChooser.GetCardInfo(PlantType)`, fallback a `ZombieChooser.GetCardInfo(PlantType)` y después `GetCardInfo(ZombieType)`. No contiene `SeedBank.Instance` ni mezcla lookup de UI con la lógica de red.
- Unity 2022.3.62f3: `Tundra build success` (5.09 s), batch exit code 0 y 24 migraciones Editor `PASS`.
- Suite Python: 420/420 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS. Inventario: 578 scripts, 6.705 `.meta`, cero GUID duplicados/faltantes y mapa completo.
- `SeedBank.Instance` bajó de 52 a 47 apariciones; `Mint` y `BattlePlayerList` quedaron en cero. `PlantManager` conserva tres usos en un solo punto de composición.
- Se publicó el lote en `30bc43405f6bdc6d57049608072f7ad0e7d8defd` (`Decouple Mint cooldown and battle card lookup`). GitHub confirma PR #4 abierto, Draft, sin merge y con ese `head`. Actions run 185 (estática) está en ejecución; run 76 (Unity) terminó `success`, pero el job de auditoría Unity fue omitido por la compuerta de licencia. La validación Unity confirmada es la ejecución local descrita arriba.
- Siguiente: `StartButton` y `OnlineSeedBank`, completados en la actualización siguiente.

## Actualización de continuidad: StartButton y OnlineSeedBank (15-12-2026)

- `ISeedBankPersistenceContext` incorpora `SaveSelectedCard`; `GameManager.TrySaveSelectedCard` reenvía la operación al contexto y devuelve false si no existe. `StartButton` ya no usa `SeedBank.Instance`.
- Nuevo `ISeedBankCardInventoryContext.AddCard`, implementado por `SeedBank`. `PlayerManager` mantiene el contexto runtime, lo enlaza con la presentación de recursos en ambos órdenes de Awake y lo limpia por identidad. `OnlineSeedBank` devuelve los slots al banco mediante `PlayerManager.SeedBankCardInventoryContext`.
- `PlayerManagerSeedBankPresentationMigration` verifica el binding/unbinding de presentación y card inventory en ambos órdenes. `GameManagerSeedBankPersistenceContextMigration` verifica el forwarding de SaveSelectedCard con un fake, el éxito con contexto y el false sin contexto.
- Unity 2022.3.62f3: `Tundra build success` (4.58 s), batch exit code 0 y 24 migraciones Editor `PASS`. Queda un warning ajeno a este lote: `CS0219`, variable `num` sin usar en `ZombieManager.cs:1629`.
- Suite Python: 427/427 PASS; `compileall Tools`, `git diff --check` y auditoría estática PASS. Inventario: 579 scripts, 6.706 `.meta`, cero GUID duplicados/faltantes y mapa completo.
- `SeedBank.Instance` bajó de 47 a 42 apariciones; `StartButton` y `OnlineSeedBank` quedaron en cero. `PlayerManager` conserva una referencia en su punto de composición.
- GitHub: auditoría estática run 185 `success`; run Unity 76 terminó `success`, pero su job de auditoría Unity fue `skipped` por la compuerta de licencia. La validación Unity confirmada es la local descrita arriba.
- Se publicó el lote en `7293edb4eddf4e3eb6c3d15dc46f5e5a3acde758` (`Decouple StartButton persistence and online card inventory`). GitHub confirma PR #4 abierto, Draft, sin merge y con ese `head`. Actions run 186 (estática) y run 77 (Unity) están en ejecución al registrar esta nota.
- Siguiente: auditar `Imitater`, `Booty`, `Roof`, `Shovel`, `SeedCChangePage` y `Sun`; separar placement, lookup de cartas, cancelación, persistencia y anchors de presentación.

## Actualización de continuidad: Imitater (15-12-2026)

- `Imitater.SpecialAnimEvent2` ya no llama a `SeedBank.Instance`; obtiene `ISeedBankPlantTransformationContext` desde `PlantManager`, comprueba la disponibilidad del contexto antes de transformar y utiliza `CheckPlant`/`PlantConfirm` conservando coste `-2`, `SPcode=1`, `PlacePlayer`, autoridad host/cliente y comportamiento Hypno/Rat.
- Si `PlantManager` o el contexto no están disponibles, el imitador termina sin lanzar una referencia nula. Si falla la creación, validación o confirmación, el objeto de planta creado se destruye cuando existe.
- Se agregó `Tools/test_imitater_seedbank_context.py` (3 pruebas) y se actualizó `Tools/test_plant_placement_transaction.py` para exigir el nuevo contrato en lugar de la llamada singleton anterior.
- El inventario de dependencias de Managers se regeneró desde los 10 scripts propietarios: 535 relaciones (536 líneas con encabezado). La expectativa de la prueba se mantiene sincronizada con el grafo generado; el primer CSV local (533) estaba desactualizado y se reemplazó por el resultado actual.
- Validación local: suite Python 430/430 PASS; `compileall Tools` PASS; `Tools/audit_static.py` exit 0 (579 scripts, 6.706 `.meta`, cero GUID duplicados); `git diff --check` PASS.
- Unity 2022.3.62f3: `Tundra build success` (4.48 s); `ProjectAuditRunner.RunBatch` terminó con exit code 0. `PlantManagerSeedBankContextMigration` y las 24 migraciones Editor registradas pasaron; 250 prefabs y 3 escenas inspeccionados, cero Missing Scripts. Persisten las dos referencias SWF ausentes ya documentadas y la validación funcional Play Mode sigue pendiente.
- Los CSV/logs generados por las auditorías se restauraron y permanecen fuera del cambio; se conserva únicamente código, pruebas y este registro.
- Próximo consumidor: `Booty` (dos lookups de carta), seguido por `Roof` (placement inicial de macetas), `Shovel`, `SeedCChangePage` y `Sun`. Separar explícitamente lookup de carta, placement, cancelación y anchors de recursos; no mover responsabilidades de gameplay sin revisar sus consumidores.

## Actualización de continuidad: Booty y Roof (15-12-2026)

- El cambio de `Imitater` quedó publicado en `88a6e65e` (`Decouple Imitater plant transformation context`) en `origin/refactor/architecture-audit`.
- `Booty` ya recibe `ISeedBankCardChooserContext` desde `LVManager` para los premios locales y sincronizados; el contrato expone lookup de carta sin que Booty dependa de `SeedBank.Instance`.
- `LVManager` enlaza el contexto de lookup tanto si `LVManager.Awake` ocurre antes como después de `SeedBank.Awake`; `SeedBank.OnDestroy` libera ambos contextos por identidad. La migración Editor ahora prueba ambas órdenes y la liberación real desde `OnDestroy`.
- Si faltan los datos visuales de una carta de premio, `Booty` oculta la previsualización y registra advertencia, sin alterar la lógica de `CollectBooty` ni el premio.
- `Roof.InitMap` utiliza `PlantManager.SeedBankPlantTransformationContext` para las macetas iniciales, preserva `needSun=0`, `SPcode=3` y destruye la planta si `PlantConfirm` falla. Si falta el contexto, falla de forma explícita en vez de acceder a un singleton nulo.
- Pruebas locales: suite Python 434/434 PASS; `compileall Tools` y `git diff --check` PASS. Unity 2022.3.62f3: `Tundra build success` (4.54 s), `ProjectAuditRunner.RunBatch` exit 0 y `LVManagerSeedBankContextMigration` PASS.
- Los reportes Unity y `ProjectSettings` modificados por la ejecución se restauraron; no se incluyen artefactos generados.
- Siguiente: `Shovel` (cancelación de placement), `SeedCChangePage` (restauración de cartas guardadas) y `Sun` (anchors Sun/Moon). Reutilizar contextos existentes cuando el contrato sea correcto y mantener separación entre cancelación, persistencia y presentación de recursos.

## Actualización de continuidad: consumidores restantes de SeedBank (15-12-2026)

- El lote `Booty`/`Roof` quedó publicado en `2550b8ba` (`Decouple Booty and Roof from SeedBank singleton`) en `origin/refactor/architecture-audit`.
- `SeedCChangePage` ahora restaura la selección guardada mediante `GameManager.TryLoadLastCard` y `ISeedBankPersistenceContext.LoadLastCard`; la migración Editor comprueba el forwarding con y sin contexto.
- `Shovel` y `ReConnect` utilizan `ISeedBankCardPlacementCancellationContext`; `IGloveSeedBankContext` hereda el contrato común y conserva sus validaciones de planta/zombi. La migración Editor verifica Glove, Shovel y ReConnect en ambos órdenes de `Awake` y el unbind real al destruir SeedBank.
- `Sun` consume `ISeedBankResourceAnchorContext` para los destinos de Sol/Luna, resuelve/reemplaza referencias destruidas y mantiene la posición actual como fallback si falta un anchor.
- `ZombieManager` consulta `AllNoSunPlace` a través de `PlayerManager.SeedBankCardInventoryContext`, no desde el singleton.
- `SeedChooser` mantiene el campo serializado `seedBank` para preservar la referencia de `level0.unity`, pero limita su uso a composición en `Awake`; `StartMove` usa `ISeedBankCardChooserContext.WorldPosition` y el contexto se enlaza/desenlaza desde SeedBank.
- Auditoría global: quedan 25 apariciones de `SeedBank.Instance` en 13 archivos; todas son puntos de composición/enlace (`Awake` o resolución lazy de contexto). Los consumidores de gameplay revisados ya no llaman directamente a `SeedBank.Instance`.
- `Assets/SCRIPT_MAP.csv` actualizado a 581 scripts: cero GUID `.meta` ausentes, cero filas de catálogo obsoletas y cuatro scripts anteriores aún sin fila de catálogo; se añadió clasificación para los dos contratos nuevos. Persiste una colisión de basename `SwampStone.cs` ya conocida.
- Validación local: suite Python 451/451 PASS; `compileall Tools`, `generate_script_map.py` y `git diff --check` PASS. Unity 2022.3.62f3: `Tundra build success` (4.52 s), `ProjectAuditRunner.RunBatch` exit 0; migraciones PlantManager, LVManager, Glove/Shovel/ReConnect y GameManager persistence PASS.
- Los informes temporales de Unity y `ProjectSettings` se restauraron; solo se conservan el mapa/catálogo versionados, código, pruebas y este registro.
- Próximo: revisar el resto de pendientes arquitectónicos del PR #4 después de esta limpieza de consumidores; no quedan usos directos de `SeedBank.Instance` en lógica de gameplay entre los archivos auditados.

## Corrección de CI del inventario de dependencias (15-12-2026)

- El run estático `49600580898` detectó que `test_generate_scene_component_binding_reports.py` esperaba 533 relaciones, pero el escaneo actual de los 10 Managers generó 535. El CSV local anterior estaba desactualizado; no era un fallo de compilación ni de las migraciones Editor.
- Se regeneró la secuencia completa del workflow (`audit_static`, dependencias de escena, bindings Managers/GameManager, puertos de presentación/servicios, ownership multiplayer y script map). `AuditReports/18-script-dependency-edges.csv` y `52-manager-script-dependency-edges.csv` ahora contienen el grafo actual; la prueba espera 535.
- Los informes estáticos versionados y `Assets/SCRIPT_MAP.csv` se actualizaron desde el estado real: 581 scripts, cero GUID `.meta` ausentes, cero filas de catálogo ausentes/obsoletas y una colisión de basename conocida (`SwampStone.cs`).
- Validación local posterior a la regeneración: suite Python 451/451 PASS; `compileall Tools`, todos los generadores del workflow y `git diff --check` PASS. Queda pendiente confirmar el nuevo run de GitHub Actions después de publicar esta corrección.

## Extracción del puerto de audio de SkyManager (15-12-2026)

- Nuevo `ISkyWeatherAudioCommands`; `AudioManager` lo implementa. `SkyManager` deja de almacenar/referenciar el tipo concreto `AudioManager` y consume el puerto mediante `MonoBehaviour` serializado. `[FormerlySerializedAs("audioManager")]` conserva la referencia original; `level0.unity` renombra solo esa propiedad manteniendo el mismo componente AudioManager `6149`.
- Se trasladó la decisión de clips de viento/lluvia/granizo al servicio de audio, pasando explícitamente `WindScale`, `RainScale` y `HailScale`; se eliminaron las lecturas inversas `SkyManager.Instance` en `AudioManager`. Se preservan los umbrales anteriores (`wind >= 3`, `rain <= 4 / > 7`, `hail > 6`), las transiciones y el comportamiento de fade. `SkyManager` también usa el puerto para música día/noche, truenos y desactivar audio meteorológico.
- `WeatherPresentationPortMigration.RunBatch`: PASS tras guardar/reabrir `level0`, comprobar el binding de AudioManager y preservar GlobalObjectIds. `ProjectAuditRunner.RunBatch`: exit 0; Tundra build success; migraciones Glove/Shovel/ReConnect y GameManager persistence PASS. Se restauraron los cambios de formato colaterales del Editor y se conserva solo el cambio YAML de una propiedad.
- Pruebas Python: 453/453 PASS; `compileall Tools`, auditoría estática y generadores PASS. Inventario actualizado: 582 scripts, 6.709 `.meta`, cero GUID faltantes/duplicados, cero filas de catálogo ausentes/obsoletas; colisión conocida `SwampStone.cs`. Grafo: 12.914 referencias exactas, 9.175 edges de escena, 21 pares de raíces / 68 edges y 535 dependencias estáticas de los diez Managers.
- `AuditReports/54-weather-presentation-port-bindings.csv` ahora registra los tres bindings del puerto/adapter; `Tools/test_weather_presentation_port.py` valida que AudioManager `6149` implemente el contrato y que el ciclo SkyManager/AudioManager esté roto.
- Estado al registrar: código, escena, migración, pruebas y reportes regenerados siguen locales sin commit. Próximo paso: publicar este lote verificado y continuar con las dependencias restantes de `SkyManager` (red/spectator), sin declarar validado el comportamiento de audio/weather en Play Mode.

## Puerto de comandos de red de SkyManager (15-12-2026)

- `ISkyManagerNetworkCommands` cubre `SpawnLightning`, `SpawnSun`, `SendWeatherCmd` y `SendTimeCmd`; `OnlineNetworkServer` implementa el contrato sin cambiar los payloads ni los IDs de mensaje.
- `SkyManager` ya no depende del tipo concreto `OnlineNetworkServer`: usa `networkCommandsComponent` como `MonoBehaviour` + interfaz. `[FormerlySerializedAs("socketServer")]` mantiene la compatibilidad y `level0.unity` conserva el mismo OnlineNetworkServer `1604552144` al renombrar solo la propiedad del componente SkyManager `5456`.
- `SkyManagerGameplayPortsMigration.ValidateCurrentProject` comprueba el adapter PvP existente y ahora también el contrato de red, el binding exacto y ambos GlobalObjectIds. Se integra en `ProjectAuditRunner.RunBatch`.
- La primera regeneración dejó obsoleto el grafo exacto de Unity; se ejecutó `ProjectAuditRunner.RunBatch` otra vez y se regeneraron los reportes 42, 45–47, 50–52 y 55 desde la escena actual. La prueba de reportes detectó la discrepancia antigua y pasó después de regenerar el grafo.
- Validación local: `Tundra build success` (5.42 s), `ProjectAuditRunner.RunBatch` exit 0, suite Python 454/454 PASS, `compileall Tools` y `git diff --check` PASS. Auditoría estática: 583 scripts, 6.710 `.meta`, cero GUID duplicados/faltantes, cero filas de catálogo ausentes/obsoletas; `SwampStone.cs` continúa como única colisión de basename.
- Pendiente publicar este segundo lote local. La validación Editor confirma compilación y cableado serializado; no sustituye una sesión Play Mode con host/cliente real para comprobar sincronización de clima, tiempo, rayos y soles.

## Puerto de estado de espectador para SkyManager (15-12-2026)

- Nuevo `ISkySpectatorState` de solo lectura; `SpectatorList` lo implementa. `SkyManager` ya no conserva ni consulta el tipo concreto `SpectatorList`: consume `spectatorStateComponent` como `MonoBehaviour` + interfaz para decidir el desplazamiento visual de soles de plantas PvP.
- `[FormerlySerializedAs("spectatorList")]` preserva el componente original; `level0.unity` mantiene el mismo `SpectatorList` `5671` bajo `MultiplayerScene/SpectatorList`. Se corrigió el YAML solo en el componente SkyManager `5456`; no se cambió el campo `spectatorList` de `PlayerManager`.
- La validación Editor de SkyManager ahora exige los tres límites: adapter PvP `196579830`/`6292`, OnlineNetworkServer `1604552144` y SpectatorList `5671`, con los contratos correctos. El `ProjectAuditRunner.RunBatch` terminó con exit code 0 y `Tundra build success` (4.60 s).
- Grafo y reportes regenerados desde Unity: 12.914 referencias exactas; el binding de `spectatorStateComponent` apunta al GlobalObjectId original `5671`. Inventario: 584 scripts, 6.711 `.meta`, cero GUID duplicados/faltantes, cero filas ausentes/obsoletas y una colisión conocida `SwampStone.cs`.
- Este lote aún está local al registrar esta sección. La lógica de inversión de posición y el estado LocalIsSpectator no se alteraron; falta validar su comportamiento en Play Mode con clientes PvP reales.

## ChooseSave pasa a ownership de Canvas y GameManager usa un puerto de presentación (15-12-2026)

- El componente `ChooseSave` dejó el GameObject persistente `GameManager` y pasó al root siempre activo `Canvas`. Se conserva el mismo component fileID `1776070183`, script GUID, y los cuatro UnityEvents persistentes (`ShowAddUser`, `ShowEditUser`, `Confirm`, `Cancel`) continúan apuntando a ese componente.
- Se conservaron los cinco bindings serializados: prefab `SaveOption` GUID/local fileID `b4fb95f620e442b43bb75532b577e204`/`1709254077376921`, `Content` `1075`, `AddUser` `5290`, `EditUser` `5904` y `ShowCanvas` `383`. El GameManager root `1776070180` ahora solo contiene su Transform y GameManager `1776070181`.
- `GameManager` no menciona ni referencia el tipo concreto `ChooseSave`: consume `IProfileSelectionPresentation`. `ProfileSelectionPresentationRegistry` permite enlazar independientemente del orden de Awake; `ChooseSave` registra en Awake y se desregistra/desenlaza en OnDestroy. Los consumidores UI existentes conservan el static `ChooseSave.Instance` y sus métodos públicos.
- `ChooseSave.ShowPanel()` controla el panel referenciado; `AddUser` y `EditUser` dejaron de activar el GameObject del controlador. El startup sin perfil llama `ShowFirstAddUser()` a través del contrato, que activa el panel y el formulario inicial.
- `GameManagerChooseSavePresentationMigration.ValidateCurrentProject` verifica los cuatro listener targets, los cinco bindings, el prefab, los GlobalObjectIds de GameManager/ChooseSave/Canvas y la propiedad de Canvas. Se integró en `ProjectAuditRunner.RunBatch`.
- Reportes exactos: `AuditReports/51-persistent-game-manager-binding-inventory.csv` queda vacío; `AuditReports/56-choose-save-presentation-bindings.csv` contiene los cinco bindings de Canvas. Grafo actualizado: 52 grupos de raíz, 20 pares cross-root/60 edges y 38 grupos de Canvas.
- Validación local: Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` exit 0, `Tundra build success` (5.15 s); Python **459/459 PASS**, `compileall Tools` y `git diff --check` PASS. Auditoría estática: 587 scripts, 6.714 `.meta`, cero GUID duplicados, 0 catálogo faltante/obsoleto; una colisión de basename conocida `SwampStone.cs`.
- El lote principal quedó publicado en `6c5c5512` sobre `origin/refactor/architecture-audit`. No se ejecutó Play Mode ni Player standalone: primera creación de perfil, edición/borrado, reload de escena y activación visual del Canvas siguen pendientes de prueba runtime.
- La validación Editor reutiliza `level0` si ya está cargada; si no, abre en Additive cuando debe preservar otras escenas o en Single si no hay ninguna, y solo cierra una escena que abrió Additive. Segunda ejecución Unity 2022.3.62f3 después del ajuste: `Tundra build success` (2.57 s), `GameManager ChooseSave presentation ownership: PASS`, `ProjectAuditRunner` completado y sin warning de cierre de la última escena. Python repetido después del ajuste: **459/459 PASS**, `compileall Tools` y `git diff --check` PASS. Log local: `AuditReports/UnityEditor/choose-save-presentation-audit-final2.log` (no versionar el log).

## Map-series selection port y política AuthProtocolVersion (15-12-2026)

- `GameManager` ya no conoce `SelectMap`, `MapStoneBase` ni `SelectedStone`. Consume `IMapSeriesSelectionContext` mediante `MapSeriesSelectionRegistry`; `SelectMap` implementa el contrato y registra/desregistra su contexto por identidad. El registry se limpia en `SubsystemRegistration` y un contexto antiguo no puede borrar uno nuevo.
- `GameManager.FirstLoadLvSeries`, `LoadLvInfo` y `TryGetSelectedSeriesCounts` seleccionan la serie y consultan cantidades mediante el contrato. `Booty` y `LVManager` también consumen `TryGetSelectedSeriesCounts`; no quedan usos de `GameManager.Instance.SelectedStone` en `Assets/Scripts`.
- No se modificó la jerarquía ni el contenido de la escena: `SelectMap` mantiene el componente `4890` en GameObject `21`, y sus dos piedras originales `5289`/`5821`. `GameManagerMapSeriesSelectionMigration` valida esos GlobalObjectIds y la identidad del registry; se ejecuta desde `ProjectAuditRunner.RunBatch`.
- `LevelProgressStoreMigration.ValidateFacadeSource` se actualizó para exigir el nuevo contrato map-series y no el antiguo acceso concreto `SelectMap.Instance.SelectedStone`; la recuperación/normalización/recording de progreso sigue validándose con filesystem temporal.
- `OnlineAuthProtocol` centraliza `LegacyVersion=0` y `CurrentVersion=1` para cliente/servidor. El servidor permite v0 solo para join fresco, exige v1 + token para reconectar y rechaza versiones negativas o superiores a 1. El cliente nuevo envía v1. Los listados públicos vacían `Password`, `ReCntCode` y `ReconnectToken`. `MULTIPLAYER_AUTH_PROTOCOL.md` documenta la matriz, token privado, hash, expiración de cinco minutos, rotación y política de upgrade sin negociación.
- Pruebas nuevas/actualizadas: `test_map_series_selection_context.py`, `test_game_manager_map_series_selection_port.py`, `test_auth_protocol_compatibility.py`, `test_online_network_lifecycle.py` y `test_level_progress_store.py`. Suite completa: **475/475 PASS**; `compileall Tools` y `git diff --check` PASS.
- `ProjectAuditRunner.RunBatch` completó tras actualizar la verificación de LevelProgressStore: `Tundra build success` (1.95 s), `GameManager ChooseSave presentation ownership: PASS`, `GameManager map-series selection port: PASS`, `LevelProgressStore integration validation: PASS` y `[PvZ Audit] Completed`.
- Auditoría estática: 591 scripts, 6.718 `.meta`, 0 GUID duplicados, 0 archivos `.meta` propios faltantes; 113 GUIDs externos no resueltos únicos permanecen clasificados para paquetes/Unity, no como assets locales faltantes. `AuditReports/52-manager-script-dependency-edges.csv`: 534 relaciones (la eliminación de MapStoneBase redujo una relación). El inventario mantiene la colisión conocida de basename `SwampStone.cs`.
- Publicado en `74fa69b6` (`Decouple map selection and define auth compatibility`) y `db0db6f6` (deduplicación de notas de ownership) sobre `origin/refactor/architecture-audit`. No se ha hecho Play Mode ni Player build; faltan pruebas reales de selección/serie, progreso, clientes legacy/current, token válido/expirado/reutilizado y rechazo de versión futura.

## Registry de cancelación de placement para Shovel/ReConnect (15-12-2026)

- `Shovel` y `ReConnect` dejaron de depender de `SeedBank.Instance`; ambos consultan `SeedBankCardPlacementCancellationRegistry.Current`. `SeedBank` registra/unregistra por identidad, conserva los bind/unbind hacia consumidores que ya despertaron y limpia su singleton si es el owner actual.
- Se validan las dos instancias ReConnect: activa `6263`/GO `1438` y HostPassword inactiva `5271`/GO `429`, además de SeedBank `5673`/GO `821` y Shovel `4912`/GO `44`. No cambió ningún binding serializado.
- `SeedBankCardPlacementCancellationMigration` integrado a ProjectAuditRunner: PASS. Unity 2022.3.62f3 Tundra build success (3.94 s); suite Python **479/479 PASS**; `compileall`, auditoría estática y generadores PASS. Inventario 593 scripts/6.720 `.meta`, cero GUID duplicados/faltantes, cero filas SCRIPT_MAP faltantes/obsoletas.
- Publicado en `c641134f` (`Route shovel and reconnect cancellation through registry`); GitHub Actions runs 200 (static full-project audit) y 88 (Unity Editor asset audit) terminaron ambos en SUCCESS. No hubo Play Mode.

## Resource anchors Sun/Moon y contexto específico de Glove (15-12-2026)

- `SeedBankResourceAnchorRegistry` publica `ISeedBankResourceAnchorContext`; `SeedBank` registra/desregistra por identidad. `Sun` ya no usa `SeedBank.Instance`: resuelve el registry en Awake y al recoger Sun/Moon, y vuelve a resolver si el provider Unity fue destruido. `SunPos`/`MoonPos` y la lógica espacial no cambian.
- `GloveSeedBankContextRegistry` publica `IGloveSeedBankContext`; `SeedBank` registra/desregistra por identidad y `Glove.Awake` resuelve el contexto desde el registry. Se mantiene el bind inverso desde SeedBank para el otro orden de Awake. `GloveSeedBankContextMigration` valida ambos órdenes, teardown y las operaciones CheckPlant/CheckZombie.
- Unity 2022.3.62f3: `Tundra build success` (5.51 s); GloveSeedBankContextMigration, Sun resource anchors, cancellation, map-series, ChooseSave y LevelProgressStore PASS; ProjectAuditRunner completado. Python **481/481 PASS**, `compileall`, auditoría estática y generadores PASS.
- Inventario actualizado tras los lotes siguientes: 603 scripts, 6.730 `.meta`, cero GUID duplicados/faltantes, cero filas SCRIPT_MAP faltantes/obsoletas, 113 GUID externos únicos sin resolver clasificados como paquetes/Unity. La primera pasada indicó 0 usos de `SeedBank.Instance`, pero omitió subdirectorios; la sección 84 contiene el recuento recursivo corregido.
- Sun/Glove están publicados en `2ae83575`. Los lotes PlantManager, ChatInput/CreatePanel, card chooser, GameManager, SetPanel/UIManager y PlayerManager están locales y aún sin commit al registrar esta actualización.

## SeedBank consumers restantes migrados a registries por capacidad (15-12-2026)

- `PlantManager` resuelve el contrato compuesto `IPlantManagerSeedBankContext` desde `PlantManagerSeedBankContextRegistry`; se eliminó su acceso a `SeedBank.Instance`.
- `ChatInput` y `CreatePanel` resuelven `ISeedBankCommandContext` desde `SeedBankCommandContextRegistry`. `UIPlantCardNC`, `ZombieChooser` y el fallback de `SeedChooser` resuelven `ISeedBankCardChooserContext` desde `SeedBankCardChooserContextRegistry`. Se conserva el campo serializado `SeedChooser.seedBank` y su prioridad.
- `GameManager` usa `SeedBankPersistenceContextRegistry`; `UIManager` conecta `SetPanel` con `SeedBankSettingsContextRegistry`. `PlayerManager` resuelve `IPlayerManagerSeedBankContext`, que compone inventario y presentación de recursos opcional.
- SeedBank registra/desregistra cada capacidad por identidad, mantiene los bind/unbind inversos para ambos órdenes de Awake y limpia los registries en `SubsystemRegistration`. No se cambiaron campos serializados, datos de guardado, card slots, cooldown ni HUD.
- Unity 2022.3.62f3: Tundra build success (5.89 s), ProjectAuditRunner completado; migraciones PlantManager, PlayerManager, SetPanel, ChatInput, CreatePanel, UIPlantCardNC y GameManager PASS. Python **481/481 PASS**, `compileall`, auditoría estática, generadores y `git diff --check` PASS.
- Inventario en ese lote: **603 scripts**, **6.730 `.meta`**, 0 GUID duplicados/faltantes, 0 filas SCRIPT_MAP faltantes/obsoletas, 113 GUID externos únicos sin resolver clasificados como Unity/paquetes. La cifra cero de `SeedBank.Instance` fue luego corregida por el escaneo recursivo de la sección 84.
- Sigue pendiente Play Mode real para pala/reconexión/guante/Sun-Moon, Imitater/Mint, placement, selección de cartas, comandos, guardado/restauración, settings y HUD/inventario multiplayer. Las migraciones Editor validan wiring y lifecycle, no gameplay.
- Publicado en `3218b3ff2b4241422001b3b8f00eb212151c14e9` (`Route SeedBank consumers through capability registries`); GitHub Actions static audit run 202 y Unity Editor asset audit run 90 terminaron ambos en SUCCESS. Checkout y `origin/refactor/architecture-audit` están sincronizados. No hacer merge sin autorización explícita.

## Windows storage: ACL de origen/destino comprobadas en Windows real (15-12-2026)

- Se añadió `Tools/test_windows_storage_acl.ps1`, que compila el servicio filesystem-only y aplica ACL deny temporales a carpetas de prueba, sin tocar `Program Files`, perfiles del usuario ni persistentDataPath.
- Caso origen: denegar lectura de `legacy/saves` produce `Success=false`, `Required=true`, marcador `legacy-migration-incomplete.txt`, sin marcador complete; tras restaurar la ACL, el archivo original existe y conserva su contenido.
- Caso destino: denegar escritura del persistent root produce `Success=false`, `Required=true`, no crea copia parcial; tras restaurar la ACL, el original conserva su contenido.
- El script restaura las ACL temporales y elimina sus directorios. Resultado local Windows: **2/2 PASS**. `Tools/test_windows_save_migration.py` actualizado a **12/12 PASS**; suite completa de ese lote **482/482 PASS**, `compileall` y `git diff --check` PASS.
- Esta prueba complementa los seis fixtures Editor y no sustituye el Windows Player instalado bajo `Program Files`, una interrupción real de proceso Player ni dos instancias Player simultáneas. Publicado en `0848a8b3f91351bf38756fcea84283bd5238d10b`; GitHub Actions static audit run 203 terminó SUCCESS.

## Corrección recursiva y cierre final de SeedBank (15-12-2026)

- La búsqueda superficial anterior omitía subdirectorios profundos. El escaneo correcto con `Get-ChildItem Assets/Scripts -Recurse -Filter *.cs` encontró 13 usos adicionales de `SeedBank.Instance` en 560 C# files: `LV` (2), `LVManager` (3), `LvItemManager` (2), `GuestPlayerManager` (2), `OnlineNetworkClient` (2) y `OnlineNetworkServer` (2).
- Se migraron a `LevelSeedBankContextRegistry`, `SeedBankVaseContextRegistry`, `GuestPlayerSeedBankContextRegistry` y `SeedBankNetworkContextRegistry`; `LV.SpSeedBankMove` resuelve `ILevelSeedBankContext` desde `LevelSeedBankContextRegistry`. SeedBank conserva el registro/unregistro por identidad y los bind/unbind inversos.
- Unity 2022.3.62f3: Tundra build success (6.41 s); LVManager, Vase, GuestPlayerManager, OnlineNetworkClient y OnlineNetworkServer migrations PASS; ProjectAuditRunner completado. Python **484/484 PASS**, `compileall`, generadores y `git diff --check` PASS.
- Resultado recursivo actual: **0 referencias `SeedBank.Instance` en 560 C# files**, 607 scripts indexados, 6.734 `.meta`, 0 GUID duplicados/faltantes, 0 filas SCRIPT_MAP faltantes/obsoletas. El inventario de dependencias de managers pasó de 534 a 533 edges y su test/report se actualizó.
- No se cambiaron escenas, prefabs ni campos serializados. Las pruebas Editor validan binding/lifecycle, no gameplay. Siguen pendientes Play Mode de vases, selección de cartas, comandos, invitados locales y conexiones host/client.
- La corrección recursiva y sus cuatro registries se publicaron en `9cdfe18da99c8e08975aea74d2d48a6f24d0b68b`; GitHub Actions static audit run 204 y Unity Editor audit run 91 terminaron SUCCESS.

## Matriz de mensajes multiplayer y hardening de frontera (15-12-2026)

- `NETWORK_MESSAGE_FLOW_MATRIX.md` documenta envelope, callbacks, emisores, receptores, DTO, validación, autoridad y host loopback. Las pruebas confirman **18 pares cliente→servidor** y **46 pares servidor→cliente**; también identifican `(1,8)` y `(1,14)` como handlers legacy rechazados en cliente→servidor y `(4,99)` como receiver diagnóstico sin emisor.
- Se corrigieron afirmaciones viejas del protocolo: `PrivateChatMsg` cliente→servidor usa `(2,1)` (no `(2,2)`); `UpdateCardCD` real es servidor→cliente `(2,4)`; no hay sender actual para `(1,8)` ni `(1,14)`; `SlotMchBag` no tiene callsite activo. Los pares son direccionales y el host local usa loopback distinto del broadcast remoto.
- Se confirmó y corrigió chat rich-text injection: `ChatText.prefab` tenía `m_RichText: 1` y `ChatText.GetContent` asignaba contenido remoto directamente. Se cambió a texto plano en el prefab y ambos overloads. También se añadieron `IsFinitePosition` guards para `PlantPreview`, `ShovelPreview`, `ZombiePreview` y `PlayerMap.Pos`; no se cambiaron wire codes ni DTOs.
- Pruebas nuevas: matriz 3/3, límites de mensajes 3/3, chat plain-text 2/2. Suite completa **492/492 PASS**, `compileall`, static audit, generadores y `git diff --check` PASS. ACL Windows sigue **2/2 PASS**.
- Unity 2022.3.62f3: Tundra build success (4.78 s), ProjectAuditRunner completado y migraciones de red/SeedBank PASS. Único warning observado: CS0219 preexistente en `ZombieManager.cs:1629`.
- Inventario: 607 scripts, 6.734 `.meta`, 0 GUID duplicados/faltantes, 0 filas SCRIPT_MAP faltantes/obsoletas; 0 `SeedBank.Instance` en el escaneo recursivo de 560 C# files. No hubo cambios de escenas; `ChatText.prefab` es el único prefab modificado (`m_RichText` deshabilitado).
- La matriz, los guards y el hardening de chat están locales después de `9cdfe18`; todavía sin commit/push. No hacer merge sin autorización explícita.

## Extracción de GlobalLight a capacidad de escena (15-12-2026)

- Se añadió `IGlobalLightContext` con las operaciones usadas por gameplay/settings (`LightingNotDark`, `HasLight`, `Intensity`, `ResetAll`, intensidad/tiempo/tormenta y escalas de lluvia/nieve/granizo) y `GlobalLightContextRegistry` con registro y liberación por identidad, además de reset en `SubsystemRegistration`.
- `GobalLight` implementa el contrato y registra/desregistra su instancia durante Awake/OnDestroy; también limpia su singleton solo si es el owner actual. `SkyManager`, `LVManager`, `GameManager` y `SetPanel` consumen el registry en lugar de acceder directamente a `GobalLight.Instance` o mantener una referencia serializada a `GobalLight`.
- Se eliminó únicamente el binding `gobalLight` del componente `SkyManager` en `level0`; el componente `GobalLight`, su `Light2D` y los demás bindings/valores de escena permanecen intactos.
- `GlobalLightContextMigration` se integró en `ProjectAuditRunner.RunBatch` y comprueba contrato, ausencia de referencia serializada, registro/reemplazo/teardown por identidad y limpieza del singleton. `Tools/test_global_light_context.py`: **7/7 PASS**; `Tools/test_generate_script_map.py`: **5/5 PASS**.
- Unity 2022.3.62f3 compiló y ejecutó `ProjectAuditRunner.RunBatch`: todas las migraciones integradas, incluida `GlobalLightContextMigration`, terminaron PASS; `[PvZ Audit] Completed`, exit code 0 y **0 errores de compilación C#**. El audit estático regeneró los índices para **610 scripts** y 4.183 callsites. El grafo de escena actual contiene 12.913 referencias, 9.174 scene-object edges, 51 grupos de raíz, 19 pares cross-root/59 edges y 38 grupos Canvas. `Managers`: 20 bindings exactos; los diez scripts Managers: 534 dependencias estáticas. Persisten dos warnings de extracción de GUID en `.meta` preexistentes (`IMultiplayerConnectionFeedback.cs.meta` y `MultiplayerConnectionFeedbackAdapter.cs.meta`); no se reportaron errores de compilación.
- Suite Python completa: **499/499 PASS**; `compileall Tools`, generadores de ownership/dependencias/script map y `git diff --check` PASS. Se actualizaron las expectativas históricas del grafo y el CSV de dependencias tras regenerar el índice de líneas fuente.
- No se ejecutó Play Mode ni un Player build en esta pasada; el audit Editor valida wiring/lifecycle, no el aspecto de iluminación ni su comportamiento visual en partida. Los logs de ejecución son temporales e ignorados por Git.
- Lote verificado y listo para commit/push a `refactor/architecture-audit`. No hacer merge sin autorización explícita.
