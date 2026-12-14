# SkyManager gameplay ports migration

- SkyManager identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5456-0`
- Canvas adapter identity: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579830-0`
- GobalEffManager target preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5086-0`
- PvPSelector target preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-6292-0`
- `SkyManager` now has one gameplay ports binding to the Canvas-owned adapter.
- The adapter implements `IGlobalEffectPresentation` and `IPvpTeamResolver`, and owns both former concrete UI references.
- The adapter delegates weather values to `GobalEffManager` and team queries to `PvPSelector`; `IsReady` preserves the old missing-selector guard.
- Scene save/reopen and all four GlobalObjectId checks: PASS
