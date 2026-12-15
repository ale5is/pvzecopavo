# Weather presentation port migration

- Scene: `Assets/Scenes/level0.unity`
- SkyManager identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5456-0`
- AudioManager identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-6149-0`
- Timetable identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-6193-0`
- Canvas root identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-914-0`
- New WeatherPresentationAdapter: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579829-0` on the always-active Canvas root
- SkyManager now consumes `IWeatherPresentation`; it no longer references the concrete Timetable type.
- SkyManager consumes `ISkyWeatherAudioCommands` through a serialized MonoBehaviour port; `FormerlySerializedAs` preserved the existing AudioManager component reference. AudioManager receives weather intensity values and no longer reads SkyManager state.
- Timetable consumes `IWeatherStateProvider` from `WeatherStateRegistry`; it no longer references the concrete SkyManager type.
- The adapter owns the existing inactive Canvas/Battle/Timetable component reference and delegates time/weather/report updates.
- Scene save/reopen and existing GlobalObjectId checks: PASS
