# Battle roster presentation adapter migration

- Scene: `Assets/Scenes/level0.unity`
- LVManager component identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5454-0`
- BattlePlayerList component identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5914-0`
- Canvas root identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-914-0`
- New adapter component: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579828-0` on the always-active Canvas root
- LVManager no longer serializes or owns BattlePlayerList; it calls `IBattlePlayerRosterPresentation` through `BattlePlayerRosterPresentationRegistry`.
- The adapter owns the existing BattlePlayerList reference and preserves its activation-before-load behavior.
- Unused `FlagMeterui` serialized field removed; source search found no code reads. `FlagMeter.Instance` remains unchanged for active behavior.
- Scene save/reopen and existing GlobalObjectId checks: PASS
