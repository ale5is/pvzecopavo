# Global-effect icon view adapter extraction — 2026-12-19

## Ownership boundary

`GobalEffManager` remains the existing state-change subscriber, singleton compatibility facade and public effect query/refresh API. Its six serialized `Image` references moved to `GlobalEffectViewAdapter` on the same `Canvas/Battle/EffPanel` GameObject. The controller now resolves `IGlobalEffectView` from its own components and reads the six images through a read-only interface; it no longer serializes the icon list.

## Exact serialized scene evidence

- Original EffPanel GameObject `231` and `GobalEffManager` component `5086` remain unchanged.
- New same-object `GlobalEffectViewAdapter` component `196579864` owns the six original Image targets: `GobalEffIcon1` `1596335093`, `GobalEffIcon2` `1857098537`, `GobalEffIcon3` `1948989190`, `GobalEffIcon4` `4600`, `GobalEffIcon5` `1196264698`, and `GobalEffIcon6` `1170117393`.
- All six references remain in the original EffPanel subtree. No image GameObject, Image component, sprite, color, alpha, enabled state, raycast setting, layout, transform, or sibling ordering was changed.
- `GobalEffManager` retains its `Instance`, `IGlobalEffectPresentation` contract, registry `StateChanged` subscription/unsubscription, and public `IsHaveThisEff`, `RefreshEffect`, and `RefreshPresentation` methods. No external script reads `EffImages`; no persistent UnityEvent targets this component.
- Updated the existing `GlobalEffectStateServiceMigration` validator and preview fixture to read the six serialized references from `GlobalEffectViewAdapter.effImages`. The ownership report generator now attributes the six image edges to the adapter rather than the controller.

## Validation

- `GlobalEffectViewMigration` is registered in `ProjectAuditRunner`. Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**. The new validator confirmed all six exact targets, activeSelf/inactive-in-hierarchy state, adapter lifecycle neutrality, icon clearing and GameplayUI save/close/reopen. The existing GlobalEffectStateService validation also completed in the same full run.
- Focused global-effect Python tests: **15/15 PASS** after the Canvas inventory ownership assertion was added. Full Python Tools suite: **790/790 PASS** with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Unity inventory: 13 scenes, 250 prefabs, 738 MonoScripts, zero Missing Scripts; two documented original `FTRuntime.SwfClip` references remain unresolved. The only compiler warning remains the existing unused local in `ZombieManager.cs:1635` (CS0219).
- SCRIPT_MAP: **738 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows. Refreshed Canvas field inventory: 423 rows; all six image references now belong to `GlobalEffectViewAdapter`, with no stale `GobalEffManager.EffImages` rows.
- Exact graph: **12,917 rows / 9,147 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/00-summary.md`, `AuditReports/UnityEditor/GlobalEffectView-validation.log`, and `AuditReports/60-global-effect-state-service-ownership.csv`.
