# Current scene dependency graph refresh

Date: 2026-12-14
Repository: `ale5is/pvzecopavo`
Branch at generation: `refactor/architecture-audit`
Unity: 2022.3.62f3

This report supersedes the pre-migration scene counts in `SCENE_INSTANCE_OWNERSHIP_AUDIT.md` and the pre-migration root summary. The exact Unity graph was regenerated after the `FrontendCatalog` move and again after the `NormalSpriteCatalog`, battle roster presentation, `StatsRecorder`, weather presentation, Canvas-owned SkyManager gameplay adapter and UI focus overlay migrations by `Pavo.EditorAudit.SceneOwnershipReferenceAudit.Run`; reports 45–47 were then rebuilt from that exact graph using `Tools/generate_scene_dependency_reports.py`.

## Exact graph

| Evidence | Current result |
|---|---:|
| `42-scene-reference-graph.csv` data rows (includes the missing-reference row) | 12,893 |
| Scene-object reference edges | 9,160 |
| Asset references | 3,729 |
| Built-in/non-persistent references | 3 |
| Missing references | 1 |
| `43-scene-component-fileid-index.csv` component rows | 4,973 |
| GameObjects | 1,633 |
| Missing scripts | 0 |
| `44-scene-unityevent-exact-index.csv` persistent UnityEvents | 166 |
| UnityEvent targets/methods found | 166/166 |

## Current scene composition

| Scene | Root groups | GameObjects | Components |
|---|---:|---:|---:|
| `Boot.unity` | 3 | 12 | 33 |
| `level0.unity` | 25 | 1,373 | 4,283 |
| `FrontendCatalog.unity` | 4 | 248 | 656 |
| **Total** | **32** | **1,633** | **4,973** |

`FrontendCatalog` contains exactly the four migrated roots: `AcvmentScence`, `AlmanacScence`, `AwardScene`, and `StoreScence`. The scene graph reports zero serialized reference edges crossing between any of the three scenes.

## Regenerated dependency summaries

- `45-scene-object-reference-edges.csv`: 9,160 exact scene-object edges, classified as component ownership, hierarchy, or functional serialized reference.
- `46-scene-root-dependency-summary.csv`: 53 root-to-root groups across all three scenes. The current `level0` graph has 21 directed cross-root pairs and 69 cross-root edges; all are intra-scene. The four moved roots have only internal references in `FrontendCatalog`.
- `47-canvas-subtree-exact-dependency-summary.csv`: 39 source-subtree/target-root groups, including the Boot loader Canvas. This is a complete grouping index, not the curated 17-pair/48-edge script-field subset in the rebuild matrix; BackPanel remains in the same Canvas subtree pair but is now owned by `UIFocusOverlayAdapter`.
- At the intermediate state after `NormalSpriteCatalog` extraction, `Managers` had 23 direct serialized bindings; the 75 former component asset bindings now live on `Assets/Data/NormalSpriteCatalog.asset` and are mapped in `AuditReports/UnityEditor/NormalSpriteCatalog-migration-map.csv`.
- Current state after the Canvas-owned gameplay ports adapter: `Managers` has 19 direct serialized bindings (LVManager 0, SkyManager 18, NormalSprite 1). The `Canvas` root adapters own the BattlePlayerList, weather, combined global-effect/PvP and focus-overlay bindings; reports 53–56 record them.
- `SkyManager.statsManager` was removed; the inactive StatisticsPage no longer has a direct serialized binding from `Managers`. `StatsRecorder` records directly into the current profile save, while `StatsManager` remains the UI presenter. Migration evidence is in `AuditReports/UnityEditor/StatsRecorder-migration-map.csv` and `StatsRecorder-migration-summary.md`.
- `GameManager.StatsManager` was also removed from the persistent root; its five remaining serialized bindings belong to `ChooseSave`. The StatsRecorder migration map records both removed fields and preserves all three component GlobalObjectIds.
- The concrete `SkyManager.timetable`/`Timetable.skyManager` cycle was replaced by `IWeatherPresentation` and `IWeatherStateProvider`; the only serialized bridge is `SkyManager.weatherPresentationComponent` → Canvas adapter `196579829`, which owns the same-root `Timetable` binding `6193`. Exact binding report: `54-weather-presentation-port-bindings.csv`.
- `SkyManager.gobalEffManager` and `SkyManager.pvpSelector` were moved to `Canvas/SkyManagerGameplayPortsAdapter` (component `196579830`), retaining target component fileIDs `5086` and `6292`. `SkyManager` now has one port binding; exact report: `55-sky-manager-gameplay-port-bindings.csv`.
- Six plant/zombie state queries now use `GlobalEffectStateRegistry`/`IGlobalEffectState` rather than `GobalEffManager.Instance`. `GobalEffManager` remains the state owner and UI presenter; the state data itself is not yet fully extracted.
- `UIManager.UIBackground` moved to `Canvas/UIFocusOverlayAdapter` (component `196579831`), preserving BackPanel GameObject `1243`, RectTransform `4676`, CanvasRenderer `3666`, Image `4677`, BlockSprite GUID `46eff2bfa5ff457479bd977946ae1287`, inactive state, sibling order, alpha and raycast state. The old `UIBackgroundImage` field was null and remains null as `overlayImage`. Exact report: `56-ui-focus-overlay-port-bindings.csv`.
- `SCENE_REBUILD_DEPENDENCY_MATRIX.md` continues to use the 17-pair/48-edge Canvas script-field subset from report 40. The BackPanel owner row now identifies `UIFocusOverlayAdapter.overlayRoot`; `Tools/refresh_canvas_field_inventory.py` updates that curated field row from report 42 without changing the pair/edge counts. This subset remains distinct from the broader exact reference index.

## Reproduction

1. Run Unity Editor batchmode with `-executeMethod Pavo.EditorAudit.SceneOwnershipReferenceAudit.Run` to refresh reports 42–44.
2. Run `python Tools/generate_scene_dependency_reports.py` to rebuild reports 45–47 from report 42.
3. Run `python Tools/refresh_canvas_field_inventory.py` to reconcile the curated BackPanel owner row in report 40 with the exact graph.
4. Run `python Tools/test_generate_scene_dependency_reports.py` and `python -m unittest discover -s Tools -p 'test_*.py'`.

The report generator does not modify scenes or assets; it only derives CSV summaries from the current exact Unity graph. The single missing reference remains the known `Zombie_boss.fla._Stage_` SWF clip reference in `level0`; the second global SWF issue is in the `Zombie_digger` prefab and is not part of this scene-only graph.
