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
