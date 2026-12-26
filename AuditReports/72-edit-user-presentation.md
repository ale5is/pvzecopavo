# GameplayUI EditUser presentation port — 2026-12-18

## Ownership boundary

`EditUser` remains the profile rename/delete controller and retains all five public Button entrypoints: `EditConfirm`, `EditCancel`, `OpenDelete`, `DeleteConfirm`, and `DeleteCancel`. Its two serialized view fields were moved to `EditUserPresentationAdapter`, attached to original GameObject `1061` as component `196579840`. `IEditUserPresentation` exposes only the existing profile-name `InputField` and delete-confirmation panel.

`EditUser.Awake` resolves exactly one provider on the same GameObject; the adapter has no lifecycle callbacks. `ChooseSave.ShowEditUser` now calls `EditUser.SetPlayerName` rather than reaching through `EditUser.inputField`. The profile rename persistence, current-profile save propagation, captured delete target, active-profile deletion protection, error confirmation and cancel/close behavior remain in the controller.

## Serialized scene evidence

- EditUser GameObject `1061` and controller component `5904` are unchanged.
- Adapter component `196579840` is attached to GO `1061`, script GUID `8e1b3c6a0f5d4492b7e8c3d2109a6f52`.
- Adapter `inputField` retains original InputField component `1944933426` on GO `1063`.
- Adapter `confirmDelete` retains original GameObject `1298`; its inactive startup state and hierarchy remain unchanged.
- EditUser controller YAML no longer contains either view field.
- All five persistent Button events still target component `5904`, call the same five public methods and retain RuntimeOnly call state `2`.

## Validation

- `Tools/test_edit_user_presentation_migration.py`: 6/6 PASS.
- Unity 2022.3.62f3 `EditUserPresentationMigration.ValidateCurrentProject`: PASS, including exact IDs, unique same-object provider, all five Button events and GameplayUI save/close/reopen.
- Full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs inspected, zero Missing Scripts and the two previously documented unresolved original SWF references.
- Full Python suite after the subsequent ChooseSave/ChatInput ports: 696/696 PASS; `compileall Tools`: PASS.
- Static inventory: 688 C# scripts, zero missing metadata GUIDs; SCRIPT_MAP has zero missing catalog rows and zero stale rows. Exact scene graph regenerated after the ChooseSave and ChatInput adapters.
- No Play Mode profile rename/delete test or Player build was run.
