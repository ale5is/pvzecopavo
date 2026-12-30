# WorldRuntime: escena propietaria de objetos pooled — 2026-12-20

## Hallazgo

La primera oleada del nivel real 10014 confirmó que los zombis se parentaban bajo `Managers/RuntimeObjects`, pero los objetos instanciados desde prefabs/pool podían conservar la escena activa de creación (`level0`). La escena propietaria correcta para esos objetos no es `WorldRuntime`: el hierarchy audit del smoke muestra que `PlantManager`, `ZombieManager`, `LVManager` y el contenedor compartido `RuntimeObjects` pertenecen a `GameplayWorld`. En cambio, `MapManager` y las raíces de mapa pertenecen a `WorldRuntime`.

La prueba ahora compara cada objeto con la escena de su propio manager/root, no con la escena de `MapManager`.

## Corrección

- `PoolManager.GetObj(prefab, activeParent)` llama `ParentToScene` antes de `SetActive(true)`, de modo que `OnEnable` ya ve el objeto en la escena propietaria correcta.
- `ParentToScene` separa primero los objetos que aún están bajo `PoolObj`, conserva su pose mundial, los mueve con `SceneManager.MoveGameObjectToScene` y luego los parenta al contenedor runtime.
- `PoolManager.AttachToRuntimeRoot` utiliza la misma ruta para objetos instanciados por otros sistemas.
- `PlantManager.GetNewPlant`, los caminos pooled de `ZombieManager` y el efecto `ZombieOutGround` solicitan instancias con `GetRuntimeObj`.
- Los usos generales de `GetObj(prefab)` sin un padre runtime explícito mantienen su comportamiento anterior.

## Verificación

- Unity 2022.3.62f3 EditMode smoke: **1/1 PASS** (`TestResults/runtime-scene-ownership-final.xml`).
- Comprueba que un efecto pooled queda en la escena `GameplayWorld` propietaria de `RuntimeObjects` antes de activarse.
- Arranca `LVManager.StartGame(null, 10014)`, llega a `Fighting`, genera la primera oleada real y verifica que cada zombi es hijo del `RuntimeObjectsRoot` y pertenece a la misma escena que `ZombieManager`.
- Conserva la comprobación separada de que las raíces de `FrontYard` y `BackYard` pertenecen a `WorldRuntime`.
- El reset destruye mapas, limpia foco, pool y registro de zombis.

## Límites

No se ha ejecutado todavía colocación real de plantas en grids, daño/muerte de zombis, oleadas posteriores hasta victoria/derrota, ni una build Player posterior. La prueba confirma el primer spawn y su ownership de escena, no una partida completa.
