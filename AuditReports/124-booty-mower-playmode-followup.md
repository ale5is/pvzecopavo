# Booty award ownership and natural mower defeat follow-up — 2026-12-24

## Changes currently in the working tree (not yet committed)

- `LVManager.GameWin(Booty)` now detaches the collected reward from the gameplay runtime hierarchy, moves it into the `AwardScence` scene when the scenes differ, and parents it under the award scene before `ResetScence()` clears `RuntimeObjectsRoot`. This addresses the concrete lifetime conflict: `SpawnBooty` attaches the reward to the runtime root, while `ClearRuntimeObjects` destroys every remaining child of that root.
- The nine-wave settlement smoke now attaches a counter to the configured `LV.Instance.BootyEvent`, invokes the production `Booty.OnMouseDown()` twice, checks that the callback and Almanac unlock happen once, advances the `BootyShine` Animator through its serialized `FillScreen` event, and checks that `AwardScence.JumpTo` retains the same reward under the award scene and switches it to `BootyNormal`.
- The mower defeat smoke starts level 10014, uses a real BackYard mower and two production NormalZombie instances in one dry lane, checks the first mower activation/kill, then allows the second zombie to cross `BackYard.EndLine`. The test now advances the production `OverPanel` Animator through the serialized `AnimtionOver` event at 2 seconds instead of calling the callback directly, then checks the restart confirmation and level restart.

## Build and runtime evidence

- Unity 2022.3.62f3 `PavoPvZ.Editor.BuildCI.BuildWindows` completed successfully in the isolated sandbox with **0 errors, 11 warnings**, output size **350,559,533 bytes**. The build included the two modified source files; their SHA-256 hashes matched the checkout at copy time.
- The retained standalone `PAVOPVZ.exe` opened on Direct3D 11 / AMD Radeon(TM) Graphics at 1366×768, initialized Unity Services and remained responsive during a short runtime smoke. The Player log contains no exception, error, crash, fatal or out-of-memory entries. No FPS/frame-time benchmark was collected.
- The superseded sandbox-only Windows test build and duplicate final build outputs were removed only after confirming the retained `Builds/Windows` payload matched the final sandbox build file-for-file and SHA-256-for-SHA-256 (excluding the two additional local Player logs).

## Validation boundary / next step

- The modified Booty pickup/award and natural mower/defeat/restart PlayMode tests have **not** been executed. The current C: free space is about **1.54 GiB**, below the project's 4 GiB minimum for another isolated Unity run. The successful Windows build and standalone launch do not substitute for those tests.
- Once C: has at least 4 GiB free, restore the disposable sandbox's test identity (`PavoAuditSandbox` / `CanvasReadiness`), reuse the isolated mutable-Library procedure, run the focused Booty and mower tests first, then the complete EditMode suite. Keep the source checkout's four user save/config files untouched and unstaged.
- No Android APK was deleted; PC phase is still open until these gameplay tests and visual verification pass. PR #4 remains Draft and unmerged.
