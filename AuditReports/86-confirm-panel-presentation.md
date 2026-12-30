# ConfirmPanel text-view adapter extraction — 2026-12-19

## Ownership boundary

`ConfirmPanel` remains the command/controller component and continues to implement `IConfirmPanelPresentation`. Its three serialized view references moved to `ConfirmPanelViewAdapter` on the same original inactive GameObject. The adapter implements `IConfirmPanelView` and owns only the original title, content and warning `Text` components. The runtime `focusOn` value is nonserialized; callback state, panel activation, scale reset, one-shot Confirm callback and Cancel focus restoration remain in the controller.

`UIManager` still discovers exactly one inactive `IConfirmPanelPresentation` provider under Canvas and registers/unregisters it by identity. The six existing callers continue through `UIManager.ConfirmPanelPresentation`; no caller or public command was removed. The two persistent Button events still target the original `ConfirmPanel` component and remain RuntimeOnly.

## Exact serialized scene evidence

- Inactive ConfirmPanel GameObject `498` remains at its original hierarchy location.
- Original controller component `5344` and its script GUID remain unchanged; it no longer serializes `TitleText`, `ContentText`, `WarnText` or `focusOn`.
- Same-object `ConfirmPanelViewAdapter` component `196579843` owns the original Text components `1359486280`, `142026205` and `286437799` through fields `titleText`, `contentText` and `warnText`.
- Persistent Confirm and Cancel Button events still target component `5344` and retain their original RuntimeOnly call state.

## Validation

- `Tools/test_confirm_panel_presentation_migration.py` and `Tools/test_confirm_panel_presentation_registry.py`: **13/13 PASS**.
- Full Python Tools suite: **754/754 PASS** with `ResourceWarning` treated as an error; `compileall Tools`: PASS.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, including registry lifecycle, controller behavior, exact serialized references, inactive state, both persistent events and GameplayUI save/close/reopen. The chooser validator was also hardened to normalize the legacy scene's bare-CR line endings before line-oriented YAML matching.
- Full project inventory: 13 scenes and 250 prefabs inspected, zero Missing Scripts, two documented unresolved original `FTRuntime.SwfClip` references.
- SCRIPT_MAP: 722 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: 12,908 rows / 9,143 scene-object edges; 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups, zero serialized cross-scene references.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/ConfirmPanel-presentation-validation-retry.log`.
