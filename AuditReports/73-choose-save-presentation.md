# GameplayUI ChooseSave presentation port — 2026-12-18

## Ownership boundary

`ChooseSave` remains the profile-selection controller and retains `SelectedSaveOption`, the profile list, disk enumeration, safe profile reads, default selection, profile loading, cancel/cleanup, `IProfileSelectionPresentation`, and its registration with `GameManager`. Its five serialized view references moved to `ChooseSavePresentationAdapter` on the existing Canvas root.

`IChooseSavePresentation` covers panel visibility, AddUser/EditUser form visibility, SaveOption prefab creation and cleanup, parent attachment, and content height. The adapter owns the prefab factory and exact view references; the controller no longer reads or writes the scene GameObjects directly. `AddUser.Display` and `EditUser` retain their existing controller entrypoints; ChooseSave delegates their visibility/name setup through the adapter.

## Serialized scene evidence

- Canvas GO `914` retains ChooseSave component `1776070183` and now also owns adapter component `196579841`.
- `ChooseSave` YAML retains `SelectedSaveOption` and no longer serializes `SaveOption`, `Content`, `AddUser`, `EditUser`, or `ShowCanvas`.
- Adapter `saveOptionPrefab` preserves prefab local fileID `1709254077376921`, GUID `b4fb95f620e442b43bb75532b577e204` (`Assets/GameObject/SaveOption.prefab`).
- Adapter `content` retains GO `1075`; `addUser` retains AddUser component `5290`; `editUser` retains EditUser component `5904`; `showCanvas` retains GO `383`.
- Both persistent profile-entry events still target ChooseSave component `1776070183`, call `ShowAddUser` / `ShowEditUser`, and remain RuntimeOnly.

## Validation

- `Tools/test_choose_save_presentation_migration.py`: 6/6 PASS.
- `Tools/test_choose_save_presentation_port.py`: 5/5 PASS; `Tools/test_generate_scene_component_binding_reports.py`: 4/4 PASS.
- Unity 2022.3.62f3 `GameManagerChooseSavePresentationMigration` and `ChooseSavePresentationMigration`: PASS. Exact five references, prefab path, unique provider, both persistent Button events, and GameplayUI save/close/reopen verified.
- Full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs inspected, zero Missing Scripts and the two previously documented unresolved original SWF references.
- Full Python suite after the subsequent ChatInput port: 696/696 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (line-ending normalization notices only).
- Static inventory: 688 C# scripts, zero missing metadata GUIDs; SCRIPT_MAP has zero missing catalog rows and zero stale rows. Exact scene graph: 12,878 rows and 9,128 scene-object edges. `56-choose-save-presentation-bindings.csv` now records the five adapter-owned references.
- No Play Mode profile creation/selection flow or Player build was run.
