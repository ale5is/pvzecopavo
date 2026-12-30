# Scene runtime readiness smoke test

## Current status (2026-12-18)

- Result: **NOT REVALIDATED after the 2026-12-18 service-owner split**. The current test now covers all 11 enabled Build Settings scenes and asserts the CoreServices NormalSprite singleton, WorldRuntime LvItemManager singleton, GameplayWorld GlobalEffectStateRegistry, camera weather provider, GameplayUI adapters and GameplayEffects Hammer root.
- The new disposable sandbox run did not reach Play Mode. During Boot scene deserialization, the copied project reported MissingScript components for GameManager, SwfManager and BootLoader; AssetDatabase.LoadAssetAtPath for BootLoader returned a MonoScript whose GetClass() was null. This is treated as a sandbox import/assembly-resolution failure, not a gameplay PASS.
- Live-project ProjectAuditRunner validation reports zero Missing Scripts in the scene inventory and validates all 11 enabled scenes, but this does not substitute for Play Mode.

## Historical result (2026-12-17, before service-owner split)

- Result: **PASS** (1/1 EditMode UnityTest, entering and exiting Play Mode; Unity 2022.3.62f3 / Test Framework 1.1.33).
- Execution: disposable project copy pvzecopavo-runtime-sandbox; companyName=PavoAuditSandbox, productName=CanvasReadiness. Original saves/ and custom/ were not copied. GameManager.SavePath resolved inside the sandbox and lastSavePath remained empty; no profile was loaded or written.
- Startup: Boot -> level0 Single transition completed; CoreServices, WorldRuntime, GameplayWorld, FrontendCatalog, Multiplayer and WorldLighting loaded additively; FrontendCatalogSceneBootstrap.IsReady and GameManager.IsStartupReady became true. GameManager persisted in DontDestroyOnLoad; AudioManager, MapManager and CobCannonTarget were available.
- Boot Canvas: Screen Space Overlay, active CanvasScaler and GraphicRaycaster; runtime pixelRect=640x480, scaleFactor=0.3333333, root localScale/lossyScale=(0.33,0.33,0.33). The active loader Graphic had non-degenerate world-corner bounds 640x480.
- level0 HUD Canvas: same runtime pixelRect=640x480, scaleFactor=0.3333333, root localScale/lossyScale=(0.33,0.33,0.33). ChooseSaveUI had non-degenerate bounds 640.3333x363.1667.
- Historical conclusion: the serialized (0,0,0) root scale is overridden by the Screen Space Canvas/CanvasScaler at runtime; it did not collapse either Canvas in that pre-split Editor Play Mode run. Keep serialized scene values unchanged.
- Limitation: this historical check covered the old six-scene additive layout and 640x480 geometry. It is not evidence of current 11-scene runtime parity or pixel parity at common display resolutions. No Player build was run.

Raw historical Unity Test Framework result: SceneRuntimeReadinessSmokeTest.xml in this folder.