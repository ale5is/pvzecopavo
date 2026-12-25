# PvZ validation builds

The existing remote validation path compiles PvZ through the Unity CI environment in
`ale5is/clickINTELINTE`, branch `improve/click-inteligente-flow`. This keeps
the Unity credentials in the repository where they are already configured;
they are not copied into the PvZ repository.

## Build workflow

Workflow: `.github/workflows/pvz-validation-builds.yml` in
`ale5is/clickINTELINTE`.

Historically it checks out `ale5is/pvzecopavo` branch
`repair/full-project-audit` and builds with Unity `2022.3.62f3`. That target
branch is not the current local `refactor/architecture-audit` branch; this
remote workflow was not triggered during the local validation below:

- Windows x64: `PAVOPVZ.exe` and `PAVOPVZ_Data`, packaged as a ZIP.
- Android: `PAVOPVZ.apk`.

The Click Inteligente repository supplies its existing `UNITY_LICENSE`,
`UNITY_EMAIL`, and `UNITY_PASSWORD` Actions secrets to GameCI. The workflow
validates that all three are present before starting Unity. No credential value
is written into either repository.

Successful outputs are checked, SHA-256 checksums are generated, and test
artifacts are retained in Actions for seven days. This workflow does not create
GitHub Releases, tags, or public downloads.

## Build entry points

`Assets/Editor/BuildCI.cs` builds using the enabled scenes from
`ProjectSettings/EditorBuildSettings.asset` and fails the job if Unity reports
a failed build or any build errors.

## First real build and source correction

Run `48921917021` validated the Unity credentials successfully. Android then
reached Unity compilation and exposed literal escaped tab sequences in
`Assets/Scripts/00_Core/ZombieManager.cs` within the zombie prefab/component
switch expressions. The source contained 498 literal `\\t` sequences,
which produced C# syntax errors.

Those escaped indentation sequences were converted to real tab characters in
commit `36893f66662f3680aee837d19500efcc4e1b760a`. This was a source correction,
not a build success. The Android attempt produced no APK. A follow-up workflow
run was queued at that time; that historical queue is not used as evidence for
the local validation builds below.

## Local sandbox validation — 2026-12-20

Source checkout: `ale5is/pvzecopavo`, branch `refactor/architecture-audit`,
HEAD `c819cceb09d4308688008a3f8ab42114fc8370e4` plus the local validation
changes recorded in this continuation. Unity `2022.3.62f3` ran the
existing `PavoPvZ.Editor.BuildCI` entry points against a disposable copy at
`C:\Users\Administrator\Downloads\trabajo\pvzecopavo-runtime-sandbox-20261220`.
The sandbox's company/product name was changed to `PavoAuditSandbox` /
`CanvasReadiness` so any persistent data and Android package identity remain
isolated. Unity imported and built only inside the sandbox; no Unity process
opened the original checkout, and its `Library` and `ProjectSettings` were not
used as build destinations.

| Target | BuildCI result | Output | SHA-256 |
|---|---|---|---|
| Windows x64 | Succeeded; 0 errors, 2 warnings; 350,463,836 bytes reported | `Builds/Windows/PAVOPVZ.exe` (666,624 bytes) + `PAVOPVZ_Data` | `4786BADDB8750DEEC6DE768F86ED0FBFF3B633AD398E08A944300C2CB3E8F936` |
| Android | Succeeded; 0 errors, 16 warnings; 1,200,084,232 bytes reported | `Builds/Android/PAVOPVZ.apk` (144,909,488 bytes) | `6E117313349A84C18D1A8638F28107A32A42A774472BD8697480FEE53B99ED5C` |

Android APK inspection with `aapt dump badging` confirmed `minSdkVersion=22`,
`targetSdkVersion=36`, and native libraries for both `armeabi-v7a` and
`arm64-v8a`. `zipalign -c -v 4` passed. `apksigner verify --verbose --print-certs`
passed v1 and v2 verification; it is signed with the Android Debug certificate,
not a production/release key. Package identity is
`com.PavoAuditSandbox.CanvasReadiness`, label `CanvasReadiness`; this is a
sandbox validation APK, not a distributable release. `adb devices` reported no
connected devices, so no Android installation/device runtime test was done.

Non-blocking build warnings retained for follow-up:

