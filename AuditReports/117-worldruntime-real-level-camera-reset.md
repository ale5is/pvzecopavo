# WorldRuntime: nivel real, cambio de cámara y limpieza del foco — 2026-12-20

## Alcance

Continuación de la migración aditiva `GameplayWorld` / `WorldRuntime`. Esta pasada verifica una definición de nivel existente con dos mapas, navegación de cámara entre ellos y cleanup de mapas/efectos pooled al reiniciar.

## Evidencia de flujo real

- El smoke test arranca desde `Boot`, carga `level0` y espera la preparación de las nueve escenas aditivas.
- `LV.LoadLV(10014, isEasy: false, onlyInfo: false, isRun: true)` ejecuta la definición real del nivel 10014, configurada con `FrontYard` y `BackYard`.
- Se comprueba que los dos mapas se crean con grids no vacíos y que ambos GameObjects pertenecen a `WorldRuntime`, no a la escena activa `level0`.
- `CameraControl.SetPosition` enfoca el primer mapa; `CameraControl.GoOtherYard(1)` cambia la posición vertical y el foco al segundo mapa.
- Se devuelve un efecto a `PoolManager` y se verifica que queda inactivo bajo `PoolObj`; el reset debe destruir el objeto pooled y su raíz.
- Tras `LVManager.ResetScence`, se comprueba la destrucción de ambos mapas, el vaciado del registro y la eliminación de las referencias administradas de cámara/foco.

## Bug encontrado y corrección

La prueba roja mostró que `MapManager.ResetScence` destruía los mapas pero dejaba `CameraControl.CurrMap` apuntando al wrapper administrado de un `MapBase` destruido. `MapFocusRegistry.FocusedMap` podía conservar el mismo objeto obsoleto. La comparación Unity `map == null` ocultaba el problema porque usa la semántica fake-null de Unity.

Corrección:

- `CameraControl.ClearMapFocus()` detiene movimiento/shake y asigna `CurrMap = null`, lo que también limpia `MapFocusRegistry` mediante el setter existente.
- `MapManager.ResetScence()` detecta si el mapa enfocado pertenece al conjunto que va a destruir; limpia el foco antes de destruirlo. Si no hay `CameraControl`, limpia directamente el registry.
- La prueba usa `ReferenceEquals` para detectar referencias administradas obsoletas y no confundirlas con el operador `==` de Unity.

## Verificación

- Unity 2022.3.62f3, EditMode `SceneRuntimeReadinessSmokeTest.BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry`: **1/1 PASS** después de la corrección.
- Prueba roja previa: **FAIL** en la aserción `ReferenceEquals(cameraControl.CurrMap, null)`, demostrando el bug antes del arreglo.
- La misma prueba verde valida dos mapas, grids, ownership `WorldRuntime`, cambio de cámara, cleanup de mapas, estado de foco y destrucción del pool.
- Suite Python completa: **898/898 PASS** con `ResourceWarning` como error; `compileall Tools` y `git diff --check`: PASS. Incluye dos regresiones nuevas para la limpieza del foco de cámara.

## Límites

Esto valida la carga real de la definición y creación de su mundo, no el ciclo completo `LVManager.StartGame` hasta combate ni una partida ganada/perdida. Tampoco sustituye la inspección visual en Player/dispositivo, las pruebas de red con dos Players o la validación de builds posteriores a este cambio.
