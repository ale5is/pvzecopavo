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
