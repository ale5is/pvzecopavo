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
