# ConfirmPanel presentation registry migration — 2026-12-18

## Ownership boundary

`IConfirmPanelPresentation` is the narrow consumer contract for `InitEvent`, `Confirm` and `Cancel`. `ConfirmPanelPresentationRegistry` owns one live provider, rejects competing providers, unregisters by provider identity, clears destroyed Unity objects and resets at `SubsystemRegistration`.

`UIManager.Awake` discovers exactly one `IConfirmPanelPresentation` through `GetComponentsInChildren<MonoBehaviour>(true)`, so the provider is found while its panel is inactive. `UIManager` exposes the interface property `ConfirmPanelPresentation`; it no longer serializes or exposes the concrete `ConfirmPanel` component. `UIManager.OnDestroy` unregisters only the provider it registered.

The six existing source callers now use the interface property: `EditUser`, `CustomMapPanel`, `Quit`, `StoreGoods`, `CustomLevelPanel` and `SetPanel`. No visual object was added, removed or moved.

## Preserved Unity serialization

- `GameplayUI.unity` UIManager component: fileID `5764`; its serialized `ConfirmPanel` field was removed.
- Original inactive panel GameObject: fileID `498`.
- Original `ConfirmPanel` component: fileID `5344`.
- Original text bindings: TitleText `1359486280`, ContentText `142026205`, WarnText `286437799`.
- Original `focusOn` remains null.
- Persistent button event `604086571` still targets component `5344`, method `Confirm`.
- Persistent button event `1386838706` still targets component `5344`, method `Cancel`.

The one-time scene migration is identity-checked and atomic. It is idempotent when the legacy UIManager field is already absent; the Python test exercises removal against a temporary legacy scene fixture and verifies the component and event identities afterward.

## Behavior preserved

- `InitEvent` stores the one-shot callback and optional previous-focus Transform, writes the same title/content/warning strings, restores local scale to one and activates the panel.
- `Confirm` clears callback/focus state and collapses the panel before invoking the callback once.
- `Cancel` clears the callback, collapses the panel and reactivates the previous-focus GameObject when present; it does not invoke the confirmation callback.

## Validation

- `Tools/test_confirm_panel_presentation_registry.py`: **7/7 PASS**.
- Unity 2022.3.62f3 `ConfirmPanelPresentationRegistryMigration.RunBatch`: PASS.
- `ProjectAuditRunner.RunBatch`: PASS after registering `ConfirmPanelPresentationRegistryMigration.ValidateCurrentProject`; final log `AuditReports/UnityEditor/Architecture-after-ConfirmPanel-MapBase-2026-12-18-retry.log`.
- Full Tools suite: **605/605 PASS** with `ResourceWarning` treated as an error.
- `python -m compileall -q Tools`: PASS.
- `git diff --check`: PASS; Git reports only existing LF/CRLF normalization warnings.

Play Mode, Player build, commit and push were not performed. Runtime visual validation remains part of the outstanding Play Mode smoke-test work.
