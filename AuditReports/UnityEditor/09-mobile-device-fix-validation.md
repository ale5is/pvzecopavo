# Mobile device compatibility and Sun animation validation

Date: 2026-12-25
Unity: 2022.3.62f3

## Mobile display

- Main game camera is constrained to the authored 16:9 viewport on mobile. Wider screens are pillarboxed and narrower screens are letterboxed, so the game does not reveal extra world content outside the intended composition.
- Boot and GameplayUI canvases use `MobileCanvasScalerPolicy`: Shrink on mobile/Android TV and Expand on desktop.
- The mobile resolution selector now changes URP render scale (50%, 62.5%, 75%, 87.5%, 100%) instead of calling unsupported Android display-mode changes. An unset mobile setting defaults to 100%.
- The desktop fullscreen toggle is hidden on mobile; the mobile resolution selector remains available.
- Android player settings: safe-area rendering constrained, `ForceInternetPermission=1`, and Android TV compatibility enabled. The generated APK manifest still needs inspection in the fresh CI artifact.

## Online networking

- Unity PlayerSettings now forces the Android Internet permission; generated-manifest verification is pending with the next APK.
- Relay and LAN failure details are propagated to the connection UI instead of being reduced to generic messages.
- LAN transport remains fail-closed when the device does not have the required certificate/key material. Relay runtime connectivity still requires a real device/network test; no live Relay session was executed in this validation.

## Collectible Sun animation

- Added an Android OpenGLES2-only bridge that copies the existing Animator material-property values into each Sun part's unique material before rendering. It is limited to the Sun prefab and does not change desktop rendering.
- The Sun uses the `LitPlantShader2` GLES2 fallback. That shader compiled in the earlier GitHub Android GLES2 build #51728736215 without shader errors; the newly added bridge still requires a fresh player build and target-device visual test.
- The source clip keeps `SUN1` stationary; `SUN2` and `SUN3` are the animated parts. Regression checks verify those two values change and that the bridge transfers them to materials.

## Validation

- Mobile display policy: 12/12 checks passed, including 16:9, ultrawide and 4:3 viewport calculations, URP render-scale application, and percentage labels.
- Sun animation: 3/3 checks passed, including Android GLES2 gating, prefab/material wiring, and Animator-to-material property transfer without Animator rebind.
- Full Unity project audit completed: 13 scenes and 250 prefabs inspected; 0 missing scripts; 2 missing serialized references. Both are existing `FTRuntime.SwfClip` references in `Assets/GameObject/Zombie_digger.prefab` and `Assets/Scenes/PrototypeStaging.unity`; the baseline audit also reported 2.
- The Philips/Mali-450 device was not connected, so launch, actual GLES2 animation appearance, and live networking remain pending on-device verification.