- `PlayerSettings.activeInputHandler=Both` is warned as unsupported on Android.
  Boot uses `StandaloneInputModule`, while gameplay code uses the new Input
  System; changing the backend safely requires migrating the UI module and its
  bindings, so no input setting was changed.
- Unity Services reports that the project is not linked. Lobby/Relay runtime
  validation still needs a real Unity project link/ID; no account linking or
  credentials were changed.
- `ZombieManager.cs(1635,7)` has an unused local (`CS0219`).
- URP Terrain/Lit shaders were stripped as unsupported, but the asset scan found
  zero Terrain materials/components in `Assets`, so no current Terrain usage
  was found.

The Editor Play Mode scene/runtime smoke test is recorded in
`CONTINUATION_STATUS.md`. These Player builds prove compilation and packaging,
not Windows Player gameplay or Android device compatibility. The remote Actions
workflow above remains unrun for the current branch.

## Rebuild after GameplayWorld Inspector/runtime ownership migration — 2026-12-20

The same disposable sandbox was synchronized to commit `c7af575bdb7649894c7e2e51479fb782bc8cdefb` before rebuilding with Unity `2022.3.62f3`. The original checkout and its `Library` remained untouched.

| Target | BuildCI result | Reported build size | Output | SHA-256 |
|---|---|---:|---|---|
| Windows x64 | Succeeded; 0 errors, 12 warnings | 350,466,411 bytes | `Builds/Windows/PAVOPVZ.exe` (666,624 bytes) + `PAVOPVZ_Data` | `4786BADDB8750DEEC6DE768F86ED0FBFF3B633AD398E08A944300C2CB3E8F936` |
| Android | Succeeded; 0 errors, 26 warnings | 1,200,067,736 bytes | `Builds/Android/PAVOPVZ.apk` (144,911,011 bytes) | `096AAD2298F9FE06B696AC7018B8A266A69D8C46F2F1A13951A9BAC4D11E85F0` |

Fresh APK inspection reconfirmed package `com.PavoAuditSandbox.CanvasReadiness`, `minSdkVersion=22`, `targetSdkVersion=36`, and both `armeabi-v7a` and `arm64-v8a`. `zipalign -c -v 4` passed for all APK entries. `apksigner verify --verbose --print-certs` passed v1 and v2; the signer remains the Android Debug certificate (SHA-256 `2364dcc5e2b7bb641ba160491811f2284c7924b46b300e4e6e3d58e1ea920b98`), not a release key. `adb devices -l` returned no connected devices.

Post-build Editor verification on the same synchronized sandbox:

