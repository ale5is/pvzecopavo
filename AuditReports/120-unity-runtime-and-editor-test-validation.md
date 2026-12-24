# Unity runtime and Editor test validation — 2026-12-24

## Environment and isolation

- Unity Editor: **2022.3.62f3**; Windows batchmode with `-nographics`.
- The runtime tests ran in `pvzecopavo-runtime-sandbox-20261223`, a disposable project copy with `companyName=PavoAuditSandbox`, `productName=CanvasReadiness`, no `custom` directory and no user profile directories. The only file created in its `saves` root was the permitted `Setting.smf`.
- Its Unity `Library` was separated from the checkout: mutable build/cache directories were copied; immutable package-cache files were hard-linked. This avoided the previous Bee/ILPP stalls caused by sharing mutable artifacts. The source checkout's four modified save/config files were never included in the sandbox or staged.

## Results

| Test run | Result | Evidence |
|---|---:|---|
| `GameplayPlacementCombatSmokeTest.RealLevelCanPlacePeashooterFirePeaDamageZombieAndReturnProjectileToPool` | **1/1 PASS** | `UnityTestResults/2026-12-24/GameplayPlacementCombat-1of1.xml` |
| `SceneRuntimeReadinessSmokeTest.BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry` | **1/1 PASS** | `UnityTestResults/2026-12-24/SceneRuntimeReadiness-1of1.xml` |
| All EditMode tests (all Editor test fixtures discovered by Unity) | **38/38 PASS, 0 failed, 0 skipped** | `UnityTestResults/2026-12-24/AllEditMode-38of38.xml` |
| `LanNetworkSmokeArchitectureMigrationTests.TwoProcessLanSmokePreservesPersistenceAndDtlsBoundaries` after adding the missing `Tools` folder to the sandbox | **1/1 PASS** | `UnityTestResults/2026-12-24/LanNetworkSmokeArchitecture-1of1.xml` |

The initial broad run had one environmental failure because the disposable copy omitted the repository's root `Tools` folder, which the LAN architecture audit reads. After copying the real `Tools` folder into the sandbox, the isolated test passed and the complete 38-test rerun passed. This was a sandbox packaging omission, not a source-code defect.

## Runtime coverage established

- Boot -> `level0` -> additive startup completed; `FrontendCatalogSceneBootstrap.IsReady` and `GameManager.IsStartupReady` became true. All required additive scenes remained loaded: CoreServices, WorldRuntime, GameplayWorld, GameplayEffects, CameraPresentation, GameplayUI, FrontendCatalog, Multiplayer and WorldLighting.
- Canvas infrastructure and visible InputField geometry assertions passed for Boot and GameplayUI. `CameraPresentation` had its camera, AudioListener, weather and volume providers registered and ready.
- Real level 10014 entered Fighting and spawned its first production wave. The combat smoke verified Peashooter placement, moving Pea damage, projectile return/reacquisition, and the tested Cabbagepult, Repeater, SnowPea, SnowRepeater, Melonpult, Wintermelonpult, GatlingPea, SplitPea, Threepeater, Cornpult, butter and kernel paths. Zombie death, exact-instance pool reuse and state reset passed.
- The smoke then exercised the defeat presentation, restart confirmation/reload, GameWin reset, award continuation and next-level load.
- Plant, projectile, zombie and pooled effect ownership/reset checks passed. ChatTextHistory, OutChat, LAN option parsing, reconnect credential storage, duplicate NGO manager guards, presentation migrations and rolling-nut registry tests also passed in the complete 38-test run.

## Limits and follow-up

- The gameplay smoke waits for the **first** production wave. It then drives defeat/restart and victory/award continuation through their real methods/callbacks; it does **not** yet play multiple later waves naturally to completion. Later-wave scheduling and a fully organic loss/win battle remain open.
- `-nographics` means canvas geometry and logic assertions are verified, not pixel output or GPU rendering. Unity logged expected null-GfxDevice/reflection-probe and missing AudioListener warnings during portions of the combat smoke; the dedicated readiness test confirmed the production CameraPresentation AudioListener exists. A visible Editor/Player run is still required for visual verification.
- Android/GLES2 hardware validation remains pending.
- The isolated test run produced no user profile directories and did not touch the source checkout's `saves` files.
