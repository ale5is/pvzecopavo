# PvZ ARMv7 / GLES2 telemetry validation

Date: 2026-12-29 (local workstation)

## Build

- Unity: 2022.3.62f3.
- Target: Android, ARMv7 only, OpenGL ES 2.0, Gamma color space.
- APK: `Builds/Android/Validation/PAVOPVZ-FrontendMapSelection-ARMv7-GLES2-telemetry-validation.apk`.
- Unity BuildPipeline result: `Succeeded`; 0 errors, 17 warnings; APK size 116,134,932 bytes.
- `aapt dump badging`: package `com.DefaultCompany.PAVOPVZ`, min SDK 22, internal-only install.
- APK native libraries: `lib/armeabi-v7a/` only (`lib_burst_generated.so`, `libil2cpp.so`, `libmain.so`, `libunity.so`).
- Manifest includes `WRITE_EXTERNAL_STORAGE` and `READ_EXTERNAL_STORAGE`.

## Automated validation

- Full Python regression suite: 1,489 tests, all passed (`Logs/PvZ-PythonFullSuite-Final-2026-12-29.log`, exit 0).
- Unity Editor `ProjectAuditRunner.RunBatch`: completed with exit 0. The generated audit summary remains the source of scene/component counts.

## PvZ emulator smoke check

- Used only `emulator-5558`, AVD `PavoPvZ_API22_ARMv7_Isolated`.
- Android API 22, ARMv7 guest, 2 GiB private `/data` image; no other emulator received PvZ install or test commands.
- APK installed and `com.DefaultCompany.PAVOPVZ/com.unity3d.player.UnityPlayerActivity` reached resumed/fully-drawn state.
- Unity telemetry opened a CSV run log and emitted CPU/RAM sampling code paths; Unity reported the log path under the app-private `files/RunLogs` directory.
- Public `Download/PAVOPVZ/RunLogs` export could not be exercised: this AVD reports no mounted external volume, despite `hw.sdCard=yes` in its config. The logger correctly fell back to private app storage. Export to Downloads on a physical device remains unverified.
- Emulator graphics are emulated GLES2/SwiftShader, not Mali-450 hardware; this is not a physical-device compatibility certification.

## Known warnings / limits

- Unity reported 17 build warnings; the build still succeeded.
- Emulator logcat included `glDrawArrays: no data bound to the command` from the emulator GLES layer. No matching Unity fatal exception was observed in the captured startup window.
- FPS/CPU/RAM overlay visibility is enabled by default for new installs and migrated once for older settings. Existing explicit current-version user choices remain preserved.
