# UIPlantCard view adapter extraction — 2026-12-19

## Ownership change

`UIPlantCard` no longer serializes or resolves its `Image`, mask `Image`, or sun-cost `Text` fields. The same-object `UIPlantCardViewAdapter` implements `IUIPlantCardView` and lazily resolves the original root Image plus the existing children named `mask` and `CardSunNumText`. The adapter owns original-sprite capture/restore, material cloning, `CardState` styling, cooldown fill, `_OpenGray`, sprite assignment and sun-cost text updates.

The controller retains its gameplay and lifecycle responsibilities: `CanPlace`/`WantPlace`, plant preview and chooser decisions, `ownerSeedBank`, PlayerManager/LVManager subscriptions, cooldown coroutine timing, Imitater behavior and public compatibility methods. The adapter has no lifecycle callbacks. Existing child lookup behavior is preserved, and every known UIPlantCard owner has exactly one adapter.

## Preserved serialized identities

| Owner | Original controller | New adapter | Original Image / mask / text |
|---|---:|---:|---|
| `GameplayUI` card GO `1504` | `6318` | `196579879` | `6319 / 113938289 / 825813082` |
| `GameplayUI` card GO `1508` | `6322` | `196579880` | `6323 / 2010275162 / 1335216642` |
| `GameplayUI` card GO `1511` | `6326` | `196579881` | `6327 / 364691344 / 1690015225` |
| `GameplayUI` card GO `1513` | `6330` | `196579882` | `6331 / 650840121 / 1585095843` |
| `UICard` prefab root GO `1709254077376921` | `114099118695303065` | `196579883` | `114884547391421755 / 114589667821646929 / 5309562981455659621` |

All four `ownerSeedBank` links remain unchanged: `5841`, `953539086`, `71418995`, and `1341827512`. The four scene controllers and the prefab controller keep their original fileIDs; only the adapter components were added. The former serialized view fields were null on all five owners and are now removed.

No persistent UnityEvent or AnimationEvent targets `UIPlantCard` methods. `UIPlantCardAnimation`, `SeedBank`, `OnlineSeedBank`, `GuestPlayerManager` and `BattlePlayerList` continue to use the existing controller API.

## Validation

- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS. Its registered `UIPlantCardPresentationMigration.ValidateCurrentProject` fixture verifies lazy root/child binding, original sprite restoration, sun text, cooldown fill, all four `CardState` visual states, independent material clones and fail-closed behavior without a view. It also verifies the prefab and all four scene identities, owner links, saved YAML and scene close/reopen. Inventory: **759 MonoScripts, 250 prefabs, 13 scenes**; **0 Missing Scripts**, **2 previously documented missing SWF references**, **186 persistent UnityEvents**, and **0 unresolved UnityEvent target methods**. All registered migration validators completed.
- Focused UIPlantCard tests: **5/5 PASS**; SCRIPT_MAP tests: **11/11 PASS**; GameplayUI scene tests: **5/5 PASS**; scene dependency report tests: **4/4 PASS**.
- Full Python Tools suite: **846/846 PASS**, with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- SCRIPT_MAP: **759 C# paths**, zero missing metadata GUIDs, missing catalog rows or stale catalog rows. The existing `SwampStone.cs` basename collision remains two distinct paths.
- Canvas field inventory remains **423 rows**. Exact scene graph: **12,953 rows / 9,165 scene-object edges**, 38 root groups, three cross-root pairs / 11 edges and 27 Canvas subtree groups. Component index: **5,031** rows; `GameplayUI`: **3,523** components.

Evidence is retained in `AuditReports/UnityEditor/00-summary.md`, `AuditReports/43-scene-component-fileid-index.csv`, `AuditReports/45-scene-object-reference-edges.csv`, the successful full Unity log in the ignored local `Logs/` folder, and `Assets/SCRIPT_MAP.csv`. No Player build or gameplay Play Mode parity run was performed.
