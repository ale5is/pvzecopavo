# GameplayUI AddUser presentation port — 2026-12-18

## Ownership boundary

`AddUser` remains the profile-creation controller and retains its public `Confirm()` and `Cancel()` entrypoints. Its two serialized view fields were moved to `AddUserPresentationAdapter`, attached to the original AddUser GameObject `449` as component `196579839`. `IAddUserPresentation` exposes only the `InputField` and duplicate-name `Text` needed by the controller.

`AddUser.Awake` resolves exactly one provider on the same GameObject. The adapter has no lifecycle callbacks, so the binding does not depend on Unity component Awake/OnEnable order. All existing controller behavior remains in place: trimmed name validation, duplicate-name coroutine and buzzer, cross-platform path sanitization, failed-save directory cleanup, successful profile load, and cancel gating.

## Serialized scene evidence

- AddUser GameObject `449` and controller component `5290` are unchanged.
- Adapter component `196579839` is attached to GO `449`, script GUID `5b8e0f3d7c2a4196b6d4e8f1027a5c93`.
- Adapter `inputField` retains original `InputField` component `1952922996` on GO `1952922995`.
- Adapter `errorText` retains original `Text` component `83239908` on GO `1351`.
- AddUser controller YAML no longer contains either view field.
- Both persistent Button events still target component `5290`, call `Confirm`/`Cancel`, and retain RuntimeOnly call state `2`.

## Validation

- `Tools/test_add_user_presentation_migration.py`: 6/6 PASS.
- Unity 2022.3.62f3 `AddUserPresentationMigration.ValidateCurrentProject`: PASS, including exact IDs, unique same-object provider, both Button events and GameplayUI save/close/reopen.
- Full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs inspected, zero Missing Scripts and the two previously documented unresolved original SWF references.
- Full Python suite after the subsequent EditUser/ChooseSave/ChatInput ports: 696/696 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (Git line-ending normalization notices only).
- Static inventory: 688 C# scripts, zero missing metadata GUIDs; SCRIPT_MAP has zero missing catalog rows and zero stale rows. Exact scene graph regenerated after all profile form/chat ports.
- No Play Mode profile creation/edit/delete test or Player build was run.
