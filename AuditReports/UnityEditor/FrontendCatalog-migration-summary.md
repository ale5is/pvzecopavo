# FrontendCatalog scene migration

- Source scene: `Assets/Scenes/level0.unity`
- Target scene: `Assets/Scenes/FrontendCatalog.unity` (additive)
- Migrated roots: AcvmentScence, AlmanacScence, AwardScene, StoreScence, MoregameScene, Mailbox_table, StartScenes, CustomScence
- GameObjects/components mapped: 1315
- Persistent asset GUID/local fileIDs checked and preserved: 1315
- Transient non-persistent MeshFilter components skipped (not serialized): 3
- Non-null serialized object references verified before and after disk reload: 1657
- Old/new GlobalObjectId mapping: `FrontendCatalog-migration-map.csv`
- No prefabs or script GUIDs were moved or rewritten.
- Play Mode behavior still requires runtime validation.

## Seguimiento: separacion del menu y carga diferida de Store/Almanac (29-12-2026)

- El root `StartScenes` se extrajo de `FrontendCatalog` a `FrontendStart`; se conservaron los fileIDs locales y los seis bindings del `StartSceneManagerPresentationAdapter`. La escena nueva se agrega a Build Settings y el bootstrap la carga como requisito antes de permitir que `GameManager.InitializeStartup` continúe.
- Los roots `AlmanacScence` y `StoreScence` se extrajeron a `FrontendAlmanac` y `FrontendStore`. `Almanac.cs` y `Store.cs` solicitan carga aditiva al abrir; sus botones de salida descargan la escena correspondiente. Las 18 referencias `StoreGoods` quedaron en `FrontendStore` y el validador `StoreGoodsCatalogMigration` ahora inspecciona esa escena.
- `FrontendCatalog` conserva dos roots de servicios: `AcvmentScence` y `MoregameScene`. `Mailbox_table` se movio a `FrontendStart` junto con `StartScenes`; `AwardScene` se extrajo a `FrontendAward` y se carga al ganar un nivel. La carga diferida total del catalogo aun no esta terminada.
- Se actualizo el mapa de 1.315 fileIDs para reflejar los GUID destino de `StartScenes`, `Mailbox_table`, `AlmanacScence`, `StoreScence`, `CustomScence` y `AwardScene` en sus escenas finales; se mantuvieron los IDs locales y las 1.657 referencias serializadas verificadas. Las 50 filas de `AwardScene` apuntan a `FrontendAward` y las 56 de `Mailbox_table` a `FrontendStart`.
- `AwardScene` contiene 13 GameObjects y 37 componentes; el grafo registra 67 edges internos, cero dependencias serializadas cross-scene y ningun UnityEvent externo dirigido a ese root. El texto del premio ahora se conserva en `AwardPresentationState` y el payload `SynBooty` usa ese estado sin depender de la vista cargada.
- `Mailbox_table` contiene 13 GameObjects y 4 componentes; el grafo registra 71 edges internos, cero dependencias serializadas cross-scene y ningun UnityEvent externo. `MailboxTable.OnMouseDown` utiliza `CameraControl` y `StartSceneManager`, que permanecen disponibles en las escenas requeridas; moverlo a `FrontendStart` conserva su ciclo de vida y disponibilidad.
- `LVManager.GameWin` carga `FrontendAward` de forma aditiva, transfiere `Booty` antes de limpiar los objetos del nivel y muestra el callback de continuar cuando la escena esta lista. La carga pendiente se cancela ante una nueva carga de nivel y la escena se descarga al continuar o volver al menu.
- Unity 2022.3.62f3 `FrontendOptionalScenesMigration.RunBatch` y `ProjectAuditRunner.RunBatch`: **exit 0**; 18 escenas inspeccionadas, 960 componentes frontend, 0 Missing Scripts y 0 fallos de migracion. Se conservan dos referencias serializadas conocidas sin resolver; no se atribuyen a estas extracciones.
- Build Settings contiene 16 escenas: Boot, level0 y 14 escenas aditivas/runtime/frontend. La suite Python completa paso **1.489/1.489**; los checks enfocados de migracion (10), culling (3), grafo (4), mapa de scripts (56) y dependencias de managers (4) tambien pasaron. La ejecucion del smoke PlayMode no produjo un archivo de resultados, asi que no se afirma un PASS de PlayMode. No se genero un APK nuevo ni se hizo prueba de dispositivo.

