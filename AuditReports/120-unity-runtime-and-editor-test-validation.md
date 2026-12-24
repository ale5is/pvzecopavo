# Unity runtime and Editor test validation — 2026-12-24

## Environment and isolation

- Unity Editor: **2022.3.62f3**; Windows batchmode with `-nographics`.
- Runtime tests ran in the disposable `pvzecopavo-runtime-sandbox-20261223` project with `companyName=PavoAuditSandbox`, `productName=CanvasReadiness`, no `custom` directory and no user profile directories. The only project-local save file created was the permitted `saves/Setting.smf`.
- Its mutable Unity Library caches were isolated from the source checkout. The source checkout's four modified save/config files were never included in the sandbox or staged.

## Results

| Test run | Result | Evidence |
|---|---:|---|
| `GameplayPlacementCombatSmokeTest.RealLevelCanPlacePeashooterFirePeaDamageZombieAndReturnProjectileToPool` | **1/1 PASS** | `UnityTestResults/2026-12-24/GameplayPlacementCombat-1of1.xml` |
| `GameplayPlacementCombatSmokeTest.RealLevelCompletesConsecutiveWavesAndTriggersConfiguredBigWave` | **1/1 PASS** | `UnityTestResults/2026-12-24/NaturalNineWaveSettlement-1of1.xml` |
| `SceneRuntimeReadinessSmokeTest.BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry` | **1/1 PASS** | `UnityTestResults/2026-12-24/SceneRuntimeReadiness-1of1.xml` |
| All EditMode tests (all Editor test fixtures discovered by Unity) | **39/39 PASS, 0 failed, 0 skipped** | `UnityTestResults/2026-12-24/AllEditMode-39of39.xml` |
| `LanNetworkSmokeArchitectureMigrationTests.TwoProcessLanSmokePreservesPersistenceAndDtlsBoundaries` | **1/1 PASS** | `UnityTestResults/2026-12-24/LanNetworkSmokeArchitecture-1of1.xml` |

The complete suite includes 15 fixtures: ChatTextHistory (1), GameplayPlacementCombat (3), LAN options (13), reconnect credentials (10), OutChat (1), and 10 single/two-test migration/registry fixtures. All passed.

## Runtime coverage established

- Boot -> `level0` -> additive startup completed; `FrontendCatalogSceneBootstrap.IsReady` and `GameManager.IsStartupReady` became true. All required additive scenes remained loaded: CoreServices, WorldRuntime, GameplayWorld, GameplayEffects, CameraPresentation, GameplayUI, FrontendCatalog, Multiplayer and WorldLighting.
- Canvas infrastructure and visible InputField geometry assertions passed for Boot and GameplayUI. `CameraPresentation` had its camera, AudioListener, weather and volume providers registered and ready.
- Real level 10014 entered Fighting and spawned its first production wave. The combat smoke verified Peashooter placement, moving Pea damage, projectile return/reacquisition, and Cabbagepult, Repeater, SnowPea, SnowRepeater, Melonpult, Wintermelonpult, GatlingPea, SplitPea, Threepeater, Cornpult, butter and kernel paths. Zombie death, exact-instance pool reuse and state reset passed.
- The combat smoke exercised defeat presentation, restart confirmation/reload, GameWin reset, award continuation and next-level load.
- The new wave-progression smoke confirmed the real easy-mode level 10014 configuration: nine waves, big-wave indices 5 and 8. It completed all nine production waves through `ZombieBase.DirectDead` -> `ZombieManager.CheckAllZombieDeadForLV` -> `AllZombieDeadAction`, confirmed both big-wave counter/state transitions, advanced to `CurrLVWave=9`, set `LvSpawnisOver`, and spawned the final Almanac `Booty` reward retained in `OnlyBooty`. For the final settlement only, the last test zombie is moved to a valid map grid so the production reward-position check can succeed.
- Plant/projectile/zombie pool ownership/reset checks passed. ChatTextHistory, OutChat, LAN option parsing, reconnect credential storage, duplicate NGO manager guards, presentation migrations and rolling-nut registry tests passed in the 39-test suite.
- Static level-wave configuration safety audit: **130 LV definitions**, 119 normal wave schedules and 11 explicit special-mode exceptions; all 143 difficulty wave counts end on a configured big wave, and no later map row is shorter than the primary wave row. Two longer, unreachable trailing rows are documented without changing balance data; see `AuditReports/121-level-wave-configuration-audit.md`.

## Limits and follow-up

- The nine-wave test is a controlled scheduler/callback test: it kills each wave's spawned zombies through the real death path to advance the scheduler. It verifies both big-wave transitions and final reward settlement, but does **not** simulate natural plant combat across all nine waves or collect the reward. The separate combat smoke verifies real plant placement, projectiles, damage and zombie death on the first production wave.
- The existing combat smoke exercises the first production wave, then drives the real defeat/restart and victory/award continuation methods. Fully organic loss/win battles remain open.
- `-nographics` verifies logic and geometry assertions, not rendered pixels or GPU output. Unity emits the expected null-GfxDevice/reflection-probe and missing AudioListener warnings in batchmode; the dedicated readiness test confirmed the production CameraPresentation AudioListener exists. A visible Editor/Player run is still required for visual verification.
- Android/GLES2 hardware validation remains pending.
- Unity Services authentication logs an unavailable-token/sign-in warning in this isolated offline run; it did not fail the gameplay or 39-test suite.
- The isolated test run created no user profile directories and did not touch the source checkout's `saves` files.
