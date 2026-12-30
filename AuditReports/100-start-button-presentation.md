# StartButton label and hover-light view extraction — 2026-12-19

## Ownership change

`StartButton` no longer serializes the `StartText` reference or owns the hover-light `Image` lookup. Each original StartButton GameObject now has a same-object `StartButtonViewAdapter` implementing `IStartButtonView`; the adapter owns the label reference and lazily resolves the existing optional child named `Light`. `StartButton.StartText` remains a public writable compatibility property, while pointer/click handlers, readiness flow, persistence call, audio feedback and client/host start behavior remain on the controller.

| Chooser | Original GO / controller | New adapter | Original Text GO / component |
|---|---|---|---|
| SeedChooser | `1092 / 5939` | `196579877` | `1390 / 1654311557` |
| ZombieChooser | `1415 / 6243` | `196579878` | `1209 / 2016211445` |

Both adapters are attached to their original StartButton GameObjects and point to the exact original Text components. `SeedChooser.startButton` remains `5939`; `ZombieChooser.startButton` remains `6243`. Both buttons preserve `activeSelf=true` and `activeInHierarchy=false` under the inactive Battle hierarchy. The `Light` child and Image are unchanged and discovered lazily by the adapter; the adapter has no Awake/OnEnable/OnDisable callback.

## Validation

- Focused Unity `StartButtonPresentationMigration.RunBatch`: PASS. It verifies same-object adapter identity, both original Text IDs, optional Light lookup, writable compatibility getter/setter, pointer enter/exit behavior, original chooser-to-controller references, inactive hierarchy, and GameplayUI close/reopen without saving changes.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS; the registered StartButton validator and all other registered validators completed. Audit summary: **756 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts, two previously documented missing SWF references, 186 persistent UnityEvents and zero unresolved target methods**.
- Focused Python StartButton migration tests: **7/7 PASS**. Full Python Tools suite: **841/841 PASS**, with `ResourceWarning` treated as an error. `compileall Tools` and `git diff --check`: PASS.
- Canvas field inventory: **423 rows**, two `StartButtonViewAdapter.startText` bindings, zero stale `StartButton.StartText` rows. No persistent UnityEvent targets either new adapter.
- Exact scene graph: **12,945 rows / 9,161 scene-object edges**, 38 root-dependency groups, three cross-root pairs / 11 edges, and 27 Canvas subtree groups. Component index: **5,027** components, including both StartButton adapters.
- SCRIPT_MAP: **756 C# paths**; zero missing metadata GUIDs, missing catalog rows, or stale catalog rows. The existing `SwampStone.cs` basename collision remains represented as two distinct paths.
- Unity's save/reopen validation reserialized unrelated adapter YAML blocks and produced line-ending/whitespace noise. `GameplayUI.unity` was restored from committed HEAD and only the two exact StartButton adapter bindings were reapplied; the final scene diff is limited to those bindings and passes `git diff --check`.

Unity evidence is retained in `AuditReports/UnityEditor/StartButtonPresentation-validation.log` and the full project audit summary. No Player build or broad multiplayer/gameplay Play Mode parity run was performed.
