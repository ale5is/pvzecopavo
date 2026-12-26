# GameplayWorld / WorldRuntime: transitorios compartidos y de mapa — 2026-12-20

## Alcance

Después de corregir el ownership de instancias pooled de plantas y zombis, se extendió la misma regla a otros objetos transitorios: los efectos compartidos pertenecen a `GameplayWorld/RuntimeObjects`; los proyectiles, el granizo y las partículas de mapa pertenecen al `MapBase` en `WorldRuntime`.

## Correcciones

- `PoolManager.GetObj(prefab, activeParent)` ahora es una sobrecarga pública explícita. Antes de activar la instancia, mueve el GameObject raíz a la escena de `activeParent` (desanclándolo primero si venía de `PoolObj`) y después lo parenta.
- `PoolManager.AttachToMapRoot` permite aplicar la misma regla a instancias ya inicializadas; `BulletBase.BaseInit` lo usa con `CurrMap`.
- `FallHail.CreateInit` y sus partículas de impacto quedan en la escena del mapa.
- `Melt`, `Splash`, partículas de plantas y monedas usan `AttachToRuntimeRoot` / `GetRuntimeObj`, por lo que quedan bajo el contenedor compartido que se limpia con el nivel.
- `LvItemManager` obtiene jarrones bajo su transform/escena propietaria, granizo bajo el mapa, `Melt` y monedas bajo `RuntimeObjects`.
- `VaseParticle` se crea bajo el mapa correspondiente (con fallback al runtime root si el grid/mapa ya no existe).

## Verificación

- Unity 2022.3.62f3 EditMode smoke: **1/1 PASS** (`TestResults/runtime-scene-ownership-final.xml`). La ruta inicia `LV10014`, llega a `Fighting`, genera la primera oleada y verifica que los zombis pertenecen a `GameplayWorld/ZombieManager.RuntimeObjectsRoot`; los mapas siguen en `WorldRuntime`.
- El mismo smoke comprueba que un objeto obtenido con `GetRuntimeObj` está en la escena propietaria de `RuntimeObjects` antes de su uso y que el reset destruye zombis, mapas y pool.
- Suite Python completa: **903/903 PASS** con `ResourceWarning` como error; `compileall Tools` y `git diff --check`: PASS.

## Límites

No se ha validado aún una colocación completa de planta con input/UI, todos los proyectiles concretos en cada mapa, todos los efectos de jarrón/granizo en runtime, progresión de oleadas hasta victoria/derrota, ni build Player/dispositivo posterior.
