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

## Applied migration batch 19: MoregameScene pasa a FrontendCatalog (17-12-2026)

- Se movió la raíz completa `MoregameScene` desde `level0.unity` a `FrontendCatalog.unity`, junto con sus 10 GameObjects y 30 componentes. El migrador existente ahora exige cinco raíces frontend y conserva el orden de componentes, jerarquía, GUIDs de scripts y local fileIDs.
- La raíz tenía 56 referencias serializadas no nulas, todas internas, cero referencias serializadas hacia otras raíces y cero UnityEvents persistentes externos. `FrontendCatalog-migration-map.csv` registra 941 objetos/componentes persistentes; el migrador verificó 1.155 referencias serializadas antes y después de guardar, cerrar y reabrir la escena. Los tres MeshFilters transitorios siguen excluidos.
- `MoreGameBackButton` conserva sus dependencias de código hacia `CameraControl`, `AudioManager` y `GameManager`; esos propietarios siguen en `level0`, que permanece cargada junto con FrontendCatalog. `SelectMap` y los dos `MapStoneBase` se trasladaron juntos. `GameManagerMapSeriesSelectionMigration` ahora comprueba que exista exactamente un `SelectMap` bajo `MoregameScene` en FrontendCatalog y que no quede una copia en level0, además de validar sus dos referencias de piedra y los mismos local fileIDs.
- Unity 2022.3.62f3 `FrontendCatalogSceneMigration.RunBatch`: guardado/reapertura PASS. `ProjectAuditRunner.RunBatch`: Tundra build success, map-series selection PASS, todas las migraciones integradas PASS, `[PvZ Audit] Completed`, exit code 0 y 0 errores C#. El resumen Editor registra cinco raíces, 686 registros inspeccionados, cero Missing Scripts y cero fallos de migración.
- Se regeneraron los informes exactos 42–47, los bindings 50–52 y `Assets/SCRIPT_MAP.csv`. Grafo actual: 12.913 filas, 9.174 scene-object edges, 51 grupos de raíz, 19 pares cross-root/59 edges y 38 grupos Canvas. Composición: Boot 3 raíces/12 GameObjects; FrontendCatalog 5/258; level0 24/1.363; total 32/1.633. Los dos missing object references globales siguen siendo los SWF `_clip` conocidos en Zombie_digger y level0; no se introdujeron referencias faltantes.
- Suite Python completa: **499/499 PASS** tras regenerar los reportes 45–47; los cuatro tests nuevos/actualizados de FrontendCatalog y los cinco de map-series pasan. `git diff --check` pasa para código y pruebas; los YAML de escena conservan los espacios finales vacíos que Unity serializa en campos vacíos.
- No se ejecutó Play Mode ni Player build. Falta probar navegación real hacia selección de mapas, retorno con cámara/audio, selección de ambas piedras, carga de perfil y descarga de FrontendCatalog. Antes de separar Gameplay y descargar level0 habrá que extraer el uso de `CameraControl` de `MoreGameBackButton` a un contrato de presentación.

## Applied migration batch 20: Mailbox_table pasa a FrontendCatalog (17-12-2026)

- Se trasladó `Mailbox_table` completo desde `level0` a FrontendCatalog: 12 GameObjects y 44 componentes serializados (32 además de Transform). Conserva `MailboxTable`, los cuatro `EdgeJump`, los cinco TextMesh y sus renderers/colliders; sus 55 referencias serializadas (27 a objetos de escena y 28 assets) son internas al subárbol. No hay edges cross-root ni UnityEvents persistentes externos.
- El migrador ahora exige seis raíces y registra 997 objetos/componentes persistentes; los 1.210 objetos referenciados no nulos se verificaron después de guardar, cerrar y reabrir la escena. Los tres MeshFilters transitorios permanecen sin cambios.
- `MailboxTable` conserva el binding `REnderer` hacia `BackMain` y sus llamadas de código a `CameraControl.Instance.SetPosition` y `StartSceneManager.Instance.LoadStartScence`. Ambos servicios siguen en `level0`, que permanece cargada durante la etapa aditiva. El componente `EdgeJump` de los cuatro botones también conserva sus bindings internos.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: Tundra build success, map-series selection PASS, FrontendCatalog migration failures 0, `[PvZ Audit] Completed`, exit code 0 y 0 errores C#. El audit inspecciona 730 registros de GameObjects/componentes en las seis raíces migradas, sin Missing Scripts.
- Se regeneraron los informes 42–47, 50–52 y `Assets/SCRIPT_MAP.csv`. Composición actual: Boot 3 raíces/12 GameObjects; FrontendCatalog 6/270; level0 23/1.351; total 32/1.633. El grafo conserva 12.913 filas, 9.174 scene-object edges, 51 grupos de raíz, 19 pares cross-root/59 edges y 38 grupos Canvas. Los dos missing object references globales son los SWF `_clip` preexistentes en Zombie_digger y level0.
- Suite Python completa: **499/499 PASS**; `compileall Tools` y `git diff --check` para código, pruebas y documentación PASS. Los YAML conservan el formato de campos vacíos serializado por Unity.
- Play Mode y Player build siguen pendientes. Antes de descargar level0, `MailboxTable` también necesita un contrato frontend para cámara/transición y confirmar la disponibilidad de `EventSystem.current` desde Boot.

## Applied migration batch 21: StartScenes pasa a FrontendCatalog (17-12-2026)

- Se trasladó la raíz `StartScenes` completa: 63 GameObjects y 169 registros de componentes serializados. El migrador verificó 1.229 identidades persistentes y 1.548 referencias serializadas tras guardar, cerrar y reabrir las escenas. No hay UnityEvents persistentes externos ni referencias serializadas a otras raíces.
- Se resolvieron las dos aristas Canvas↔StartScenes. `ChangeUser.ChooseSaveObject` era un campo público sin uso; se eliminó del script y de `level0.unity`. `LevelSelector.AdventureText` apuntaba al TextMesh de `StartScenes`; la propiedad pasó a `StartSceneManager.adventureText` (mismo local fileID `2303`) y LevelSelector ahora llama `SetAdventureLevelText`. Se retiró la fila obsoleta de `LevelSelector.AdventureText` del inventario Canvas.
- `StartSceneManager.OnDestroy` limpia `Instance` solo cuando el objeto destruido sigue siendo el propietario. El bootstrap aditivo carga FrontendCatalog antes de que GameManager cargue perfil/ajustes, por lo que StartSceneManager ya está disponible para los flujos de navegación y perfil.
- Las llamadas runtime a `GameManager`, `AudioManager`, `CameraControl` y `ChooseSave` siguen dependiendo de propietarios que permanecen en level0; `EventSystem.current` sigue viniendo de Boot. Esos servicios deben recibir contratos frontend antes de descargar level0.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: Tundra build success, map-series selection PASS, FrontendCatalog migration failures 0, `[PvZ Audit] Completed`, exit code 0, cero errores C# y cero Missing Scripts. El gate inspeccionó 899 registros de GameObjects/componentes en las siete raíces migradas.
- Grafo regenerado: 12.912 filas, 9.173 scene-object edges, 49 grupos de raíz, 17 pares cross-root/57 edges y 37 grupos Canvas. Composición: Boot 3 raíces/12 GameObjects; FrontendCatalog 7/333; level0 22/1.288; total 32/1.633. No hay edges serializados entre escenas. Los dos missing object references globales siguen siendo los SWF `_clip` conocidos en Zombie_digger y level0.
- Play Mode y Player build siguen pendientes. El siguiente bloque grande es MultiplayerScene/Canvas: el lobby conserva dependencias serializadas con Canvas y requiere una migración por adaptadores antes de moverlo.

## Applied migration batch 22: CustomScence pasa a FrontendCatalog (17-12-2026)

- Se trasladó `CustomScence` completo: 26 GameObjects y 59 registros del índice de componentes. Sus 108 referencias serializadas restantes son internas; no tiene UnityEvents persistentes externos ni edges cross-root.
- Los dos campos serializados `mapPanel` y `levelPanel` se sustituyeron por propiedades respaldadas por `CustomContentPanelRegistry`. `CustomContentPanelsAdapter`, en la raíz Canvas, resuelve exactamente un `CustomMapPanel` y un `CustomLevelPanel` bajo esa jerarquía; registra en `Awake` y libera su registro por identidad en `OnDestroy`. No agrega referencias serializadas al grafo.
- `CustomContentPanelsMigration.RunBatch` añadió el adaptador al Canvas existente. Su validación Editor comprueba la ubicación del adaptador, la unicidad y resolución de ambos paneles, que `CustomScence` esté únicamente en FrontendCatalog y el reemplazo/limpieza identity-safe del registry. `ProjectAuditRunner.RunBatch` ejecuta esa validación.
- `CustomScence` conserva la API pública `mapPanel`/`levelPanel` para `CustomLevelPanel`, `CustomSaveOption` y `CreatePanel`; añade limpieza identity-safe de `Instance`. Los paneles permanecen en Canvas durante la fase aditiva y deben migrarse con su contrato antes de descargar level0.
- El migrador verifica ocho raíces, 1.314 identidades persistentes y 1.656 referencias serializadas tras disk reload. Unity 2022.3.62f3: Tundra build success, CustomContentPanelsMigration PASS, map-series selection PASS, FrontendCatalog migration failures 0, Missing Scripts 0 y ProjectAuditRunner exit 0.
- Grafo actual: 12.912 filas, 9.172 scene-object edges, 48 grupos de raíz, 16 pares cross-root/55 edges y 37 grupos Canvas. Composición: Boot 3/12 GameObjects; FrontendCatalog 8/359; level0 21/1.262; total 32/1.633.
- Play Mode y Player build siguen pendientes. El siguiente límite grande es MultiplayerScene/Canvas, que conserva dependencias serializadas desde Canvas y requiere adaptadores antes de moverlo.

## Applied migration batch 23: Multiplayer pasa a su propia escena aditiva (17-12-2026)

- Se trasladaron `MultiplayerScene` (89 GameObjects) y la raíz `GameObject` que contiene `GuestPlayerManager` (un GameObject) desde `level0` a `Assets/Scenes/Multiplayer.unity`. La escena está habilitada en Build Settings.
- `FrontendCatalogSceneBootstrap` carga FrontendCatalog y Multiplayer de forma aditiva y `GameManager` espera a que ambas estén cargadas antes de continuar con el perfil. `ProjectAuditRunner` invoca `MultiplayerSceneMigration.ValidateCurrentProject`; el migrador comprueba roots, bindings de presentación, singleton, bootstrap y Build Settings.
- `MultiplayerScenePresentationAdapter` y `MultiplayerScenePresentationRegistry` sustituyen 16 campos serializados Canvas→MultiplayerScene. Se conservan los accesores públicos de `BattlePlayerList` y `PlayerShow`; el adapter resuelve los cuatro Shovel animators, cuatro Hammer animators y el par Gridselector1/PlayerName.
- `GuestPlayerManager` se mueve junto a sus ocho referencias de cursores, que quedan internas a Multiplayer. `SeedChooser` y `SkyManager` consultan `SpectatorList.Instance`; se eliminaron los bindings serializados entre escenas y `OnDestroy` limpia el singleton solo si sigue siendo su propietario.
- Unity 2022.3.62f3: `MultiplayerSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cuatro escenas inspeccionadas, cero Missing Scripts y cero fallos de migraciones frontend. El grafo actual contiene 12.896 filas, 9.155 scene-object edges, 3.737 referencias a assets, 46 grupos de raíces, 14 pares cross-root/37 edges y 36 grupos Canvas. Hay **cero referencias serializadas que crucen escenas**.
- Suite Python completa: **507/507 PASS**; `compileall Tools` PASS. `AuditReports/49-current-scene-dependency-refresh.md` contiene el inventario exacto y la reproducción.
- Estado físico: Boot 3 raíces/12 GameObjects; FrontendCatalog 8/359; level0 19/1.172; Multiplayer 2/90. Total: 32 raíces/1.633 GameObjects. `level0` sigue siendo la escena funcional de gameplay.
- Pendiente: Play Mode de arranque/carga aditiva, lobby, roster, cursores de invitados, espectadores y descarga/reentrada; Player build; seleccionar el siguiente límite de extracción mediante auditoría de ownership de Canvas/Managers/Main Camera. No declarar equivalencia funcional hasta ejecutar esas pruebas.

## Applied migration batch 24: GobalLight pasa a WorldLighting (17-12-2026)

- Se trasladó la raíz activa `GobalLight` desde `level0` a `Assets/Scenes/WorldLighting.unity`. Se conservaron GameObject fileID `1484`, Transform `2055`, GobalLight component `6312`, Light2D component `718916993`, estado activo y binding interno hacia Light2D. La escena está habilitada en Build Settings.
- `MapBase` ya no declara ni serializa `GobalLight`; `LightOpenClose` resuelve `IGlobalLightContext` mediante `GlobalLightContextRegistry`. La auditoría de prefabs confirmó que los cinco campos antiguos estaban en null y no tenían asignaciones por código.
- `FrontendCatalogSceneBootstrap` carga FrontendCatalog, Multiplayer y WorldLighting de forma aditiva. `GameManager` espera a que las tres escenas estén cargadas antes de continuar con perfil y ajustes. `WorldLightingSceneMigration.ValidateCurrentProject` comprueba root ownership, Light2D, capability de MapBase, Build Settings y bootstrap; ProjectAuditRunner integra el gate.
- Unity 2022.3.62f3: `WorldLightingSceneMigration.RunBatch` PASS; `ProjectAuditRunner.RunBatch` PASS, Tundra build success y cinco escenas inspeccionadas. Cero Missing Scripts; dos referencias serializadas ausentes preexistentes corresponden a clips SWF en `level0` y `Zombie_digger.prefab`. No hay referencias serializadas entre escenas.
- Grafo regenerado: 12.896 filas, 9.155 scene-object edges, 3.737 asset references, 46 grupos de raíces, 14 pares cross-root/37 edges y 36 grupos Canvas. Composición: Boot 3/12; FrontendCatalog 8/359; level0 18/1.171; Multiplayer 2/90; WorldLighting 1/1. Total 32 raíces/1.633 GameObjects.
- `Global Volume` y `Lightning` permanecen en level0; Lightning conserva su enlace desde Managers y Main Camera mantiene postprocessing desactivado. No se incluyeron en WorldLighting.
- Pendiente: ejecutar Play Mode para arranque aditivo, ciclo día/noche, `MapBase.LightOpenClose`, clima y transiciones; ejecutar Player build. `level0` sigue siendo la escena funcional de gameplay; Canvas, Managers y Main Camera requieren otro pase de ownership antes de construir Gameplay.

## Applied migration batch 25: Lightning se integra en WorldLighting (17-12-2026)

- Se movió el root inactivo `Lightning` desde `level0` a `Assets/Scenes/WorldLighting.unity`, preservando GameObject fileID `382`, Transform `1699`, componente Lightning `5228`, Light2D `580820954`, seis GameObjects y todas las referencias internas a ParticleSystems/luces. Su `activeSelf=false` y el componente habilitado se conservaron.
- `WorldLightingPresentationAdapter` se agregó al root activo `GobalLight` y guarda la referencia interna a Lightning. `WorldLightingPresentationRegistry` publica el provider por identidad, limpia solo el owner actual y se resetea en SubsystemRegistration.
- `SkyManager.lightning` dejó de ser campo serializado y ahora es una propiedad de compatibilidad que resuelve `WorldLightingPresentationRegistry.Current?.Lightning`. El setter de `Time` captura el provider una vez por strike; `ClientLightningThis` retorna si el provider no está disponible.
- El edge `Managers -> Lightning` desapareció y fue reemplazado por `WorldLighting/GobalLight -> Lightning`, un edge interno de la nueva escena. Managers baja de 19 a 18 bindings serializados.
- Unity 2022.3.62f3: `WorldLightingSceneMigration.RunBatch` PASS; `ProjectAuditRunner.RunBatch` PASS, Tundra build success y cinco escenas inspeccionadas. Cero Missing Scripts; dos referencias ausentes preexistentes corresponden a clips SWF; cero referencias serializadas entre escenas.
- Grafo actualizado: 12.898 filas, 9.156 scene-object edges, 3.738 asset references, 3 built-in/non-persistent y 1 missing-reference en el grafo; 46 grupos de raíces, 14 pares cross-root/37 edges y 36 grupos Canvas. Composición: Boot 3/12; FrontendCatalog 8/359; level0 17/1.165; Multiplayer 2/90; WorldLighting 2/7. Total 32 raíces/1.633 GameObjects.
- `Global Volume` permanece en level0; Main Camera conserva postprocessing desactivado. El efecto de tormenta Lightning ya pertenece a WorldLighting.
- Pendiente: Play Mode para strike local/host/cliente, tiempos de activación de partículas/luces, desconexión/reentrada y descarga de escena; Player build. Suite Python y compileall se ejecutarán al cerrar la tanda.

## Applied migration batch 26: Global Volume se integra en WorldLighting (17-12-2026)

- Se movió la raíz activa `Global Volume` desde `level0` a `Assets/Scenes/WorldLighting.unity`. Se preservaron GameObject fileID `1188`, Transform `1958`, Volume component `1401087722`, `isGlobal=true`, weight `1`, priority `0` y shared profile GUID `47f94f6665a7ec24ba0af7e94a6bb15f`.
- El root no tenía referencias serializadas a otros objetos de escena, consumidores de código ni UnityEvents. `WorldLightingSceneMigration.ValidateCurrentProject` comprueba que sigue activo/global y conserva perfil, peso y prioridad.
- WorldLighting ahora contiene GobalLight, Lightning y Global Volume: tres raíces/ocho GameObjects. `level0` queda con 16 raíces/1.164 GameObjects. Total: cinco escenas, 32 raíces/1.633 GameObjects.
- Main Camera conserva su propio componente Volume y `m_RenderPostProcessing=0`; el volumen global separado queda disponible en WorldLighting si se habilita postprocesado más adelante.
- Grafo: 12.898 filas, 9.156 scene-object edges, 3.738 referencias a assets, 3 built-in/non-persistent, 1 missing-reference, 46 grupos de raíz, 14 pares cross-root/37 edges, 36 grupos Canvas y cero referencias serializadas entre escenas.
- Unity 2022.3.62f3 `WorldLightingSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cinco escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Suite Python **514/514 PASS** con ResourceWarning tratado como error; `compileall Tools` PASS.

## Applied migration batch 27: SwfManager y BootLoader pasan a ownership persistente de Boot (17-12-2026)

