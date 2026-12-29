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
- `FrontendCatalog` conserva cinco roots que siguen teniendo responsabilidades de gameplay/servicios (incluidos logros y recompensas); por eso todavia permanece en el gate obligatorio. No se declara aun toda la UI opcional como lazy.
- Se actualizo el mapa de 1.315 fileIDs para reflejar el GUID destino de `StartScenes` en `FrontendStart`; se mantuvieron los IDs locales y las 1.657 referencias serializadas verificadas.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: **exit 0**. `FrontendOptionalScenesMigration`, `StoreGoodsCatalogMigration` y `StartSceneManagerPresentationMigration` PASS; cero fallos de migracion del catalogo y cero Missing Scripts. El resumen conserva dos referencias serializadas conocidas sin resolver; no se atribuyen a esta extraccion.
- Build Settings contiene 14 escenas: Boot, level0 y 12 escenas aditivas/frontend. El smoke PlayMode de arranque se actualizo para comprobar el nuevo conjunto, pero todavia debe ejecutarse en un sandbox aislado. No se genero un APK nuevo despues de esta extraccion.

## Estado final actualizado — 29-12-2026: FrontendCustom diferido

- `CustomScence` se extrajo de `FrontendCatalog` a `FrontendCustom`. El boton principal `CustomBtn` (BtnType 1) carga la escena aditivamente, espera un frame para que termine `CustomScence.Start` y abre el panel; BtnType 2 vuelve al menu y descarga la escena. `CustomScence.Instance` se limpia en `OnDestroy`.
- `CustomContentPanelsMigration` ahora valida `CustomScence` en `FrontendCustom`; los paneles `CustomMapPanel` y `CustomLevelPanel` siguen registrados desde el Canvas de `GameplayUI`, sin duplicar esos paneles.
- `FrontendCatalog` conserva cuatro roots: `AcvmentScence`, `AwardScene`, `MoregameScene` y `Mailbox_table`. Sigue siendo requerida por ahora; no se declara terminada la carga diferida total.
- El mapa de 1.315 objetos conserva los fileIDs locales y ahora dirige los GUID de `StartScenes`, `AlmanacScence`, `StoreScence` y `CustomScence` a sus escenas finales. Se mantienen verificadas 1.657 referencias serializadas.
- Unity 2022.3.62f3: `FrontendOptionalScenesMigration.RunBatch` y `ProjectAuditRunner.RunBatch` terminaron con exit 0. El resumen local inspecciono 17 escenas y 960 componentes de las escenas frontend; 0 Missing Scripts y 0 fallos de migracion.
- Build Settings contiene 15 escenas (Boot, level0 y 13 escenas aditivas/runtime/frontend). El smoke PlayMode sigue pendiente de un sandbox aislado.
- GitHub `PvZ static full-project audit` run #556: success; las regresiones de migracion, animadores, ChooseSave y grafo de escenas pasaron. El job Unity remoto se omite por falta de `UNITY_LICENSE`; la auditoria Unity indicada arriba fue local.
- No se genero APK: C: tenia 25.65 GiB libres, por debajo del umbral de 30 GiB. El workflow Android de fallback necesita licencia; usar el bridge de build autorizado o liberar espacio antes de un build local.
- Para pruebas PvZ se mantiene exclusivamente `PavoPvZ_API22_ARMv7_Isolated` en `emulator-5558`: imagen de datos propia de 2 GiB (`userdata-qemu.img`), `/data` con 1.8 GiB libres, Android API 22 y ABI `armeabi-v7a`. No se uso ni se mezclo el almacenamiento de Minecraft/Crash. El AVD esta limpio, aun sin APK PvZ instalado. `hw.ramSize=2048` es la configuracion solicitada; no se certifica que el guest exponga los 2 GiB completos.
## CI confirmation after FrontendCustom split — 29-12-2026

- Commit `5641b25f` is pushed to `refactor/architecture-audit`; local HEAD and origin are equal.
- GitHub static full-project audit run #556: **success**. `test_frontend_catalog_migration.py` passed 9 tests, `test_frontend_animator_culling.py` passed 3 tests, and `test_generate_scene_dependency_reports.py` passed 4 tests; the remaining static regression scripts also passed.
- GitHub Unity Editor asset audit run #320 completed with its Unity audit job skipped because repository secret `UNITY_LICENSE` is unavailable. The successful Unity validation is the local `ProjectAuditRunner.RunBatch` run recorded above.