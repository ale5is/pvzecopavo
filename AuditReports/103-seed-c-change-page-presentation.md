# SeedCChangePage light view extraction — 2026-12-19

## Ownership change

`SeedCChangePage` no longer owns or resolves the `Light` child Image. The same-object `SeedCChangePageViewAdapter` implements `ISeedCChangePageView`, lazily resolves the existing direct child named `Light`, and owns the visibility operation by setting that Image Transform's local scale to zero or one. Missing `Light` or missing Image still fails immediately with a clear `MissingComponentException`.

The controller retains all EventSystem interfaces and callbacks, `BtnType`, page navigation, last-card loading and click audio. `Awake` hides the light, pointer enter shows it, and pointer exit hides it. `BtnType` behavior remains: `1` advances the page, `2` goes back, `4` loads the last card, and `3` keeps its existing no-op click branch while still playing the button sound. The adapter has no lifecycle callbacks and no serialized fields.

## Preserved scene identities

All eight instances are in `GameplayUI`; there are no prefab instances. The original controller IDs, `BtnType` values and Light Image component IDs remain unchanged.

| Owner GameObject | Controller | New adapter | BtnType | Original Light Image |
|---:|---:|---:|---:|---:|
| `55` | `4926` | `196579883` | 1 | `4076` |
| `391` | `5233` | `196579884` | 4 | `1205973256` |
| `410` | `5252` | `196579885` | 3 | `4667` |
| `413` | `5256` | `196579886` | 2 | `777725841` |
| `784` | `5637` | `196579887` | 1 | `4043` |
| `1206` | `6044` | `196579888` | 4 | `50094361` |
| `1305` | `6127` | `196579889` | 2 | `4389` |
| `1475` | `6303` | `196579890` | 3 | `672094692` |

All eight owners retain their original direct child named `Light` and its Image. No persistent UnityEvent or AnimationEvent targets the pointer callbacks. No gameplay click dispatch or audio code moved into the adapter.

## Validation

- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. The registered `SeedCChangePagePresentationMigration.ValidateCurrentProject` fixture verifies the lazy Light binding, initial hidden state, pointer enter/exit scale behavior, missing-Light fail-fast behavior, all eight scene identities, all `BtnType` values, original Image IDs, saved YAML and scene close/reopen. The log contains `[SeedCChangePagePresentationMigration] PASS`.
- Focused SeedCChangePage tests: **4/4 PASS**. Full Python Tools suite: **850/850 PASS**, with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Unity inventory: **762 MonoScripts, 250 prefabs, 13 scenes**, **0 Missing Scripts**, **2 previously documented missing SWF references**, **186 persistent UnityEvents**, and **0 unresolved UnityEvent target methods**.
- SCRIPT_MAP: **762 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. Canvas field inventory remains **423 rows**.
- Exact scene graph: **12,969 rows / 9,173 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: **5,039** rows; `GameplayUI`: **3,531** components.

The next candidate identified is `UIPlantCardNC`: 120 scene instances have null serialized `cardImage` and `needText` references, but its gameplay caller surface is broader. Any follow-up should keep the view extraction narrow and preserve the controller API and `OwnerSprite` compatibility. No Player build or gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, `Assets/SCRIPT_MAP.csv`, and the successful full Unity log in the ignored local `Logs/` folder.