## Estado final actualizado — 29-12-2026: FrontendCustom diferido

- `CustomScence` se extrajo de `FrontendCatalog` a `FrontendCustom`. El boton principal `CustomBtn` (BtnType 1) carga la escena aditivamente, espera un frame para que termine `CustomScence.Start` y abre el panel; BtnType 2 vuelve al menu y descarga la escena. `CustomScence.Instance` se limpia en `OnDestroy`.
- `CustomContentPanelsMigration` ahora valida `CustomScence` en `FrontendCustom`; los paneles `CustomMapPanel` y `CustomLevelPanel` siguen registrados desde el Canvas de `GameplayUI`, sin duplicar esos paneles.
- `FrontendCatalog` conserva tres roots: `AcvmentScence`, `MoregameScene` y `Mailbox_table`. Sigue siendo requerida por ahora; no se declara terminada la carga diferida total.
- El mapa de 1.315 objetos conserva los fileIDs locales y ahora dirige los GUID de `StartScenes`, `AlmanacScence`, `StoreScence`, `CustomScence` y `AwardScene` a sus escenas finales. Se mantienen verificadas 1.657 referencias serializadas.
- Unity 2022.3.62f3: `FrontendOptionalScenesMigration.RunBatch` y `ProjectAuditRunner.RunBatch` terminaron con exit 0. El resumen local inspecciono 18 escenas y 960 componentes de las escenas frontend; 0 Missing Scripts y 0 fallos de migracion.
- Build Settings contiene 16 escenas (Boot, level0 y 14 escenas aditivas/runtime/frontend). La suite Python completa termino con 1.489/1.489 PASS; el smoke PlayMode sigue pendiente porque la ejecucion por linea de comandos no genero resultados.
- GitHub `PvZ static full-project audit` run #556: success; las regresiones de migracion, animadores, ChooseSave y grafo de escenas pasaron. El job Unity remoto se omite por falta de `UNITY_LICENSE`; la auditoria Unity indicada arriba fue local.
- No se genero APK: C: tenia 25.65 GiB libres, por debajo del umbral de 30 GiB. El workflow Android de fallback necesita licencia; usar el bridge de build autorizado o liberar espacio antes de un build local.
- Para pruebas PvZ se mantiene exclusivamente `PavoPvZ_API22_ARMv7_Isolated` en `emulator-5558`: imagen de datos propia de 2 GiB (`userdata-qemu.img`), `/data` con 1.8 GiB libres, Android API 22 y ABI `armeabi-v7a`. No se uso ni se mezclo el almacenamiento de Minecraft/Crash. El AVD esta limpio, aun sin APK PvZ instalado. `hw.ramSize=2048` es la configuracion solicitada; no se certifica que el guest exponga los 2 GiB completos.
## CI confirmation after FrontendCustom split — 29-12-2026

- Commit `5641b25f` is pushed to `refactor/architecture-audit`; local HEAD and origin are equal.
- GitHub static full-project audit run #556: **success**. `test_frontend_catalog_migration.py` passed 9 tests, `test_frontend_animator_culling.py` passed 3 tests, and `test_generate_scene_dependency_reports.py` passed 4 tests; the remaining static regression scripts also passed.
- GitHub Unity Editor asset audit run #320 completed with its Unity audit job skipped because repository secret `UNITY_LICENSE` is unavailable. The successful Unity validation is the local `ProjectAuditRunner.RunBatch` run recorded above.
- Static audit refreshed to 1,071 C# scripts and 18 scenes; `Assets/SCRIPT_MAP.csv` contains 1,071 entries with zero missing meta GUIDs and zero missing/stale catalog rows. The manager code dependency report now has 518 edges, including the new lazy Award scene flow.
- GitHub `PvZ static full-project audit` run #559 completed successfully after the migration-summary wording assertion was corrected. The Unity Editor asset-audit job remains skipped because `UNITY_LICENSE` is not configured.
- AwardScene root GlobalObjectIds now resolve to `FrontendAward.unity`; local fileIDs remain unchanged. The migration map retains 1,315 rows and 1,657 verified serialized references.
- AwardScene root GlobalObjectIds now resolve to `FrontendAward.unity`; local fileIDs remain unchanged.
- Mailbox_table root GlobalObjectIds now resolve to `FrontendStart.unity`; local fileIDs remain unchanged.
