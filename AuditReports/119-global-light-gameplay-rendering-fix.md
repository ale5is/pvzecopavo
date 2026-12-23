# Gameplay sprite lighting correction — 2026-12-22

## Root cause

- The additive `WorldLighting` scene's active `GobalLight` root (GO `1484`, `Light2D` component `718916993`) was serialized as `m_LightType: 3` (`Point`), not `Global` (`4`). Its point-light geometry was centered around `(-20, -20)` with an approximately one-unit radius, so most of the gameplay world received no 2D illumination.
- The affected content correctly retained its existing lit materials: the FrontYard tree, Pea and Kernal projectile renderers, and the three SpriteRenderers in `HeadDropEF.prefab` use `Universal Render Pipeline/2D/Sprite-Lit-Default`. The main light's sorting-layer list already covered the gameplay layers; the defect was the light type, not missing material references or missing sorting-layer IDs.
- The actual detached zombie-head effect is `HeadDropEF` (called by `ZombieBase.DropHead`), not the separate `ZombieHeadParticle` prefab. Its three head-part renderers also use the original Sprite-Lit material.

## Fix

- Changed only the `GobalLight` component's serialized `m_LightType` from `3` to `4` (`Light2D.LightType.Global`). The other point lights, light color/intensity controls, sorting layers, materials, sprites, prefab hierarchies and gameplay code remain unchanged.
- Strengthened `WorldLightingSceneMigration.ValidateCurrentProject` to reject a non-Global main Light2D, and extended `Tools/test_global_light_context.py` to enforce both the serialized type and the Editor validator guard.

## Validation

- Focused Python contract: **9/9 PASS**.
- Full Python Tools suite (`python -m unittest discover -s Tools -p 'test_*.py'`): **989/989 PASS** (64.895 s).
- `python -m compileall -q Tools`: PASS; `git diff --check`: PASS.
- Unity 2022.3.62f3 `WorldLightingSceneMigration.ValidateCurrentProject`: **PASS**, exit code 0.
- GitHub push workflows for commit `4188a376`: static full-project audit **success** (run #346; both jobs passed), including the Python asset audit and deterministic credential-store tests.
- Isolated Windows Player runtime probe (sandbox-only `PavoLightTest` identity): log reported `activeGlobalLight=True; type=Global; intensity=1.00`. The original `ProjectilePea`, `Cornpult_kernal` and `HeadDropEF` sprites all rendered using their original `Sprite-Lit-Default` shader and appeared colored in the captured Player frame. The first-level gameplay capture also showed the house-side tree and zombies with their textures restored.
- Final clean Windows x64 Player build, after removing the temporary runtime probe and restoring the sandbox `ProjectSettings.asset` from the repository: **Succeeded**, 0 errors, 2 BuildSummary warnings, **350,529,277 bytes**. The final build contains no probe script or probe scene object.

## Validation boundary

- Full Unity `ProjectAuditRunner.RunBatch`: **completed successfully**, exit code 0. It traversed 13 scenes, 250 prefabs and 805 MonoScripts; the `GlobalLightContextMigration` and `ShovelViewPresentationMigration` checks both passed. The run was read-only.
- The Player runtime smoke used an isolated test identity and a temporary probe that was removed before the clean build. No Android/GLES2 device validation is claimed.
- GitHub Unity Editor workflow run #190 completed its license check, but skipped the remote Unity asset-audit job because the `UNITY_LICENSE` secret is unavailable. The local Unity full audit above is the completed Editor validation.
- Evidence remains in the ignored local sandbox `C:\Users\Administrator\Downloads\trabajo\pvzecopavo-runtime-sandbox-20261220\Logs\`: `GlobalLightFix_Aventura_20261223.png`, `HeadDropProbe_Objects_20261223.png`, `PlayerHeadDropProbe_20261223.log`, `WorldLightingValidator_20261223.log` and `BuildWindows_CleanGlobalLight_20261223.log`.

No PR merge was performed.