- Se trasladó `SwfManager` desde `level0` a `Boot`, preservando GameObject fileID `1370`, Transform `2019` y componente `6198`. No tiene referencias serializadas entrantes ni UnityEvents.
- `SwfManager.Awake` establece el singleton y llama `DontDestroyOnLoad` solo en Play Mode; `OnDestroy` limpia `_instance` por identidad; `ResetInstance` corre en SubsystemRegistration. Se conserva el fallback lazy `GetInstance(true)`. `SwfClip` y `SwfClipController` siguen registrándose/desregistrándose desde sus callbacks.
- Se movió `BootLoader` desde `Canvas/loader` a la raíz `Canvas`, copiando `firstScene=level0`, Slider, TextMeshProUGUI, progressSpeed y finalDelay. `DontDestroyOnLoad(gameObject)` ahora se aplica al root Canvas y puede mantener la UI de carga hasta `GameManager.IsStartupReady`; luego destruye el Canvas.
- Build Settings mantiene Boot como primera escena y level0 como segunda. Boot carga primero el runtime SWF, que se persiste durante la transición Single a level0.
- Grafo: cinco escenas, 12.898 filas, 9.156 scene-object edges, 3.738 asset references, 3 built-in/non-persistent, 1 missing-reference conocida, 46 grupos de raíz, 14 pares cross-root/37 edges, 36 grupos Canvas y cero referencias serializadas entre escenas. SwfManager no tiene referencias entrantes.
- Composición: Boot 4/13; FrontendCatalog 8/359; level0 15/1.163; Multiplayer 2/90; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `SwfManagerBootSceneMigration.RunBatch` PASS en primera ejecución y replay idempotente; `ProjectAuditRunner.RunBatch` terminó con exit code 0, cinco escenas inspeccionadas y cero Missing Scripts. Suite Python **520/520 PASS** con `ResourceWarning` como error; `compileall Tools` PASS; `git diff --check` PASS excluyendo YAML de escenas serializados por Unity.
- Play Mode y Player build pendientes: verificar que el Canvas de carga persiste hasta startup-ready, que SwfManager sobrevive Boot→level0 y que clips/controladores SWF se registran al cargar level0 y FrontendCatalog.

## Applied migration batch 28: NetworkManager y Unity Services pasan a Multiplayer (17-12-2026)

- Se trasladó `ServerOnlineManager` desde `level0` a `Assets/Scenes/Multiplayer.unity`, preservando GameObject fileID `2117112843`, Transform `2117112845`, NetworkManager `2117112848`, UnityTransport `2117112847` y UnityServicesInitializer `2117112849`.
- El binding `NetworkConfig.NetworkTransport` sigue apuntando al UnityTransport del mismo root y se conserva `DefaultNetworkPrefabs`. La raíz está activa y no tiene referencias serializadas entrantes ni UnityEvents.
- `NetworkManager.OnEnable` establece `NetworkManager.Singleton` y persiste el root con `DontDestroyOnLoad`; `UnityServicesInitializer.Awake` establece `Instance`, persiste el mismo root e inicia la inicialización asíncrona de Unity Services. `FrontendCatalogSceneBootstrap` ya carga Multiplayer como escena requerida y abre readiness después de su carga.
- `OnlineNetworkServer` y `OnlineNetworkClient` permanecen en level0 con sus referencias actuales de presentación. Este lote mueve únicamente el runtime compartido de NetworkManager/transport/Unity Services.
- Grafo regenerado: cinco escenas, 12.898 filas, 9.156 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 46 grupos de raíces, 14 pares cross-root/37 edges, 36 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; FrontendCatalog 8/359; level0 14/1.162; Multiplayer 3/91; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `MultiplayerSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cinco escenas inspeccionadas y cero Missing Scripts. Suite Python **520/520 PASS** con `ResourceWarning` como error; `compileall Tools` PASS; `git diff --check` PASS excluyendo YAML de escenas serializados por Unity.
- Play Mode y Player build pendientes: verificar que NetworkManager y UnityServicesInitializer estén disponibles antes de que `GameManager.IsStartupReady` abra la UI, Relay/LAN y reconexión después de Boot→level0, y que el runtime persista al descargar/reentrar en Multiplayer.

## Applied migration batch 29: ServerOnlineHost y ServerOnlineClient se incorporan a Multiplayer (17-12-2026)

- Se movió `ServerOnlineHost` (GameObject `1604552142`, NetworkObject `1604552143`, OnlineNetworkServer `1604552144`) y `ServerOnlineClient` (GameObject `1183225678`, OnlineNetworkClient `1183225679`) desde level0 a Multiplayer.unity, junto al NetworkManager/UnityTransport/UnityServicesInitializer que ya pertenecían a esa escena.
- Se eliminaron los tres vínculos serializados entrantes: `SeedChooser.socketClient` ahora resuelve `OnlineNetworkClient.Instance`, `Timetable.socketServer` resuelve `OnlineNetworkServer.Instance` y `SkyManager.NetworkCommands` usa `OnlineNetworkServer.Instance` como `ISkyManagerNetworkCommands`. Los campos serializados fueron retirados; los consumidores conservan sus llamadas. Server y client limpian sus singletons por identidad en OnDestroy.
- El validador de Multiplayer comprueba las cinco raíces, NetworkObject/OnlineNetworkServer, OnlineNetworkClient, NetworkManager/UnityTransport/UnityServicesInitializer y el binding NetworkConfig.NetworkTransport. `SkyManagerGameplayPortsMigration` valida el nuevo proveedor runtime y conserva el adapter PvP en Canvas.
- Grafo: 12.895 filas, 9.153 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 43 grupos de raíces, 11 pares cross-root/34 edges, 34 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; FrontendCatalog 8/359; level0 12/1.160; Multiplayer 5/93; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `MultiplayerSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; cinco escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Suite Python **520/520 PASS** con `ResourceWarning` como error; `compileall Tools` PASS.
- Play Mode y Player build pendientes: verificar el arranque de NGO después de la carga aditiva, el spawn de ServerOnlineHost al iniciar Host, los flujos Relay/LAN, SeedChooser/Timetable/SkyManager en host/cliente y el cierre de sesión al descargar Multiplayer.

## Applied migration batch 30: AudioManager pasa a CoreServices (17-12-2026)

- Se trasladó `AudioManager` desde `level0` a `Assets/Scenes/CoreServices.unity`, preservando GameObject fileID `1328`, Transform `2008`, componente AudioManager `6149`, AudioSource root `2272` y las cuatro referencias a sus AudioSource hijos. CoreServices se añadió habilitada a Build Settings.
- `UIManager.audioManager` y `SkyManager.weatherAudioCommandsComponent` se retiraron como campos serializados. `UIManager` ahora resuelve `AudioManager.Instance`; `SkyManager.WeatherAudio` usa `AudioManager.Instance` mediante `ISkyWeatherAudioCommands`.
- `AudioManager.OnDestroy` limpia el singleton por identidad y `ResetInstance` corre en SubsystemRegistration. Se mantiene `DontDestroyOnLoad`.
- `FrontendCatalogSceneBootstrap` carga CoreServices primero y, al completarse, inicia FrontendCatalog, Multiplayer y WorldLighting. `IsReady` exige las cuatro escenas; GameManager espera el gate antes de continuar con el startup de perfil.
- Grafo: seis escenas, 12.893 filas, 9.151 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 41 grupos de raíces, 9 pares cross-root/32 edges, 33 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; CoreServices 1/5; FrontendCatalog 8/359; level0 11/1.155; Multiplayer 5/93; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `CoreServicesSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; seis escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Suite Python **525/525 PASS** con `ResourceWarning` como error; `compileall Tools` PASS.
- Play Mode y Player build pendientes: validar reproducción de audio antes y después de cargar escenas aditivas, UIManager/SkyManager durante startup, persistencia tras LoadScene Single y limpieza del singleton al terminar Play Mode.

## Applied migration batch 31: MapManager pasa a WorldRuntime (17-12-2026)

- Se trasladó `MapManager` desde `level0` a `Assets/Scenes/WorldRuntime.unity`, preservando GameObject fileID `1364`, Transform `2017` y componente `6191`. WorldRuntime se añadió habilitada a Build Settings.
- `SkyManager.mapManager` se convirtió en propiedad `MapManager.Instance`, eliminando el único vínculo serializado entrante a MapManager. `MapManager.OnDestroy` limpia el singleton por identidad y `ResetInstance` corre en SubsystemRegistration.
- `FrontendCatalogSceneBootstrap` carga CoreServices, después WorldRuntime y luego FrontendCatalog, Multiplayer y WorldLighting. `IsReady` exige las cinco escenas aditivas antes de continuar el startup de perfil.
- `GlobalEffectStateServiceMigration` valida el proveedor singleton de MapManager y ya no busca el campo serializado retirado.
- Grafo: siete escenas, 12.892 filas, 9.150 scene-object edges, 3.738 asset references, tres built-in/non-persistent, una referencia SWF ausente, 40 grupos de raíces, 8 pares cross-root/31 edges, 33 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 4/13; CoreServices 1/5; WorldRuntime 1/1; FrontendCatalog 8/359; level0 10/1.154; Multiplayer 5/93; WorldLighting 3/8. Total 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `WorldRuntimeSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; siete escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Suite Python **530/530 PASS** con `ResourceWarning` como error; `compileall Tools` PASS.
- Play Mode y Player build pendientes: validar acceso a MapManager desde SkyManager y CustomLevelPanel, map selection y grid queries tras carga aditiva, transición entre escenas y limpieza del singleton al descargar WorldRuntime.

## Applied migration batch 32: GameManager pasa a Boot (17-12-2026)

- Se trasladó el root `GameManager` desde `level0` a `Boot`, preservando GameObject fileID `1776070180`, Transform `1776070182` y componente `1776070181`. Boot ya es la primera escena habilitada y el manager conserva `DontDestroyOnLoad` para sobrevivir a la transición Single hacia level0.
- `UIManager`, `SkyManager`, `SeedChooser` y `Timetable` dejaron de serializar referencias a GameManager y resuelven `GameManager.Instance`. Los contextos de `ChooseSave` y `SeedBank` se registran cuando sus escenas aditivas cargan. `OnDestroy` limpia el singleton por identidad y `ResetInstance` corre en SubsystemRegistration.
- `FrontendCatalogSceneBootstrap.IsRequired` reconoce Boot y level0; GameManager espera el readiness de CoreServices, WorldRuntime, FrontendCatalog, Multiplayer y WorldLighting antes de continuar con perfil/settings.
- `GameManagerBootSceneMigration.RunBatch` y su validador pasan. El grafo exacto elimina los enlaces cruzados hacia GameManager y conserva cero referencias serializadas entre escenas.

## Applied migration batch 33: CobCannonTarget pasa a WorldRuntime (17-12-2026)

