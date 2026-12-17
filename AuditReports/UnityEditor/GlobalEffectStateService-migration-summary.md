# Global effect state ownership migration

- Managers root identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-597-0`.
- New state service identity: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5460-0`.
- Existing GobalEffManager presenter identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5086-0`.
- Existing Canvas PvP adapter identity preserved: `GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-196579830-0`.
- Serialized legacy effects transferred in original order: 0.
- Existing EffImages bindings preserved: 6/6.
- `GlobalEffectStateService` now owns weather-derived active state and the PlantManager/ZombieManager speed-reset consequences.
- PlantManager and ZombieManager are explicit serialized Inspector dependencies; state evaluation no longer looks up those owners through static singletons.
- `GobalEffManager` now only presents the current state through the six original Image references and retains compatibility query/refresh methods.
- Gameplay has no Canvas dependency for global effect state; `SkyManager.RefreshGlobalEffects` calls `GlobalEffectStateRegistry` directly.
- `SkyManagerGameplayPortsAdapter` now owns only `PvPSelector` and `IPvpTeamResolver`.
- Preview Scene state-transition, duplicate-owner, event notification and icon-visibility checks: PASS.
- Scene save/reopen, existing GlobalObjectIds, six Image visual bindings and removal of legacy YAML fields: PASS.
