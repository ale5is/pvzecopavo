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

1. Ejecutar Play Mode host LAN/Relay + cliente remoto para reconexión, chat, loopback, rate limits, FrozenEvolution, placement, mapas múltiples y PvP; comprobar que el replay se rechaza y que el fallo RNG no consume el token anterior.
2. Extraer una validación pura de `LoadLVBag` y ejecutarla antes de que `StartGame` cierre selectores, active HUD, cambie `levelStarting` o arranque coroutines; ahora parte de la validación ocurre dentro de `StartLv`, después de mutaciones de UI/estado.
3. Decidir/documentar compatibilidad de `AuthProtocolVersion`: el servidor acepta versión 0 para conexión normal legacy, pero exige versión 1 para reconexión. El cliente nuevo envía versión 1.
4. Cerrar seguridad de LAN directa: el transporte directo sigue sin cifrado autenticado; Password y ReconnectToken viajan en mensajes personalizados. Relay usa DTLS. No capturar secretos ni declarar LAN segura hasta resolverlo.
5. Completar migración Windows: excluir reparse points/junctions, deduplicar el manifiesto de conflictos, ofrecer recuperación explícita, bloquear/posponer lectura y escritura si la copia falla y probar múltiples instancias/interrupción bajo `Program Files`. La copia actual es atómica por archivo, pero la migración de árbol es síncrona y no tiene marcador de finalización.
6. Recuperar los dos clips SWF originales o su fuente verificable; no asignar atlas ni crear placeholders.
7. Validar Renderer2D/TMP/GLES2 visualmente en Play Mode y en dispositivo; ejecutar el build Android completo del juego (el probe no lo sustituye).
8. Completar la migración de escenas por ownership; los informes identifican 29 raíces, 134 subárboles directos de Canvas, 21 cruces entre raíces y 12 cruces Canvas. Todavía no se movieron objetos ni se dividieron escenas.
9. Revisar los seis Animator states con motion vacío y los 38 candidatos de coste por frame; medir rendimiento con Profiler antes de optimizar.
10. Revisar diff completo y mantener los artefactos de `AuditReports` y logs fuera del commit salvo decisión expresa. No hacer commit/push/merge.

No se ha hecho commit ni push de estos cambios en este estado.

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
- `Tools/test_windows_save_migration.py`: 11/11 PASS. La ejecución real bajo `Program Files`, ACL restringidas, interrupción de proceso y dos instancias Player todavía requiere Windows Player/runtime; la prueba fuente no sustituye esa validación.
- La lógica de filesystem se extrajo de `GameManager` a `LegacyWindowsStorageMigrator`, sin dependencia de Unity. El Editor ejecutó seis fixtures con filesystem temporal real: copia saves/custom preservando origen, conflicto + manifest idempotente, migración incompleta + retry, temporal huérfano por interrupción, lock exclusivo y junction real rechazada; 6 PASS, 0 fallos, 0 skips. El binario bajo `Program Files`/ACL y dos procesos Player completos sigue pendiente.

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
