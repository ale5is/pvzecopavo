# GameplayWorld: primera oleada y ownership de zombis — 2026-12-20

## Alcance

Extiende la prueba de `LVManager.StartGame` hasta el primer ciclo de combate. Se mantiene el nivel real 10014 (`FrontYard` + `BackYard`) y se acelera solo el temporizador inicial de preparación para no esperar los 12–16 segundos configurados por el nivel.

## Flujo probado

- Después de que `StartRunLv` completa el retorno de cámara, el test establece `LV.Instance.SetupTime = Vector2.zero` únicamente en memoria de prueba.
- Ejecuta `LVStartEFOver`, alcanza `LVState.Fighting` y deja que `RunLv` programe la primera oleada por su ruta normal (`AutoStartNextWave` / `NextWave`).
- Espera un máximo de 12 segundos y exige que `ZombieManager.GetZombieNum()` sea mayor que cero.
- Para cada zombi de la oleada, verifica que existe, es hijo de `ZombieManager.RuntimeObjectsRoot` y pertenece a la escena `GameplayWorld` (la escena propietaria de `ZombieManager` y `RuntimeObjects`).
- Reinicia mediante `LVManager.ResetScence` y verifica que el registro de zombis queda vacío, además de los mapas y el foco de cámara ya comprobados.

## Verificación

- Unity 2022.3.62f3 EditMode, smoke completo: **1/1 PASS** (`TestResults/first-wave-runtime-red.xml` es el nombre histórico del resultado final, cuyo XML indica `Passed=1`, `Failed=0`).
- La prueba cubre Boot, nueve escenas aditivas, `LV10014`, `LVManager.StartGame`, `StartRunLv`, `LVState.Fighting`, primera oleada, ownership de zombis y reset.
- El perfil de prueba continúa siendo solo memoria; no se activa un `lastSavePath` ni se crean carpetas de perfiles.

## Límites

Se confirma el primer spawn, no el vaciado completo de oleadas ni el resultado final de la partida. No se han validado todavía colocación real de plantas/semillas, muerte de zombis, progresión de varias oleadas, victoria/derrota, reinicio desde UI, red multicliente, inspección visual Player ni builds posteriores.
