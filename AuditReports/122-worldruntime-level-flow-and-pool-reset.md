# Real two-yard level, first wave and pooled reset ? 2026-12-20

## Changes verified

- `SceneRuntimeReadinessSmokeTest` now starts level `10014` through `LVManager.StartGame(null, 10014)` with a temporary in-memory `UserSave`. The isolated sandbox keeps `lastSavePath` empty, so the test does not create or modify a user profile.
- The smoke waits for `levelReady`, then verifies that both configured maps and their grids exist in `WorldRuntime`.
- `CameraControl.SetPosition` focuses the first map; `GoOtherYard(1)` moves focus to the second map and updates the camera's vertical position. The test returns focus to the first map before starting the run.
- `StartRunLv` executes the production camera-return transition. The test invokes `LVStartEFOver`, the same callback used by the start-effect Animation Event, and verifies `GameIsStart` and `LVState.Fighting`.
- The test accelerates only the in-memory setup timer, waits for the first real wave, and checks that each spawned zombie is parented beneath `ZombieManager.RuntimeObjectsRoot` in `GameplayWorld`.
- After the fight starts, reset must clear the map registry, camera/focus references, zombie registry, and pooled runtime object. Because Unity defers `Destroy`, the smoke waits up to two seconds for the `PoolObj` root to become Unity-null before asserting cleanup.
- Updated the Editor migration validator and two static Python tests to assert the current scene-aware pooling contract (`ParentToScene`, scene migration before activation, and `AttachToRuntimeRoot`) rather than obsolete direct `SetParent` source strings.

## Verification

- Unity 2022.3.62f3 EditMode integration smoke: **1/1 PASS** (`TestResults/startgame-pool-release.xml` in the disposable sandbox).
- Full `ProjectAuditRunner.RunBatch`: **completed PASS** after the validator update. `GameplayManagersInspectorMigration.ValidateCurrentProject` explicitly reports PASS.
- Unity project inventory: 774 MonoScripts, 250/250 prefabs, 13/13 scenes; 0 missing scripts; 2 pre-existing documented missing serialized references; 427 AnimationEvents with 0 unresolved method names; 186 persistent UnityEvents with 0 unresolved targets. Strict round-trip for all 28 network DTOs: 0 failures.
- Python unittest discovery: **894/894 PASS**, with `ResourceWarning` treated as an error.
- `compileall Tools`: **PASS**. The two affected ownership/pooling modules: **8/8 PASS**.

## Remaining limits

This verifies the real level-start path, two-map camera transition, first wave, and reset. It does **not** yet prove a complete match through victory/defeat, interactive seed-card placement and projectile hit behaviour, every transient effect, UI-triggered restart, multiplayer host/client flows, a fresh Player build, or a device run. The Animation Event callback is invoked directly by the smoke rather than by visually playing the Animator.