- `SceneRuntimeReadinessSmokeTest.BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry`: **1/1 PASS** in Play Mode. It loaded `level0` and all nine additive scenes, reached `FrontendCatalogSceneBootstrap.IsReady` and `GameManager.IsStartupReady`, checked both Canvases, verified the individual GameplayWorld Inspector targets and shared `RuntimeObjects`, then confirmed an active pooled `PeaParticle` is destroyed by runtime cleanup without destroying the five manager targets.
- Fresh `ProjectAuditRunner.RunBatch`: exited batchmode successfully. `GameplayWorldSceneMigration`, `ManagersServiceOwnershipSplitMigration` and `GameplayManagersInspectorMigration.ValidateCurrentProject` passed along with the registered migration validators. Inventory: 774 MonoScripts, 250/250 prefabs, 13/13 scenes, 0 Missing Scripts, 2 missing serialized references already documented (Zombie_boss staging SWF and Zombie_digger prefab SWF), 186 persistent UnityEvents and 0 unresolved target methods.
- Python Tools suite: **893/893 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` passed.

A separate headless Windows Player startup was attempted only as a process check; `-nographics` selected `NullGfxDevice` and emitted unsupported-shader errors, so it is **not** counted as visual or gameplay validation. No Android device, real GPU visual pass, full level-playthrough, or two-Player LAN/Relay session was available. These remain separate validation gates; successful Player builds and the focused Editor Play Mode smoke do not replace them.

## Rebuild after production plant-placement and combat regression — 2026-12-20

The build source is commit `dedbaebc` on `refactor/architecture-audit`. Unity `2022.3.62f3` built the Windows x64 and Android players in the disposable sandbox at `C:\Users\Administrator\Downloads\trabajo\pvzecopavo-runtime-sandbox-20261220`; the original checkout and its `Library` were not used as build destinations.

| Target | BuildCI result | Reported build size | Output | SHA-256 |
|---|---|---:|---|---|
| Windows x64 | Succeeded; 0 errors, 2 warnings | 350,468,020 bytes | `Builds/Windows/PAVOPVZ.exe` (666,624 bytes) + `PAVOPVZ_Data` | EXE `4786BADDB8750DEEC6DE768F86ED0FBFF3B633AD398E08A944300C2CB3E8F936` |
| Android | Succeeded; 0 errors, 16 warnings | 1,200,112,375 bytes | `Builds/Android/PAVOPVZ.apk` (144,912,152 bytes) | `651C7CC0E82892D0557094D1AE411F338626712441B5482887FFEF0AB07C48E9` |

The Windows `Assembly-CSharp.dll` was rebuilt (1,462,784 bytes; SHA-256 `76175829056E5D2F7FEFF03F619E53FC7084E578C302767BB6B16737EB28F985`). The executable stub retained its deterministic hash. The Android APK inspection confirmed package `com.PavoAuditSandbox.CanvasReadiness`, `minSdkVersion=22`, `targetSdkVersion=36`, and both `armeabi-v7a` and `arm64-v8a`. `zipalign -c -v 4` passed; `apksigner verify` passed v1 and v2. It is signed with the Android Debug certificate (SHA-256 `2364dcc5e2b7bb641ba160491811f2284c7924b46b300e4e6e3d58e1ea920b98`), not a release key. `adb devices -l` found no connected device.

Post-build validation on the same source state:

- Unity EditMode suite: **4/4 PASS**, including `GameplayPlacementCombatSmokeTest.RealLevelCanPlacePeashooterFirePeaDamageZombieAndReturnProjectileToPool`.
- The gameplay regression places a Peashooter through `SeedBank.CheckPlant`/`PlantConfirm`, creates a pooled Pea, verifies its lane/scene, invokes the production `BulletBase.OnTriggerEnter2D` path and observes zombie HP `270 -> 250`; projectile and killed zombie return to their pools. It then verifies defeat presentation, the `LogPanel.Confirm` restart callback, `GameWin` cleanup and the `AwardScence` continuation callback reloading the adventure level.
- `ProjectAuditRunner.RunBatch`: exit code 0; 775 MonoScripts, 250/250 prefabs, 13/13 scenes, 0 Missing Scripts, 2 pre-existing documented missing serialized references, 427 AnimationEvents with 0 unresolved method names, and 186 persistent UnityEvents with 0 unresolved target methods. Summary: `AuditReports/UnityEditor/00-summary.md` in the sandbox.
- Python Tools suite: **903/903 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` passed.

A Windows Player startup smoke was also run from the sandbox without `-nographics`: the process stayed alive for 25 seconds, created a Direct3D 11 device on `AMD Radeon(TM) Graphics`, initialized `Windows.Gaming.Input` and PhysX, and logged successful Unity Services initialization. No exception/error lines were found in that startup log. The process was then stopped intentionally. This proves the built Player can initialize the real GPU/input runtime; the window was hidden and no visual scene inspection, user input, or gameplay interaction was performed. Log: `Logs/windows-player-gpu-startup.log` in the sandbox.

These are compilation, packaging, static-audit and Editor test results, not a visual Player/device acceptance. The test invokes the Animator callback and projectile trigger callback directly and calls the registered UI/award confirmation handlers; it does not simulate a physical pointer click, a real physics-frame collision, or visually play the Animator. The two-process Windows loopback LAN/DTLS smoke passed, but remote physical-device/subnet LAN, firewall traversal, Relay, complete wave progression and Android device behavior remain unverified. The current Android APK is debug-signed validation output, not a distributable release.

## Two-process Windows Player LAN/DTLS smoke — 2026-12-21

Unity `2022.3.62f3` built the current `refactor/architecture-audit` working tree with `PavoPvZ.Editor.BuildCI.BuildWindows`:

| Artifact | Result |
|---|---|
| Windows x64 Player | Succeeded; 0 errors, 12 warnings; 350,515,865 bytes reported |
| `Builds/Windows/PAVOPVZ.exe` | 666,624 bytes; SHA-256 `4786BADDB8750DEEC6DE768F86ED0FBFF3B633AD398E08A944300C2CB3E8F936` |
| `PAVOPVZ_Data/Managed/Assembly-CSharp.dll` | 1,507,840 bytes; SHA-256 `9839AA0A0146AA55D45BDBBECF030E8CA4AC235B723B43B533A7E924E23929BD` |

