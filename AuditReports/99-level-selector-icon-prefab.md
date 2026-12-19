# LevelSelector MapInfoIcon prefab ownership — 2026-12-19

## Ownership change

The existing same-object `LevelSelectorPresentationAdapter` now owns the `MapInfoIcon` prefab reference. `LevelSelector.IconPrefab` remains a public writable compatibility property backed by lazy `ILevelSelectorPresentation` discovery, so pre-Awake callers still read and assign the original prefab. `CreateMapIcons` now asks the presentation adapter to create an icon from the map sprite; the adapter instantiates its own `iconPrefab`.

| Binding | Original asset identity | New owner |
|---|---|---|
| `IconPrefab` | `Assets/GameObject/MapInfoIcon.prefab`, GUID `09d34825c25c90148a9d70dfca0f1995`, local ID `1709254077376921` | `LevelSelectorPresentationAdapter.iconPrefab` |

The original `Canvas/LevelSelect` GameObject `753`, `LevelSelector` component `5607`, and adapter component `196579850` are unchanged. The nine existing adapter-owned view references remain exact. `DisPlay1`–`DisPlay4` remain on `LevelSelector` because they reference interactive `LevelDisPlay` subcontrollers rather than passive presentation assets; `IsEasy` and selection/gameplay state also remain on the controller.

## Validation

- Focused Unity `LevelSelectorPresentationMigration.ValidateCurrentProject`: PASS. It verifies pre-Awake compatibility getter/setter behavior, the exact MapInfoIcon prefab GUID/path/local ID, all nine previous view targets, absence of serialized `IconPrefab` on the controller, and saved-scene close/reopen.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; the registered LevelSelector validator and all other validators completed. Full audit summary: 753 scripts, 250 prefabs, 13 scenes, zero Missing Scripts, two previously documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- Focused LevelSelector migration tests: **5/5 PASS**; IconPrefab extraction tests: **6/6 PASS**; SCRIPT_MAP tests: **11/11 PASS**; GameplayUI scene tests: **5/5 PASS**.
- Full Python Tools suite: **834/834 PASS**, with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**: one `LevelSelectorPresentationAdapter.iconPrefab` row, zero stale `LevelSelector.IconPrefab` rows, and four retained `DisPlay1`–`DisPlay4` controller references.
- Exact scene graph: **12,941 rows / 9,159 scene-object edges**, 38 root-dependency groups, three cross-root pairs / 11 edges, and 27 Canvas subtree groups. Component index: **5,025** components.
- SCRIPT_MAP: **753 C# paths**; zero missing metadata GUIDs, missing catalog rows, or stale catalog rows. The existing `SwampStone.cs` basename collision remains preserved as two distinct paths.

Unity evidence is retained in `AuditReports/UnityEditor/LevelSelectorIconPrefab-validation.log` and the full project audit summary. No Player build or LevelSelect gameplay Play Mode parity run was performed.
