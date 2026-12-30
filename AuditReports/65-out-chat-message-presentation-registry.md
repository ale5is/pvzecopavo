# OutChat message presentation registry migration (2026-12-18)

`OutChatTextGroup` now implements `IOutChatMessagePresentation`. `OutChatMessagePresentationRegistry` owns one scene-lifetime provider, rejects a different second provider, unregisters only the matching instance and resets at `SubsystemRegistration`. `UIManager.Awake` discovers exactly one provider using `GetComponentsInChildren<MonoBehaviour>(true)` and registers it; `UIManager.OnDestroy` releases its own registration. No `OnEnable`/`OnDisable` registration is used, because `OutChatView` is intentionally disabled while the chat input is open.

The two `ChatInput.AddMessage` overloads now call `ChatTextGroup.Instance.InputContent` first and then `OutChatMessagePresentationRegistry.Current.InputContent`, preserving the plain and `Color32` overloads. `OutChatTextGroup.Instance` and its singleton `Awake` ownership were removed; repository search found no other callers. The provider's `ChatTextPrefab` binding, five-message cap, five-second lifetime, child instantiation and content/color handling remain unchanged.

## Serialized scene evidence

No scene YAML was edited. `Assets/Scenes/GameplayUI.unity` retains:

- OutChat provider GameObject `1200` (`ChatTextGroup`), RectTransform `4652`, component `6035`, script GUID `e0f4955e6d2dc1892de41250d376f548`.
- `ChatTextPrefab` asset reference `{fileID: 1709254077376921, guid: be2bbbedf8f3a19478081b8a11f7ae61, type: 3}`.
- Parent `OutChatView` GameObject `771`, RectTransform `4359`; child Transform `4652` retains `m_Father: {fileID: 4359}` and parent children retains `4652`.
- UIManager component `5764` on Canvas GameObject `914` retains `OutChatBox: {fileID: 771}`.
- Main chat history remains GameObject `259`, component `5116` (script GUID `51d631f470f1b7d346e3fa4db9f5b26a`). It is a separate provider and is not part of this migration.

There are no persistent UnityEvent targets to component `6035`. `OutChatView` remains active in serialized startup state and its existing `UIManager.IsChatBoxOpen` activation behavior is untouched. Incoming messages instantiate beneath the inactive parent and become visible when it is reactivated.

## Validation

- `Tools/test_out_chat_message_presentation_registry.py`: **7/7 PASS**.
- `Tools/test_generate_script_map.py`: **7/7 PASS**. `Tools/generate_script_map.py` regenerated `Assets/SCRIPT_MAP.csv` for **658 current C# files**, with zero missing meta GUIDs and 21 unclassified migration-catalog rows (17 existing plus four new scripts).
- Full Python suite with `ResourceWarning` treated as an error: **621/621 PASS**. `compileall Tools`: PASS.
- Targeted `git diff --check`: PASS (Git emitted only the existing LF/CRLF normalization notice for `CONTINUATION_STATUS.md`).
- `ProjectAuditRunner.RunBatch` invokes the EditMode validator for source/scene/prefab identity and registry-only checks. It does **not** call `OutChatTextGroup.InputContent`, instantiate message objects, or exercise delayed `Destroy`; therefore it cannot trigger the EditMode `Destroy(obj, t)` restriction.
- Actual plain/colored prefab message delivery under an inactive parent and visibility after reactivation is isolated in `Assets/Editor/OutChatMessagePresentationPlayModeSmokeTest.cs` (`[UnityTest]`). Prefab GUID resolution, `AssetDatabase.LoadAssetAtPath` and prefab assertions occur after `EnterPlayMode`, so the loaded asset reference is acquired after the domain reload. Unity 2022.3.62f3 Test Runner (without `-nographics`) executed this test: **PASS 1/1**. The initial fixture's pre-PlayMode prefab lookup was moved after `EnterPlayMode`; the retry passed.
- Corrected stale field candidates in `AuditReports/22-unity-serialized-field-candidates.csv`: removed only obsolete `UIManager.ConfirmPanel` / `UIManager.OverPanel` rows and `SkyManager.lv` / `SkyManager.lvManager` rows (all are now presentation/singleton properties, not serialized fields). Preserved all other field-candidate rows and metadata. Regenerated SCRIPT_MAP and added regression assertions for all four removals while confirming `UIManager.BattleUI` and `OutChatBox` remain represented.
- Prime's Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch` also completed: 13 scenes and 250 prefabs inspected, zero Missing Scripts, and the two previously documented SWF references remain the only known unresolved references.
- The subsequent full Python suite with `ResourceWarning` treated as an error passed **628/628**; `compileall Tools` and `git diff --check` passed in the same implementation pass.
- No scene visual/hierarchy change, Player build, commit or push was performed.
