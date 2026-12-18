# ChatText history presentation registry migration (2026-12-18)

`ChatTextGroup` now implements `IChatTextHistoryPresentation`. `ChatTextHistoryPresentationRegistry` owns one scene-lifetime history provider, rejects a different second provider, unregisters only the matching instance, clears stale Unity-object references and resets at `SubsystemRegistration`. `UIManager.Awake` discovers exactly one provider with `GetComponentsInChildren<MonoBehaviour>(true)`; `UIManager.OnDestroy` unregisters its stored owner. The registry remains registered while Chatbox is inactive.

The two `ChatInput.AddMessage` overloads dispatch to `ChatTextHistoryPresentationRegistry.Current` first and then `OutChatMessagePresentationRegistry.Current`, preserving the plain and `Color32` paths. `ChatTextGroup.Instance` ownership was removed. Its `Awake` remains only to fill a missing `rectTransform` reference. Existing serialized references and behavior remain: 20-message cap, 400px base height, 50px minimum line height, wheel scrolling, scroll clamping/position, prefab instantiation and parenting, message content/color, and `Clear` reset.

## Serialized scene evidence

No scene YAML was edited. `Assets/Scenes/GameplayUI.unity` retains:

- History provider GameObject `259`, component `5116`, RectTransform `4016`, script GUID `51d631f470f1b7d346e3fa4db9f5b26a`.
- `ChatTextPrefab` reference `{fileID: 1709254077376921, guid: be2bbbedf8f3a19478081b8a11f7ae61, type: 3}`.
- Hierarchy `Canvas` GO `914` / Transform `4458` -> `Chatbox` GO `310` / Transform `4047` -> `ViewPort` GO `1166` / Transform `4630` -> `ChatTextGroup` GO `259` / Transform `4016`.
- UIManager component `5764` remains on Canvas GO `914`; its serialized `ChatBox` field is null (`fileID: 0`) in the checked-in scene. The `Chatbox` GameObject/Transform `310`/`4047` remains in the hierarchy and still owns the history provider. This migration does not silently restore the pre-existing null field.
- The distinct OutChat provider remains GO `1200`, component `6035`, under OutChatView GO `771`; its implementation was not changed by this migration.

Chatbox is active in the serialized scene but `UIManager.Start` deactivates it. The history provider is therefore inactive in hierarchy during ordinary play. Inactive-inclusive discovery keeps the registry available while messages arrive; messages become active in hierarchy when Chatbox reopens.

## Validation

- `Tools/test_chat_text_history_presentation_registry.py`: **6/6 PASS**. It covers the contract, registry, lifecycle ownership, overload order, exact scene IDs/hierarchy/prefab reference and retained history behavior.
- `Tools/test_out_chat_message_presentation_registry.py`: **7/7 PASS**. Its ChatInput expectations now require history-registry dispatch before OutChat dispatch; OutChat provider implementation remains unchanged.
- `ChatTextHistoryPresentationRegistryMigration` is registered in `ProjectAuditRunner` and validates exact scene/provider bindings and registry lifecycle without invoking runtime message creation in EditMode.
- `ChatTextHistoryPresentationPlayModeSmokeTest` exercises inactive-Chatbox delivery, reactivation, both overloads/colors, trimming to 20, layout expansion, scroll offset and `Clear` in PlayMode. Prefab GUID resolution, `AssetDatabase.LoadAssetAtPath` and prefab assertions occur after `EnterPlayMode`, acquiring the prefab reference after the domain reload. Unity 2022.3.62f3 Test Runner (without `-nographics`) executed this test: **PASS 1/1**. The initial fixture's pre-PlayMode prefab lookup was moved after `EnterPlayMode`; the retry passed.
- Full Python suite with `ResourceWarning` treated as an error: **628/628 PASS**. `compileall Tools`: PASS. `git diff --check`: PASS (Git emitted only its existing LF/CRLF normalization notices).
- Regenerated static reports 02/17/18/22 from current source, `Assets/SCRIPT_MAP.csv` (662 C# files, zero missing GUIDs/catalog rows and zero stale catalog rows), and report 52 from the refreshed dependency index (517 edges). Report 22 still excludes the four previously corrected stale fields (`UIManager.ConfirmPanel`, `UIManager.OverPanel`, `SkyManager.lv`, `SkyManager.lvManager`). Runtime dependency edges contain no `ChatTextGroup.Instance` reference.
- Prime's Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` completed: 13 scenes and 250 prefabs inspected, zero Missing Scripts, and the two known unresolved SWF references remain.
- The full Python suite with `ResourceWarning` treated as an error passed **628/628**; `compileall Tools` and `git diff --check` passed in that pass.
- No scene YAML edit for this ChatText migration, Player build, commit or push was performed.
