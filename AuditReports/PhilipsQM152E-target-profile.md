# Philips QM152E target hardware profile

This is the previously reported hardware/software profile for the Philips TV targeted by the next optimization phase. Values below are reported from the device, not inferred from the commercial model name.

## Verified/reported device identity

- Reported model: `QM152E`
- Android product/device string: `philips_MT5593HT_LT`
- TP Vision platform ID: `TPM156L`
- Software build: `TPM156L.5.255.41.112`
- Model group: `PHTV15AMT1`
- Commercial retail model printed on the TV label: not yet identified.

## Hardware and OS

- Android 5.1, ARMv7 32-bit
- MediaTek platform/SoC: `mt5861`
- GPU: Mali-450 (Utgard); driver `mali-utgard.0`, module `mali.ko`, GLES library `libGLES_mali.so`
- Linux kernel: `3.10.27`
- Reported OSD/source modes: `960x540` and `1280x720`
- `mtk.video.display=2k` was reported; this property alone does not prove the panel's native resolution or a supported Unity render mode.

## Measurements still required before tuning

- Installed RAM and available memory under the TV's normal launcher workload.
- Actual EGL/OpenGL ES version and extension list reported by the running driver. Do not assume GLES 3.x from the GPU family.
- Physical panel resolution, current output mode, refresh rate, and whether 50/60 Hz modes are exposed.
- CPU core count/frequency, thermal behavior, and sustained frame-time under load.
- Actual input devices and key mappings (remote D-pad/Enter/Back, USB/Bluetooth controller, HDMI-CEC).
- Whether the installed Android 5.1 firmware accepts the Unity 2022.3 ARMv7 package and which graphics API is stable on this firmware.
- Live ADB query is currently blocked: the previously recorded target `192.168.1.47:5555` did not respond (TCP timeout 10060; ping reported DestinationHostUnreachable). `adb devices -l` currently lists only two offline emulator transports; no live TV metrics were collected.

## Initial build constraints

Keep the target 32-bit ARMv7 and Android 5.1-compatible. Do not select an API level, GLES version, render resolution, frame-rate target, or quality tier until the device values above are queried or measured. The 960x540 and 1280x720 modes are known candidate output modes, not a permission to lower the game's internal render scale without measurement.


## Current Unity Android configuration (2026-12-28)

Read-only inspection of the current `pvzecopavo` project found:

- Unity 2022.3.62f3, URP 14.0.12.
- `AndroidMinSdkVersion: 22` (matches Android 5.1); `AndroidTargetSdkVersion: 0` (automatic).
- `AndroidTargetArchitectures: 3`, i.e. ARMv7 + ARM64; a TV-specific package should be ARMv7-only if the device is confirmed 32-bit.
- Android Graphics API list is automatic and serializes to Vulkan (`GraphicsDeviceType.Vulkan`, 21) plus OpenGLES3 (11). OpenGLES2 is absent. This is the main compatibility risk for the reported Mali-450.
- Android default quality tier is index 2 (`Medium`). The Medium URP asset has render scale 1.0, HDR off, MSAA off, opaque texture on, main-light and additional-light shadows on (1024 maps), shadow distance 20, one cascade, and one additional light per object.
- Project color space is Linear. The generic default window size is 1920x1080; this does not prove the TV's actual Android surface size.

### Compatibility implications

Arm documents the Utgard Mali family as OpenGL ES 1.1/2.0 hardware; ES 3.0-3.2 and Vulkan are not supported on Utgard. Khronos conformance records the Mali-450 MP with OpenGL ES 2.0. Unity 2022.3 supports Android 5.1/API 22 and supports GLES2 at the Player level, although new projects omit GLES2 from their default API list. URP 14 changelog entries include GLES2-specific fallbacks, but the project's actual shaders/materials still need a dedicated GLES2 build and a real-device test.

**The shared Android settings remain unchanged.** Added `PavoPvZ.Editor.BuildCI.BuildAndroidGLES2Armv7`, a separate TV build entry point that temporarily selects ARMv7-only, GLES2, Gamma, ETC textures and 16-bit ETC2 fallback, writes `PAVOPVZ-PhilipsQM152E-ARMv7-GLES2-validation.apk`, and restores the previous architecture/API/color-space/texture settings in `finally`. The existing multi-architecture `BuildAndroidGLES2` entry point remains unchanged.

The first attempt used the existing multi-architecture entry point and began 5,645 native build tasks (ARMv7 + ARM64); it was deliberately stopped at 329 tasks to avoid spending disk/time on ARM64 for this 32-bit TV. It produced no APK. The two settings it had temporarily changed (color space and Android graphics API list) were restored to the exact Git baseline; the empty partial Burst output directory was removed.

Only after the TV is reachable should quality tier, color space, render scale, opaque texture, lighting/shadows, and input mappings be tuned.

References:

- [Unity 2022.3 Android requirements and graphics API support](https://docs.unity.cn/2022.3/Documentation/Manual/android-requirements-and-compatibility.html)
- [Arm Mali GPU hardware families (Utgard API support)](https://support.arm.com/documentation/100587/0101/The-Mali-GPU-Hardware-Families/About-the-Mali-GPU-hardware-families)
- [Khronos OpenGL ES conformant products (Mali-450 MP)](https://www.khronos.org/conformance/adopters/conformant-products/opengles)
- [URP 14.0 changelog (GLES2 fallback fixes)](https://docs.unity.cn/Packages/com.unity.render-pipelines.universal@14.0/changelog/CHANGELOG.html)

## ARMv7 GLES2 validation build result (2026-12-28/29)

The dedicated `BuildAndroidGLES2Armv7` entry point completed successfully in Unity 2022.3.62f3 batchmode:

- Unity build result: **Succeeded**, 0 errors, 17 warnings; BuildReport total size 1,056,102,787 bytes.
- APK: `Builds/Android/Validation/PAVOPVZ-PhilipsQM152E-ARMv7-GLES2-validation.apk` (116,106,143 bytes). SHA-256: `C218E763C28B1D73B7EDB11C6CF3E71CD0AA258B2241688FCC0140B89C14D1F4`.
- `aapt dump badging`: package `com.DefaultCompany.PAVOPVZ`, version `1` / `1.0`, minSdk 22, targetSdk 36, native code `armeabi-v7a`. Manifest declares OpenGL ES `0x20000` (GLES2). APK contains ARMv7 native libraries only; no ARM64 library.
- `apksigner verify --verbose --print-certs`: signature verifies using v1 and v2 schemes; signed with Unity Android debug certificate (SHA-256 `2364dcc5e2b7bb641ba160491811f2284c7924b46b300e4e6e3d58e1ea920b98`). This is a validation/debug APK, not a production-signed release.
- Temporary architecture, graphics API, color-space and texture settings were restored. The shared project PlayerSettings match their original build baseline after the build.
- Warnings include Unity Services project-unlink build warning and URP `CopyDepth` GLES implicit vector truncation warning. These need runtime/visual evaluation; no claim of zero warnings.
- The TV has not yet been tested: ADB to the last known `192.168.1.47:5555` was unreachable, so installation, launch, controls, frame rate and thermal behavior remain unverified. The APK is retained locally as the latest validation artifact.

Build log: `AuditReports/UnityEditor/2026-12-28-philips-armv7-gles2-build.log` (local ignored evidence).
