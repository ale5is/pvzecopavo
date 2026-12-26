# WorldRuntime: StartGame hasta Fighting — 2026-12-20

## Alcance

Ampliación del smoke de arranque aditivo para cubrir el orquestador real `LVManager.StartGame`, no solo `LV.LoadLV` directo. Se utiliza el nivel normal 10014 (`FrontYard` + `BackYard`) y un `UserSave` temporal creado únicamente en memoria.

## Flujo ejercitado

1. Se instala un `UserSave` temporal (`WorldRuntimeSmoke`, 6 slots) en `GameManager.LocalPlayerSave`. `lastSavePath` permanece vacío y no se crea ni modifica ningún perfil en disco.
2. Se invoca `LVManager.StartGame(null, 10014)` por la API de producción.
3. Se espera el flag interno `levelReady` con timeout; el método debe completar `StartLv`, crear los dos mapas, preparar BattleUI/FlagMeter/SeedBank y finalizar `TryFinalizeLevelStart`.
4. Se verifica que el juego queda en `LVState.Start` (selección/preparación), con ambos mapas y grids válidos en `WorldRuntime`, pero aún sin `GameIsStart`.
5. Se invoca `StartRunLv`; se espera que la transición de cámara de producción termine en X = -3.5.
6. Se invoca `LVStartEFOver`, el callback que llama el evento de animación `LVStartEF.LVStartShowOver`, y se verifica `GameIsStart == true` y `LVState.Fighting`.
7. Se ejecuta `LVManager.ResetScence`; se verifica que desaparecen los mapas y las referencias de foco de cámara/registry. Se restaura el perfil temporal y los flags del test.

## Verificación

- Unity 2022.3.62f3 EditMode: `SceneRuntimeReadinessSmokeTest.BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry` **1/1 PASS** con el flujo completo añadido.
- El smoke también conserva las verificaciones anteriores: `level0` activa, escenas aditivas listas, dos mapas creados, transición `GoOtherYard`, cleanup de mapas, pool `PoolObj` y limpieza de foco administrado.
- No se escribió perfil: `lastSavePath` se mantuvo vacío y el perfil sintético existió solo en memoria. El sandbox solo admite `Setting.smf` (ajustes generales), y rechaza cualquier subdirectorio de perfil u otro archivo bajo `saves`.

## Límites

La prueba ejecuta la ruta de `StartGame` hasta `LVState.Fighting`, pero llama directamente al callback `LVStartEFOver` que normalmente dispara el Animation Event; no valida la temporización/renderizado visual de la animación en un Player. Tampoco simula combate completo, victoria/derrota, reinicio desde el menú, ni una sesión LAN/Relay con varios clientes. El smoke no sustituye la prueba visual manual ni builds posteriores a estos cambios.
