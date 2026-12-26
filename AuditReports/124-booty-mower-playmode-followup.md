# Booty award ownership and natural mower defeat follow-up — 2026-12-24

## Integrated changes

- `LVManager.GameWin(Booty)` now detaches the collected reward from the gameplay runtime hierarchy, moves it into the `AwardScence` scene when the scenes differ, and parents it under the award scene before `ResetScence()` clears `RuntimeObjectsRoot`. This addresses the concrete lifetime conflict: `SpawnBooty` attaches the reward to the runtime root, while `ClearRuntimeObjects` destroys every remaining child of that root.
- The nine-wave settlement smoke now attaches a counter to the configured `LV.Instance.BootyEvent`, invokes the production `Booty.OnMouseDown()` twice, checks that the callback and Almanac unlock happen once, advances the `BootyShine` Animator through its serialized `FillScreen` event, and checks that `AwardScence.JumpTo` retains the same reward under the award scene and switches it to `BootyNormal`.
- The mower defeat smoke starts level 10014, uses a real BackYard mower and two production NormalZombie instances in one dry lane, checks the first mower activation/kill, then allows the second zombie to cross `BackYard.EndLine`. The test now advances the production `OverPanel` Animator through the serialized `AnimtionOver` event at 2 seconds instead of calling the callback directly, then checks the restart confirmation and level restart.

- The production ownership fix and both smoke tests are included in commit `54bfc33e` on `refactor/architecture-audit`, published to `origin`.

## Build and runtime evidence

- Unity 2022.3.62f3 `PavoPvZ.Editor.BuildCI.BuildWindows` completed successfully in the isolated sandbox with **0 errors, 11 warnings**, output size **350,559,533 bytes**. The build included the two modified source files; their SHA-256 hashes matched the checkout at copy time.
- The retained standalone `PAVOPVZ.exe` opened on Direct3D 11 / AMD Radeon(TM) Graphics at 1366×768, initialized Unity Services and remained responsive during a short runtime smoke. The Player log contains no exception, error, crash, fatal or out-of-memory entries. No FPS/frame-time benchmark was collected.
- The superseded sandbox-only Windows test build and duplicate final build outputs were removed only after confirming the retained `Builds/Windows` payload matched the final sandbox build file-for-file and SHA-256-for-SHA-256 (excluding the two additional local Player logs).

## Runtime validation — 2026-12-24

- Refreshed `pvzecopavo-runtime-sandbox-20261224-booty` from the current checkout while preserving its isolated `Library`, logs and previous results. Restored the sandbox-only identity `PavoAuditSandbox` / `CanvasReadiness` and set `PVZ_SCENE_RUNTIME_SMOKE_ROOT` to the exact disposable project root.
- The sandbox initially contained byte-identical copies of the checkout's five save files and six tracked custom-map configs. Their SHA-256 values were compared against the source checkout before removing only those copies from the disposable sandbox; the original `saves/` and `custom/` directories in the repository were not modified.
- `GameplayPlacementCombatSmokeTest.RealLevelCompletesConsecutiveWavesAndTriggersConfiguredBigWave`: **1/1 PASS**, NUnit case duration **19.150403 s**. This exercises the real `OnMouseDown` handler twice, exactly one configured reward callback, Almanac unlock, `BootyShine`/`FillScreen`, award-scene ownership and `BootyNormal` state.
- `GameplayPlacementCombatSmokeTest.RealMowerKillsZombieThenSecondZombieTriggersDefeatAndRestart`: **1/1 PASS**, NUnit case duration **14.201310 s**. This exercises the production mower trigger/launch/kill, the second zombie crossing `EndLine`, the serialized OverPanel animation event and restart path.
- Full Unity 2022.3.62f3 EditMode suite: **40/40 PASS, 0 failed, 0 skipped, 0 inconclusive**; NUnit suite duration **9.3077932 s**. Both new gameplay tests are present and pass in the full-suite XML.
- Repeated both focused tests and the complete 40-case EditMode suite with graphics enabled via `-force-d3d11` (without `-nographics`): Booty **1/1 PASS** (16.154387 s), mower **1/1 PASS** (14.624661 s), and full suite **40/40 PASS**, 0 failed/skipped/inconclusive (8.8012314 s). Unity initialized Direct3D 11 and reported `AMD Radeon(TM) Graphics (ID=0x1638)`.
- Raw NUnit XML evidence is committed under `AuditReports/UnityTestResults/2026-12-24/`: `BootyPickup-1of1.xml`, `NaturalMowerDefeatRestart-1of1.xml`, and `AllEditMode-40of40.xml`. The sandbox logs remain local and were not added to Git.
- Additional graphics-enabled NUnit XML evidence is committed alongside those files: `BootyPickup-D3D11-1of1.xml`, `NaturalMowerDefeatRestart-D3D11-1of1.xml`, and `AllEditMode-D3D11-40of40.xml`. The temporary screenshot instrumentation was confined to the sandbox and the test source was restored byte-for-byte to the committed source before the final D3D11 suite run.
- Unity's LicensingClient still logs `No ULF license found` / `Token not found in cache`, but the Test Framework executed all requested tests and wrote valid NUnit XML; the focused and full-suite test results above are from those XML files, not inferred from the process exit code.

## Validation boundary / next step

- The focused gameplay tests and complete EditMode suite pass both headlessly and with the AMD D3D11 graphics device initialized. The isolated Windows Player now also has live visual evidence for level 10014 Booty spawn, the award scene with the same reward owned by `AwardScence` in `BootyNormal`, natural mower/game-over, and restart. Exact screenshots and build/runtime evidence are recorded in `AuditReports/WindowsValidation/2026-12-24.md`.
- The PC verification phase for these flows is complete. Android/GLES2 device validation remains a separate future phase; the old ES3-only APK and its single-file backup were removed because they were unused for PC testing. Their hashes and compatibility limits are retained in `AuditReports/AndroidValidation/2026-12-24.md`; a fresh APK should be generated when Android work starts.
- The source checkout's four user save/config modifications remain untouched and unstaged. PR #4 remains Draft and unmerged.
