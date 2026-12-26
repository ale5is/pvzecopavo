# UIPlantCardNC view extraction — 2026-12-19

## Ownership change

`UIPlantCardNC` no longer stores the private serialized `cardImage` and `needText` fields. Its same-object `UIPlantCardNCViewAdapter` implements `IUIPlantCardNCView` and owns the visual bindings and writes. It preserves the original fallback order exactly: `GetComponent<Image>()` for the card root and `GetComponentInChildren<Text>(true)` for the first descendant Text, including inactive children. Missing Image/Text retains the original null-guard behavior.

The controller retains gameplay state and public compatibility APIs: `OwnerSprite`, `IsChoosed`, `IsUnLock`, `ClickThis`, `OnPointerDown`, `BindSeedBankContext`, `UnbindSeedBankContext`, `CardAnimationRegistry`, `NeedNum`, card types and all selection/context behavior. It still computes FreeDay cost text and decides when the placeholder sprite is applied. The adapter has no lifecycle callbacks or serialized fields.

## Scene migration and preserved data

All **120** `UIPlantCardNC` components are in `GameplayUI`; none are in prefabs. Before migration, every `cardImage` and `needText` serialized reference was `{fileID: 0}`. Those null fields were removed and 120 same-object adapters were added with deterministic IDs `196580000`–`196580119`, assigned by sorted controller fileID. Each adapter resolves the same root Image and first descendant Text that the old Awake fallback selected.

The three non-null serialized `OwnerSprite` references were preserved exactly:

| Owner GameObject | Sprite GUID | Local fileID |
|---:|---|---:|
| `583` | `3c2b8ee5fc0293149824d588b03825a4` | `21300000` |
| `1017` | `5a34f962a8e220445beaf62ca494e986` | `21300000` |
| `1089` | `8f0ca6207fff3d547818057a1d60a970` | `21300000` |

`OwnerSprite` remains public because Almanac, card animation, slot machine, plant card, level display, vase and other gameplay/UI consumers still read it. `Tools/migrate_ui_plant_card_nc_view.py` performs the scene migration deterministically, refuses non-null legacy view references or fileID collisions, verifies those three sprite references and is idempotent. Its writer uses a same-directory temporary file, flush/fsync, byte verification and `os.replace`; failure injection confirms the original scene survives a failed replacement.

The Editor fixtures that create `UIPlantCardNC` now attach `UIPlantCardNCViewAdapter` first: `UIPlantCardNCSeedBankContextMigration`, `SeedBankAuxiliaryPresentationMigration` and `ChooserPanelPresentationMigration`.

## Validation

- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. `UIPlantCardNCViewMigration.ValidateCurrentProject` logged PASS after verifying source/API contracts, inactive Text fallback, OwnerSprite capture, ordinary cost and deterministic FreeDay override, unlocked/selected/locked visual transitions, missing-Image and missing-Text null guards, missing/duplicate view-provider exceptions, all 120 scene adapters, all three serialized OwnerSprite references, saved YAML and scene close/reopen. The same run also passed `SeedCChangePagePresentationMigration` and `FpsDisplayViewMigration`.
- Full Python Tools suite: **862/862 PASS**, with `ResourceWarning` treated as an error. Focused UIPlantCardNC tests: **6/6 PASS**. The migration script's default validation mode, `compileall Tools` and `git diff --check`: PASS.
- Unity inventory: **768 MonoScripts, 250 prefabs, 13 scenes**, **0 Missing Scripts**, **2 pre-existing missing SWF references**, **186 persistent UnityEvents**, and **0 unresolved UnityEvent target methods**.
- SCRIPT_MAP: **768 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. Canvas field inventory remains **423 rows**.
- Exact scene graph: **13,211 rows / 9,294 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: **5,160** rows; `GameplayUI`: **3,652** components.

No Player build or gameplay Play Mode parity run was performed. Evidence: `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, `Assets/SCRIPT_MAP.csv`, and the successful full Unity log in ignored local `Logs/PvZ-full-audit-2026-12-19-final-pass.log`.
