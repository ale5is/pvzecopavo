# UIManager legacy scene bindings restoration — 2026-12-20

## Finding

The pre-migration `level0` recovery snapshot showed that the original `UIManager` component had references for `BattleUI`, `SetPanel`, `LastStandBtn`, `chatInput`, `ChatBox`, `OutChatBox`, `OpenChatButton` and `QuickChatGroup`. After the additive scene split, the `GameplayUI` `UIManager` component `5764` retained the fields in code but all eight serialized values were null. Several of those nulls made live controller paths no-op: `LVManager` checks `UIManager.Instance.LastStandBtn`, toggles `UIManager.Instance.BattleUI`, and `UIManager.OpenBattleUI` uses `SetPanel` and `QuickChatGroup`.

## Restored references

The following six references were restored to their original same-scene targets:

| UIManager field | Target | Exact identity |
|---|---|---|
| `BattleUI` | `Canvas/Battle` | GameObject `1153` |
| `SetPanel` | `Canvas/SetPanel` | `SetPanel` component `6204` |
| `LastStandBtn` | `Canvas/Battle/LastStandBtn` | GameObject `1022` |
| `chatInput` | `Canvas/Chatbox/InputField` | `ChatInput` component `2015389941` |
| `OpenChatButton` | `Canvas/OpenChatBtn` | GameObject `539` |
| `QuickChatGroup` | `Canvas/MoreOption/QuickChatPage` | GameObject `69` |

`ChatBox` and `OutChatBox` intentionally remain null. The ChatTextHistory and OutChatMessage presentation migrations explicitly leave those roots unbound to `UIManager`; their existing tests verify that ownership boundary. No runtime `UIManager` or `LVManager` behavior was changed in this repair.

## Regression guards

- `UIManagerFocusOverlayMigration` now checks all six serialized references by property type, local fileID and (for GameObjects) name; it also checks that `ChatBox` and `OutChatBox` remain null.
- The validator verifies that `LastStandBtn` retains exactly one persistent Button callback to the same `UIManager` component `5764`, method `StartLastStand`.
- The validator still verifies unique `IUIFocusOverlay` provider discovery, the existing overlay root and scene save/close/reopen.
- `Tools/test_ui_manager_focus_overlay_migration.py`: **5/5 PASS**; `test_chat_text_history_presentation_registry.py`: **6/6 PASS**; `test_out_chat_message_presentation_registry.py`: **7/7 PASS**.

## Validation

- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: **PASS**, batch return code 0. The new UIManager binding validator passed as part of the run.
- Full Python Tools suite: **865/865 PASS**; `compileall Tools` and `git diff --check`: PASS.
- The refreshed Canvas field inventory now includes the six restored UIManager dependencies and excludes the eight stale BattlePlayerList animation-array rows: **421 rows**. Exact subtree dependency matrix: **25 directed pairs / 29 candidate edges**; reports 45–47 were regenerated from graph 42.
- Unity inventory: 768 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts and zero unresolved persistent UnityEvent methods. The two previously documented `FTRuntime.SwfClip._clip` references remain unresolved. The only compiler warning is the pre-existing CS0219 in `ZombieManager.cs:1635`.
- The single JSON parse error logged during `ProfileStorageServiceMigration.ValidateFilesystemRoundTrips` is from its intentional malformed-profile negative fixture; the migration and full batch audit both passed.
- Evidence: `AuditReports/42-scene-reference-graph.csv`, `AuditReports/UnityEditor/00-summary.md` and `Logs/PvZ-full-audit-2026-12-20-uimanager-bindings.log`.
- No Player build or broad gameplay Play Mode parity run was performed.
