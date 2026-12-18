# LogPanel presentation registry migration — 2026-12-18

## Scope and ownership

The existing `Canvas/logPanel` remains a view owned by `GameplayUI`. The migration removes the concrete serialized `UIManager.LogPanel` dependency and replaces it with `ILogPanelPresentation` plus `LogPanelPresentationRegistry`. The concrete `LogPanel` implements the provider contract in place; no new visual object or layout change is introduced.

`UIManager.Awake` searches its complete child hierarchy with `GetComponentsInChildren<MonoBehaviour>(true)`, so the inactive panel is discoverable. It requires exactly one provider, registers it, and unregisters by identity in `OnDestroy`. The registry rejects a competing provider, tolerates destroyed Unity objects, and clears its static state at `SubsystemRegistration`. The `UIManager.LogPanel` compatibility property returns the interface from the registry.

## Preserved serialized graph

| Object/component | Exact identity | Preserved data |
|---|---:|---|
| Canvas GameObject | `914` | Existing GameplayUI Canvas root |
| UIManager component | `5764` | Existing component identity; concrete LogPanel field removed |
| `Canvas/logPanel` GameObject | `1181` | Remains inactive at startup |
| LogPanel component | `6016` | Script GUID `1bd136189776b9d1842cf49e812010a9` |
| LogPanel `logText` | `2092101504` | Existing Text binding |
| LogPanel `ButtonText` | `1297773574` | Existing Text binding |
| LogPanel `Button` | `1554633400` | Existing Button binding |

The persistent UnityEvent on Button component `1554633400` still targets component `6016` and calls `Confirm()`. The UIManager serialized `LogPanel: {fileID: 6016}` field is absent. The LogPanel GameObject, component, children, visual properties, hierarchy and inactive startup state are preserved.

## Consumers and behavior

- `LVManager` close paths at its existing teardown/reset callsites use the interface `Close()` operation.
- `LVManager` win presentation keeps the original winner message, callback and `返回主界面` label; clients still hide the button.
- `LVManager.OverPanelEvent` keeps `游戏结束。`, its restart callback and `重新开始` label.
- `MultiplayerConnectionFeedbackAdapter.ShowMessage` displays the existing message and reconnect callback through the interface; `Confirm` routes through the provider.
- `DisplayLog` activates the panel and button, writes the message, resets the button label to `SI`, and stores the callback.
- `Confirm` plays the original GraveButton audio, clears the action, closes the panel, then invokes the captured callback.
- `CancelConfirm` clears the action and hides only the button. `Close` clears the action and deactivates the panel.

The provider lives in `GameplayUI`; `FrontendCatalogSceneBootstrap` loads that scene after `CameraPresentation` and before `FrontendCatalog` and `Multiplayer`, and readiness waits for it before gameplay startup.

## Validation

- `Tools/test_log_panel_presentation_registry.py`: **5/5 PASS**.
- `Tools/migrate_log_panel_registry_scene_field.py`: PASS; field absent and component/Text/Button/persistent-event references verified.
- Unity 2022.3.62f3 `LogPanelPresentationRegistryMigration.RunBatch`: PASS. The Editor validator exercises registry lifecycle and a temporary real LogPanel instance for activation, default text, callback order/exactly-once behavior, cancellation, close, win/end labels and button visibility. Compilation had one unrelated pre-existing CS0219 warning in `ZombieManager.cs(1635,7)`.
- Full Tools regression suite: 596 tests, 593 passed and three failed outside this migration because generated scene-component inventory and SCRIPT_MAP expectations are stale relative to the current dirty worktree (`LV2`/Manager count and 639-vs-648 script rows). No unrelated report or scene data was changed to mask those failures.
- No Play Mode gameplay session or Player build was run. No commit or push was made.
