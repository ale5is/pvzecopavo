# GameplayUI MoreOption presentation port — 2026-12-18

## Ownership boundary

`SetPanel` remains the controller for MoreOption behavior. Its 22 serialized view fields were moved to `MoreOptionPresentationAdapter`, which implements `IMoreOptionPresentation` and is attached to the existing inactive `MoreOption` root GameObject `653` as component `196579838`. The adapter deliberately has no `Awake`/`OnEnable` initialization; `SetPanel.Awake` resolves it synchronously through the Canvas root, including inactive descendants.

The 22 references retain their exact original targets: seven page/root GameObjects, ten indicator Images, two Text labels and three QuickChat InputFields. `SetPanel.FrameDisObj` remains serialized on SetPanel and still points to GameObject `954`. `QuickChat1` and `QuickChat2` persistence now reads through `TryGetQuickChatText`; `QuickChat3` remains intentionally outside `GameManager.SaveUserInfo`, matching the previous save behavior.

## Serialized scene evidence

- Canvas root GameObject `914` remains the ancestor of both components.
- MoreOption root GameObject `653` remains inactive (`m_IsActive: 0`); its Transform `4280` and hierarchy are unchanged.
- Adapter component `196579838`, script GUID `0c3f851ad25c4b5d93e9eda795ba442a`, owns all 22 original exact references.
- SetPanel component `6204` remains on GameObject `1375`; its existing `FrameDisObj` reference to GO `954` is unchanged.
- All 19 persistent Button calls under MoreOption still target SetPanel component `6204`; no target method names or call states were changed.

## Validation

- `Tools/test_more_option_presentation_migration.py`: 13/13 PASS.
- `Tools/test_setpanel_more_option_presentation_port.py`: 7/7 PASS.
- Unity 2022.3.62f3 `MoreOptionPresentationMigration.ValidateCurrentProject`: PASS, including exact binding types/IDs, provider uniqueness, all 19 persistent Button targets, and save/close/reopen verification.
- The same `ProjectAuditRunner.RunBatch` completed successfully with chooser and all existing validators: 13 scenes and 250 prefabs inspected, zero Missing Scripts, two known unresolved original SWF references.
- Full Python suite after the subsequent AddUser/EditUser/ChooseSave/ChatInput ports: 696/696 PASS; `compileall Tools`: PASS. SCRIPT_MAP: 688 current C# paths, zero missing metadata GUIDs or catalog rows.
- No Play Mode, Player build, or visual-parity claim is made by this Editor/YAML validation.
