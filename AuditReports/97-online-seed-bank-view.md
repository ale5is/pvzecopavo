# OnlineSeedBank card-slot parent extraction — 2026-12-19

## Ownership change

The four `OnlineSeedBank` controllers no longer serialize their `group` parent Transform. Each `CardPanel` has a same-object `OnlineSeedBankViewAdapter` implementing `IOnlineSeedBankView`; the public writable `OnlineSeedBank.group` compatibility property forwards to `Group`. The controller retains `OwnerShow`, card count, cooldown/selection state, slot mappings and all spawn/selection behavior.

| Player slot | CardPanel GameObject / OnlineSeedBank | Adapter | Original group Transform | Preserved OwnerShow |
|---|---|---|---|---|
| Host | `995` / `5841` | `196579872` | `4791` (GO `1412`) | `6339` |
| Player 2 | `71418993` / `71418995` | `196579873` | `1437136681` (GO `1437136680`) | `475705163` |
| Player 3 | `953539084` / `953539086` | `196579874` | `1607288483` (GO `1607288482`) | `1549315575` |
| Player 4 | `1341827510` / `1341827512` | `196579875` | `345211205` (GO `345211204`) | `968704167` |

`SpawnCardSlot` still checks the same group binding and parents every instantiated `UIPlantCard` under that exact Transform. The adapter has no `Awake`, `OnEnable`, or `OnDisable` callback; lazy same-object discovery works while the `Battle` hierarchy is inactive. No card data, OwnerShow relationship, card-slot GameObject, or child hierarchy changed.

## Validation

- Focused Unity `OnlineSeedBankPresentationMigration.RunBatch`: PASS. It verifies lazy pre-Awake getter/setter compatibility, all four controller/adapter/group identities, the four OwnerShow links, card startup state, inactive hierarchy and saved-YAML close/reopen.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; all registered validators completed. Full audit summary: 750 scripts, 250 prefabs, 13 scenes, zero Missing Scripts, two previously documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python tests: **6/6 PASS**; SCRIPT_MAP tests **11/11 PASS**; GameplayUI scene tests **5/5 PASS**.
- Full Python Tools suite: **821/821 PASS**, with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory remains **423 rows**: four `OnlineSeedBank.group` bindings now belong to `OnlineSeedBankViewAdapter`, zero stale controller group rows, and all four `OnlineSeedBank.OwnerShow` references remain.
- Exact scene graph: **12,939 rows / 9,158 scene-object edges**, 38 root-dependency groups, three cross-root pairs / 11 edges, and 27 Canvas subtree groups. Component index: 5,024 components, including four OnlineSeedBank view adapters.
- SCRIPT_MAP: **750 C# paths**; zero missing metadata GUIDs, missing catalog rows, or stale catalog rows. The existing `SwampStone.cs` basename collision remains preserved as two distinct paths.

Unity evidence is retained in `AuditReports/UnityEditor/OnlineSeedBankPresentation-validation.log` and the full project audit summary. No Player build or multiplayer Play Mode parity run was performed. Runtime multiplayer match behavior still needs a later Play Mode pass.
