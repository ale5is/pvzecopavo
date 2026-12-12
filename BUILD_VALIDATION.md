# PvZ validation builds

The audit branch has a non-release Unity CI workflow at
`.github/workflows/pvz-validation-builds.yml`.

## Required repository configuration

The workflow requires a valid Unity license file stored as a GitHub Actions
repository secret named `UNITY_LICENSE`.

1. In the repository, open **Settings → Secrets and variables → Actions**.
2. Add a **New repository secret** named exactly `UNITY_LICENSE`.
3. Set its value to the contents of the Unity license file exported for the
   Unity account that is authorized to build this project.
4. Do not commit the license file, paste it into source files, or share it in
   issues or chat.

The workflow intentionally stops before invoking Unity if this secret is
missing. It does not attempt to create, bypass, or embed a Unity license.

## Running the test builds

Open **Actions → PvZ validation builds → Run workflow** and select
`repair/full-project-audit`.

The workflow builds both targets independently with Unity
`2022.3.62f3`:

- **Windows x64**: `PAVOPVZ.exe` plus `PAVOPVZ_Data`, packaged as a ZIP.
- **Android**: `PAVOPVZ.apk`.

Each output is checked for existence and receives a SHA-256 checksum. Successful
outputs are uploaded as Actions artifacts for seven days. This workflow does
not create GitHub Releases, tags, or public downloads.

## First workflow attempt

Run `48918511913` checked out the audit branch successfully, then both matrix
jobs stopped at the explicit license prerequisite because the
`UNITY_LICENSE` secret was not configured/available to the workflow.
Unity was not launched, so this was a CI configuration prerequisite failure,
not a failed Unity compilation. No EXE, APK, or build artifact was produced.
