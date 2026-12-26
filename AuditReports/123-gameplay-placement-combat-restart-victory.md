# Real plant placement, projectile combat, defeat restart and victory continuation

Date: 2026-12-20
Unity: 2022.3.62f3
Source commit: `dedbaebc` (`test: cover plant placement and projectile combat`)

## Regression scope

`Assets/Editor/GameplayPlacementCombatSmokeTest.cs` runs only in EditMode and refuses to execute outside the disposable `PavoAuditSandbox/CanvasReadiness` project. It opens the real Boot/level0 additive scene set, uses a temporary in-memory `UserSave`, and verifies that the profile path remains empty.

The test starts real level `10014`, verifies both yard maps and their grids, starts the fight through `StartRunLv` and the `LVStartEFOver` callback, accelerates only the test's `SetupTime`, and waits for the first production wave to spawn a real hostile zombie.

## Plant placement and projectile hit

- It creates the configured Peashooter prefab with `PlantManager.GetNewPlant`, chooses a legal grass grid in the target zombie's lane, and passes the candidate through `PlantPlacementRules.CanPlaceOnGrid`.
- It executes the production `SeedBank.CheckPlant` and `SeedBank.PlantConfirm` transaction. The test verifies the plant/grid bidirectional references, PlantManager registry and `RuntimeObjects` ownership.
- The test exposed a real null dereference in `PlantBase.Hp`: the setter unconditionally called `CreatePanel.Instance.ChangeHp` even when the optional editor/presentation panel was not loaded in the extracted additive gameplay scene set. `PlantBase.Hp` now guards the optional `CreatePanel` before notifying it; HP initialization and damage continue without requiring that panel.
- It wakes/thaws the Peashooter through its existing gameplay methods, calls `PeaShooter.SpecialAnimEvent1`, and verifies a new active pooled `Pea` in the map's owning scene and the target lane.
- It invokes the production `BulletBase.OnTriggerEnter2D` callback against the hostile zombie collider. The observed HP transition is **270 -> 250**. The projectile is inactive again after the hit, confirming pool return.
- `ZombieBase.DirectDead` removes the zombie from `ZombieManager` and returns it to its configured pool. `LVManager.ZombieGameOver` displays the real `OverPanel`.

## Defeat restart and victory continuation

- `OverPanel.AnimtionOver` routes to `LVManager.OverPanelEvent`, which displays the production `LogPanel` confirmation.
- The test invokes `LogPanel.Confirm`, the same handler wired to the UI confirmation button. Its registered callback closes the dialog and calls `ReStartGame`; the test waits for `levelReady`, checks both maps are recreated and verifies the defeat panel is hidden.
- It selects the actual first map-series stone through `SelectMap.TrySelectSeries`, checks the real series count and then calls `LVManager.GameWin(null)`. The game resets maps and zombies and registers the production continuation callback on `AwardScence`.
- The test invokes that registered `UnityAction` directly and verifies the next adventure level becomes ready with both maps recreated. It then runs `ResetScence` and verifies plant, zombie and map registries are clean.

## Results

- Focused gameplay regression: **1/1 PASS** (`TestResults/gameplay-placement-combat-victory-ui-final4.xml` in the sandbox).
- Full Unity EditMode suite: **4/4 PASS** (`TestResults/all-editmode-final2.xml` in the sandbox): ChatText history, plant/combat/restart/victory, OutChat inactive-parent delivery and scene/runtime readiness.
- Python Tools: **903/903 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS.
- `ProjectAuditRunner.RunBatch`: exit code 0. Inventory: 775 MonoScripts, 250/250 prefabs, 13/13 scenes, 0 Missing Scripts, 2 pre-existing documented missing serialized references, 427 AnimationEvents with 0 unresolved method names and 186 persistent UnityEvents with 0 unresolved targets. Detailed summary: sandbox `AuditReports/UnityEditor/00-summary.md`; log: `Logs/project-audit-plant-combat-final.log`.
- Windows x64 Player: Succeeded, 0 errors, 2 warnings. Android Player: Succeeded, 0 errors, 16 warnings. Exact package details and hashes are recorded in `BUILD_VALIDATION.md`.

## Limits not claimed as passed

- The test invokes `LVStartEFOver` and `BulletBase.OnTriggerEnter2D` directly; it does not play the Animator visually or simulate a physics-frame collision.
- `LogPanel.Confirm` and the `AwardScence` continuation delegate are invoked directly. The test validates the real registered callbacks and state transitions, not physical mouse/touch input or visual animation timing.
- It covers one Peashooter/Pea/zombie combination and the first production wave, not every plant/projectile/zombie family or a complete multi-wave playthrough.
- No visual Windows Player acceptance, connected Android device run, or two-Player LAN/Relay session was available. Successful builds do not prove those runtime gates.
