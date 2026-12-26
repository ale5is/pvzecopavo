# PlayerManager root extraction ? 2026-12-20

## Decision and evidence

`PlayerManager` was the only member of the previous six-component `Managers` root that could be separated without changing its public contract or scene object dependencies:

- 143 `PlayerManager.Instance` callsite lines across 25 runtime scripts; no callsite reads `PlayerManager.transform` or `.gameObject`.
- No serialized inbound scene references to its original component fileID `5451`; zero persistent UnityEvent targets; no AnimationEvent method-name overlap.
- Its only manager singleton dependency is `LV.Instance` (20 references). The five remaining manager systems have stronger internal links, especially `LVManager` ? `LV` (153), `ZombieManager` (31), `SkyManager` (22), `PlantManager` (10) and `PlayerManager` (10), so they remain co-located.
- `PlayerManagerSeedBankPresentationMigration` already verifies the SeedBank context binds/unbinds correctly in either Awake order.

## Scene result

- New root: `PlayerManager` GO `613636323`, Transform `613636325`, component `613636324`, GUID `1d2db03a7c38d7976cf46ea1cb8019e9`.
- Original component `5451` removed from Managers GO `597`; its serialized values preserved exactly: `IsDebug: 0`, `Coins: []`, `GetSunUp: 0`, `NormalSunUp: 0`.
- Managers now retains PlantManager `5452`, ZombieManager `5453`, LV `5455`, LVManager `5454`, SkyManager `5456` and Transform `1765`.
- No script callsites or PlayerManager production behavior changed.

## Validation

- RED: new scene ownership regression test failed before migration because the dedicated PlayerManager root did not exist. Migration ran through Unity 2022.3.62f3 and logged `ManagersServiceOwnershipSplitMigration: PASS`.
- Focused tests: GameplayWorld root allowlist 6/6, Managers migration 9/9, service ownership split 5/5. Full Tools suite **887/887 PASS** with `ResourceWarning` treated as an error; `compileall Tools`, static audit, scene dependency report generation and `git diff --check` PASS.
- Full Tools suite was 886/886 PASS before the final additional GameplayWorld allowlist test; final full-suite count is to be recorded after rerun.
- Current exact graph: 12 nonempty scenes, 36 root GameObjects, 1,637 scene GameObjects, 13,217 graph rows, 9,298 scene-object edges, 3,915 asset references, 39 root-dependency groups and 3 cross-root pairs/11 edges; no cross-scene serialized object references.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: exit 0, read-only. `GameplayWorldSceneMigration: PASS`; `ManagersServiceOwnershipSplitMigration: PASS`; 13 scenes/250 prefabs inspected; 0 Missing Scripts; 2 previously documented missing serialized object references.
- Updated `SceneRuntimeReadinessSmokeTest` to assert that `PlayerManager.Instance` resolves to the component on the dedicated root. Not executed because the test intentionally refuses to run outside a disposable sandbox. Only 0.19 GB remained free on C: and no other filesystem volume was available, so no sandbox was created and the main `Library` cache/assets were retained. No Player build or broad Play Mode parity test was run.

## Exact reports

`AuditReports/42-scene-reference-graph.csv`, `AuditReports/45-scene-object-reference-edges.csv`, `AuditReports/46-scene-root-dependency-summary.csv`, `AuditReports/47-canvas-subtree-exact-dependency-summary.csv`, `Logs/PlayerManagerOwnershipMigration-2026-12-20.log`, and `Logs/PvZ-full-audit-2026-12-20-player-manager-owner-readonly.log`.