- Se trasladó `CobCannonTarget` desde `level0` a `WorldRuntime.unity`, preservando GameObject fileID `994`, Transform `1893`, SpriteRenderer `2726`, componente `5839` y CapsuleCollider2D `2267`. Se conservan el sprite `CobCannon_target`, sorting order `9999`, posición inicial `(0,10,0)`, escala `(1.6,1.6,1)`, collider habilitado y tamaño original.
- `CobCannon.cs` y `Hepatica.cs` mantienen sus llamadas `StartAim`; `Glove.cs`, `Shovel.cs` y `LVManager.cs` mantienen sus llamadas `StopAim`. No había referencias serializadas funcionales entrantes ni UnityEvents. El singleton ahora descarta duplicados, limpia por identidad en `OnDestroy` y se reinicia en SubsystemRegistration.
- `WorldRuntime` conserva `MapManager` y ahora posee también `CobCannonTarget`. El bootstrap ya carga esa escena antes de abrir el readiness del gameplay; no hay llamadas de descarga de escenas en el runtime del proyecto.
- `SwfManager.GetInstance(true)` ahora crea su fallback solo en Play Mode. Abrir level0 directamente en Edit Mode ya no crea un manager que pueda guardarse accidentalmente en la escena.
- Grafo actualizado: siete escenas, 12.888 filas, 9.146 scene-object edges, 3.738 asset references, tres built-in/non-persistent y una referencia SWF ausente; 38 grupos de raíces, 6 pares cross-root/27 edges, 31 grupos Canvas y cero referencias serializadas entre escenas. Composición: Boot 5/14; CoreServices 1/5; WorldRuntime 2/2; FrontendCatalog 8/359; level0 8/1.152; Multiplayer 5/93; WorldLighting 3/8. Total: 32 raíces/1.633 GameObjects.
- Unity 2022.3.62f3 `CobCannonTargetWorldRuntimeMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS; siete escenas inspeccionadas, cero Missing Scripts y dos referencias SWF ausentes preexistentes. Suite Python **540/540 PASS** con `ResourceWarning` como error; `compileall Tools` y `git diff --check` (excluyendo YAML de escenas Unity) PASS.
- Play Mode y Player build pendientes. La escala `(0,0,0)` del root Canvas/BootLoader ya estaba serializada así en el `level0` de entrada; se conservó para no alterar todo el HUD sin validación visual. Comprobar en Play Mode si el loading UI requiere corregir esa escala.

## Applied migration batch 34: GameplayWorld inicial (17-12-2026)

- Se creó `Assets/Scenes/GameplayWorld.unity` como escena vacía y se movió el root `BlockSprite` desde level0, preservando GameObject `920`, Transform `1868` y SpriteRenderer `2706`, sprite, posición `(-43.5742,-9.5647,1)` y escala `(10,8.601,1)`.
- La raíz tiene solo Transform y SpriteRenderer: sin scripts, colliders, code callers, referencias serializadas entrantes ni UnityEvents. Las posiciones de cámara que fija `CameraControl` en el código actual no alcanzan su coordenada X; permanece cargada como contenido aislado del mundo para futuras ampliaciones.
- `GameplayWorld` se añadió a Build Settings y al bootstrap. Se carga después de WorldRuntime y antes de FrontendCatalog; `IsReady` ahora requiere seis escenas aditivas además de Boot/level0. GameManager continúa esperando el readiness completo.
- `GameplayWorldSceneMigration.RunBatch` y `ProjectAuditRunner.RunBatch` PASS en Unity 2022.3.62f3. La auditoría inspecciona ocho escenas, cero Missing Scripts y dos referencias SWF ausentes conocidas. Grafo: 12.888 filas, 9.146 scene-object edges, 3.738 asset references, 38 grupos de raíz, 6 pares cross-root/27 edges, 31 grupos Canvas y cero referencias serializadas entre escenas.
- Suite Python **545/545 PASS** con `ResourceWarning` como error; `compileall Tools` y `git diff --check` excluyendo YAML serializado por Unity PASS.
- Composición actual: Boot 5/14; CoreServices 1/5; WorldRuntime 2/2; GameplayWorld 1/1; FrontendCatalog 8/359; level0 7/1.151; Multiplayer 5/93; WorldLighting 3/8. Total: 32 raíces/1.633 GameObjects.
- `New`, `TallNut_1`, `Hammer`, `debug`, Main Camera, Managers y Canvas siguen en level0 hasta terminar sus auditorías de ownership/Play Mode.
- Se extrajeron 22 de las 29 raíces originales de level0 (**75,9% por raíz**); quedan siete: Canvas, Main Camera, Managers, New, TallNut_1, Hammer y debug. No equivale a 75,9% de paridad runtime.
- Auditoría de los cinco roots pequeños: `Hammer` tiene Animator, SortingGroup y UniqueMaterialController; no tiene refs externas/eventos, pero clona materiales sin liberarlos en `OnDestroy` y no se identificó el activador de este root. `TallNut_1` no tiene sprite asignado. `debug` es GuestInputDebug inactivo y queda en tooling. `New` tiene 35 GameObjects/76 componentes inactivos y un clip SWF ausente (`e30b2d486f58dfc4f80a90d78687a533`); requiere reparar y clasificar subárboles antes de mover.
- Canvas de Boot verificado estáticamente como Screen Space Overlay con CanvasScaler Scale With Screen Size (1920x1080, factor 1); ningún script escribe la escala del root. El `localScale=(0,0,0)` serializado también existía en el Canvas original y por sí solo no demuestra que el loading UI esté colapsado. Confirmar escala efectiva, GetWorldCorners y píxeles visibles en Play Mode.
- Auditoría adicional: `Managers` tiene 10 managers de gameplay, 14 bindings serializados directos, siete referencias entrantes desde Canvas y cinco hacia Main Camera; no es candidato a CoreServices como raíz completa. `Main Camera` contiene 47 GameObjects/114 componentes (Camera, HUD SeedBank, ConveyorBelt, SlotMachine y clima); Canvas tiene cuatro referencias hacia él y Managers cinco hacia sus hijos meteorológicos. `SkyManager` mantiene referencias a NormalLightning, ScrollFog, RainParticle, SnowParticle y HailParticle bajo Main Camera; no separarlos a WorldLighting hasta validar su relación camera-relative y ampliar el adapter.
- `New` se clasificó como staging mixto: rig Zombie_boss 24 GOs/48 componentes con sprites/Animator/clips válidos pero sin owner/caller/transiciones; siete sprites sueltos; Icecone/Ice 2 GOs/7 componentes con collider incompatible con `OnTriggerEnter2D` y pool incorrecto (`GameConf.Pea`); stage SWF 1 GO/6 componentes con mesh ausente, Renderer deshabilitado y GUID e30b2d486f58dfc4f80a90d78687a533 roto desde el snapshot Git inicial. No mover New completo ni rebindear el stage al atlas.
- Se añadió `Assets/Editor/SceneRuntimeReadinessSmokeTest.cs`, prueba legacy Editor `[UnityTest]` con guard obligatorio de sandbox, para Boot→level0, seis escenas aditivas, singletons y geometría de Canvas. **PASS 1/1** en copia desechable `pvzecopavo-runtime-sandbox` con identidad `PavoAuditSandbox/CanvasReadiness`, sin copiar `saves/` ni `custom/`; `GameManager.SavePath` quedó dentro del sandbox y `lastSavePath` vacío. Los seis additive scenes alcanzaron `IsReady`, GameManager `IsStartupReady` y persistió entre escenas; AudioManager, MapManager y CobCannonTarget estaban disponibles.
- Resultado runtime Canvas: Boot y HUD level0 `pixelRect=640x480`, `scaleFactor=0.3333333`, root `localScale/lossyScale=(0.33,0.33,0.33)`. Loader bounds 640x480; `ChooseSaveUI` 640.3333x363.1667. El `(0,0,0)` serializado es reemplazado por CanvasScaler en Play Mode y no colapsa el Canvas; mantener YAML intacto. Límite: geometría batchmode 640x480, no captura pixel-perfect a resoluciones de usuario. Evidencia `AuditReports/UnityEditor/SceneRuntimeReadinessSmokeTest.xml` y `.md`; no Player build.


## Current scene ownership — 2026-12-18

The original 29 roots from level0 are now all extracted (29/29). level0 is empty but remains enabled as the compatibility/entry scene. The project contains 13 scene files: 11 enabled runtime scenes and two non-runtime support scenes (PrototypeStaging and InputDebugTools). Current populated-scene inventory is 35 roots, 1,636 GameObjects and 4,986 component records.

Current independent owners:
- CoreServices: AudioManager and NormalSprite catalog facade.
- WorldRuntime: MapManager, CobCannonTarget and LvItemManager.
- GameplayWorld: BlockSprite, Managers (six tightly-coupled gameplay managers) and GlobalEffectStateService.
- CameraPresentation: Main Camera plus its intact camera-relative weather, SeedBank, ConveyorBelt and SlotMachine subtree.
- GameplayUI: Canvas/HUD composition root.
- GameplayEffects: Hammer.
- PrototypeStaging: New and TallNut_1 prototypes.
- InputDebugTools: debug tooling.
- FrontendCatalog, Multiplayer and WorldLighting retain their extracted domains.

The Managers service split preserves serialized catalog/effect state. SkyManager resolves LvItemManager through LvItemManager.Instance; GlobalEffectStateService has two explicit same-scene Inspector references to PlantManager and ZombieManager. The exact graph contains 38 root-dependency groups, three directed cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene object references.

Main Camera remains one scene root because its children are camera-relative. Managers retains six components because their initialization/dependency graph remains tightly coupled; the independent shared services have been extracted. Two original FTRuntime.SwfClip _clip references remain unresolved: Zombie_digger/Digger_rising_dirt (86d6e12196d2cea418c30c84446ebf2b) and New/Zombie_boss.fla._Stage_ (e30b2d486f58dfc4f80a90d78687a533). No substitute was created. Hammer activation/material cleanup and prototype behavior remain functional-validation items.

## Latest continuation status — 2026-12-18

- Branch: refactor/architecture-audit. HEAD remains 5ac994da; no commit or push.
- Root extraction: 29/29 original level0 roots moved. level0 is empty and retained as the enabled entry/compatibility scene.
- Additional decomposition completed: NormalSprite moved to CoreServices, LvItemManager to WorldRuntime, and GlobalEffectStateService to its own GameplayWorld root. SkyManager now uses the LvItemManager singleton instead of a serialized component reference. GlobalEffectStateService retains its PlantManager and ZombieManager references.
- Managers retains six tightly-coupled gameplay managers on its original root. Main Camera retains its camera-relative subtree in CameraPresentation; no unsafe child detach was attempted.
- Unity Editor ownership migration and the final ProjectAuditRunner run completed successfully on Unity 2022.3.62f3 (log: AuditReports/UnityEditor/Architecture-final-2026-12-18.log). The current audit lists the two unresolved serialized object references in AuditReports/UnityEditor/07-missing-references.csv and reports no Missing Scripts.
- Python regression suite: 580/580 PASS with ResourceWarning treated as an error. Python compileall over Tools: PASS.
- Git diff --check: PASS (only Git LF/CRLF normalization warnings remain).
- Current Play Mode smoke test: NOT REVALIDATED after the service split. The disposable sandbox fails to resolve BootLoader/GameManager/SwfManager MonoScripts before Play Mode; the older 1/1 PASS is explicitly historical and predates the 11-scene layout.
- Two unresolved FTRuntime.SwfClip _clip references remain: Zombie_digger/Digger_rising_dirt GUID 86d6e12196d2cea418c30c84446ebf2b and PrototypeStaging New/Zombie_boss stage GUID e30b2d486f58dfc4f80a90d78687a533. Neither original asset was found in current Assets, Packages, Library or local Git history; no substitute was invented. New/Zombie_boss has no owner/spawner/consumer; Icecone has an invalid trigger/pool path; TallNut_1 has no sprite; Hammer activation/material lifetime is not yet proven.
- No Player build, commit or push was performed.

## Continued migration status — 2026-12-18 (latest)

- Branch remains `refactor/architecture-audit`; HEAD remains `5ac994da`. All existing dirty work was preserved; no commit or push was made.
- `ConfirmPanel` is now composed through `IConfirmPanelPresentation` and `ConfirmPanelPresentationRegistry`. `UIManager` discovers the provider in inactive descendants; six source callers use the interface. Original panel GameObject `498`, component `5344`, TitleText `1359486280`, ContentText `142026205`, WarnText `286437799`, null focus reference and persistent events `604086571 -> Confirm` / `1386838706 -> Cancel` remain intact. Only UIManager's concrete serialized field was removed. See `AuditReports/63-confirm-panel-presentation-registry.md`.
- `MapBase` no longer serializes `skyManager`, `lv`, `seedBank` or `playerManager`; all four were null/default across the seven GameConf map prefabs with no runtime assignment path. The previous `gameManager` field removal is also included in the regression guard. Current behavior is intentionally preserved: `GetIsDay` remains false, `RefreshNatureTemperature` remains a no-op, and `SkySunCondition` remains true. This does not restore day/night, nature-temperature or sun-suppression features. See `AuditReports/MapBase-dormant-manager-references.md`.
- `Assets/SCRIPT_MAP.csv` now contains one row for each of the 651 current C# files; the script-map regression test includes the three new ConfirmPanel scripts. The migration catalog still lacks classification rows for 14 scripts; this does not affect SCRIPT_MAP path coverage and remains audit metadata work.
- `ProjectAuditRunner.RunBatch` passed on Unity 2022.3.62f3 after adding MapBase, LogPanel and ConfirmPanel validators. Final log: `AuditReports/UnityEditor/Architecture-after-ConfirmPanel-MapBase-2026-12-18-retry.log`. The audit inspected 13 scenes and 250 prefabs, found zero Missing Scripts and retained the two known missing FTRuntime.SwfClip references.
- Full Python suite: **605/605 PASS** with `ResourceWarning` treated as an error. Focused MapBase tests 5/5, ConfirmPanel tests 7/7 and LogPanel tests 5/5 pass. `compileall Tools` and `git diff --check` pass; remaining Git messages are LF/CRLF normalization warnings.
- Play Mode remains NOT REVALIDATED after the 11-scene/service split; the previous sandbox import issue still needs resolution. No Player build was run. No visual/layout changes were made.
- The two unresolved SWF clip references remain unchanged: `Zombie_digger/Digger_rising_dirt` GUID `86d6e12196d2cea418c30c84446ebf2b` and `New/Zombie_boss.fla._Stage_` GUID `e30b2d486f58dfc4f80a90d78687a533`. The read-only recovery search inspected all six published branch trees, the first tracked commit, releases/tags and public upstream sources; no byte-exact asset or `.meta` was found. A full scan of 1,622 unreachable local Git commits and inaccessible private owner packages remains a coverage caveat. No substitute has been created. See `AuditReports/64-swf-clip-recovery-search.md`.

## LogPanel presentation registry migration (2026-12-18)

- `ILogPanelPresentation` now describes `DisplayLog`, `Confirm`, `CancelConfirm`, `Close`, button label and button visibility. `LogPanelPresentationRegistry` owns the single active provider, rejects a second provider, unregisters by identity and resets at `SubsystemRegistration`.
- `UIManager.Awake` discovers the provider through `GetComponentsInChildren<MonoBehaviour>(true)`, including the inactive view, and registers it; `OnDestroy` unregisters only its own provider. `UIManager.LogPanel` remains a compatibility property but exposes only the interface. The provider stays inside `GameplayUI`, which the bootstrap loads before FrontendCatalog/Multiplayer and before GameManager opens gameplay readiness.
- `LVManager` now uses the interface for its two close paths, win/end dialogs, exact labels (`返回主界面`, `重新开始`) and client-side button hiding. `MultiplayerConnectionFeedbackAdapter` uses the same interface for connection errors and reconnect confirmation. No consumer mutates `ButtonText` or `Button.gameObject` directly.
- Original serialized identities remain: Canvas/UIManager GameObject `914` / component `5764`; `Canvas/logPanel` GameObject `1181` / component `6016`; `logText` component `2092101504`; `ButtonText` component `1297773574`; Confirm Button component `1554633400`. The UIManager `LogPanel` YAML field was removed; the LogPanel component, its bindings, inactive startup state and persistent Button event (`1554633400` → `6016.Confirm`) remain unchanged. No visual/layout object was added, removed or moved.
- `LogPanel` behavior remains: DisplayLog activates panel and button, sets the message and resets label to `SI`, then stores the callback; Confirm plays the original GraveButton audio, clears the stored action, closes before invoking the callback; CancelConfirm clears the action and hides only the button; Close clears the action and deactivates the panel.
- `LogPanelPresentationRegistryMigration` is integrated into `ProjectAuditRunner`; its Editor validation checks scene IDs/bindings/event, single-provider lifecycle, and exercises a temporary real `LogPanel` through DisplayLog/Confirm/CancelConfirm/Close plus win/end labels and button visibility. Unity 2022.3.62f3 reported `LogPanelPresentationRegistryMigration PASS`; the script compilation completed with only the pre-existing `ZombieManager.cs(1635,7)` CS0219 warning. An earlier invocation first encountered a stale compiled migration method while the Editor refreshed, then compiled/reloaded and emitted the PASS marker.
- `Tools/test_log_panel_presentation_registry.py`: **5/5 PASS**. `Tools/migrate_log_panel_registry_scene_field.py` confirmed the legacy UIManager field is already absent and the original bindings/event are intact. The complete Tools suite ran **596 tests: 593 passed, 3 failed** in unrelated stale generated inventories: `test_generate_scene_component_binding_reports` expects removed `LV2` and three Manager entries; `test_generate_script_map` expects 639 rows while the current script map contains 648. These reports/tests were not changed as part of LogPanel migration.
- No Play Mode gameplay session, Player build, commit or push was performed. Full-suite inventory failures remain separate follow-up work.

## OverPanel presentation registry migration (2026-12-18)

- `OverPanel` now implements `IOverPanelPresentation`; `OverPanelPresentationRegistry` enforces a single identity-owned provider, unregisters only its owner and resets at `SubsystemRegistration`. `UIManager` discovers exactly one provider in inactive descendants and exposes `OverPanelPresentation` as an interface property. `OnDestroy` unregisters the matching provider.
- `OverPanel.Over()` preserves activation followed by `Animator.Play("OverPanel", 0, 0f)`; `Hide()` deactivates the view; public `AnimtionOver()` still calls `LVManager.Instance.OverPanelEvent()`. `LVManager.ResetLv` calls `Hide()` and `GameOver` calls `Over()` through the interface.
- `GameplayUI.unity` preserves OverPanel GameObject `1372`, Transform `4763`, component `6199`, and inactive startup state; UIManager component `5764` on Canvas `914` has only its legacy `OverPanel` field removed. Verified actual serialized IDs in this checkout: Animator `2295` (`!u!95`), CanvasRenderer `3751` (`!u!222`), animated Image child GameObject `898` / Image component `4452`, and BlackPanel child GameObject `457` / Image component `4146`. The task's stated Animator `3751` / Image `2295` labels were reversed relative to the current YAML; both actual child Images, their sprite bindings, and the Animator controller remain intact.
- `OverPanel.anim` was not modified; its `AnimtionOver` event and `OverPanel` controller state/clip binding are checked by the Editor validator. `OverPanelPresentationRegistryMigration.ValidateCurrentProject` is integrated into `ProjectAuditRunner.RunBatch` and exercises provider lifecycle plus real panel `Over()`/`Hide()` behavior with the existing controller.
- `Tools/migrate_over_panel_registry_scene_field.py` uses exact component identity checks, atomic replacement and idempotent replay. Its regression test exercises the removal against a temporary injected legacy field. The actual scene field is absent and all original references were rechecked.
- `Tools/test_over_panel_presentation_registry.py`: **6/6 PASS**. Focused OverPanel, LogPanel, ConfirmPanel and SCRIPT_MAP tests: **23/23 PASS**. `compileall Tools`: PASS.
- `Tools/generate_script_map.py` regenerated `Assets/SCRIPT_MAP.csv`: **654 C# files**, zero missing meta GUIDs. Seventeen migration-catalog rows remain unclassified (14 existing plus the three new OverPanel scripts).
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, return code 0; 13 scenes and 250 prefabs inspected, zero Missing Scripts and two known missing SWF serialized references. Existing `ZombieManager.cs` CS0219 and two `.meta` GUID parser warnings remain.
- Gameplay Play Mode and Player build remain pending. No commit or push was performed. Details: `AuditReports/64-over-panel-presentation-registry.md`.

## OutChat message presentation registry migration (2026-12-18)

- `OutChatTextGroup` now implements `IOutChatMessagePresentation`; `OutChatMessagePresentationRegistry` owns exactly one scene-lifetime provider, rejects duplicate identities, unregisters only its owner and resets at `SubsystemRegistration`.
- `UIManager.Awake` discovers the provider through `GetComponentsInChildren<MonoBehaviour>(true)`, including inactive descendants, and registers it. `UIManager.OnDestroy` unregisters only its owned provider. No OnEnable/OnDisable registration is used because `OutChatView` is disabled while chat input is open.
- Both `ChatInput.AddMessage` overloads preserve `ChatTextGroup.Instance` first, then dispatch through `OutChatMessagePresentationRegistry.Current`; the `Color32` overload is retained. `OutChatTextGroup.Instance` and its singleton Awake were removed after confirming there are no other callers.
- No scene YAML or visual hierarchy was edited. GameplayUI retains provider GO1200 / Transform4652 / component6035 / script GUID `e0f4955e6d2dc1892de41250d376f548`, the `ChatTextPrefab` reference GUID `be2bbbedf8f3a19478081b8a11f7ae61`, and parent OutChatView GO771 / Transform4359. Transform4652 remains a child of Transform4359; UIManager component5764 retains its pre-existing null `OutChatBox: {fileID: 0}` field (the field is still used behind null guards in UIManager). Main history ChatTextGroup GO259/component5116 remains untouched.
- `OutChatMessagePresentationRegistryMigration` is registered in `ProjectAuditRunner.RunBatch`; it checks exact YAML identities/prefab binding, no persistent UnityEvent target, registry duplicate/identity/reset behavior and source-level consumer ordering. It does not call either production `InputContent` overload.
- Python regression test `Tools/test_out_chat_message_presentation_registry.py`: **7/7 PASS**. `Assets/SCRIPT_MAP.csv` regenerated for 658 C# scripts with zero missing meta GUIDs; script-map test **7/7 PASS**. Full Python suite with `ResourceWarning` treated as an error: **621/621 PASS**; `compileall Tools` and targeted `git diff --check` pass (line-ending notices only). Removed only stale UIManager ConfirmPanel/OverPanel and SkyManager.lv/lvManager serialized-field candidate rows from report 22; all other field-candidate metadata preserved and guarded by tests.
- EditMode safety correction: actual plain/colored message creation under inactive parent/reopen is isolated in `OutChatMessagePresentationPlayModeSmokeTest`, which enters PlayMode before invoking production delayed-destroy calls and exits during normal completion or teardown. This PlayMode smoke test has not yet run. Unity Editor is intentionally not launched while prime validates the shared project. No Player build, commit or push.

## SkyManager LV singleton ownership port — 2026-12-18

- `SkyManager.lv` and `SkyManager.lvManager` are now runtime properties backed by `LV.Instance` and `LVManager.Instance`. The matching two serialized references were removed from `GameplayWorld.unity`; SkyManager/LV/LVManager component identities and all existing callsite null guards remain unchanged.
- `ManagersGameplayWorldMigration` now requires exact `LV`/`LVManager` property types, rejects fields with those names, and requires identity-safe `OnDestroy` cleanup for both singleton owners. The Python binding-report generator filters obsolete graph rows; reports 42 and 45 were updated by removing exactly those two stale serialized edges, and report 50 now has no direct Managers binding rows.
- Focused tests: `test_managers_gameplay_world_migration.py` 9/9 PASS; `test_generate_scene_component_binding_reports.py` 4/4 PASS. Full Python suite: **612/612 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS. The scene dependency report generator was rerun after removing the two obsolete edges.
- Unity Editor/ProjectAuditRunner was not run, per the prime's validation constraint. No commit or push was performed.

## OutChat and ChatText PlayMode revalidation — 2026-12-18

- Prime executed `OutChatMessagePresentationPlayModeSmokeTest`: **PASS 1/1**, and `ChatTextHistoryPresentationPlayModeSmokeTest`: **PASS 1/1**, on Unity 2022.3.62f3 without `-nographics`.
- Both smoke fixtures now resolve the ChatTextPrefab GUID, load it through `AssetDatabase.LoadAssetAtPath`, and assert its ChatText component only after `yield return new EnterPlayMode()`. The retry after this domain-reload-safe fixture correction passed.
- Prime's `ProjectAuditRunner.RunBatch` completed successfully: 13 scenes and 250 prefabs inspected, zero Missing Scripts, and two known unresolved SWF references.
- Full Python suite with `ResourceWarning` treated as an error: **628/628 PASS**. `compileall Tools` and `git diff --check` passed.
- This confirms the OutChat inactive-parent delivery and ChatText inactive-history/reopen/layout/clear PlayMode smoke coverage. No Player build, commit or push was performed.

## BattlePlayerList Shovel presentation port — 2026-12-18

- Rechecked the exact GameplayUI composition before editing: Canvas root GO `914` is active; UIManager component `5764` referenced the BattlePlayerList component `5914` on PlayerList GO `1069`; the already-enabled `BattlePlayerListPresentationAdapter` component `196579828` on the same Canvas root already owned that exact `5914` reference and registers/unregisters through `OnEnable`/`OnDisable`.
- Extended `IBattlePlayerRosterPresentation` with `PlayShovelAnimation(Vector2, int, string)` and delegated it through the existing Canvas adapter. Both `Shovel` animation callsites now dispatch through `BattlePlayerRosterPresentationRegistry.Current`, preserving the original sound values (`2` for snow, `1` for plants), grid position and player name. `BattlePlayerList.PlayShovelAnimation` implementation was not changed.
- Removed only `UIManager.BattlePlayerList` and its duplicate YAML binding from component `5764`. Adapter component `196579828` retains `battlePlayerList: {fileID: 5914}`. PlayerList GO `1069` remains inactive at startup; Canvas and adapter remain active. No hierarchy, visual, animator or target-component changes.
- Added `BattlePlayerRosterShovelPresentationMigration` to `ProjectAuditRunner.RunBatch`. Its Editor validation checks interface/method delegation, both consumers, exact component identities, active Canvas/adapter, inactive PlayerList startup state, serialized field absence and adapter target; it saves/reopens GameplayUI and rechecks persisted YAML.
- Updated report 53 to document the active Canvas adapter and Shovel consumers, removed the stale UIManager.BattlePlayerList row from report 22, and regenerated SCRIPT_MAP for **663 C# files** (zero missing GUIDs/catalog rows or stale rows). Details: `AuditReports/67-battle-player-roster-shovel-presentation.md`.
- Focused tests: Battle roster **8/8 PASS**; SCRIPT_MAP **8/8 PASS**. Full Python suite with `ResourceWarning` treated as an error: **630/630 PASS**; `compileall Tools` and `git diff --check` PASS (only existing LF/CRLF normalization notices). Direct source/YAML/report22 cross-check PASS.
- The new Editor validator has not been run in Unity; prime must rerun ProjectAuditRunner to exercise the GameplayUI save/reopen assertion. No Unity launch, commit or push by worker-5.

## LVStartEF presentation port — 2026-12-18

- Audited the next Canvas dependency from reports 40/41/47/50/52 and the ownership documents. `UIManager` component `5764` had one narrow binding to `LVStartEF` component `5758` on GameObject `911` (`Canvas/Battle/LVEF`); the active Canvas root is GameObject `914`. The only code callers are the four existing `UIManager` public wrapper methods, including the two `LVManager` callsites to the start/stop wrappers.
- Added `ILVStartEffectPresentation`, `LVStartEffectPresentationRegistry` and `LVStartEffectPresentationAdapter` component `196579836` on the existing Canvas root. The adapter owns the exact original component `5758` and forwards the four commands. The registry uses identity-safe registration/unregistration, Unity destroyed-object cleanup and `SubsystemRegistration` reset.
- Removed only the `UIManager.LVStartEF` serialized field and its YAML line. The public `ShowLVStartEF`, `StopLVStartEF`, `ShowBigWaveEF` and `ShowFinalWaveEF` methods remain and delegate through the registry. `LVStartEF.cs` was not modified; its GameObject `911`, Transform `4455`, Animator `2286`, CanvasRenderer `3465`, Image `5759`, component `5758`, controller GUID `095bf465d83d9d2478364062c5d64023`, hierarchy and animation callbacks remain intact. No hierarchy, visual or gameplay state changes were made.
- Added `LVStartEffectPresentationMigration` to `ProjectAuditRunner.RunBatch`; it validates source contracts, exact component identities, active Canvas adapter, adapter target, original Animator/controller and the removed UIManager field, then saves/reopens GameplayUI and rechecks YAML.
- `Tools/test_lv_start_effect_presentation_port.py`: **8/8 PASS**; `test_generate_script_map.py` **8/8 PASS**; BattlePlayerList regression **8/8 PASS**; GameplayUI scene migration **5/5 PASS**; scene-component binding report tests **4/4 PASS**. The report generator is idempotent, refreshed reports 40/41 and added report 68; SCRIPT_MAP now covers 667 C# files with zero missing GUIDs, missing catalog rows or stale catalog rows. Report 22 no longer lists the removed UIManager field.
- Full Python suite on the available Python 3.9.1 interpreter: **638 tests, 636 passed, 2 failed**. The remaining failures are outside this port: `test_chat_text_history_presentation_registry` expects `UIManager.ChatBox` fileID `310`, while the current shared GameplayUI YAML has `ChatBox: {fileID: 0}`; `test_generate_scene_dependency_reports` compares report 45/47 against the older report 42 graph, whose serialized edge snapshot predates the already-applied Canvas adapter migrations. The current UIManager YAML changed during this shared-worktree session; this worker did not restore or overwrite those unrelated bindings.
- `python -m compileall -q Tools`: PASS. `git diff --check`: PASS; only existing Git LF/CRLF normalization notices. Unity was not launched. No commit or push.

## Consolidated current state — 2026-12-18 22:38 UTC

- Branch: `refactor/architecture-audit`; pre-commit HEAD: `5ac994dabda1596cb9b6dbd60fdaa0c2544dafbf`. The full dirty worktree is architecture migration work and is being preserved for the requested GitHub upload; only verified disposable test-result files are excluded from the commit.
- Scene ownership: all 29/29 original `level0` roots are extracted. `level0` remains empty and enabled as the compatibility/entry scene. There are 13 scene files, 11 enabled runtime scenes and two support scenes (`PrototypeStaging`, `InputDebugTools`). Current populated inventory is 35 roots, 1,636 GameObjects and 4,986 component records.
- Current exact graph: 12,864 rows, 9,121 scene-object edges, 38 root-dependency groups, three directed cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references. Reports 45/46/47 were regenerated from the latest Unity graph 42.
- Ownership/presentation work includes independent CoreServices/WorldRuntime/GameplayWorld/CameraPresentation/GameplayUI/GameplayEffects/Multiplayer/FrontendCatalog/WorldLighting scenes; service ownership split for NormalSprite, LvItemManager and GlobalEffectStateService; lifecycle-safe SkyManager LV/LVManager singleton properties; MapBase dormant serialized-field cleanup; and presentation registries/adapters for LogPanel, ConfirmPanel, OverPanel, OutChat, ChatText history, BattlePlayerList/Shovel and LVStartEF.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: **PASS**; 13 scenes and 250 prefabs inspected, zero Missing Scripts, two unresolved serialized object references. The two references are the original `FTRuntime.SwfClip` assets: Zombie_digger/Digger_rising_dirt GUID `86d6e12196d2cea418c30c84446ebf2b` and PrototypeStaging New/Zombie_boss stage GUID `e30b2d486f58dfc4f80a90d78687a533`. No substitute was created.
- Full Python suite: **638/638 PASS** with `ResourceWarning` treated as an error. `compileall Tools`: PASS. `git diff --check`: PASS; only LF/CRLF normalization notices.
- OutChat and ChatText PlayMode smoke tests previously passed 1/1 each. The broader 11-scene readiness smoke test remains NOT REVALIDATED after the service-owner split. No Player build or full gameplay Play Mode session was run.
- Validator corrections made during this continuation: ChatText source validation normalizes CRLF before matching multiline code; the OutChat validator asserts the checked-in `UIManager.OutChatBox` field remains null (`fileID: 0`) rather than inventing a GO771 binding. The UIManager field and its null-guarded source uses remain unchanged.
- Remaining functional blockers: recover the two exact SWF clips; verify Hammer activation/material cleanup; repair/classify Zombie_boss ownership, Icecone trigger/pool and TallNut_1 sprite; validate camera-relative subtree semantics and full runtime parity. These are not represented as completed.
- GitHub push is the next repository operation; no Player build is included in this checkpoint.


## Battle-entry Canvas port and validation checkpoint ? 2026-12-18 23:05 UTC

- Current branch/remote baseline: `refactor/architecture-audit`, HEAD `63bbe17e6508b281d7ee738893f2e8eca08b0607` (the completed scene/presentation migration commit is already on `origin`). The follow-up BattleEntry port is the only new runtime migration currently pending commit; all unrelated local work was preserved.
- `UIManager` no longer serializes Shovel, Glove or CreatePanel. The active Canvas root has `BattleEntryPresentationAdapter`, bound to original Shovel component 4912 (GO 44), Glove 5019 (GO 158) and CreatePanel 5274 (GO 430). `UIManager.OpenBattleUI()` keeps its compatibility signature and original delegation/QuickChat/BattleUI order; the adapter preserves Shovel ? Glove ? CreatePanel order and null guards. Shovel remains activeSelf beneath the inactive Battle parent.
- `BattleEntryPresentationMigration.ValidateCurrentProject` passed in Unity 2022.3.62f3, including exact identities, provider uniqueness, references and GameplayUI save/reopen. ProjectAuditRunner.RunBatch completed with exit code 0; 13 scenes and 250 prefabs were inspected; Missing Scripts: 0; Missing serialized object references: 2. The two outstanding references are the already-documented missing `FTRuntime.SwfClip._clip` references in Zombie_digger and PrototypeStaging/Zombie_boss; no substitute was invented.
- The isolated Editor-preview path in `UIManager.Awake` now treats zero battle-entry providers as valid for preview scenes, while still rejecting duplicates; the real GameplayUI Editor validator requires exactly one provider. This removed false error logs from preview-based validators.
- Exact refreshed graph: 12,866 rows, 9,122 scene-object edges, 38 root-dependency groups, 3 cross-root pairs/11 edges, 27 Canvas subtree/root groups. GameplayUI contains 1,061 GameObjects and 3,479 component-index rows. Property-level Canvas field audit now reports 21 directed subtree pairs/41 candidate edges.
- `Assets/SCRIPT_MAP.csv` covers 670 C# files with 0 missing GUIDs, 0 missing catalog rows and 0 stale catalog rows.
- Python suite: **644/644 PASS** with ResourceWarning treated as error. `compileall Tools`: PASS. `git diff --check`: PASS after normalizing the two empty YAML scalar lines emitted by Unity.
- No Player build or broad gameplay Play Mode session was run. Existing OutChat/ChatText PlayMode smoke tests remain prior verified evidence; the full 11-scene readiness smoke remains pending.

## Chooser and MoreOption presentation ports — 2026-12-18 23:52 UTC

- `UIManager` component `5764` no longer serializes the concrete `SeedChooser`/`ZombieChooser` fields. Canvas component `196579837` implements `IChooserPresentation` and owns the original chooser components `5330` and `4972`. `AlmanacScence` uses the narrow contract for card/page data; the two persistent `ChangeChooser` Button events still target `UIManager.ChangeChooser`.
- `SetPanel` component `6204` no longer serializes the 22 MoreOption view fields. Adapter component `196579838` on the existing inactive MoreOption GO `653` implements `IMoreOptionPresentation` and retains all 22 original exact references. `FrameDisObj` remains on SetPanel and still points to GO `954`; all 19 persistent MoreOption Button events still target SetPanel.
- `GameManager.SaveUserInfo` reads QuickChat1/2 through `SetPanel.TryGetQuickChatText`, preserving null handling and the prior behavior that QuickChat3 is not persisted.
- `ChooserPresentationMigration` and `MoreOptionPresentationMigration` are registered in `ProjectAuditRunner`. Both passed Unity 2022.3.62f3 save/close/reopen validation. Full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes, 250 prefabs, zero Missing Scripts, two known unresolved original SWF references.
- Focused tests: chooser 6/6, MoreOption 13/13, SetPanel 7/7, GameplayUI scene 5/5, SCRIPT_MAP 10/10. Full Python suite: **672/672 PASS**; `compileall Tools`: PASS. SCRIPT_MAP: 676 C# paths, zero missing metadata GUIDs.
- Evidence: `AuditReports/69-chooser-presentation.md`, `AuditReports/70-more-option-presentation.md`, and `AuditReports/UnityEditor/Chooser-MoreOption-current-validation.log`.
- No Play Mode visual-parity validation or Player build was run. Existing runtime blockers remain: two missing source SWF clips, Hammer activation/material cleanup, prototype ownership/trigger/sprite issues, and full gameplay parity. No local backup or unrelated project file was deleted.

## AddUser presentation port — 2026-12-18

- `AddUser` component `5290` on GO `449` retains all profile-creation and filesystem behavior plus public Confirm/Cancel entrypoints, but no longer serializes `inputField` or `Errortext`. `AddUserPresentationAdapter` component `196579839` on the same GO owns the exact original `InputField` `1952922996` and `Text` `83239908` through `IAddUserPresentation`.
- The adapter has no lifecycle callbacks; `AddUser.Awake` resolves one same-object provider. Both persistent Confirm/Cancel Button events still target AddUser component `5290` and remain RuntimeOnly.
- `AddUserPresentationMigration` is registered in ProjectAuditRunner and passed Unity 2022.3.62f3 scene save/close/reopen validation. Full ProjectAuditRunner completed successfully; 13 scenes and 250 prefabs inspected, zero Missing Scripts, two known missing source SWF references.
- Static audit and scene graph regenerated. Exact graph at the AddUser checkpoint: 12,872 rows / 9,125 scene-object edges. SCRIPT_MAP at that checkpoint: 679 C# scripts. Full Python suite after both profile form ports: **684/684 PASS**; `compileall Tools`: PASS.
- Evidence: `AuditReports/71-add-user-presentation.md`; Unity batch log retained outside repository. No Play Mode profile create/edit/delete test or Player build.

## EditUser presentation port — 2026-12-18

- `EditUser` component `5904` on GO `1061` no longer serializes `inputField` or `ConfirmDelete`. Adapter component `196579840` on the same GO owns original InputField `1944933426` and ConfirmDelete GO `1298` through `IEditUserPresentation`.
- `ChooseSave.ShowEditUser` uses `EditUser.SetPlayerName` instead of accessing the InputField directly. All five persistent events (`EditConfirm`, `EditCancel`, `OpenDelete`, `DeleteConfirm`, `DeleteCancel`) still target component `5904` and remain RuntimeOnly.
- `EditUserPresentationMigration` is registered in ProjectAuditRunner and passed Unity 2022.3.62f3 save/close/reopen validation. Full ProjectAuditRunner passed: 13 scenes, 250 prefabs, zero Missing Scripts, two known missing SWF references.
- Static audit and scene graph regenerated. Exact graph: 12,874 rows / 9,126 scene-object edges. SCRIPT_MAP: 682 C# scripts, zero missing meta GUIDs/catalog rows/stale rows. Full Python suite: **684/684 PASS**; `compileall Tools`: PASS.
- Evidence: `AuditReports/72-edit-user-presentation.md`; Unity batch log retained outside repository. No Play Mode profile rename/delete test or Player build.

## ChooseSave presentation port — 2026-12-18

- `ChooseSave` component `1776070183` on Canvas GO `914` retains profile selection, disk enumeration, `SelectedSaveOption`, and `IProfileSelectionPresentation`, but no longer serializes `SaveOption`, `Content`, `AddUser`, `EditUser`, or `ShowCanvas`.
- Adapter component `196579841` on the same Canvas owns the exact SaveOption prefab (`1709254077376921`, GUID `b4fb95f620e442b43bb75532b577e204`), Content GO `1075`, AddUser component `5290`, EditUser component `5904`, and ShowCanvas GO `383` through `IChooseSavePresentation`.
- `GameManagerChooseSavePresentationMigration` now validates adapter-owned references; `ChooseSavePresentationMigration` validates exact bindings, prefab path, provider uniqueness, two persistent profile-entry events and save/close/reopen. Both passed Unity 2022.3.62f3.
- Full ProjectAuditRunner passed: 13 scenes, 250 prefabs, zero Missing Scripts, two known missing source SWF references. Static graph: 12,876 rows / 9,127 scene-object edges. SCRIPT_MAP: 685 C# scripts, zero missing meta GUIDs/catalog rows/stale rows. Full Python suite: **690/690 PASS**; `compileall Tools`: PASS.
- Evidence: `AuditReports/73-choose-save-presentation.md`; full Unity batch log retained outside repository. No Play Mode profile creation/selection flow or Player build.

## ChatInput presentation port — 2026-12-18

- `ChatInput` component `2015389941` on InputField GO `2015389939` no longer serializes its InputField component. Adapter component `196579842` on the same GO owns original InputField component `2015389942` through `IChatInputPresentation`.
- Chat command parsing, chat history, transport and SeedBank command-context lifecycle remain in ChatInput. `UIManager` now calls `ChatInput.FocusInputField()` instead of reaching through the removed public InputField field; activation, focus and caret-to-end order are preserved.
- `ChatInputPresentationMigration` is registered in ProjectAuditRunner and passed Unity 2022.3.62f3 save/close/reopen validation. Full ProjectAuditRunner passed: 13 scenes, 250 prefabs, zero Missing Scripts, two known missing source SWF references.
- Static graph: 12,878 rows / 9,128 scene-object edges. SCRIPT_MAP: 688 C# scripts, zero missing meta GUIDs/catalog rows/stale rows. Full Python suite: **696/696 PASS**; `compileall Tools`: PASS.
- Evidence: `AuditReports/74-chat-input-presentation.md`; full Unity batch log retained outside repository. No Play Mode chat send/command workflow or Player build.

## ConfirmPanel text-view boundary and current verification (2026-12-19)

- Completed the inactive `ConfirmPanel` view extraction. `ConfirmPanelViewAdapter` component `196579843` is attached to the original inactive GO `498` in `GameplayUI.unity`; it owns the unchanged title/content/warning Text components `1359486280`, `142026205`, and `286437799` through `IConfirmPanelView`.
- `ConfirmPanel` retains its `IConfirmPanelPresentation` command contract, lazy same-object provider resolution and one-shot Confirm callback semantics. Its old serialized text/focus fields are gone; `focusOn` is runtime-only. `UIManager` and six callers use the presentation registry. Both original persistent Confirm/Cancel Button events still target component `5344` and remain RuntimeOnly.
- `ConfirmPanelPresentationMigration` and `ConfirmPanelPresentationRegistryMigration` are registered in `ProjectAuditRunner`; Unity 2022.3.62f3 verified the adapter, exact serialized bindings, inactive startup state, provider uniqueness, registry lifecycle, callback/focus behavior, both Button events and scene save/close/reopen.
- Full `ProjectAuditRunner.RunBatch` completed with 13 scenes and 250 prefabs inspected, zero Missing Scripts and two unresolved serialized references (the two previously documented original `FTRuntime.SwfClip` assets). The current exact graph has 12,880 rows, 9,129 scene-object edges, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Python Tools suite: **702/702 PASS** with `ResourceWarning` treated as an error. `compileall Tools`: PASS. `git diff --check`: PASS after removing YAML trailing whitespace and regenerating the dependency graph.
- No Player build or broad gameplay Play Mode parity run was performed. The existing OutChat/ChatText smoke tests and 11-scene readiness smoke test must not be treated as newly revalidated by this Editor audit.

## ReConnect presentation adapter — 2026-12-19

- Active ReConnect controller component `6263` on GO `1438` now resolves `IReConnectPresentation`; adapter component `196579844` on the same GO owns the original Text components `344541757`, `2000656745` and `1622605444`. `ReConnect` keeps its singleton, SeedBank context lifecycle, multiplayer facade methods and original persistent `ReConnectBtn` event.
- The inactive HostPassword copy GO `429`/component `5271` is preserved and still has no view binding; the old null serialized fields were removed. No hierarchy or Button was moved.
- `ReConnectPresentationMigration` is wired into `ProjectAuditRunner`; focused Python tests are added. Unity 2022.3.62f3 ProjectAuditRunner.RunBatch passed, including exact bindings, persistent RuntimeOnly event, inactive HostPassword copy and save/close/reopen. Evidence: AuditReports/UnityEditor/ReConnect-final-2026-12-19.log (exit 0).
- Targeted ownership rows in reports `21`, `22`, `28`, `36`, `40`, `43` and `47` were refreshed. `41` is unchanged because references remain within the same subtree. See `AuditReports/75-reconnect-presentation.md`.

## CodeUI TMP view extraction — 2026-12-19

- `CodeUI` component `205016629` no longer serializes its `TMP_Text`; `CodeUIPresentationAdapter` component `196579845` on the same CodeButton GO `205016628` owns original TMP component `1173420129` through `ICodeUIPresentation`.
- `CodeUI` retains current-code state, dynamic `GetComponent<Button>()` fallback, runtime CopyCode listener attach/remove, clipboard copy and restore coroutine cancellation on Show/disable/destroy. Existing MultiplayerCodePresentationAdapter still owns the CodeUI controller and keeps its show/hide registry.
- `MultiplayerCodePresentationMigration` and new `CodeUIPresentationMigration` validate the adapter binding, exact original identities, Button lifecycle and scene save/close/reopen. Unity 2022.3.62f3 ProjectAuditRunner.RunBatch: PASS; exit 0; zero Missing Scripts; two known missing SWF references.
- Full Python suite: 715/715 PASS; compileall Tools: PASS; SCRIPT_MAP: 697 C# files with zero missing GUIDs/catalog rows/stale rows. Exact graph: 12,884 rows / 9,131 scene-object edges.
- Evidence: `AuditReports/76-codeui-presentation.md` and `AuditReports/UnityEditor/CodeUI-final-2026-12-19-retry3.log`. No Player build or broad gameplay Play Mode parity run.
## LevelSelect card presentation extraction — 2026-12-19

- Four LevelDisPlay controllers (IDs `6122`, `1789396819`, `937330542`, `744667144`) retain their level-save and pointer/audio behavior. Their 20 original visual bindings now live in four same-object LevelDisplayPresentationAdapter components (`196579846`–`196579849`) through `ILevelDisplayPresentation`.
- Exact original targets for MapImage, LevelText, REnderer, LvCard and LockImg were preserved for all four cards; no hierarchy/layout move occurred.
- Unity 2022.3.62f3 ProjectAuditRunner.RunBatch: PASS; four card adapters, exact IDs/references and GameplayUI save/close/reopen validated. Missing Scripts: 0; two original missing SWF references remain.
- Full Tools suite: 720/720 PASS; compileall Tools: PASS; SCRIPT_MAP: 700 C# files, zero missing metadata GUIDs/catalog rows/stale rows. Exact graph: 12,892 rows / 9,135 scene-object edges.
- Evidence: `AuditReports/77-leveldisplay-presentation.md` and `AuditReports/UnityEditor/LevelDisplay-final-2026-12-19.log`. No Player build or broad gameplay Play Mode parity run.

## LevelSelector parent presentation extraction — 2026-12-19

- `LevelSelector` component `5607` on existing GO `753` no longer serializes its nine view fields. Same-object `LevelSelectorPresentationAdapter` component `196579850` owns the original five Text targets, IconGroup Transform and three category Images. Four `LevelDisPlay` references, `IconPrefab`, `IsEasy`, level navigation, save selection, LV loading, weather/pass-time calculations and audio remain on the controller.
- Added `ILevelSelectorPresentation`, adapter and Editor validator; wired `LevelSelectorPresentationMigration.ValidateCurrentProject()` into `ProjectAuditRunner`. The validator checked exact fileIDs, unique same-object provider, removed legacy serialized fields, then saved/closed/reopened `GameplayUI`: PASS.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS, 13 scenes and 250 prefabs inspected, zero Missing Scripts, two known unresolved original FTRuntime.SwfClip references. Evidence: `AuditReports/UnityEditor/Architecture-LevelSelector-2026-12-19.log`.
- Full Python Tools suite: **725/725 PASS**; focused LevelSelector tests **5/5 PASS**; `compileall Tools`: PASS. SCRIPT_MAP: **703 C# files**, zero missing metadata GUIDs, zero missing catalog rows and zero stale catalog rows. Updated script migration catalog and ownership review for the three new scripts.
- Regenerated exact scene graph: **12,894 rows / 9,136 scene-object edges**, 38 root-dependency groups, three directed cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Evidence: `AuditReports/78-levelselector-presentation.md`. No Player build or broad gameplay Play Mode parity run. Working changes have not yet been committed or pushed.

## ChatTextGroup view adapter extraction — 2026-12-19

- `ChatTextGroup` remains the unique `IChatTextHistoryPresentation` provider; history dispatch, 20-message cap, scroll/layout, colored messages, inactive-parent delivery and clear lifecycle are preserved. Its serialized `rectTransform` and `ChatTextPrefab` fields moved to same-object `ChatTextGroupPresentationAdapter` component `196579851` on GO `259`, retaining exact targets RectTransform `4016` and prefab `Assets/GameObject/ChatText.prefab` fileID `1709254077376921`.
- Added `IChatTextGroupView`; `ChatTextGroup.Awake` resolves exactly one same-object provider. Updated registry validator and PlayMode smoke fixture. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; 13 scenes/250 prefabs; zero Missing Scripts; two known unresolved original `FTRuntime.SwfClip` references. Evidence: `AuditReports/UnityEditor/Architecture-ChatTextGroupAdapter-final-2026-12-19.log`.
- Unity PlayMode smoke wrapper: **1/1 PASS**; full Python Tools suite: **725/725 PASS**; focused chat-history tests **6/6 PASS**; `compileall Tools`: PASS; `git diff --check`: PASS.
- SCRIPT_MAP: **705 C# files**, zero missing GUIDs/catalog rows/stale rows. Exact scene graph: **12,896 rows / 9,137 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Evidence: `AuditReports/79-chat-text-group-view-adapter.md` and `AuditReports/UnityEditor/ChatTextGroup-PlayMode-final-2026-12-19.xml`. No Player build or full-game Play Mode parity run. This migration is verified locally but not yet committed/pushed.

## LogPanel view adapter extraction — 2026-12-19

- `LogPanel` remains the unique inactive `ILogPanelPresentation` provider; callback lifecycle, Confirm/Cancel/Close semantics and persistent `LogPanel.Confirm` Button event are preserved. Removed its three serialized Text/Button fields; same-object `LogPanelPresentationAdapter` component `196579853` on GO `1181` owns the original Text `2092101504`, ButtonText `1297773574` and Button `1554633400`.
- Added `ILogPanelView`; `LogPanel` resolves it lazily and in `Awake`, preserving calls while the panel starts inactive. Updated registry behavior validator and `MultiplayerConnectionArchitectureMigration` preview/report to use the adapter.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes/250 prefabs; zero Missing Scripts; two known unresolved original `FTRuntime.SwfClip` references. Both LogPanel registry and multiplayer architecture validators ran.
- Full Python Tools suite **725/725 PASS**; focused LogPanel tests **5/5 PASS**; `compileall Tools`: PASS; `git diff --check`: PASS. SCRIPT_MAP: **707 C# files**, zero missing GUIDs/catalog rows/stale rows.
- Exact scene graph: **12,898 rows / 9,138 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Evidence: `AuditReports/80-logpanel-view-adapter.md` and `AuditReports/UnityEditor/Architecture-LogPanelAdapter-final-2026-12-19.log`. No Player build or full-game Play Mode parity run. This migration is verified locally but not yet committed/pushed.

## CustomLevelPanel view adapter extraction — 2026-12-19

- `CustomLevelPanel` remains controller component `5158` on GO `306`; twelve visual references moved to same-object `CustomLevelPanelPresentationAdapter` component `196579854`. `CurrLvSave` and its serialized save data remain on the controller. Original list/map transforms, six labels, preview image and `CustomMapOption.prefab` fileID/GUID are retained exactly.
- Added `ICustomLevelPanelView` and `CustomLevelPanelPresentationMigration.ValidateCurrentProject()` to `ProjectAuditRunner`. Validator confirms exact target IDs, prefab GUID/path, retained save state and all ten original persistent Button methods after GameplayUI disk reopen: PASS.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes/250 prefabs; zero Missing Scripts; two known unresolved original `FTRuntime.SwfClip` references. Full Python suite **731/731 PASS**; focused tests **6/6 PASS**; `compileall Tools`: PASS; `git diff --check`: PASS.
- SCRIPT_MAP: **710 C# files**, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: **12,900 rows / 9,139 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Evidence: `AuditReports/81-custom-level-panel-view-adapter.md` and `AuditReports/UnityEditor/Architecture-CustomLevelPanelAdapter-2026-12-19.log`. No Player build or full gameplay Play Mode parity run. This migration is verified locally but not yet committed/pushed.

## CustomMapPanel view adapter extraction — 2026-12-19

- `CustomMapPanel` remains controller component `5363` on GO `515`; seven visual references moved to same-object `CustomMapPanelPresentationAdapter` component `196579855`. `CurrMapSave` and serialized map-save data remain on the controller. The original six UI targets and `CustomMapOption.prefab` fileID/GUID are preserved.
- Added `ICustomMapPanelView` and `CustomMapPanelPresentationMigration.ValidateCurrentProject()` to `ProjectAuditRunner`. Validator confirms exact target IDs, prefab GUID/path, retained save state and all nine original persistent Button methods after GameplayUI disk reopen: PASS.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes/250 prefabs; zero Missing Scripts; two known unresolved original `FTRuntime.SwfClip` references. Full Python suite **737/737 PASS**; focused tests **6/6 PASS**; `compileall Tools`: PASS; `git diff --check`: PASS.
- SCRIPT_MAP: **713 C# files**, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: **12,902 rows / 9,140 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Evidence: `AuditReports/82-custom-map-panel-view-adapter.md` and `AuditReports/UnityEditor/Architecture-CustomMapPanelAdapter-2026-12-19.log`. No Player build or full gameplay Play Mode parity run. This migration is verified locally but not yet committed/pushed.

## StatsManager view adapter extraction — 2026-12-19

- `StatsManager` remains singleton/controller component `5721` on GO `867`; its three view references moved to same-object `StatsManagerPresentationAdapter` component `196579856`. The original `StatsContent.prefab`, Content RectTransform and ScrollView targets remain exact. `StatsManager.Instance`, StatsRecorder calls and `SetPanel` callsites are unchanged.
- Added `IStatsManagerView` and `StatsManagerPresentationMigration.ValidateCurrentProject()` to `ProjectAuditRunner`. Validator confirms all three targets, prefab GUID/path, controller identity and existing callsites after GameplayUI disk reopen: PASS.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes/250 prefabs; zero Missing Scripts; two known unresolved original `FTRuntime.SwfClip` references. Full Python suite **742/742 PASS**; focused tests **5/5 PASS**; `compileall Tools`: PASS; `git diff --check`: PASS.
- SCRIPT_MAP: **716 C# files**, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: **12,904 rows / 9,141 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Evidence: `AuditReports/83-stats-manager-view-adapter.md` and `AuditReports/UnityEditor/Architecture-StatsManagerAdapter-2026-12-19.log`. No Player build or full gameplay Play Mode parity run. This migration is verified locally but not yet committed/pushed.

## PvPSelector view adapter extraction — 2026-12-19

- `PvPSelector` remains controller component `6292` on GO `1466`; 24 view references moved to same-object `PvPSelectorPresentationAdapter` component `196579857`. Controller singleton, mode/sky/team/card state and public time/sun accessors remain unchanged. Original images, three sprite assets, four transforms, two input fields, three ordered Text lists and CardNumText retain exact targets.
- Added `IPvPSelectorView` and `PvPSelectorPresentationMigration.ValidateCurrentProject()` to `ProjectAuditRunner`. Validator confirms all 24 bindings, sprite GUIDs/paths, retained state and all 13 persistent Button methods after GameplayUI disk reopen: PASS.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes/250 prefabs; zero Missing Scripts; two known unresolved original `FTRuntime.SwfClip` references. Full Python suite **748/748 PASS**; focused tests **6/6 PASS**; `compileall Tools`: PASS; `git diff --check`: PASS.
- SCRIPT_MAP: **719 C# files**, zero missing metadata GUIDs/catalog rows/stale rows. Current reference inventory: **9,142 scene-object edges**, 423 Canvas field rows, 22 cross-subtree dependency groups and 27 exact Canvas subtree summaries. Existing AddUser/EditUser/ChatInput/ConfirmPanel adapter ownership was corrected in the Canvas inventory without redoing those migrations.
- Evidence: `AuditReports/84-pvp-selector-view-adapter.md` and `AuditReports/UnityEditor/Architecture-PvPSelectorAdapter-2026-12-19.log`. No Player build or full gameplay Play Mode parity run. This migration is verified locally but not yet committed/pushed.

## CreatePanel view adapter extraction — 2026-12-19

- `CreatePanel` remains controller component `5274` on GO `430`; its 33 serialized view fields moved to same-object `CreatePanelPresentationAdapter` component `196579858` through `ICreatePanelView`. The adapter retains 31 exact object references and both original null lists (8 and 5 entries); the `OpenBtn` reference remains the original sibling `Canvas/CreateBtn` object.
- Controller state, save/editor behavior, `IsCustomMode`, public command methods and SeedBank command-context lifecycle remain on `CreatePanel`. `Awake` binds context before resolving the adapter; `OnDestroy` clears the context and singleton.
- `CreatePanelPresentationMigration` validates exact component IDs, 31 object bindings, null arrays, removed legacy fields and all 63 persistent UnityEvent targets (including Slider events), before and after GameplayUI disk close/reopen. Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; evidence `AuditReports/UnityEditor/Architecture-CreatePanelAdapter-2026-12-19-retry2.log`.
- Focused tests: **6/6 PASS**. SCRIPT_MAP: **722 C# files**, zero missing GUIDs/catalog rows/stale rows. Exact graph: **12,908 rows / 9,143 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas groups and zero serialized cross-scene references.
- Full Python Tools suite: **754/754 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS; `git diff --check`: PASS. ProjectAuditRunner inspected the current project successfully with zero Missing Scripts and the two already-documented original `FTRuntime.SwfClip` references still unresolved. No Player build or broad gameplay Play Mode parity run.

## ConfirmPanel text-view adapter extraction — 2026-12-19

- The inactive `ConfirmPanel` GO `498` retains controller component `5344`; adapter `196579843` now owns its three original Text components `1359486280`, `142026205` and `286437799` through `IConfirmPanelView`. The controller retains `IConfirmPanelPresentation`, Confirm/Cancel one-shot behavior and runtime focus restoration; `focusOn` is now nonserialized.
- `UIManager` and all six callers still use `ConfirmPanelPresentationRegistry`; both persistent Confirm/Cancel Button events continue to target controller `5344` with RuntimeOnly state.
- `ConfirmPanelPresentationMigration` is registered in `ProjectAuditRunner`; Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. It checked exact identities/bindings, inactive startup state, registry lifecycle, callback behavior, persistent events and GameplayUI save/close/reopen. `ChooserPresentationMigration` was hardened for bare-CR scene line endings after a reproducible validator-only failure; its focused tests pass.
- Full Python Tools suite: **754/754 PASS** with `ResourceWarning` treated as an error; focused ConfirmPanel tests **13/13 PASS**; focused chooser tests **6/6 PASS**; `compileall Tools`: PASS. SCRIPT_MAP: **722 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Latest exact graph: **12,908 rows / 9,143 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two documented original SWF references remain unresolved.
- Evidence: `AuditReports/86-confirm-panel-presentation.md` and `AuditReports/UnityEditor/ConfirmPanel-presentation-validation-retry.log`. No Player build or broad gameplay Play Mode parity run.

## SetPanel view adapter extraction — 2026-12-19

- Inactive `Canvas/SetPanel` GO `1375` and controller component `6204` remain unchanged. New same-object `SetPanelViewAdapter` component `196579859` owns the eleven original references: MusicSlider `1535995653`, SoundSlider `570697298`, ContinueText `800631389`, ContinueText2 `73222524`, BackMenu `745`, Restart `1016`, ClientQuit `1425`, MoreOption `1242`, FrameDisObj `954`, FullScreen `1904560102`, and X2Speed `217569509`.
- `SetPanel` retains its settings state, audio/quality/frame-rate logic, SeedBank context, quick-chat API and public command methods. No external C# consumer referenced the removed view fields. All 31 persistent Button/Slider events still target controller `6204`, including the three quick-chat actions and two volume sliders.
- Updated `MoreOptionPresentationMigration` so `FrameDisObj` is validated through the new SetPanel adapter; its 22 MoreOption bindings and 19 persistent events remain unchanged. Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS; SetPanel runtime provider fixture and exact refs/events passed after GameplayUI save/close/reopen.
- Focused SetPanel tests **7/7 PASS**; focused MoreOption tests **13/13 PASS**. Refreshed Canvas inventory now assigns exactly 22 MoreOption bindings to `MoreOptionPresentationAdapter` and 11 SetPanel bindings to `SetPanelViewAdapter`, with no stale `SetPanel` controller field rows. Full Python Tools suite: **761/761 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS. SCRIPT_MAP: **725 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Latest exact graph: **12,910 rows / 9,144 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two documented original SWF references remain unresolved.
- Evidence: `AuditReports/87-set-panel-presentation.md` and `AuditReports/UnityEditor/SetPanel-presentation-validation-pass.log`. No Player build or broad gameplay Play Mode parity run.

## FlagMeter UI view adapter extraction — 2026-12-19

- Original `Canvas/Battle/FlagMeter` GO `574` and controller component `5428` remain unchanged. Same-object `FlagMeterViewAdapter` component `196579860` owns all twelve original UI references: Head `1330785236`, MaskImg `1082318308`, SizeMark1 `4858`, SizeMark2 `3894`, SizeMark3 `4321`, name1 `795245468`, name2 `912737642`, name3 `1235774095`, LvSpText1 `1431906639`, LvSpText2 `1213788410`, LvSpText3 `4150`, and NextSubLvText `945275252`.
- `FlagMeter` keeps its static Instance, all public gameplay methods, server/client synchronization and wave/flag logic. `lvFlagPrefab` remains on the controller with original asset GUID `a4f71e517825f4c4c963634c79941773` and fileID `114703437598541787`. No external script reads the moved UI fields; no persistent UnityEvent targets FlagMeter.
- `FlagMeterPresentationMigration` is registered in `ProjectAuditRunner`; Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. It verified same-object provider binding, all twelve exact references, prefab identity, activeSelf/inactiveInHierarchy state, and GameplayUI save/close/reopen.
- Focused FlagMeter tests **5/5 PASS**. Full Python Tools suite: **767/767 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS. SCRIPT_MAP: **728 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Latest exact graph: **12,912 rows / 9,145 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two documented original SWF references remain unresolved.
- Evidence: `AuditReports/88-flag-meter-presentation.md` and `AuditReports/UnityEditor/FlagMeter-presentation-validation.log`. No Player build or broad gameplay Play Mode parity run.

## BigTitle text view adapter extraction — 2026-12-19

- Original `Canvas/Battle/BigTitle` GO `204` and controller component `5057` remain unchanged. Same-object `BigTitleViewAdapter` component `196579861` owns the original title Text `4411` and shadow Text `4205`.
- `BigTitle` retains its static Instance, Awake/OnDestroy singleton lifecycle, Start deactivation, intensity/spark animation, coroutine timing, `LvReset` and `DisPlayInfo` callback behavior. No external C# caller reads the removed public Text fields and no persistent UnityEvent targets the controller.
- `BigTitlePresentationMigration` is registered in `ProjectAuditRunner`; Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. It verified both exact Text targets, singleton fixture, activeSelf/inactiveInHierarchy state and GameplayUI save/close/reopen.
- Focused BigTitle tests **5/5 PASS**. Full Python Tools suite: **772/772 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS. SCRIPT_MAP: **731 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Latest exact graph: **12,914 rows / 9,146 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two documented original SWF references remain unresolved.
- Evidence: `AuditReports/89-big-title-presentation.md` and `AuditReports/UnityEditor/BigTitle-presentation-validation.log`. No Player build or broad gameplay Play Mode parity run.

## GoOtherMap button-image adapter extraction — 2026-12-19

- Original `Canvas/Battle/GotoOtherMap` GO `1060` and controller component `5903` remain unchanged. Same-object `GoOtherMapViewAdapter` component `196579862` owns the original Image targets GotoMap1 `4197` and GotoMap2 `1408608700`.
- `GoOtherMap` retains its static Instance, keyboard shortcuts, map-order logic, `LoadInit`, `GoOtherYard`, `GoOtherYard2`, and camera/audio/network/statistics behavior. Both persistent Button events remain on controller `5903`: source Button `4198` -> `GoOtherYard`, and source Button `1408608699` -> `GoOtherYard2`, both RuntimeOnly.
- `GoOtherMapPresentationMigration` is registered in `ProjectAuditRunner`; Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. It verified both exact Image targets, singleton/provider fixture, both event source/method/state tuples, hierarchy inactive state and GameplayUI save/close/reopen.
- Focused GoOtherMap tests **5/5 PASS**. Full Python Tools suite: **777/777 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS. SCRIPT_MAP: **734 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Latest exact graph: **12,916 rows / 9,147 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two documented original SWF references remain unresolved.
- Evidence: `AuditReports/90-go-other-map-presentation.md` and `AuditReports/UnityEditor/GoOtherMap-presentation-validation.log`. No Player build or broad gameplay Play Mode parity run.

## UIManager focus-overlay provider discovery — 2026-12-19

- Removed the serialized `focusOverlayComponent` MonoBehaviour pointer from UIManager component `5764` on Canvas GO `914`. `UIManager.Awake` now discovers exactly one `IUIFocusOverlay` provider through inactive-inclusive Canvas descendants, stores a runtime-only interface owner and clears it on destruction. Existing `OpenAndFocusUI`/`CloseUI` public methods still dispatch to the interface.
- Existing `UIFocusOverlayAdapter` component `196579831` remains on Canvas GO `914`; its original inactive BackPanel target GO `1243` and null optional image are unchanged. BackPanel hierarchy, transform, image/alpha/sibling behavior and all other UIManager serialized controller references remain unchanged.
- `UIManagerFocusOverlayMigration` is registered in `ProjectAuditRunner`. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; runtime provider fixture, original overlay-root binding and GameplayUI save/close/reopen all passed. All other registered ownership validators also completed.
- Updated the original UIFocusOverlay regression tests for nonserialized provider discovery. Full Python Tools suite: **782/782 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS; `git diff --check`: PASS. SCRIPT_MAP: **735 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows; duplicate GUIDs: 0.
- Latest exact graph: **12,915 rows / 9,146 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene edges. No serialized `UIManager.focusOverlayComponent` edge remains; the adapter still targets `Canvas/BackPanel`. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two documented original SWF references remain unresolved.
- Evidence: `AuditReports/91-ui-manager-focus-overlay.md` and `AuditReports/UnityEditor/UIManagerFocusOverlay-validation.log`. No Player build or broad gameplay Play Mode parity run.

## Local workspace and next audit boundary — 2026-12-19

- `refactor/architecture-audit` was clean and equal to `origin/refactor/architecture-audit` at `8ccbb5f7` before this status update. The latest UIPlantCardNC source, migration, tests and evidence report are already committed and pushed; no uncommitted source changes were found.
- Unity-generated `Library/` is a recent reusable cache and `UserSettings/` contains local editor preferences; neither is a source artifact to publish or remove as routine cleanup. The final successful full audit log remains local under ignored `Logs/`; intermediate logs must not be confused with the final run.
- Reconciled `AuditReports/40-canvas-script-field-dependency-audit.csv` against the current exact graph and `GameplayUI.unity`: eight obsolete `BattlePlayerList.HammerAnims` / `ShovelAnims` rows described references no longer serialized by the controller. `refresh_canvas_field_inventory.py` removes those exact rows only after confirming their absence from graph 42; the four real `HostShow` / `Player2Show` / `Player3Show` / `Player4Show` bindings remain. That intermediate report had **415 rows**; the subsequent six restored UIManager bindings bring the current report to **421 rows**.
- The remaining `PlayerShow.SeedBank` bindings are still serialized gameplay/context links and remain in the inventory. Do not move them into presentation adapters.
- Runtime Play Mode parity, Windows Player storage migration, LAN/Relay two-Player behavior, Android Player build/device rendering, and recovery of the two original SWF clips remain separate open validations; a successful Editor audit does not close them.

## Canvas field inventory stale BattlePlayerList rows — 2026-12-19

- Exact graph 42 and `GameplayUI.unity` component `5914` show only four serialized BattlePlayerList player-slot links (`HostShow`, `Player2Show`, `Player3Show`, `Player4Show`). The controller's `HammerAnims` and `ShovelAnims` are registry-backed properties, not serialized fields; the eight corresponding rows in report 40 were stale.
- `Tools/refresh_canvas_field_inventory.py` now lists those eight exact array property paths in `REMOVED_FIELDS`; it refuses to remove a row if graph 42 shows the property still serialized. The refreshed report 40 drops from **423 to 415 rows**, and report 41 is regenerated from that result. The four player-slot links remain unchanged.
- New `Tools/test_refresh_canvas_field_inventory.py`: **2/2 PASS**, covering the eight-row prune and fail-closed behavior if a supposedly removed property returns. The complete Python Tools suite after this addition: **864/864 PASS**; `compileall Tools` and `git diff --check` PASS. No runtime C# or scene YAML changed.

## FpsDisplay Text view extraction — 2026-12-19

- `FpsDisplay` no longer holds the private runtime `fpsText` reference. Same-object `FpsDisplayViewAdapter` / `IFpsDisplayView` resolves the original `Text` with `GetComponent<Text>()`, caches it and owns text writes. The controller retains `Start`, `Update`, frame counting, interval accumulation, `Time.deltaTime` / `Time.timeScale` calculations, formatting and the missing-Text warning. The adapter has no lifecycle callbacks or serialized fields.
- One instance exists at `GameplayUI/Canvas/FrameDisplay`: GameObject `954`, controller `5801`, original Text `5802`; new adapter `196580120`. No prefab instances, external runtime callers, persistent UnityEvent targets or AnimationEvent targets. `Tools/migrate_fps_display_view.py` is deterministic, idempotent and writes atomically through a verified same-directory temporary file; its failure-injection test confirms the original scene survives a failed replacement.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. `FpsDisplayViewMigration` logged PASS after checking same-object Text binding, writes, missing-Text no-op behavior, controller FPS/warning contract, saved YAML and scene close/reopen. `SeedCChangePagePresentationMigration` and `UIPlantCardNCViewMigration` also passed in the same run.
- Full Python Tools suite: **861/861 PASS** with `ResourceWarning` treated as an error. Both scene migration scripts' default validation modes, `compileall Tools` and `git diff --check`: PASS. Unity inventory: 768 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two pre-existing missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- SCRIPT_MAP: 768 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Canvas field inventory remains 423 rows. Exact scene graph: 13,211 rows / 9,294 scene-object edges, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: 5,160 rows; GameplayUI: 3,652.
- Evidence: `AuditReports/105-fps-display-presentation.md`, `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, `Assets/SCRIPT_MAP.csv`, and the successful full Unity log in ignored local `Logs/PvZ-full-audit-2026-12-19-fpsdisplay.log`. No Player build or gameplay Play Mode parity run.