`Tools/Run-LanNetworkSmoke.ps1` then launched two independent Windows Player processes on UDP loopback port `17777` with isolated nonce-owned save/security roots. Result: **PASS**. The host observed both local clients and the unique peer player name; the client observed `ConnectionEstablished` and `GameManager.isOnline`; DTLS stayed enabled after both `StartHost` and `StartClient`; NGO additive synchronization reused the ten preloaded scenes and retained one owner per NetworkManager/session/client/server service. Both save roots remained file-free, the client received only the public PEM certificate, both processes exited with code 0, and the temporary private key/root were removed after success.

The certificate generator was also exercised under Windows PowerShell 5.1: it produced a 3072-bit RSA certificate/key pair, the PKCS#8 private key imported through CNG, and its public modulus matched the certificate. This removes the previous OpenSSL/PowerShell 7 requirement for the local smoke runner.

Post-change Editor validation: `ProjectAuditRunner.RunBatch` exited successfully; 785 MonoScripts, 250/250 prefabs, 13/13 scenes, 0 Missing Scripts, 2 known legacy SWF references, 427 AnimationEvents with 0 unresolved method candidates, and 186 persistent UnityEvents with 0 unresolved public target methods. Strict gates: DTO 28/28, `LoadLVBag` 15/15, storage 6/6, LAN/Relay transport configuration 4/4, Renderer2D/TMP/FTRuntime PASS. Focused LAN options/architecture tests passed 14/14; duplicate client/server tests passed 2/2. The unfiltered EditMode run in the primary checkout was 25/27: its two remaining PlayMode smoke tests correctly refused to run without the explicit disposable-sandbox environment variable; they are not counted as code regressions.

This validates a two-process Windows loopback LAN session, not a second physical device/subnet, firewall traversal, a linked Unity Relay project, reconnect/chat/PvP, visual gameplay acceptance, or Android device behavior. The actual Player process kill/restart during migration under `Program Files` is covered by the test below. The full Python Tools suite was not rerun locally because no Python interpreter was available; GitHub Actions `PvZ static full-project audit` passed for `c34d2f16`, `04bbf7f`, and `69c75fed`. The c34 Editor asset audit job skipped its licensed Unity step because no Unity license secret was available; the equivalent Editor audit passed locally.

## Program Files Player storage migration — 2026-12-21

After adding `FindReparsePointInPath`, `ProjectAuditRunner.RunBatch` exercised eight real filesystem migration cases, including a legacy install directory beneath a junction ancestor and a persistent destination beneath a junction ancestor. Both were rejected before copying/creating data; the source stayed intact. The existing direct directory-junction case also remains rejected. The summary reported 8 service cases, 0 failures, 0 skips. `Tools/test_windows_storage_acl.ps1` passed its source-read denial and destination-write denial checks and its new Program Files probe.

An isolated Windows Player was built with `companyName=PavoAuditSandbox` and `productName=ProgramFilesMigration_20261221`, installed temporarily under `C:\Program Files\PavoPvZ-StorageAudit-20261221`, and launched from there. A sentinel legacy `saves/ProgramFilesMigrationProbe/Player.config` and `custom/maps/ProgramFilesMigrationProbe.txt` were copied into `AppData/LocalLow/PavoAuditSandbox/ProgramFilesMigration_20261221`; both destination payloads matched, both Program Files originals remained unchanged, `legacy-migration-complete.txt` existed, and `legacy-migration-incomplete.txt` did not. The existing `DefaultCompany/PAVOPVZ` persistent directory's last-write timestamp remained at 2026-12-18, before the test. The temporary install, isolated LocalLow root, and project/build sandbox were removed afterward.

The profile file was deliberately a sentinel string rather than a playable profile, so the Player logged the expected JSON parse warning when normal profile loading reached it. This proves the migration path from an actual Player under Program Files; it does not prove profile parsing/gameplay.

