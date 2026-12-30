# GameplayUI ChatInput presentation port — 2026-12-18

## Ownership boundary

`ChatInput` remains the multiplayer chat and command controller. It retains chat history navigation, message submission, slash-command parsing, transport dispatch, command authority checks and the injected SeedBank command context. Its only serialized view reference, the `InputField`, moved to `ChatInputPresentationAdapter` on the same existing InputField GameObject.

`IChatInputPresentation` exposes the single InputField binding. `ChatInput.Awake` resolves exactly one provider on its own GameObject; the adapter has no lifecycle callbacks. `UIManager` previously reached through the public `ChatInput.InputField` field to activate/focus the control and move the caret to the end. That behavior is now encapsulated in `ChatInput.FocusInputField()`, preserving the same sequence without exposing the concrete UI component.

## Serialized scene evidence

- Chat input GameObject `2015389939` remains at `Canvas/Chatbox/InputField`.
- ChatInput controller component `2015389941` and original InputField component `2015389942` are unchanged.
- Adapter component `196579842` is attached to GO `2015389939`, script GUID `e46a8b0d3f7c4291b5e6d8a2039c7f14`.
- Adapter `inputField` retains the exact original InputField component `2015389942`.
- ChatInput controller YAML no longer contains its serialized `InputField` field.
- No persistent InputField UnityEvent target was moved or rewritten.

## Validation

- `Tools/test_chat_input_presentation_migration.py`: 6/6 PASS.
- Unity 2022.3.62f3 `ChatInputPresentationMigration.ValidateCurrentProject`: PASS, including exact IDs, unique same-object provider and GameplayUI save/close/reopen.
- `UIManager` focus behavior now calls `ChatInput.FocusInputField()`; no external script accesses `ChatInput.InputField`.
- Full `ProjectAuditRunner.RunBatch`: PASS; 13 scenes and 250 prefabs inspected, zero Missing Scripts and the two previously documented unresolved original SWF references.
- Full Python suite: 696/696 PASS; `compileall Tools`: PASS; `git diff --check`: PASS (line-ending normalization notices only).
- Static inventory: 688 C# scripts, zero missing metadata GUIDs; SCRIPT_MAP has zero missing catalog rows and zero stale rows. Exact scene graph: 12,878 rows and 9,128 scene-object edges.
- No Play Mode chat send/command workflow or Player build was run.