## UIPlantCard view adapter extraction — 2026-12-19

- `UIPlantCard` no longer serializes its root Image, child mask Image or `CardSunNumText`. Same-object `UIPlantCardViewAdapter` / `IUIPlantCardView` lazily resolves those original targets and owns sprite capture/restore, independent material clones, CardState styling, cooldown fill, `_OpenGray`, sprite assignment and sun-cost text updates.
- Gameplay ownership remains on `UIPlantCard`: CanPlace/WantPlace, preview and chooser decisions, ownerSeedBank, PlayerManager/LVManager subscriptions, cooldown coroutine, Imitater behavior and the existing public controller API. The adapter has no lifecycle callbacks. All four scene instances and the UICard prefab now have exactly one adapter.
- Exact scene controller IDs `6318`, `6322`, `6326`, `6330` and original root Image/mask/Text targets are preserved. New adapters are `196579879`–`196579882`; `UICard` prefab controller `114099118695303065` remains on root `1709254077376921` and adapter `196579883` is added. All four ownerSeedBank references remain unchanged.
- Focused Unity `UIPlantCardPresentationMigration.RunBatch`: PASS; verifies lazy bindings, original sprite restoration, sun text, cooldown fill, four CardState styles, independent material clones, no-view fail-closed behavior, exact prefab/scene identities and saved-scene close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; 759 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- Focused UIPlantCard tests **5/5 PASS**; SCRIPT_MAP tests **11/11 PASS**; GameplayUI scene tests **5/5 PASS**; scene dependency report tests **4/4 PASS**. Full Python Tools suite **846/846 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**. Exact scene graph: **12,953 rows / 9,165 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: **5,031** rows; GameplayUI: **3,523**. SCRIPT_MAP: **759 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows; the existing `SwampStone.cs` basename collision remains distinct.
- Evidence: `AuditReports/102-ui-plant-card-presentation.md`, `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, the successful full Unity log in the ignored local `Logs/` folder and `Assets/SCRIPT_MAP.csv`. No Player build or gameplay Play Mode parity run.

## SeedCChangePage light view extraction — 2026-12-19

- `SeedCChangePage` now delegates only the `Light` child Image visibility operation to same-object `SeedCChangePageViewAdapter` / `ISeedCChangePageView`. The adapter lazily resolves the direct child and sets its Transform scale to zero or one; missing Light/Image fails immediately with `MissingComponentException`. The adapter has no lifecycle callbacks or serialized fields.
- All EventSystem pointer interfaces, callbacks, `BtnType`, page navigation, last-card loading and click audio remain on the controller. `BtnType` mappings remain 1=next, 2=previous, 4=load last card, 3=existing no-op branch. All eight original controller IDs, owner GameObjects and Light Image targets are preserved; new adapter IDs are `196579883`–`196579890`.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. `SeedCChangePagePresentationMigration.ValidateCurrentProject` logged PASS after checking the fixture, missing-Light failure behavior, eight scene bindings, BtnType values, Light Image identities, saved YAML and scene close/reopen.
- Focused SeedCChangePage tests **4/4 PASS**; full Python Tools suite **850/850 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS. Unity inventory: 762 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- SCRIPT_MAP: 762 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Canvas field inventory remains 423 rows. Exact scene graph: 12,969 rows / 9,173 scene-object edges, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: 5,039 rows; GameplayUI: 3,531.
- Next candidate: `UIPlantCardNC`, 120 scene instances with null serialized `cardImage`/`needText` references and a broader gameplay caller surface. Keep any future extraction view-only and preserve the controller API and `OwnerSprite` compatibility.
- Evidence: `AuditReports/103-seed-c-change-page-presentation.md`, `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, the successful full Unity log in ignored local `Logs/` and `Assets/SCRIPT_MAP.csv`. No Player build or gameplay Play Mode parity run.

