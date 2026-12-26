# Windows x64 Player visual smoke — 2026-12-22

## Build and runtime evidence

- Built the current `refactor/architecture-audit` source in the isolated `pvzecopavo-runtime-sandbox-20261220` copy with Unity 2022.3.62f3 and `PavoPvZ.Editor.BuildCI.BuildWindows`.
- Build result: **Succeeded**, **0 errors**, **2 BuildSummary warnings**, output **350,526,405 bytes**. This is a validation build in the disposable copy, not a release artifact in the production checkout.
- Player initialized **Direct3D 11** on `AMD Radeon(TM) Graphics`, driver `31.0.14070.0`. Unity Services initialized. The Player log contains **0 `[UIManager]` errors**, **0 exceptions**, and no `Shader error` entries.
- Captured the main menu and the seed-selection screen. Their textures, sprites, text and UI panels rendered; no black-screen failure or broad texture loss was observed. The menu's dark silhouette background is part of its visible art. The lawn-mower prefab also has an explicit `Shadow` child using `Shadow.asset`; the dark shapes at the far-left edge are not enough evidence to classify them as a rendering defect.
- The automated interaction reached the seed selector and selected a plant card, but did not complete the transition into a full live battle. Do not treat this as a full gameplay visual certification or an Android/device test.

## Runtime defect found and fixed

- The first Player run emitted three `UIManager` provider errors for LVStartEF, battle-player roster and Relay-code presentation.
- Runtime diagnostics proved that all three adapters were serialized, enabled and on the active Canvas, but `Behaviour.isActiveAndEnabled` was still `false` while `UIManager.Awake()` ran.
- Updated the three Canvas resolvers to filter with `behaviour.enabled && behaviour.gameObject.activeInHierarchy`, which correctly recognizes these enabled providers during `Awake`. The rebuilt Player then logged **zero** `[UIManager]` errors.
- Added source-contract assertions for all three resolver paths and updated the two Editor migration validators that inspect the source contract.
- The full Editor `ProjectAuditRunner.RunBatch` initially exposed a separate pre-existing validator defect: the battle-roster validator escaped its dispatch string before passing it to a helper that escapes internally. Removed the double escape and added a regression assertion. The rerun completed with **55 PASS validators, 0 exceptions and exit code 0**.

## Automated validation

- Full Python Tools suite after the runtime resolver fix: **987/987 PASS**. Focused battle-roster test after the validator-regression assertion: **8/8 PASS**; LVStartEF **8/8 PASS**; MultiplayerCode **14/14 PASS**.
- `compileall Tools` and `git diff --check`: PASS before the final workflow/documentation additions.
- Updated `.github/workflows/pvz-static-audit.yml` to run `test_lv_start_effect_presentation_port.py` when its source/test path changes. GitHub Actions static audit run **343** for commit `0c2dba7c` completed **SUCCESS** in both jobs. Unity Editor workflow run **188** passed its license-availability check but skipped the remote Editor audit because `UNITY_LICENSE` is unavailable; the local Editor audit above did run and pass.
- No scene YAML, prefab hierarchy, component IDs, persistent UnityEvents, gameplay rules or art assets were changed. PR #4 remains Draft; no merge.

## Limits

- This validates Windows x64 startup and two UI screens on the local AMD GPU. It does **not** prove every battle animation/effect, every resolution/fullscreen mode, LAN/Relay UI, Android GLES2 rendering, or device performance is defect-free.
- The disposable sandbox contains preserved custom-content files; the guarded `SceneRuntimeReadinessSmokeTest` was not run because its safety precondition requires a sandbox with no `custom` directory. No custom content or user data was removed to bypass that guard.
