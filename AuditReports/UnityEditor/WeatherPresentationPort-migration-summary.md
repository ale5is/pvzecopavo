# Weather presentation ports after Managers extraction

- Gameplay owner: Assets/Scenes/GameplayWorld.unity/Managers (GlobalObjectId_V1-2-687f4fc9ce56b984fb80e4914e3d4344-5456-0 for SkyManager).
- Camera owner remains Assets/Scenes/level0.unity/Main Camera; WeatherWorldPresentationAdapter identity: GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5185-0; separate CameraVolumePresentationAdapter identity: GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5186-0.
- Camera adapter preserves the original NormalLightning, ScrollFog, Rain, Snow and Hail targets; the Snow ExternalForces module and its Particle System Force Field remain in the camera hierarchy.
- Canvas weather adapter identity remains GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579829-0; it retains the existing inactive Canvas/Battle/Timetable component (6193).
- WeatherPresentationRegistry exposes IWeatherPresentation from Canvas without a serialized SkyManager-to-Canvas reference.
- WeatherWorldPresentationRegistry exposes IWeatherWorldPresentation from Main Camera without serialized GameplayWorld-to-camera references.
- CameraVolumePresentationRegistry exposes ICameraVolumePresentation independently from the five weather visuals; Timetable binds the Volume capability without making WeatherWorldPresentationAdapter own post-processing.
- SkyManager resolves weather state, Canvas presentation, camera presentation and audio through runtime capabilities; Timetable resolves LV and NormalSprite through their runtime owners.
- ISkyWeatherAudioCommands remains provided by CoreServices AudioManager; audio receives weather intensity values and no longer reads SkyManager state.
- AuditReports/54-weather-presentation-port-bindings.csv records seven same-scene provider bindings: one Canvas timetable binding, five camera-owned weather visuals, and one independent camera Volume binding.
- Exact scene graph confirms zero cross-scene serialized object references after the Managers move.
- Editor audit and static contract checks: PASS. Runtime PlayMode readiness is tracked separately.
