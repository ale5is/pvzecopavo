# MapBase dormant manager-reference cleanup

## Scope and evidence

The seven map prefabs referenced by `Assets/Resources/GameConf.asset` were checked by exact prefab GUID, root GameObject fileID, `MapBase` component fileID, and component script GUID. The four inherited serialized fields (`skyManager`, `lv`, `seedBank`, and `playerManager`) were null in the five prefabs that explicitly serialized them and absent/default-null in `BackSwamp` and `PvPYard`. No runtime assignment paths or serialized UnityEvent/reflection consumers were found for these fields. The earlier unused `gameManager` field is also included in the current Editor/Python guard so that its removal remains covered.

The cleanup removes those four fields from `MapBase` and removes only their four null YAML keys from `BackYard`, `CustomYard`, `FrontSwamp`, `FrontYard`, and `Roof`. `BackSwamp` and `PvPYard` already omitted the keys and remain unchanged. All seven GameConf references and map component identities remain unchanged.

## Behavior deliberately preserved

This is a dead serialized-reference cleanup, **not** a restoration of the dormant gameplay features:

- `GetIsDay()` remains public and always returns `false`, matching the old null-`skyManager` branch. `LightOpenClose()` therefore retains its previous `!GetIsDay()` result.
- `GetTimeTempt()` was private and had no callers outside `RefreshNatureTemperature()`; it is removed.
- `RefreshNatureTemperature()` remains public as an explicit no-op. Previously it returned immediately because `skyManager` and `lv` were null, before writing `natureTempt` or `targetTempt`.
- `SkySunCondition()` remains protected and always returns `true`, matching the old null-field behavior. Infinite-sun/no-cooldown and LastStand suppression are **not** activated.

The existing subclass callsites of `SkySunCondition()` in `BackYard`, `CustomYard`, `FrontYard`, and `Roof` are preserved. No singleton replacement or caller/UI changes are part of this cleanup.

## Validation

`Tools/test_mapbase_unused_game_manager_field_migration.py` checks all seven exact GameConf prefab/component identities, absent serialized keys (the null-default proof), removed field/assignment absence in `MapBase`, retained null-derived method behavior, and the subclass/API callsite contract. `MapBaseUnusedGameManagerFieldMigration.ValidateCurrentProject()` provides the corresponding Unity Editor validation for all seven prefab identities and field absence.

The current Editor guard also includes the previously removed `gameManager` field so that its earlier five-prefab null-key cleanup remains protected by the same regression test. The prefab GUID parser accepts Windows CRLF metadata lines. Final validation on 2026-12-18: focused tests **5/5 PASS**; `ProjectAuditRunner.RunBatch` PASS under Unity 2022.3.62f3; full Tools suite **605/605 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS.
