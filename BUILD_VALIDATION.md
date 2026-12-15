# PvZ validation builds

The PvZ audit branch is compiled through the existing Unity CI environment in
`ale5is/clickINTELINTE`, branch `improve/click-inteligente-flow`. This keeps
the Unity credentials in the repository where they are already configured;
they are not copied into the PvZ repository.

## Build workflow

Workflow: `.github/workflows/pvz-validation-builds.yml` in
`ale5is/clickINTELINTE`.

It checks out `ale5is/pvzecopavo` branch
`repair/full-project-audit` and builds with Unity `2022.3.62f3`:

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
run is queued to compile the corrected audit branch for Windows and Android.

No test build has been marked successful until its executable/APK and checksum
are verified.
