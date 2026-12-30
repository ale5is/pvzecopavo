# StatsRecorder migration

- Scene: `Assets/Scenes/level0.unity`
- SkyManager identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5456-0`
- GameManager identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-1776070181-0`
- StatsManager UI component identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5721-0`
- `StatsRecorder` now owns profile-stat mutation and capacity initialization independently of the inactive StatisticsPage UI.
- `StatsManager` remains the UI presenter and forwards legacy Add/Clear calls to the service.
- Neither `SkyManager` nor persistent `GameManager` serializes or reads the `StatsManager` component; all profile-stat writes/capacity initialization use `StatsRecorder`.
- `StatsManager` remains the UI presenter; UI-only calls (`LoadStats`, `CloseViwer`) remain on StatsManager.
- 22 gameplay write callsites now call `StatsRecorder`; no `StatsManager.Instance.AddStatsNum` or `GameManager.Instance.StatsManager` source references remain.
- Editor behavior checks: capacity initialization, positive/negative saturation, add, clear and null-GameManager guards all PASS using a temporary in-memory StatsAcvSave; the original profile-save object and static GameManager reference were restored before exit.
- Scene save/reopen and component GlobalObjectId checks: PASS
