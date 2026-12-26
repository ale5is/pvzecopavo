# PlayerShow visual binding extraction — 2026-12-19

## Ownership change

The four `PlayerShow` components under `Canvas/Battle/PlayerList` retain their multiplayer/controller responsibilities, pointer handlers, `OnlineSeedBank` references and runtime plant/zombie preview state. Only the three view references (`State`, `MapSprite`, `nameText`) move to a same-GameObject `PlayerShowViewAdapter` through `IPlayerShowView`.

| Player slot | Original GameObject / PlayerShow | Adapter | Preserved view targets | Preserved SeedBank |
|---|---|---|---|---|
| Host | `1556` / `6339` | `196579868` | `329622703`, `927588019`, `2093904594` | `5841` |
| Player 2 | `475705161` / `475705163` | `196579869` | `1437482179`, `1202553517`, `1606813771` | `71418995` |
| Player 3 | `1549315573` / `1549315575` | `196579870` | `1324607855`, `2067683584`, `1482706695` | `953539086` |
| Player 4 | `968704165` / `968704167` | `196579871` | `939135169`, `1063993273`, `769108209` | `1341827512` |

The compatibility properties remain public and writable, so `BattlePlayerList` continues to read/write `show.nameText`, `show.MapSprite`, and `show.IsPrepare` without changing its controller references. `PlayerShow` still owns `SeedBank`, `plantInGrid`, and `zombieInGrid`; the four PlayerShow GameObjects, their children, and their inactive-in-hierarchy startup state are unchanged. The view adapter adds no `Awake`, `OnEnable`, or `OnDisable` callback.

## Validation

- Focused Unity `PlayerShowPresentationMigration.RunBatch`: PASS. Four same-object providers, exact component/target fileIDs, preserved `BattlePlayerList` slot references, inactive hierarchy, SeedBank/preview state, and saved-YAML close/reopen all verified.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; all registered validators completed. Full audit summary: 747 scripts, 250 prefabs, 13 scenes, zero Missing Scripts, two previously documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods.
- Focused Python tests: **7/7 PASS**; SCRIPT_MAP tests **11/11 PASS**; GameplayUI scene migration tests **5/5 PASS**.
- Full Python Tools suite: **815/815 PASS**, with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Static inventory: 423 Canvas field rows; 12 bindings now belong to `PlayerShowViewAdapter`, zero stale `PlayerShow.State` / `MapSprite` / `nameText` rows, and all four `PlayerShow.SeedBank` bindings remain on the controllers.
- Exact scene graph: 12,931 rows / 9,154 scene-object edges; 38 root-dependency groups; three cross-root pairs / 11 edges; 27 Canvas subtree groups. Component index: 5,020 components, including four PlayerShow view adapters.
- SCRIPT_MAP: 747 C# paths; zero missing metadata GUIDs, missing catalog rows, or stale catalog rows. The existing `SwampStone.cs` basename collision remains preserved as two distinct paths.

Unity evidence is retained in `AuditReports/UnityEditor/PlayerShowPresentation-validation.log` and the full project audit summary. No Player build or broad gameplay Play Mode parity run was performed. The change is validated through Unity Editor composition/reopen checks and exact serialized references; multiplayer match behavior still needs a later Play Mode pass.
