# SkyManager gameplay ports migration

- SkyManager identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5456-0`
- GobalEffManager target preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5086-0`
- PvPSelector target preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-6292-0`
- `GobalEffManager` implements `IGlobalEffectPresentation` and receives `IWeatherStateProvider` rather than reading `SkyManager.Instance`.
- `PvPSelector` implements `IPvpTeamResolver`; `SkyManager` no longer references the concrete selector type.
- FormerlySerializedAs field migration, scene save/reopen and GlobalObjectId checks: PASS
