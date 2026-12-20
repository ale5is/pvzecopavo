# SkyManager late camera-weather binding and full reset regression — 2026-12-20

## Finding

- `GameplayWorld` is loaded before `CameraPresentation` by the additive bootstrap. `SkyManager.OnEnable` and `Start` can therefore run while `WeatherWorldPresentationRegistry.Current` is still null.
- Before this correction, `SkyManager.Start` initialized `RainEmissionModule`, `SnowEmissionModule` and `HailEmissionModule` only when the camera presentation provider already existed. The later `WeatherWorldPresentationAdapter.OnEnable` registered the provider, but `SkyManager` did not observe the registry change.
- `LVManager.ResetScence` calls `SkyManager.ResetAll`, which calls `ClearAllWeather` and `SetSnowScale(0, isDirect: true)`. The particle reference was now available, but the cached `SnowEmissionModule` was still its default struct value; writing `rateOverTime` raised `NullReferenceException`. The same lifecycle gap affected rain and hail module caches.

## Correction

- `SkyManager.OnEnable` subscribes to `WeatherWorldPresentationRegistry.Changed`; `OnDisable` unsubscribes to avoid stale callbacks.
- The shared `BindWeatherParticleModules` method refreshes each emission module from the currently registered camera-owned ParticleSystem references.
- When a ready provider registers, `HandleWeatherWorldPresentationChanged` binds the modules and reapplies the current weather emission rates through `RefreshPerformanceWeatherParticles`.
- `Start`, performance refresh, and all three direct weather-scale entry points also bind modules before using them. The world manager remains dependent on `IWeatherWorldPresentation`/the registry rather than owning or serializing camera objects.

## Verification

- Test-first regression assertion added to `Tools/test_weather_presentation_port.py`; focused weather presentation tests: **10/10 PASS**.
- Full Python Tools suite: **894/894 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Unity 2022.3.62f3 Play Mode `SceneRuntimeReadinessSmokeTest.BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry`: **1/1 PASS**. The test now invokes the real `LVManager.ResetScence` rather than only the leaf cleanup helper. It verifies that the active pooled particle and runtime probe are destroyed; PlantManager, ZombieManager, LV, LVManager, SkyManager, PlayerManager and MapManager retain their identities; `Managers/RuntimeObjects` remains the same empty Transform; and the map registry is cleared.
- Full Unity `ProjectAuditRunner.RunBatch` completed all registered validators. Fresh audit: Unity 2022.3.62f3, 774 MonoScripts, 250/250 prefabs, 13/13 scenes, 0 Missing Scripts, 2 previously documented missing SWF object references, 186 persistent UnityEvents and 0 unresolved event target methods. `AuditReports/UnityEditor/00-summary.md` was refreshed.

## Scope still not covered

- The smoke starts from the additive boot path without starting a real level, so this specifically validates the camera-provider late-registration path and the full reset method with an empty runtime map list. It does not yet prove a populated multi-map level start/restart, map switching, visual weather parity, Android hardware, or LAN/Relay gameplay.
- No Player build was needed for this focused Editor regression. The previous Windows/Android build results remain separate and unchanged.