## UIPlantCardNC view extraction — 2026-12-19

- `UIPlantCardNC` no longer owns the private serialized `cardImage` and `needText` fields. Same-object `UIPlantCardNCViewAdapter` / `IUIPlantCardNCView` owns the root `GetComponent<Image>()` and first descendant `GetComponentInChildren<Text>(true)` bindings and visual writes. Missing Image/Text keeps the original null-guard behavior. The adapter has no lifecycle callbacks or serialized fields.
- All 120 `UIPlantCardNC` instances are in `GameplayUI`; there are no prefab instances. Every original serialized `cardImage`/`needText` reference was null. The scene migration adds adapters `196580000`–`196580119`, sorted by controller fileID, and removes those null fields. `Tools/migrate_ui_plant_card_nc_view.py` is deterministic, checks fileID collisions and is idempotent; its writer uses a same-directory temporary file, flush/fsync, byte verification and `os.replace`, with a failure-injection test proving the original scene survives a failed replacement.
- `OwnerSprite` remains public and all three non-null serialized sprite references are preserved: GameObject `583` → GUID `3c2b8ee5fc0293149824d588b03825a4`; `1017` → `5a34f962a8e220445beaf62ca494e986`; `1089` → `8f0ca6207fff3d547818057a1d60a970` (all local fileID `21300000`). External Almanac, animation, slot-machine, plant-card, level-display and vase consumers continue to use the same field.
- `IsChoosed`, `IsUnLock`, `ClickThis`, `OnPointerDown`, seed-bank context binding, `CardAnimationRegistry`, FreeDay logic and gameplay card state remain on `UIPlantCardNC`. The three existing Editor fixtures that create UIPlantCardNC now add the adapter first.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. `UIPlantCardNCViewMigration` logged PASS after checking inactive Text fallback, original sprite capture, ordinary cost and deterministic FreeDay override, unlocked/selected/locked states, missing Image/Text null guards, missing/duplicate provider exceptions, all 120 adapters, all three OwnerSprite references, saved YAML and scene close/reopen. `SeedCChangePagePresentationMigration` and `FpsDisplayViewMigration` also passed in the same run.
- Full Python Tools suite: **862/862 PASS** with `ResourceWarning` treated as an error. Focused UIPlantCardNC tests: **6/6 PASS**. Migration script default validation, `compileall Tools` and `git diff --check`: PASS. Unity inventory: 768 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two pre-existing missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- SCRIPT_MAP: 768 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Canvas field inventory remains 423 rows. Exact scene graph: 13,211 rows / 9,294 scene-object edges, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: 5,160 rows; GameplayUI: 3,652.
- Evidence: `AuditReports/104-ui-plant-card-nc-presentation.md`, `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, `Assets/SCRIPT_MAP.csv`, and the successful full Unity log in ignored local `Logs/PvZ-full-audit-2026-12-19-final-pass.log`. No Player build or gameplay Play Mode parity run.

## SeedChooser / ZombieChooser page-control view extraction — 2026-12-19

- `SeedChooser` and `ZombieChooser` no longer serialize their page roots, card-size reference, or three page/control transforms. The same-object `ChooserPanelViewAdapter` owns those five binding kinds through `IChooserPanelView`; `SeedChooser` retains two original page roots and `ZombieChooser` retains one.
- Original GameObjects and controller component IDs remain unchanged: SeedChooser GO `486` / component `5330`; ZombieChooser GO `102` / component `4972`. Adapter components `196579866` and `196579867` are attached to those exact GameObjects. The 11 original target IDs are preserved: Seed `4295`, `4605`, `4915`, `4599`, `4656`, `4114`; Zombie `4689`, `5386`, `3993`, `4097`, `4834`.
- Both controllers lazily discover the same-object interface provider so hierarchy-inactive chooser objects can still serve `ChooserPresentationAdapter` and pre-Awake callers. Compatibility properties preserve existing `Pages`, `ForGetSizeNc`, `ChangeChooserBtn`, `CallBtn`, and `LookGroundBtn` access; page/card discovery and control activation dispatch through the adapter. `UIPlantCardAnimation` and existing chooser presentation callers remain compatible.
- Existing `SeedBankAuxiliaryPresentationMigration` and `UIPlantCardNCSeedBankContextMigration` fixtures now attach the view adapter before creating chooser controllers, covering the actual composition requirement in both test paths.
- `ChooserPanelPresentationMigration` is registered in `ProjectAuditRunner`. Focused Unity validation passed: lazy pre-Awake property access, page switching/card discovery, control activation, original controller dependencies, exact serialized target IDs, inactive hierarchy and saved `GameplayUI` close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; all registered validators completed, Missing Scripts: 0, missing serialized references: 2 (the two previously documented SWF clips), 186 persistent UnityEvents and 0 unresolved target methods.
- Focused Python tests: **8/8 PASS**. Full Python Tools suite: **808/808 PASS** with `ResourceWarning` treated as an error. `compileall Tools`, `Tools/audit_static.py`, `Tools/generate_script_map.py`, `Tools/refresh_canvas_field_inventory.py`, `Tools/generate_scene_dependency_reports.py`, and `git diff --check`: PASS. SCRIPT_MAP: **744 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows; the existing two-path `SwampStone.cs` basename collision remains distinct and documented.
- Exact scene graph: **12,923 rows / 9,150 scene-object edges**, 38 root-dependency groups, three cross-root pairs / 11 edges, and 27 Canvas subtree groups. Canvas field inventory now records **11 `ChooserPanelViewAdapter` bindings** and no stale chooser view-field rows.
- Evidence: `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/45-scene-object-reference-edges.csv`, `AuditReports/46-scene-root-dependency-summary.csv`, `AuditReports/47-canvas-subtree-exact-dependency-summary.csv`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or broad gameplay Play Mode parity run; continue with the next independently safe Canvas ownership extraction.

## PlayerShow visual binding extraction — 2026-12-19

- The four `PlayerShow` components under `Canvas/Battle/PlayerList` now use same-object `PlayerShowViewAdapter` / `IPlayerShowView` providers for only `State`, `MapSprite`, and `nameText`. The existing public writable compatibility properties remain on `PlayerShow`, so `BattlePlayerList` keeps its original `HostShow`, `Player2Show`, `Player3Show`, and `Player4Show` references and callsites.
- Exact original identities are preserved: GO/component pairs `1556/6339`, `475705161/475705163`, `1549315573/1549315575`, and `968704165/968704167`; adapters `196579868`–`196579871`. All 12 visual target IDs are unchanged and moved to the corresponding adapter. The four `SeedBank` bindings remain on PlayerShow (`5841`, `71418995`, `953539086`, `1341827512`); `plantInGrid` and `zombieInGrid` remain runtime controller state. No hierarchy or inactive startup-state changes.
- `PlayerShowViewAdapter` has no Awake/OnEnable/OnDisable callback. Lazy interface discovery handles the inactive `Battle` hierarchy and preserves access before any lifecycle callback. Pointer enter/exit handling remains on PlayerShow.
- `PlayerShowPresentationMigration` is registered in `ProjectAuditRunner`. Focused Unity `RunBatch` passed exact component/target checks, BattlePlayerList slot references, retained SeedBank/preview state, inactive hierarchy and saved-YAML close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` also completed successfully; Missing Scripts: 0, missing serialized references: 2 (the previously documented SWF clips), 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python tests: **7/7 PASS**; SCRIPT_MAP tests: **11/11 PASS**; GameplayUI scene tests: **5/5 PASS**. Full Python Tools suite: **815/815 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**: 12 moved visual bindings now belong to `PlayerShowViewAdapter`, zero stale PlayerShow visual-field rows, and all four PlayerShow SeedBank references remain. Exact scene graph: **12,931 rows / 9,154 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges, and 27 Canvas groups. Component index contains four PlayerShow adapters.
- SCRIPT_MAP: **747 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. The existing `SwampStone.cs` basename collision remains separately represented.
- Evidence: `AuditReports/96-player-show-presentation.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/PlayerShowPresentation-validation.log`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or broad multiplayer Play Mode parity run.

