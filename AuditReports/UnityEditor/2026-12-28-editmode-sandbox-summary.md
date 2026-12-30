# Isolated Unity EditMode and runtime smoke suite

- Unity: 2022.3.62f3
- Result: **55 passed / 55 total; 0 failed; 0 skipped**.
- Test run: `2026-12-29 02:13:32Z` to `02:13:44Z`; reported duration 11.811 s.
- Environment: disposable Git worktree at `PavoAuditSandbox`, `companyName=PavoAuditSandbox`, `productName=CanvasReadiness`, `PVZ_SCENE_RUNTIME_SMOKE_ROOT` set to the sandbox root. The sandbox had no `saves` or `custom` directories. The original worktree and user data were not modified; the disposable worktree was removed after copying the result XML and log.

## Runtime smoke coverage

- `SceneRuntimeReadinessSmokeTest.BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry` ? PASS.
- `GameplayPlacementCombatSmokeTest.RealLevelCanPlacePeashooterFirePeaDamageZombieAndReturnProjectileToPool` ? PASS.
- `GameplayPlacementCombatSmokeTest.RealLevelCompletesConsecutiveWavesAndTriggersConfiguredBigWave` ? PASS.
- `GameplayPlacementCombatSmokeTest.RealMowerKillsZombieThenSecondZombieTriggersDefeatAndRestart` ? PASS.
- `GameplayPlacementCombatSmokeTest.PultWindRateResetsWhenReusedProjectileIsInitializedInCalmWeather` ? PASS.
- Chat history and OutChat inactive-parent presentation smoke tests ? PASS.

## Log observations

- No C# compile errors, `Compilation failed`, `AssertionException`, or `NullReferenceException` were found in the log.
- 54 shader fallback warnings across 20 unique shader names were logged during import/initialization. The corresponding URP and Shader Graph fallback shader source files exist in the package cache. They did not fail the suite; verify actual shader inclusion/behavior in the eventual Philips TV build.

Evidence: `2026-12-28-editmode-sandbox-results.xml` and `2026-12-28-editmode-sandbox.log`.
