# FpsDisplay Text view extraction — 2026-12-19

## Ownership change

`FpsDisplay` no longer holds its private runtime `fpsText` reference. Its same-object `FpsDisplayViewAdapter` implements `IFpsDisplayView`, resolves the existing `Text` with `GetComponent<Text>()`, caches it and owns text writes. The controller retains `Start`, `Update`, interval accumulation, frame counting, `Time.deltaTime` / `Time.timeScale` calculation, formatting and the existing warning when Text is missing. The adapter has no lifecycle callbacks or serialized fields.

There is one `FpsDisplay` instance, in `GameplayUI/Canvas/FrameDisplay`, with no prefab instances or external runtime callers. No persistent UnityEvent or AnimationEvent targets it. The controller's FPS calculation and lifecycle behavior remain in the controller.

## Preserved scene identities

| Object | Original fileID | New fileID |
|---|---:|---:|
| `Canvas/FrameDisplay` GameObject | `954` | unchanged |
| `FpsDisplay` controller | `5801` | unchanged |
| Original same-object `Text` | `5802` | unchanged |
| `FpsDisplayViewAdapter` | — | `196580120` |

`Tools/migrate_fps_display_view.py` adds the adapter deterministically, checks the controller/Text/owner identities and fileID uniqueness, and is idempotent. Its writer uses a same-directory temporary file, flush/fsync, byte verification and `os.replace`; failure injection confirms the original scene survives a failed replacement.

## Validation

- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. `FpsDisplayViewMigration.ValidateCurrentProject` logged PASS after checking the controller's FPS calculation and missing-Text warning contract, same-object Text binding, text writes, missing-Text no-op behavior, exact scene identities, saved YAML and scene close/reopen. `SeedCChangePagePresentationMigration` and `UIPlantCardNCViewMigration` also passed in the same run.
- Full Python Tools suite: **861/861 PASS**, with `ResourceWarning` treated as an error. The default validation modes of `Tools/migrate_fps_display_view.py` and `Tools/migrate_ui_plant_card_nc_view.py`, `compileall Tools` and `git diff --check`: PASS.
- Unity inventory: **768 MonoScripts, 250 prefabs, 13 scenes**, **0 Missing Scripts**, **2 pre-existing missing SWF references**, **186 persistent UnityEvents**, and **0 unresolved UnityEvent target methods**.
- SCRIPT_MAP: **768 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. Canvas field inventory remains **423 rows**.
- Exact scene graph: **13,211 rows / 9,294 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: **5,160** rows; `GameplayUI`: **3,652** components.

No Player build or gameplay Play Mode parity run was performed. Evidence: `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, `Assets/SCRIPT_MAP.csv`, and the successful full Unity log in ignored local `Logs/PvZ-full-audit-2026-12-19-fpsdisplay.log`.