## OnlineSeedBank card-slot parent extraction — 2026-12-19

- The four `OnlineSeedBank` controllers no longer serialize `group`; each `CardPanel` now has a same-object `OnlineSeedBankViewAdapter` / `IOnlineSeedBankView` provider. The public writable `group` compatibility property forwards to the adapter's `Group`, preserving the existing `SpawnCardSlot` parent operation.
- Exact CardPanel/controller pairs `995/5841`, `71418993/71418995`, `953539084/953539086`, and `1341827510/1341827512` are unchanged; adapters `196579872`–`196579875` retain group Transform IDs `4791`, `1437136681`, `1607288483`, and `345211205`. All four `OwnerShow` links (`6339`, `475705163`, `1549315575`, `968704167`) and `CardNum=4` / startup selection state remain on OnlineSeedBank.
- The adapter has no lifecycle callbacks. Focused Unity validation passed lazy pre-Awake getter/setter compatibility, all four exact scene targets, OwnerShow/card state, inactive hierarchy and saved-YAML close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` completed successfully; Missing Scripts: 0, missing serialized references: 2 (the previously documented SWF clips), 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python tests: **6/6 PASS**; SCRIPT_MAP tests: **11/11 PASS**; GameplayUI scene tests: **5/5 PASS**. Full Python Tools suite: **821/821 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**: four group bindings moved to `OnlineSeedBankViewAdapter`, zero stale OnlineSeedBank.group rows, and all four OwnerShow rows remain. Exact scene graph: **12,939 rows / 9,158 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges, and 27 Canvas groups. Component index contains four new adapters.
- SCRIPT_MAP: **750 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. The existing `SwampStone.cs` basename collision remains separately represented.
- Evidence: `AuditReports/97-online-seed-bank-view.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/OnlineSeedBankPresentation-validation.log`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or multiplayer Play Mode parity run.

## Glove cursor and sprite presentation extraction — 2026-12-19

- `Glove` no longer serializes its six sprite references or caches the child cursor Transform. Same-object `GloveViewAdapter` / `IGloveView` owns the six original Sprite assets and lazily resolves the existing child named `glove`. Public writable compatibility properties remain on `Glove`; `gloveImg` and its cache-only `Start` callback were removed from the controller.
- Original GO `158`, controller `5019`, child GO `936`, child Transform `4475`, and Image `1760620984` are unchanged; adapter component `196579876` is on the original Glove GO. All six Sprite GUIDs and local IDs are preserved. `Indicator` remains null, pointer handlers and `IGloveSeedBankContext` behavior remain on Glove.
- Focused Unity validation passed exact sprite GUID/path checks, lazy cursor lookup, compatibility getter/setter fixture, pointer/context contract and saved-YAML close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` completed successfully; Missing Scripts: 0, missing serialized references: 2 (the previously documented SWF clips), 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python tests: **7/7 PASS**; SCRIPT_MAP tests: **11/11 PASS**; GameplayUI scene tests: **5/5 PASS**. Full Python Tools suite: **828/828 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**: six sprite refs now belong to `GloveViewAdapter`, all six attributed to original source GO `158`, zero stale Glove sprite rows. External-asset owner IDs are derived from exact adapter `m_GameObject` graph edges rather than a hardcoded GO ID. Exact scene graph after the later StartButton extraction: **12,945 rows / 9,161 scene-object edges**; component index: **5,027**.
- SCRIPT_MAP: **753 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. The existing `SwampStone.cs` basename collision remains separately represented.
- Evidence: `AuditReports/98-glove-presentation.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/GlovePresentation-validation.log`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or gameplay Play Mode parity run.