`Tools/test_windows_storage_interruption.ps1` additionally compiled the exact `LegacyWindowsStorageMigrator.cs` source into a separate Windows PowerShell child process and used a 1 GiB random source file. The parent terminated that process after the same-directory temporary file had been written but before `CopyFileAtomically` performed its final rename. At interruption, the legacy source and orphan temporary file remained, while the final destination and completion marker were absent. A fresh child process retried the migration, returned `Success=True`, verified and committed the destination, wrote `legacy-migration-complete.txt`, and left the orphan temporary file unpromoted. The script cleaned its owned temporary root after PASS.

`Tools/test_windows_player_storage_interruption.ps1` then exercised the same failure against an actual Windows Player installed under `Program Files`, using an isolated build identity (`PavoAuditTest1/Audit01`) so the real `DefaultCompany/PAVOPVZ` user data could not be touched. The first Player process was terminated with the 1 GiB temporary file fully written but before the final atomic rename. On the second launch the Player completed migration; the original source and orphan temp survived, `legacy-migration-complete.txt` existed, `legacy-migration-incomplete.txt` was absent, both `saves` and `custom` sentinels arrived, and source/destination SHA-256 matched (`9353894FF24D2443C8FD07B9B4E63CDC3FC26C15332957A33AF597C7C78CA025`). The isolated Program Files install and LocalLow root were cleaned. The temporary Editor identity override was removed, `ProjectSettings` restored, and the main `DefaultCompany/PAVOPVZ` Windows build restored.

Reproduction command used: `Tools/test_windows_player_storage_interruption.ps1 -PlayerPath .\Builds\Windows\PAVOPVZ.exe -CompanyName PavoAuditTest1 -ProductName Audit01 -FileSizeBytes 1073741824`. The script validates the embedded Player identity before launch, uses GUID-owned Program Files/LocalLow paths, and retains diagnostic artifacts only on failure. First/second Player logs were saved under `Logs/programfiles-player-interruption-<guid>-first.log` and `...-second.log`; neither contained exception/error lines.

## Unity Relay service-link status — rechecked 2026-12-25

The Relay package (`com.unity.services.relay` 1.2.0) and the allocation/join-code client/server code are present. The current `ProjectSettings/ProjectSettings.asset` contains a `cloudProjectId` and `organizationId`, so the previous statement that both fields were absent was incorrect. However, `cloudEnabled` is `0`, and `ProjectSettings/UnityConnectSettings.asset` still has `m_Enabled: 0`.

A disposable Unity 2022.3.62f3 probe using copies of these exact ProjectSettings files queried `UnityEditor.CloudProjectSettings.projectBound`, `projectId`, and `organizationId`; it returned `projectBound=False` and empty runtime IDs. The probe was isolated from the source checkout. The Licensing Client also reported `No ULF license found` / `Token not found in cache`, so this does not establish an authenticated Dashboard session. Do not treat the serialized ID strings alone, or `UnityServices.InitializeAsync` logging at Player startup, as proof that Relay can allocate.

No project settings were changed and no Unity Cloud project was created or linked on the user's behalf. Confirm the intended project in Unity Editor at Edit > Project Settings > Services while signed in to the correct Unity account; only after the Editor reports the project as linked should a real Relay host/client smoke be attempted with two independent Players.

## Unity PlayMode test execution gate — 2026-12-21

An attempted rerun of `GameplayPlacementCombatSmokeTest` in the isolated `PavoAuditSandbox/CanvasReadiness` project did not execute tests: the Unity Licensing Client reported `No ULF license found` and `Token not found in cache`. Both the class filter and exact method filter produced NUnit XML with `testcasecount=0`, `total=0`, and `result=Passed` (zero tests discovered); neither is a test PASS. The Editor imported assets and compiled assemblies, but no PlayMode test ran. No new plant-coverage PASS is claimed, and the unverified ThreePeater test prototype was reverted. The earlier recorded sandbox PlayMode passes predate the current `GameplayPlacementCombatSmokeTest.cs` revision and are not evidence for this revision. Additional PlayMode coverage requires a valid local Unity license or the GitHub Actions Unity license secret.

