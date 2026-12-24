# Natural defeat and lawn-mower audit — 2026-12-24

## Production defeat path

- The normal zombie defeat condition is inside `ZombieBase.Move`: after refreshing `CurrGrid` from `MapManager.GetGridByWorldPos(CurrMap, position, CurrLine)`, a walking, left-facing, non-hypnotized zombie crossing `transform.position.x < CurrMap.EndLine` calls `LVManager.ZombieGameOver(position)`. IZombie instead calls `CleanerDead`; clients and critical-state zombies do not trigger the local defeat branch.
- `MapManager.GetGridByWorldPos(map, position, line)` returns the nearest grid in that row, not null merely because the zombie has moved beyond the outermost cell. This allows the end-line check to execute beyond the lawn edge.
- `BackYard` is the relevant map for the left-facing zombie route. It has 6 rows, `IsFacingLeft == true`, and 9 columns per row. Its grid x positions begin at map-local `-5.9` and advance by `1.33`; the inherited `MapBase.EndLine` is `-7.6`.
- `ZombieGameOver` stops LVManager coroutines, pauses map coroutines, calls `GameOverFakeDeath` for all plants/zombies, stops audio, cancels seed-bank placement, and invokes `OverPanelPresentation.Over()`. `OverPanel.Over()` activates the panel and plays the `OverPanel` animation. `OverPanel.AnimtionOver()` is the later animation callback that invokes `LVManager.OverPanelEvent()`; the existing restart smoke then checks the restart confirmation and `Confirm()` path.

## Lawn-mower interaction that a real defeat test must preserve

- `BackYard.SpawnMower` creates one `LawnMower` per row. The mower is initialized at the leftmost grid minus 1.2 units and is stationary until its trigger callback sees a valid same-row, non-hypnotized, living zombie with the `Zombie` tag; then `Launch(false)` starts the mower.
- The real `Assets/GameObject/Zombie.prefab` root is tagged `Zombie` and carries an enabled trigger `CapsuleCollider2D` on the same root object as the `ZombieBase` component. `Assets/GameObject/LawnMower.prefab` has an enabled non-trigger `CapsuleCollider2D` on the mower root. That collider pairing satisfies Unity's 2D trigger requirement, and `LawnMower.OnTriggerEnter2D` can resolve the root `ZombieBase` via `GetComponent<ZombieBase>()`; no child-collider relay is needed for this prefab pair.
- A launched mower kills eligible zombies in its row (`CleanerDead`) while moving right. Therefore a first zombie entering an unused mower lane should consume that lane's mower, and a subsequent normal zombie in that same lane can reach `EndLine` and cause natural defeat.
- The BackYard may substitute a `PoolCleaner` on water rows when the profile has `SpItem.PoolCleaner`; the isolated fixture should use a fresh profile without that item or explicitly account for the different mower prefab. The water rows also have water movement rules, so prefer a non-water BackYard row for the initial natural-defeat smoke.
- The test must allow real 2D trigger processing for the mower collision, assert that the first zombie launches the mower and is cleaned, then place/spawn a second production zombie in the same lane and let its normal `Update`/`Move` cross `EndLine`. It must not call `ZombieGameOver` directly, teleport the second zombie past the end line and then invoke the handler, or call `CleanerDead` on the first zombie as a substitute for mower collision.

## Test integration proposal

- Extend the existing isolated `GameplayPlacementCombatSmokeTest` only after recreating the disposable sandbox with a fresh Library and at least 4 GiB free on C:. Start real level 10014, identify the active `BackYard`, choose a dry row, and confirm the spawned mower's collider and the normal zombie's collider/tag overlap contract from the loaded prefabs.
- Use two ordinary production zombies on the same BackYard row. First one trips the real mower trigger and is removed by the running mower. After confirming `mower.IsRun` and the first zombie is no longer active, allow a second zombie to walk left under its normal `ZombieBase.Update` until it crosses `BackYard.EndLine`.
- Assert the real `OverPanelPresentation` activates, map/plant/zombie pause effects are applied, then wait for the production `OverPanel` animation callback and exercise the restart confirmation. Verify level initialization recovers and final cleanup removes both maps/zombies/plants.
- Save isolation must remain enforced by `AssertIsolatedSandbox`; keep `lastSavePath` empty and restore in-memory profile, debug flags, difficulty and `Time.timeScale` in teardown.

## Static regression coverage

- Added `Tools/test_natural_defeat_mower_contract.py` to lock down the production call chain without pretending to simulate physics: `ZombieBase.Move`'s real EndLine condition, `LawnMower.OnTriggerEnter2D`'s tag/row/state filters, launched-mower cleanup, BackYard's per-row mower creation and PoolCleaner substitution, and the `ZombieGameOver` → OverPanel animation callback → restart-confirmation path.
- The test is wired into `.github/workflows/pvz-static-audit.yml` for both path filtering and execution. It is source-contract coverage only; the two-zombie trigger/EndLine PlayMode scenario remains pending and still requires an isolated Unity sandbox with sufficient free disk space.

## Validation boundary

- Read-only source audit. No Unity PlayMode test, Player build, visual check or Android/device run was executed for this natural defeat path.
- C: free space at inspection was 2,619,478,016 bytes (~2.44 GiB), below the 4 GiB threshold. Do not recreate/build the Unity sandbox until disk space is sufficient. No gameplay source or prefab was changed based on this review.