## LevelSelector MapInfoIcon prefab ownership — 2026-12-19

- The existing `LevelSelectorPresentationAdapter` now owns the `MapInfoIcon` prefab. `LevelSelector.IconPrefab` remains a public writable compatibility property backed by lazy `ILevelSelectorPresentation` discovery; `CreateMapIcons` delegates icon instantiation to the adapter, which uses its own serialized `iconPrefab`.
- The original Canvas/LevelSelect GO `753`, LevelSelector component `5607`, and adapter `196579850` are unchanged. The exact prefab identity is preserved: `Assets/GameObject/MapInfoIcon.prefab`, GUID `09d34825c25c90148a9d70dfca0f1995`, local ID `1709254077376921`. The nine existing view targets remain unchanged. `DisPlay1`–`DisPlay4` remain controller references to interactive LevelDisPlay subcontrollers; `IsEasy` and gameplay selection state remain on LevelSelector.
- Focused Unity validation now creates an inactive fixture owner before adding `LevelSelector`, verifies no `Awake`/singleton assignment occurs during lazy getter/setter access, and passes the exact prefab GUID/path/local ID, absence of serialized controller IconPrefab, all nine prior view targets and saved-scene close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` completed successfully; Missing Scripts: 0, missing serialized references: 2 (the previously documented SWF clips), 186 persistent UnityEvents and zero unresolved target methods.
- Focused LevelSelector migration tests: **6/6 PASS**; IconPrefab extraction tests: **6/6 PASS**; SCRIPT_MAP tests: **11/11 PASS**; GameplayUI scene tests: **5/5 PASS**. Full Python Tools suite: **841/841 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**: one adapter-owned iconPrefab row attributed to source GO `753`, zero stale controller IconPrefab rows, and four retained DisPlay controller refs. External-asset rows derive owner GO IDs from the adapter's exact `m_GameObject` graph edge; all six Glove sprite rows now resolve to source GO `158`. Exact scene graph: **12,945 rows / 9,161 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges, and 27 Canvas groups. Component index: **5,027**.
- SCRIPT_MAP: **756 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. The existing `SwampStone.cs` basename collision remains separately represented.
- Evidence: `AuditReports/99-level-selector-icon-prefab.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/LevelSelectorIconPrefab-validation.log`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or LevelSelect gameplay Play Mode parity run.

## StartButton label and hover-light view extraction — 2026-12-19

- Each original StartButton GO now has a same-object `StartButtonViewAdapter` / `IStartButtonView` owner for the `StartText` reference and lazy optional `Light` Image lookup. `StartButton.StartText` remains a public writable compatibility property. Pointer/click handlers, readiness flow, save call, audio feedback and host/client start logic remain on the controller.
- Exact identities preserved: SeedChooser button GO/controller/adapter `1092/5939/196579877`, original Text GO/component `1390/1654311557`; ZombieChooser `1415/6243/196579878`, original Text `1209/2016211445`. `SeedChooser.startButton` and `ZombieChooser.startButton` still target the original controller components. Both buttons remain activeSelf but inactiveInHierarchy; adapter has no lifecycle callbacks.
- Focused Unity validator passed compatibility getter/setter, pointer enter/exit, optional Light lookup, exact scene targets, chooser links and saved-scene close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` completed successfully; Missing Scripts: 0, missing serialized references: 2 (the previously documented SWF clips), 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python StartButton tests: **7/7 PASS**. Full Python Tools suite: **841/841 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory: **423 rows**, two adapter-owned `startText` bindings, zero stale controller `StartText` rows. Exact scene graph: **12,945 rows / 9,161 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges, and 27 Canvas groups. Component index: **5,027**. SCRIPT_MAP: **756 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows; existing `SwampStone.cs` basename collision remains distinct.
- Unity save/reopen reserialized unrelated adapter YAML blocks and generated line-ending/whitespace noise. `GameplayUI.unity` was reconstructed from committed HEAD and only the two StartButton adapter bindings reapplied; final diff passes `git diff --check` and preserves all earlier committed adapter blocks.
- Evidence: `AuditReports/100-start-button-presentation.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/StartButtonPresentation-validation.log`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or broad gameplay Play Mode parity run.

## CoS code-review corrections — 2026-12-19

- A read-only review of `7a17d6b8` found that the LevelSelector compatibility fixture used an active GameObject and therefore did not prove the getter/setter worked before `Awake`. The fixture now sets its owner inactive before adding components, verifies the previous singleton remains unchanged, and exercises lazy access before lifecycle activation. Focused `LevelSelectorPresentationMigration.ValidateCurrentProject`: PASS.
- The external-asset branch of `Tools/refresh_canvas_field_inventory.py` incorrectly used hardcoded source GO fileID `259`. It now resolves the owner through the unique `m_GameObject` graph edge for the adapter type/path and refreshes rows that differ only in source owner ID. LevelSelector iconPrefab now maps to GO `753`; all six Glove sprite rows map to GO `158`; other owners are derived from their own graph edges.
- Test-first assertions failed against the old behavior and now pass: LevelSelector migration **6/6**, Glove migration **7/7**. Full Unity `ProjectAuditRunner.RunBatch`: PASS; full Python Tools suite **841/841 PASS**, `compileall Tools` and `git diff --check`: PASS.
- Evidence: `AuditReports/101-code-review-follow-up.md`, updated `AuditReports/98-glove-presentation.md`, `AuditReports/99-level-selector-icon-prefab.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, and `AuditReports/UnityEditor/LevelSelectorIconPrefab-validation.log`.

## Global-effect icon view adapter extraction — 2026-12-19

- Original `Canvas/Battle/EffPanel` GO `231` and controller component `5086` remain unchanged. Same-object `GlobalEffectViewAdapter` component `196579864` now owns all six original icon Image bindings: `GobalEffIcon1` `1596335093`, `GobalEffIcon2` `1857098537`, `GobalEffIcon3` `1948989190`, `GobalEffIcon4` `4600`, `GobalEffIcon5` `1196264698`, and `GobalEffIcon6` `1170117393`.
- `GobalEffManager` retains its singleton, `IGlobalEffectPresentation`, state registry event subscription/unsubscription and public query/refresh methods. It resolves `IGlobalEffectView` on the same GameObject; the serialized `EffImages` list was removed from the controller. No external `EffImages` consumer or persistent UnityEvent target exists.
- Updated `GlobalEffectStateServiceMigration` to validate adapter-owned images and to configure its preview fixture through the new adapter. Updated `generate_global_effect_state_service_report.py` and Canvas field inventory to attribute all six references to `GlobalEffectViewAdapter`.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; `GlobalEffectViewMigration` verified six exact targets, icon clearing, inactive-in-hierarchy state, lifecycle neutrality and GameplayUI save/close/reopen. All other registered validators completed.
- Focused global-effect tests **15/15 PASS**; full Python Tools suite **790/790 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS. SCRIPT_MAP: **738 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Latest exact graph: **12,917 rows / 9,147 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene edges. Canvas field inventory: 423 rows, six adapter-owned Image references and no stale `GobalEffManager.EffImages` rows. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two documented original SWF references remain unresolved.
- Evidence: `AuditReports/92-global-effect-view.md`, `AuditReports/UnityEditor/GlobalEffectView-validation.log`, and `AuditReports/60-global-effect-state-service-ownership.csv`. No Player build or broad gameplay Play Mode parity run.

## Timetable weather/time view adapter extraction — 2026-12-19

- Original `Canvas/Battle/Timetable` GO `1367` and controller component `6193` remain unchanged. Same-object `TimetableViewAdapter` component `196579865` owns the eleven original UI bindings: TimeText `4790`, WeatherText `1370891949`, TemperatureText `1251857427`, WindText `1886223270`, WindPointer `4807`, TemptMeter `1041341942`, CurrWeather `889728513`, NextWeather `1656155659`, NextWeatherText `1153165809`, NextWeather2 `528173925`, NextWeather2Text `1141013865`.
- `Timetable` retains its singleton, `IMapFocusPresentation`, weather state, wind settings and public update/sync methods. It resolves `ITimetableView` lazily so active Canvas-root `WeatherPresentationAdapter` calls remain valid before the Timetable hierarchy is enabled. The view adapter has no Awake/OnEnable dependency.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; `TimetablePresentationMigration` verified lazy pre-Awake dispatch, exact target IDs, weather/wind/forecast/temperature presentation and GameplayUI save/close/reopen. All registered validators completed.
- Full Python Tools suite: **800/800 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS. SCRIPT_MAP: **741 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows.
- Latest exact graph: **12,919 rows / 9,148 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene edges. Canvas field inventory: 423 rows, eleven `TimetableViewAdapter` bindings and no stale Timetable view fields. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0; two pre-existing missing `FTRuntime.SwfClip._clip` references remain in Zombie_digger.prefab and PrototypeStaging.unity.
- Evidence: `AuditReports/93-timetable-presentation.md`, `AuditReports/UnityEditor/TimetablePresentationMigration-validation.log`, and `AuditReports/UnityEditor/00-summary.md`. No Player build or broad gameplay Play Mode parity run.

## Canvas view ownership inventory reconciliation — 2026-12-19

- Updated `Tools/refresh_canvas_field_inventory.py` so the 423-row Canvas field inventory attributes all completed view ports to their real adapter owners: FlagMeter 12, BigTitle 2, GoOtherMap 2, GlobalEffect 6, Timetable 11, SetPanel 11 and MoreOption 22. `FlagMeter.lvFlagPrefab` correctly remains controller-owned as a gameplay spawn asset.
- No stale view-field rows remain under FlagMeter, BigTitle, GoOtherMap, GlobalEffect, Timetable, SetPanel or the MoreOption-backed SetPanel controller. Cross-subtree summary remains 21 pairs / 23 candidate edges.
- Focused tests: FlagMeter **6/6**, BigTitle **6/6**, GoOtherMap **6/6 PASS**. Full Python Tools suite: **800/800 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Inventory/report/test-only reconciliation; no runtime or scene changes. Existing full Unity ProjectAuditRunner evidence remains applicable.
- Evidence: `AuditReports/94-view-inventory-reconciliation.md` and `AuditReports/40-canvas-script-field-dependency-audit.csv`.

## UIManager focus-overlay interface discovery — 2026-12-19

- `UIManager` component `5764` on Canvas GO `914` no longer serializes the concrete `focusOverlayComponent` pointer. Its existing Awake composition resolves exactly one `IUIFocusOverlay` provider, stores the interface owner, and clears it in `OnDestroy`.
- Follow-up against the preserved pre-migration level0 snapshot found six still-live `UIManager` fields whose references had been cleared during the scene split. Restored `BattleUI` GO `1153`, `SetPanel` component `6204`, `LastStandBtn` GO `1022`, `chatInput` component `2015389941`, `OpenChatButton` GO `539` and `QuickChatGroup` GO `69`. `ChatBox` and `OutChatBox` intentionally remain null per the chat-history and out-chat presentation migrations.
- Existing `UIFocusOverlayAdapter` component `196579831` remains on the same Canvas root and retains overlayRoot GO `1243` and null optional overlayImage. The Editor validator now checks the six restored reference types/fileIDs, both intentionally null chat roots, the single persistent `LastStandBtn` -> `UIManager.StartLastStand` callback, unique provider discovery and GameplayUI save/close/reopen.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS, return code 0. Focused suites: UIManager **5/5**, ChatTextHistory **6/6**, OutChat **7/7 PASS**. Full Python Tools suite after the inventory-preservation regression test: **865/865 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Latest Unity inventory: 768 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two previously documented `FTRuntime.SwfClip._clip` references remain unresolved, and zero unresolved persistent UnityEvent methods. The only compiler warning remains the pre-existing CS0219 in `ZombieManager.cs:1635`.
- Evidence: `AuditReports/91-ui-manager-focus-overlay.md`, `AuditReports/106-ui-manager-legacy-bindings-restoration.md`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/UnityEditor/00-summary.md` and `Logs/PvZ-full-audit-2026-12-20-uimanager-bindings.log`. No Player build or broad gameplay Play Mode parity run.

## Local workspace cleanup — 2026-12-20

- Published tracked source, tests and audit reports before cleanup. Removed the stale `pvzecopavo-pr4-checkout` snapshot after confirming its unique files were superseded or unreferenced, removed its duplicate `pvzecopavo-pr4.zip`, six superseded full-audit logs and generated `Tools/__pycache__`.
- Kept the current Unity `Library/` cache, `UserSettings/`, the latest successful full-audit log, and all `pvzecopavo-level0-*.unity` recovery snapshots. The `before-*` snapshots were checked against historical `Assets/Scenes/level0.unity` blobs and are not exact Git-recoverable copies, so they were deliberately retained rather than deleted or uploaded as source.

## UIManager binding restoration inventory follow-up — 2026-12-20

- The six restored UIManager bindings are now represented in report 40; `ChatBox` and `OutChatBox` remain intentionally absent. The eight obsolete BattlePlayerList array rows remain pruned with graph-checked fail-closed tests.
- Current Canvas field inventory: **421 rows**. Current Canvas cross-subtree matrix: **25 directed pairs / 29 candidate edges**. Reports 45–47 were regenerated from exact graph 42, and `SCENE_REBUILD_DEPENDENCY_MATRIX.md` plus its regression test were updated to those counts.

## Shovel cursor and visibility presentation extraction — 2026-12-20

