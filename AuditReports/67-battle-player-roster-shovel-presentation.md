# BattlePlayerList Shovel presentation port (2026-12-18)

`UIManager.BattlePlayerList` was a duplicate serialized reference to the same `BattlePlayerList` component already owned by `BattlePlayerListPresentationAdapter` on the always-active Canvas root. Batch 34 removes the intermediate static registry: UIManager now resolves and caches the adapter, and LVManager plus both Shovel animation paths use that cached interface.

## Runtime boundary

- `IBattlePlayerRosterPresentation` now includes `PlayShovelAnimation(Vector2 gridPos, int sound, string playerName)` alongside `LoadAllSeedBank`.
- `BattlePlayerListPresentationAdapter` delegates the new method to its existing `battlePlayerList` binding and no longer has registry lifecycle callbacks.
- UIManager resolves exactly one `IBattlePlayerRosterPresentation` provider from the Canvas hierarchy during Awake and clears the cached reference on destruction. `LVManager` and `Shovel` dispatch through this cached provider, preserving grid position, player name and sound values `2` (snow) / `1` (plant). `BattlePlayerList.PlayShovelAnimation` itself was not modified.
- Removed only the `UIManager.BattlePlayerList` field and its duplicate `BattlePlayerList: {fileID: 5914}` YAML binding. The adapter binding remains `battlePlayerList: {fileID: 5914}`.

## Exact scene/lifecycle evidence

- Canvas root GameObject `914` remains active. UIManager component `5764` remains on that root with script GUID `8fee9c72e836bc0b2aee6c80f9b602fb` and no longer serializes `BattlePlayerList`.
- `BattlePlayerListPresentationAdapter` component `196579828` remains on active Canvas root `914`, script GUID `9058301c3b7ca984ba7b6d33f65f9ee0`, and retains `battlePlayerList: {fileID: 5914}`.
- Original BattlePlayerList component `5914` remains on PlayerList GameObject `1069`, whose startup `m_IsActive: 0` state is preserved. The adapter remains enabled/active independently of the inactive target GameObject.
- No hierarchy, visual, animator, PlayerList component or animator-reference changes were made.

## Batch 34 — static registry removed

- `BattlePlayerRosterPresentationRegistry.cs` and its `.meta` file were deleted. `UIManager` resolves the adapter from the active Canvas hierarchy, and `LVManager.LoadBattlePlayerList` plus both Shovel paths use `UIManager.BattlePlayerRosterPresentation`.
- `BattlePlayerRosterShovelPresentationMigration` now explicitly invokes the private resolver in EditMode before asserting the cached provider, because opening a scene asset does not execute runtime `Awake`. The existing PlayerList inactive startup state and adapter activation-before-load behavior are still checked.
- No scene YAML or hierarchy changes were made. Static source audit and script map are current at 802 C# scripts with zero missing GUIDs or catalog rows; report 52 now contains 519 manager dependency edges and no roster-registry edge. Focused tests pass (roster 8/8, Shovel 6/6, script map 11/11, scene component report 4/4); full Python suite **985/985 PASS**. GitHub and Unity runtime validation remain pending.

## Editor validation and static reports

- `BattlePlayerRosterShovelPresentationMigration` is wired into `ProjectAuditRunner.RunBatch`. It checks the exact UIManager/adapter/target fileIDs, active Canvas and adapter, inactive PlayerList startup state, absence of the field in compiled UIManager and `SerializedObject`, the adapter's serialized target and method delegation, both Shovel callsites, then saves/reopens GameplayUI and rechecks the serialized YAML bindings.
- `AuditReports/53-battle-player-roster-presentation-binding.csv` now documents the adapter as the owner and both Shovel dispatches as consumers. `AuditReports/22-unity-serialized-field-candidates.csv` no longer lists `UIManager.BattlePlayerList`; `Assets/SCRIPT_MAP.csv` was regenerated for 663 C# files with zero missing GUIDs, missing catalog rows or stale catalog rows.
- Focused Python tests: `test_battle_roster_presentation_port.py` **8/8 PASS**; `test_generate_script_map.py` **8/8 PASS**. Full Python suite with `ResourceWarning` treated as an error: **630/630 PASS**; `compileall Tools` and `git diff --check` PASS (only existing LF/CRLF normalization notices). Direct source/YAML/report22 cross-check PASS.
- Prime's preceding Unity 2022.3.62f3 run confirmed both ChatText/OutChat PlayMode smoke tests **1/1 PASS** and `ProjectAuditRunner.RunBatch` inspected 13 scenes / 250 prefabs with zero Missing Scripts and two known unresolved SWF references. The new BattlePlayerList validator has not yet been run in Unity; prime must rerun `ProjectAuditRunner.RunBatch` to validate its save/reopen path.
- No commit or push was performed.