After the storage ancestor fix, the main checkout was rebuilt again with `PavoPvZ.Editor.BuildCI.BuildWindows`: **Succeeded**, 0 errors, 12 warnings, 350,516,377 bytes reported. The final local Player is `Builds/Windows/PAVOPVZ.exe` (666,624 bytes, SHA-256 `4786BADDB8750DEEC6DE768F86ED0FBFF3B633AD398E08A944300C2CB3E8F936`) with `PAVOPVZ_Data/Managed/Assembly-CSharp.dll` (1,508,352 bytes, SHA-256 `DAA927156C1AEA75F3C9AFE10AEC2DB5BD8B68F64905ADF32110B115A3E567A3`). The two-process LAN/DTLS smoke was repeated against this rebuilt Player on UDP loopback port `17777`: **PASS**; host observed both clients, client observed `ConnectionEstablished`/`isOnline`, NGO reused the ten preloaded additive scenes, isolated save roots remained empty, and only the public certificate reached the client.

GitHub Actions for storage-fix commit `c34d2f16cdd2da2d22a7756e719d0dd9e461b6cf`: `PvZ static full-project audit` **success** (all steps); `PvZ Unity Editor asset audit` completed successfully but skipped its Unity read-only job because no Unity license secret was available. The equivalent Editor audit was run locally and passed.

## Full Android Player build — 2026-12-21

`PavoPvZ.Editor.BuildCI.BuildAndroid` completed in Unity `2022.3.62f3`: **Succeeded**, 0 errors, 26 warnings, BuildCI-reported output size 1,201,602,123 bytes. The resulting `Builds/Android/PAVOPVZ.apk` is 145,003,220 bytes with SHA-256 `B534F1264939A8CACC8A75FC71E3DFBC5B2D3870D3855B7F8C79295A3252791E`.

`aapt dump badging` reports package `com.DefaultCompany.PAVOPVZ`, version `1.0`/code `1`, minSdk `22`, target/compile SDK `36`, and native ABIs `arm64-v8a` plus `armeabi-v7a`. `zipalign -c 4` passed. `apksigner verify --print-certs` passed with v1/v2 signatures; the certificate is the default Android Debug certificate, so this is not a release-signed APK. `apksigner` also warned that two build metadata entries under `META-INF` are not covered by the JAR signature; these warnings did not invalidate verification.

The Unity log recorded a Licensing Client 500 (`No ULF license found`, token not in cache) at startup, but the build completed and exited with code 0. Resolve the licensing state before any release build. No Android device was connected, so installation, startup on API 22 hardware, Renderer2D/TMP appearance, touch input, and gameplay remain unverified. After verification, only the generated `Library/Bee/artifacts/Android` intermediate cache (5.05 GB) was deleted; the APK and build log were retained, and free disk space returned to 7.15 GB.

## Animator and frame-callback candidate review — 2026-12-21

The six controller states with `m_Motion: {fileID: 0}` were inspected against their state-machine layers/transitions, assigned prefabs/scenes, and script calls. All six are intentional neutral/default states: leaf controllers use them as transition entry/return states; Cage starts neutral and `Cage.cs` plays `CageSplit`; ScaredyShroom and Squash use an empty Eye Layer between scripted `anim_blink` plays; SlotMachine explicitly plays `New State` as its reset state. No state or controller was deleted or renamed.

All 38 rows in `AuditReports/25-frame-callback-cost-candidates.csv` were classified in `AuditReports/26-animation-and-frame-callback-review.md`: 13 component searches, 10 instantiate/destroy sites, 10 spatial queries, and 5 coroutine scheduling sites. Most are one-shot impact/landing/cleanup branches or guarded state transitions. The recurring profiler targets are projectile grid/map lookups, attacking-zombie grid refresh, moving mower/wheel lookups, and the conveyor-belt `PlantCard` component lookup. No optimization was made without runtime Profiler evidence.

## Current production-settings Windows build — 2026-12-21

Unity `2022.3.62f3` built the actual checkout (`companyName=DefaultCompany`, `productName=PAVOPVZ`) after the portal-sorting and BulletPult world-space fixes. `PavoPvZ.Editor.BuildCI.BuildWindows`: **Succeeded**, 0 errors, 12 warnings, BuildCI-reported size 350,516,378 bytes.

- `Builds/Windows/PAVOPVZ.exe`: 666,624 bytes, SHA-256 `4786BADDB8750DEEC6DE768F86ED0FBFF3B633AD398E08A944300C2CB3E8F936` (deterministic Unity stub hash).
- `Builds/Windows/PAVOPVZ_Data/Managed/Assembly-CSharp.dll`: 1,508,352 bytes, SHA-256 `AD86697C223DC69399B9AB7D460895C5C9474A33FC22A4C2ABBD9158C3796E4E`.
- This is the current production-settings Windows validation build. It is not a signed/release package; no Player visual acceptance was performed in this build run.