- Added `IShovelView` and same-object `ShovelViewAdapter` to the original Shovel GameObject `44` (new component `4914`). The adapter owns the original direct child `shovel` lookup, cursor world position/rotation/hover scale/reset, and the original root visibility scale toggled by `LvStart`.
- `Shovel` no longer contains the `shovelImg` Transform cache or a `Start` lookup. It lazily resolves exactly one same-object `IShovelView`, so the activeSelf/inactiveInHierarchy startup state under Battle does not depend on adapter Awake/OnEnable ordering. Pointer handlers, input, grid targeting, card-placement cancellation, PvP checks, online preview, network tool messages, animation dispatch, audio and statistics remain on Shovel.
- Original identities remain: Shovel GO `44`, Transform `3874`, component `4912`; cursor GO `407`, RectTransform `4111`. Original root scale `(0,1,1)`, cursor scale `(1,1,1)`, anchored position `(4.8,8.3)` and inactive Battle ancestry were preserved. No child/root was moved or recreated and the adapter adds no serialized scene references.
- `ShovelViewPresentationMigration` is registered in `ProjectAuditRunner`; its focused Unity batch passed and verified unique provider discovery, exact IDs, inactive hierarchy, original cursor layout and saved-scene close/reopen. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit code 0.
- Focused Shovel tests: **6/6 PASS**. Full Python Tools suite: **871/871 PASS**; `compileall Tools` and `git diff --check`: PASS. Static audit and SCRIPT_MAP refreshed: **771 C# paths**, zero missing metadata GUIDs, zero missing catalog rows and zero stale catalog rows; the existing `SwampStone.cs` basename collision remains distinct.
- Ownership review report 36 now includes the Editor validator, view contract and adapter, and updates the Shovel controller row to its current GameplayUI attachment.
- Latest exact graph: **13,219 rows / 9,301 scene-object edges / 3,914 asset references**, 38 root groups, three cross-root pairs / 11 edges and zero serialized cross-scene references. Component index: **5,161 rows / 1,636 GameObjects / 5,158 components**; GameplayUI has 3,653 component-index rows. Unity inspected 13 scenes/250 prefabs; Missing Scripts: 0, two documented original SWF references remain unresolved, 186 persistent UnityEvents and zero unresolved target methods.
- Canvas field inventory remains **421 rows** and cross-subtree matrix **25 pairs / 29 candidate edges**; ShovelViewAdapter has no serialized references, so it introduces no new field edge. `SCENE_REBUILD_DEPENDENCY_MATRIX.md` and reports 42–47 were refreshed.
- Evidence: `AuditReports/107-shovel-view-presentation.md`, `AuditReports/94-view-inventory-reconciliation.md`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/00-summary.md` and `Logs/PvZ-full-audit-2026-12-20-shovel-view.log`. No Player build or broad gameplay Play Mode parity run.

## Chooser adapter moved to inactive Battle root — 2026-12-20

- Moved only the owner of `ChooserPresentationAdapter` component `196579837` from Canvas GO `914` to the original inactive Battle GO `1153`. The adapter's original `seedChooser` component `5330` and `zombieChooser` component `4972` references remain unchanged; SeedChooser/ZombieChooser, their same-object page adapters, page/control targets and both persistent `UIManager.ChangeChooser` events remain intact.
- Verified safe inactive discovery: `UIManager.Awake` uses `GetComponentsInChildren<MonoBehaviour>(true)` and `ChooserPresentationAdapter` has no Awake/OnEnable/OnDisable methods. The Editor validator checks `Battle.activeSelf == false`, adapter `enabled == true`, `isActiveAndEnabled == false`, one Canvas-hierarchy provider and working plant/zombie Almanac page-count calls.
- Updated `ChooserPanelPresentationMigration` to check the Battle-root owner instead of the old Canvas-root assumption. Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit code 0; `ChooserPresentationMigration`, `ChooserPanelPresentationMigration` and `ShovelViewPresentationMigration` all logged PASS.
- Exact scene move preserves component fileID `196579837`: Canvas GO `914` no longer lists it; Battle GO `1153` lists it after Transform `4619`; the component block now references GO `1153`. No GameObject, child, Transform, controller, event or asset was recreated.
- Canvas field inventory remains **421 rows**. The two chooser references are now source subtree `Battle`, source path `Canvas/Battle`, dependency class `same Canvas subtree`; current cross-subtree matrix is **25 directed pairs / 27 candidate edges** (down from 29). `<CanvasRoot> -> Battle` is now three edges instead of five.
- The exact scene graph remains **13,219 rows / 9,301 scene-object edges / 3,914 asset references**, with 38 root groups, three cross-root pairs / 11 edges, and zero cross-scene references. Component index remains **5,161 rows / 1,636 GameObjects / 5,158 components**.
- Focused Python: ChooserPresentationMigration **6/6**, ChooserPanel view **8/8**, field inventory refresh **4/4**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**, GameplayUI scene **5/5 PASS**. Full Tools suite: **872/872 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Evidence: `AuditReports/108-chooser-adapter-battle-root.md`, `AuditReports/69-chooser-presentation.md`, `AuditReports/95-chooser-panel-presentation.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv`, and `Logs/PvZ-full-audit-2026-12-20-chooser-root-pass2.log`. No Player build or broad gameplay Play Mode parity run.

## Focus overlay adapter moved onto inactive BackPanel — 2026-12-20

- Preserved `UIFocusOverlayAdapter` component `196579831` and moved its owner from Canvas GO `914` to inactive BackPanel GO `1243`. `overlayRoot` is now a self-reference; optional `overlayImage` remains null. BackPanel RectTransform `4676`, CanvasRenderer `3666`, Image `4677`, sprite, alpha, raycast, sibling order and startup inactive state are unchanged.
- `UIManager.ResolveFocusOverlay` discovers with `GetComponentsInChildren<MonoBehaviour>(true)` during Awake. The adapter has no Awake/OnEnable/OnDisable callbacks, so UIManager caches it while inactive; `Open`/`Close` can activate/deactivate the same owner without losing the interface reference. The Editor fixture exercises close and reopen through the same cached provider.
- `UIManagerFocusOverlayMigration` now performs the guarded YAML move and validates the inactive self-owner. The dependent `test_ui_focus_overlay_port.py` and report generator now expect BackPanel ownership. The obsolete `Assets/Editor/UIFocusOverlayMigration.cs` menu script, which still wrote the removed `focusOverlayComponent` field, was deleted.
- Canvas field inventory remains **421 rows**; the `overlayRoot` self-binding is internal to BackPanel. Current cross-subtree matrix is **24 directed pairs / 26 candidate edges** (down from 25/27).
- Focused Python: UIManager focus-overlay **5/5**, UI focus-overlay port **9/9**, field inventory refresh **5/5**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**. Full Tools suite: **873/873 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0; UIManagerFocusOverlayMigration, ChooserPresentationMigration, ChooserPanelPresentationMigration and ShovelViewPresentationMigration all passed. SCRIPT_MAP: **770** C# paths, zero missing GUIDs/catalog rows/stale rows; Unity inventory: 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts.
- Evidence: `AuditReports/109-ui-focus-overlay-backpanel-root.md`, `AuditReports/91-ui-manager-focus-overlay.md`, `AuditReports/56-ui-focus-overlay-port-bindings.csv`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv` and `Logs/PvZ-full-audit-2026-12-20-backpanel-root.log`. No Player build or broad gameplay Play Mode parity run.

## Battle-entry adapter moved onto inactive Battle — 2026-12-20

- Preserved `BattleEntryPresentationAdapter` component `1776070185` and moved its owner from Canvas GO `914` to inactive Battle GO `1153`. Its original Shovel `4912`, Glove `5019` and CreatePanel `5274` references are unchanged.
- `UIManager.Awake` calls extracted `ResolveBattleEntryPresentation()`, which discovers providers with `GetComponentsInChildren<MonoBehaviour>(true)` and caches the adapter while Battle is inactive. The adapter has no Awake/OnEnable/OnDisable callbacks; `OpenBattleUI` still invokes it before `BattleUI.SetActive(true)`.
- Shovel is now an internal Battle-subtree binding; Glove and CreatePanel remain external coordinator targets. The Editor fixture verifies inactive discovery, cached ownership and method invocation before Battle activation.
- Canvas field inventory remains **421 rows**. Cross-subtree matrix is now **23 directed pairs / 25 candidate edges** (down from 24/26); Canvas groups remain **28**.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0; BattleEntryPresentationMigration, UIManagerFocusOverlayMigration, ChooserPresentationMigration, ChooserPanelPresentationMigration and ShovelViewPresentationMigration passed. Evidence: `AuditReports/110-battle-entry-adapter-battle-root.md`, `AuditReports/69-battle-entry-presentation-port.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/42-scene-reference-graph.csv` and `Logs/PvZ-full-audit-2026-12-20-battle-entry.log`.
- Focused Python: Battle-entry port **7/7**, field inventory refresh **6/6**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**, GameplayUI scene **5/5**. Full Tools suite: **875/875 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS. No Player build or broad gameplay Play Mode parity run.

## QuickChatGroup delegated to MoreOption adapter — 2026-12-20

- Removed duplicate `UIManager.QuickChatGroup` reference to GO `69`; `MoreOptionPresentationAdapter.MOQuickChatPage` already owns that exact target. `SetPanel.SetQuickChatGroupActive(bool)` delegates through the existing adapter property.
- `UIManager.OpenBattleUI()` preserves the original call position between battle-entry preparation and `BattleUI.SetActive(true)`. UIManager now has five restored active serialized bindings; ChatBox/OutChatBox remain intentionally null.
- Exact inventory regeneration removes one obsolete UIManager row (421 -> **420**); cross-subtree matrix moves from 23/25 to **22/24**; Canvas groups remain **28**. See `AuditReports/111-quick-chat-group-moreoption-owner.md`.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0. `MoreOptionPresentationMigration`, `UIManagerFocusOverlayMigration`, `BattleEntryPresentationMigration`, chooser, chooser-panel and Shovel validators all passed. Editor summary: 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two existing missing serialized references, 186 persistent UnityEvents and zero unresolved event target methods.
- Focused Python: MoreOption **14/14**, SetPanel/MoreOption **7/7**, UIManager focus-overlay **5/5**, BattleEntry **7/7**, field inventory **6/6**, dependency matrix **3/3** PASS. Full Tools suite: **876/876 PASS** with `ResourceWarning` treated as an error; `compileall Tools`, `Tools/audit_static.py` and `git diff --check`: PASS. SCRIPT_MAP: 770 paths, zero missing GUID/catalog/stale rows; one known `SwampStone.cs` basename collision.
- Evidence: `AuditReports/111-quick-chat-group-moreoption-owner.md`, `AuditReports/UnityEditor/00-summary.md`, reports 40–47 and `Logs/PvZ-full-audit-2026-12-20-quickchat-moreoption-pass2.log`. No Player build or broad gameplay Play Mode parity run.
## BattleUI and LastStandBtn delegated to inactive Battle adapter ? 2026-12-20

- Preserved `BattleEntryPresentationAdapter` component `1776070185` on inactive Battle GO `1153`; added only its `lastStandButton` binding to original GO `1022`. Its `BattleRoot` property returns its own GameObject. Existing Shovel `4912`, Glove `5019` and CreatePanel `5274` references are unchanged.
- Extended `IBattleEntryPresentation` with `BattleRoot` and `LastStandButton`. `UIManager.BattleUI` and `UIManager.LastStandBtn` are read-only compatibility properties backed by the cached provider. The old serialized fields were removed from UIManager component `5764`; existing runtime reads and activation order are unchanged.
- `UIManager.Awake` discovers the adapter with `GetComponentsInChildren<MonoBehaviour>(true)`, so it resolves while Battle is inactive. The adapter has no Awake/OnEnable/OnDisable callbacks. LastStandBtn remains activeSelf=true/inactiveInHierarchy at startup and retains its one persistent `UIManager.StartLastStand` callback.
- Exact scene delta: remove `BattleUI: {fileID: 1153}` and `LastStandBtn: {fileID: 1022}` from UIManager; add `lastStandButton: {fileID: 1022}` to the adapter. No scene objects/components/events were recreated. `.gitattributes` pins `*.unity` to LF.
- UIManager now has three serialized view bindings: SetPanel `6204`, chatInput `2015389941`, OpenChatButton GO `539`; ChatBox/OutChatBox remain null. Canvas inventory **419 rows**; matrix **22 pairs / 22 edges**; Canvas groups 28. Remaining CanvasRoot->Battle edge is LVStartEffect's active registry lifecycle.
- Exact graph **13,217 rows / 9,299 scene-object edges / 3,914 asset refs**; component index **5,161 rows / 1,636 GameObjects / 5,158 components**. SCRIPT_MAP **770 paths**, no missing GUID/catalog/stale rows, one known SwampStone basename collision.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit code 0, read-only. Full Python Tools suite **878/878 PASS**; focused BattleEntry **7/7**, UIManager focus **5/5**, MoreOption **14/14**, inventory **6/6**, matrix **3/3**, SCRIPT_MAP **11/11**, read-only guard **2/2**. `compileall Tools`, static audit, report regeneration and `git diff --check`: PASS.
- Evidence: `AuditReports/112-battle-ui-root-properties.md`, `AuditReports/40-canvas-script-field-dependency-audit.csv`, `AuditReports/41-canvas-cross-subtree-dependency-summary.csv`, `AuditReports/42-scene-reference-graph.csv`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/UnityEditor/00-summary.md` and `Logs/PvZ-full-audit-2026-12-20-battle-root-properties-readonly-final.log`. No Player build or broad gameplay Play Mode parity run.
## UIManager null chat bindings removed ? 2026-12-20

- Removed UIManager `ChatBox` and `OutChatBox` serialized fields because both were null in `GameplayUI.unity`; removed only their no-op `SetActive` branches and the two null YAML keys from component `5764`.
- Preserved the actual Chatbox GO `310`, OutChatView GO `771`, their child hierarchies, ChatTextGroup/OutChatTextGroup providers, adapters and message delivery. `chatInput` and `OpenChatButton` remain live bindings pending separate lifecycle/ownership review.
- Updated the ChatInput, ChatTextHistory, OutChat and UIManager focus-overlay source/scene validators and regression tests to enforce absence of dead fields.
- Full Tools suite **879/879 PASS** with ResourceWarning as error; `compileall Tools`, static audit, inventory/dependency/script-map generation and `git diff --check` PASS. Unity 2022.3.62f3 full ProjectAuditRunner exit code 0; read-only summary regenerated, 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents and 0 unresolved event methods.
- Latest evidence: `Logs/PvZ-full-audit-2026-12-20-null-chat-fields-removed-readonly.log`, `AuditReports/UnityEditor/00-summary.md`, `AuditReports/112-battle-ui-root-properties.md`. No Player build or broad gameplay Play Mode parity run.
## UIManager.ChatInput singleton resolution ? 2026-12-20

- Removed the serialized UIManager `chatInput` binding and replaced it with `private ChatInput chatInput => ChatInput.Instance`. ChatInput owns its singleton lifecycle in Awake/OnDestroy; UIManager first consumes it after Awake, and no external `UIManager.Instance.chatInput` consumer existed. Keyboard, focus, slash-open and send callsites remain unchanged.
- Kept ChatInput component `2015389941`, its adapter `196579842`, and original InputField `2015389942` intact. UIManager now has only two serialized bindings: SetPanel and OpenChatButton.
- Canvas inventory **418 rows**; exact graph **13,216 rows / 9,298 scene-object edges**; cross-subtree matrix **21 pairs / 21 edges**; Canvas groups 28. SCRIPT_MAP 770 paths, no missing GUID/catalog/stale rows, one known SwampStone basename collision.
- Full Python Tools suite **879/879 PASS** with ResourceWarning as error; `compileall Tools`, static audit, inventory/dependency/script-map generation and `git diff --check` PASS. Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0, read-only, 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents, 0 unresolved event methods.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-chatinput-singleton-owner-final-readonly.log`, `AuditReports/112-battle-ui-root-properties.md`, reports 40?47 and `AuditReports/UnityEditor/00-summary.md`. No Player build or broad gameplay Play Mode parity run.
## OpenChatBtn local visibility owner ? 2026-12-20

- Added `IOpenChatButtonPresentation` and `OpenChatButtonPresentationAdapter` component `196580121` to original OpenChatBtn GO `539`. The adapter has no serialized fields or lifecycle callbacks; its `SetVisible` toggles its own GameObject.
- UIManager discovers the provider through `GetComponentsInChildren<MonoBehaviour>(true)` and delegates the same `gameManager != null && gameManager.isAndroid` gate in Start. GameManager sets `isAndroid` in Awake, before Start.
- Removed UIManager's serialized `OpenChatButton` field and YAML pointer. Preserved Button component `173571582` and its single persistent callback to UIManager component `5764`, `OpenChatBtn`. UIManager now retains only SetPanel `6204` as a serialized view binding.
- Canvas inventory **417 rows**; exact graph **13,217 rows / 9,298 scene-object edges**; component index **5,162 rows / 1,636 GameObjects / 5,159 components**; cross-subtree matrix **20 pairs / 20 edges**; Canvas groups 28. SCRIPT_MAP 773 paths, no missing GUID/catalog/stale rows, one known SwampStone basename collision.
- Full Python Tools suite **884/884 PASS** with ResourceWarning as error; `compileall Tools`, static audit, inventory/dependency/script-map generation and `git diff --check` PASS. Direct OpenChatButton validator PASS. Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0, read-only, 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents, 0 unresolved event methods.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-openchatbutton-local-owner-final-readonly.log`, `Logs/OpenChatButtonPresentationMigration-2026-12-20-pass2.log`, `AuditReports/112-battle-ui-root-properties.md`, reports 40?47, `Assets/SCRIPT_MAP.csv`, `AuditReports/UnityEditor/00-summary.md`. No Player build or broad gameplay Play Mode parity run.
## SetPanel runtime discovery ? 2026-12-20

- Removed the last UIManager serialized view binding `SetPanel: {fileID: 6204}`. UIManager resolves the original inactive SetPanel controller through `GetComponentsInChildren<SetPanel>(true)` in Awake and exposes `public SetPanel SetPanel => setPanelOwner` for existing read callsites.
- Original SetPanel component `6204` on inactive GO `1375`, same-object adapter `196579859`, 11 view targets, retained state and 31 persistent events remain unchanged. SeedBank settings context continues to bind through the public property; updated Editor fixture verifies both UIManager-first and SeedBank-first initialization orders without direct field assignment.
- UIManager now has **zero serialized view bindings**. Canvas inventory **416 rows**; exact graph **13,216 rows / 9,297 scene-object edges**; component index **5,162 rows / 1,636 GameObjects / 5,159 components**; cross-subtree matrix **19 pairs / 19 edges**; Canvas groups 28. SCRIPT_MAP 773 paths, no missing GUID/catalog/stale rows, one known SwampStone basename collision.
- Full Python Tools suite **885/885 PASS** with ResourceWarning as error; `compileall Tools`, static audit, inventory/dependency/script-map generation and `git diff --check` PASS. Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0, read-only; SetPanel, SeedBank settings-context, OpenChatButton and UIManager focus validators PASS; 0 Missing Scripts, 2 existing missing serialized references, 186 persistent UnityEvents, 0 unresolved event methods.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-setpanel-runtime-owner-final-readonly.log`, `Logs/SetPanelSeedBankSettingsContextMigration-2026-12-20-runtime-owner.log`, `AuditReports/112-battle-ui-root-properties.md`, reports 40?47, `Assets/SCRIPT_MAP.csv`, `AuditReports/UnityEditor/00-summary.md`. No Player build or broad gameplay Play Mode parity run.
## Remaining Canvas dependency review ? 2026-12-20

- Reviewed all **19 remaining cross-subtree pairs / 19 edges** after UIManager reached zero serialized view bindings. No additional safe mechanical moves were identified.
- Canvas-root adapters intentionally remain active for registry/lifecycle reasons: LVStartEffect and BattlePlayerList must register while their Battle targets are inactive; MultiplayerCode `OnEnable` hides CodeButton and would self-disable if moved there; MultiplayerConnectionForms coordinates four independently shown/hidden forms.
- BattleEntry retains its intentional Glove/CreatePanel callouts in the validated Shovel ? Glove ? CreatePanel order. SetPanelViewAdapter retains its separate FrameDisplay overlay reference to preserve same-object SetPanel view ownership and existing hierarchy.
- Any further reduction requires redesigning registry lifetimes or splitting the four-form coordinator, not moving serialized pointers by hierarchy alone. Rationale recorded in `SCENE_REBUILD_DEPENDENCY_MATRIX.md` and `AuditReports/112-battle-ui-root-properties.md`.
## GlobalEffectStateService ownership checkpoint ? 2026-12-20

- Reconciled the remaining local documentation/test wording with the already-applied scene split: `GlobalEffectStateService` is a separate active root in `Assets/Scenes/GameplayWorld.unity`, not a component on `Managers`. Exact scene identities: owner GO `468067431`, service component `468067432`, script GUID `08b56b4999cf41fab7d9a445cb7c8209`; the component retains its serialized `PlantManager` `5452` and `ZombieManager` `5453` bindings. `Managers` GO `597` contains the six gameplay components and no `GlobalEffectStateService`.
- Updated only the service's ownership summary and the matching source-regression assertion; no gameplay behavior or serialized scene data changed.
- Fresh focused tests: GlobalEffectStateRegistry **7/7**, global-effect service report **1/1**, ManagersGameplayWorld migration **9/9** PASS. Full Tools suite **885/885 PASS** with `ResourceWarning` treated as an error; `compileall Tools`, `audit_static.py`, scene dependency report generation and `git diff --check` PASS.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0, read-only; it invoked `GlobalEffectStateServiceMigration.ValidateCurrentProject()` and all registered validators, inspected 13 scenes/250 prefabs, found 0 Missing Scripts and 2 previously documented missing serialized object references. The logged JSON parse error at `MyTool.TryParseJson` is the intentional corrupt-backup recovery fixture in `ProfileStorageServiceMigration`, followed by successful backup recovery; not a project compilation failure. Licensing client emitted an unavailable-token warning; audit completed.
- Evidence: `Logs/PvZ-full-audit-2026-12-20-global-effect-world-owner-readonly.log`, `AuditReports/UnityEditor/00-summary.md`, `AuditReports/60-global-effect-state-service-ownership.csv`, `Assets/Scenes/GameplayWorld.unity`, and `Tools/test_global_effect_state_registry.py`. No Player build or broad gameplay Play Mode parity run.
