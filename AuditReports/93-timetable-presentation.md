# Timetable weather/time view adapter extraction — 2026-12-19

## Ownership boundary

`Timetable` remains the weather/time controller, singleton compatibility entry point and `IMapFocusPresentation` provider. Its eleven serialized UI references moved to `TimetableViewAdapter` on the same `Canvas/Battle/Timetable` GameObject. The controller now dispatches through `ITimetableView` and no longer imports `UnityEngine.UI` or serializes `Text`, `Image` or `Transform` presentation targets.

The view provider is resolved lazily from the same GameObject, not only in `Awake`: the existing `WeatherPresentationAdapter` on the active Canvas root can call `Timetable.UpdateTime`, `UpdateWeather` or `UpdateWeatherReport` while the Timetable hierarchy is still inactive. `TimetableViewAdapter` deliberately has no `Awake` or `OnEnable` lifecycle dependency.

## Exact serialized scene evidence

- Original `Canvas/Battle/Timetable` GameObject `1367` and controller component `6193` remain unchanged. The object retains `activeSelf = 1` and `activeInHierarchy = false`.
- New same-object `TimetableViewAdapter` component `196579865` owns all eleven original references: TimeText `4790`, WeatherText `1370891949`, TemperatureText `1251857427`, WindText `1886223270`, WindPointer `4807`, TemptMeter `1041341942`, CurrWeather `889728513`, NextWeather `1656155659`, NextWeatherText `1153165809`, NextWeather2 `528173925`, and NextWeather2Text `1141013865`.
- Original wind settings `maxShakeAngle = 30` and `shakeFrequency = 5` remain serialized on `Timetable`. `WeatherPresentationAdapter` component `196579829` on Canvas root `914` still targets the original controller component `6193`.
- Existing time formatting, current-weather labels/sprites, wind angle, forecast slots, temperature meter color/fill/text, map-focus updates, `ClientSyn`, `LvReset`, and public controller methods are retained. Forecast unknown-type handling preserves the existing icon while clearing the label.
- No external script references the removed view fields, and no persistent Button/Slider UnityEvent targets either the controller or new adapter.

## Validation

- `TimetablePresentationMigration` is registered in `ProjectAuditRunner`. Its fixture calls `UpdateTime(125)` before the inactive controller's `Awake`, verifies lazy same-object provider discovery, then checks wind, current weather, forecast and temperature presentation operations. It also checks all eleven exact scene targets, inactive hierarchy state, the unchanged WeatherPresentationAdapter binding and GameplayUI save/close/reopen.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**; `TimetablePresentationMigration` and all other registered validators completed.
- Full Python Tools suite: **797/797 PASS** with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Unity inventory: 13 scenes, 250 prefabs, 741 MonoScripts, zero Missing Scripts. Two existing missing serialized references remain: `FTRuntime.SwfClip._clip` in `Assets/GameObject/Zombie_digger.prefab` and `Assets/Scenes/PrototypeStaging.unity`; neither is introduced by this migration.
- SCRIPT_MAP: **741 C# paths**, zero missing metadata GUIDs/catalog rows/stale rows. Refreshed Canvas field inventory: 423 rows; all eleven Timetable view bindings belong to `TimetableViewAdapter`, with no stale controller view rows.
- Exact graph: **12,919 rows / 9,148 scene-object edges**, 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups and zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/00-summary.md`, `AuditReports/UnityEditor/TimetablePresentationMigration-validation.log`, and `AuditReports/40-canvas-script-field-dependency-audit.csv`.