Warning review for the current Windows build: the only source-level C# warning is `CS0219` at `Assets/Scripts/00_Core/ZombieManager.cs:1640` (`num` is assigned but never used); the remaining build warnings include Unity Services Core's expected project-unlink warning. The unused local was not changed during the active Android IL2CPP build to avoid invalidating its generated code/cache.

## Current production-settings Android build and Editor audit — 2026-12-21

The actual checkout (`companyName=DefaultCompany`, `productName=PAVOPVZ`) was built with Unity `2022.3.62f3` and `PavoPvZ.Editor.BuildCI.BuildAndroid`:

| Check | Result |
|---|---|
| BuildCI | **Succeeded**, 0 errors, 26 warnings; reported build size 1,201,603,106 bytes |
| IL2CPP/Bee | Tundra success; 7,504 tasks evaluated, 1,527 updated, 470.35 seconds |
| APK | `Builds/Android/PAVOPVZ.apk`, 145,003,043 bytes; SHA-256 `48A4BA4978459C82B198860A39709A47CF247736B8197885E82538737DACBF53` |
| `aapt dump badging` | package `com.DefaultCompany.PAVOPVZ`; minSdk 22; target/compile SDK 36; native code `arm64-v8a` and `armeabi-v7a` |
| `zipalign -c -v 4` | PASS |
| `apksigner verify --verbose --print-certs` | PASS for v1 and v2; Android Debug signer SHA-256 `2364dcc5e2b7bb641ba160491811f2284c7924b46b300e4e6e3d58e1ea920b98` |
| APK archive integrity | 7-Zip test: 5,250 files, no CRC errors |

The build log is `Logs/BuildAndroidProductionSettings20261221.log`. The two `META-INF` Gradle metadata entries are not covered by the JAR signature; apksigner reports those warnings but signature verification succeeds. The package is debug-signed, not a release artifact. No Android device is connected, so API 22 installation, touch, Renderer2D/TMP/GLES2 appearance and gameplay remain unverified. The previous known-good APK was restored from `PAVOPVZ.apk.previous.7z`, verified against SHA-256 `B534F1264939A8CACC8A75FC71E3DFBC5B2D3870D3855B7F8C79295A3252791E`, then its extracted duplicate was removed; the compressed backup remains.

`ProjectAuditRunner.RunBatch` was run against the actual checkout and exited 0. Its read-only Editor summary (`AuditReports/UnityEditor/00-summary.md`, ignored runtime output) records 796 MonoScripts, 416 AnimationClips, 155 AnimatorControllers, 250/250 prefabs, 13/13 scenes, 165 materials, 55 shaders, zero Missing Scripts, two missing serialized references (the known SWF clips), 427 AnimationEvents with zero unresolved methods, and 186 persistent UnityEvents with zero unresolved public target methods. Strict gates: 28/28 DTO round trips, 15/15 LoadLVBag preflight cases, 8/8 Windows storage migration cases, 4/4 LAN/Relay transport configuration cases, FrontendCatalog migration, FTRuntime mesh cleanup, Renderer2D and TMP resources all passed.

The Python suite was run after executing the same report generators that CI runs before its tests: **944/944 PASS**, with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` passed. This includes 8 Cattail/TrackBullet source contracts and 12 new ingress/card-authority source contracts. A mutation check changing the gameplay rate from 90 to 91 caused exactly the intended contract test to fail. Running the suite before regenerating reports yielded 929/932 because three tests consumed stale generated CSVs; the workflow order corrected the fixture state, and the rerun passed. The local Unity Test Runner was also attempted in the isolated sandbox, but both filters discovered zero tests and the Licensing Client reported `No ULF license found` / `Token not found in cache`; no PlayMode PASS is claimed for the current gameplay test source.

After the verified build, only regenerable caches were removed: main `Library/Bee/artifacts` (6.70 GB), main `Library/Bee/Android` (3.41 GB), and the disposable sandbox `Library` (2.47 GB on its final import). Sandbox source, `ProjectSettings`, `Packages`, saves sentinel, `Logs`, `TestResults`, and audit evidence were retained. The checkout had 13.48 GB free after cleanup. No user saves, custom content, source assets, or build outputs were deleted.
