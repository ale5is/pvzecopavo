#!/usr/bin/env python3
"""Guard the persistent ChatTextGroup history-provider migration."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ChatTextHistoryPresentationRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (ASSETS / "Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8")
        cls.chat_input = (ASSETS / "Scripts/03_Multiplayer/ChatInput.cs").read_text(encoding="utf-8")
        cls.provider = (ASSETS / "Scripts/03_Multiplayer/ChatTextGroup.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/IChatTextHistoryPresentation.cs").read_text(encoding="utf-8")
        cls.registry = (ASSETS / "Scripts/00_Core/ChatTextHistoryPresentationRegistry.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/ChatTextHistoryPresentationRegistryMigration.cs").read_text(encoding="utf-8")
        cls.playmode = (ASSETS / "Editor/ChatTextHistoryPresentationPlayModeSmokeTest.cs").read_text(encoding="utf-8")
        cls.inventory_refresh = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")

    def test_contract_registry_and_singleton_removal(self):
        self.assertIn("interface IChatTextHistoryPresentation", self.contract)
        self.assertIn("void InputContent(string content);", self.contract)
        self.assertIn("void InputContent(string content, Color32 color);", self.contract)
        self.assertIn("private static IChatTextHistoryPresentation current", self.registry)
        self.assertIn("ReferenceEquals(current, provider)", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)
        self.assertIn("MonoBehaviour, IChatTextHistoryPresentation", self.provider)
        self.assertNotRegex(self.provider, r"static\s+ChatTextGroup\s+Instance")
        awake = self.provider[self.provider.index("private void Awake()") : self.provider.index("private void Update()")]
        self.assertIn("OfType<IChatTextGroupView>().ToArray()", awake)
        self.assertIn("providers.Length == 1", awake)
        self.assertNotIn("Instance", awake)
        self.assertNotRegex(self.provider, r"public\s+(?:RectTransform|GameObject)\s+(?:rectTransform|ChatTextPrefab)\b")
        self.assertIn("interface IChatTextGroupView", (ASSETS / "Scripts/03_Multiplayer/IChatTextGroupView.cs").read_text(encoding="utf-8"))
        self.assertIn("class ChatTextGroupPresentationAdapter : MonoBehaviour, IChatTextGroupView", (ASSETS / "Scripts/03_Multiplayer/ChatTextGroupPresentationAdapter.cs").read_text(encoding="utf-8"))

    def test_uimanager_inactive_discovery_and_identity_safe_teardown(self):
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.manager)
        self.assertIn("OfType<IChatTextHistoryPresentation>()", self.manager)
        self.assertIn("ChatTextHistoryPresentationRegistry.Register", self.manager)
        self.assertIn("chatTextHistoryPresentationOwner", self.manager)
        destroy = self.manager[self.manager.index("private void OnDestroy()") :]
        self.assertIn("ChatTextHistoryPresentationRegistry.Unregister(chatTextHistoryPresentationOwner)", destroy)
        self.assertNotRegex(self.manager, r"private void OnDisable\s*\(")

    def test_both_chat_input_overloads_dispatch_history_before_outchat(self):
        plain = self.chat_input[self.chat_input.index("public void AddMessage(string content)") :
                                self.chat_input.index("public void AddMessage(string content, Color32 color)")]
        colored = self.chat_input[self.chat_input.index("public void AddMessage(string content, Color32 color)") :
                                  self.chat_input.index("private void Command(")]
        self.assertLess(plain.index("ChatTextHistoryPresentationRegistry.Current.InputContent(content)"),
                        plain.index("OutChatMessagePresentationRegistry.Current.InputContent(content)"))
        self.assertLess(colored.index("ChatTextHistoryPresentationRegistry.Current.InputContent(content, color)"),
                        colored.index("OutChatMessagePresentationRegistry.Current.InputContent(content, color)"))
        self.assertEqual(2, len(re.findall(r"ChatTextHistoryPresentationRegistry\.Current\.InputContent\(", self.chat_input)))
        self.assertEqual(2, len(re.findall(r"OutChatMessagePresentationRegistry\.Current\.InputContent\(", self.chat_input)))
        self.assertNotIn("ChatTextGroup.Instance", self.chat_input)

    def test_history_cap_scroll_layout_clear_and_prefab_behavior_are_preserved(self):
        for expected in (
            "MaxMessages = 20", "BaseHeight = 400f", "LineHeight = 50f",
            'InputCompat.GetAxis("Mouse ScrollWheel")', "Canvas.ForceUpdateCanvases()",
            "Mathf.CeilToInt", "Mathf.Clamp", "-225f", "LineHeight * scrollNum",
            "while (chatTexts.Count > MaxMessages)", "Instantiate(view.ChatTextPrefab)",
            "component.transform.SetParent(", "component.GetContent(content, color)",
            "public void Clear()", "chatTexts.Clear()", "scroll = 0", "scrollNum = 0",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, self.provider)

    def test_exact_scene_identity_hierarchy_and_serialized_prefab_are_unchanged(self):
        def block(class_id, file_id):
            match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\n.*?(?=^--- !u!|\Z)", self.scene)
            self.assertIsNotNone(match, f"Missing scene object block {class_id}/{file_id}")
            return match.group(0)

        manager = block(114, 5764)
        provider = block(114, 5116)
        adapter = block(114, 196579851)
        game_object = block(1, 259)
        transform = block(224, 4016)
        viewport = block(1, 1166)
        viewport_transform = block(224, 4630)
        chatbox = block(1, 310)
        chatbox_transform = block(224, 4047)
        canvas = block(1, 914)
        self.assertIn("guid: 8fee9c72e836bc0b2aee6c80f9b602fb, type: 3}", manager)
        self.assertIn("guid: 51d631f470f1b7d346e3fa4db9f5b26a, type: 3}", provider)
        self.assertIn("m_GameObject: {fileID: 259}", provider)
        self.assertNotIn("rectTransform:", provider)
        self.assertNotIn("ChatTextPrefab:", provider)
        self.assertIn("guid: b61e3a5c7d9f4b2a8c0e1f3d5a7b9c42, type: 3}", adapter)
        self.assertIn("m_GameObject: {fileID: 259}", adapter)
        self.assertIn("rectTransform: {fileID: 4016}", adapter)
        self.assertIn("chatTextPrefab: {fileID: 1709254077376921, guid: be2bbbedf8f3a19478081b8a11f7ae61, type: 3}", adapter)
        self.assertIn("m_Name: ChatTextGroup", game_object)
        self.assertIn("- component: {fileID: 5116}", game_object)
        self.assertIn("- component: {fileID: 196579851}", game_object)
        self.assertIn("m_Father: {fileID: 4630}", transform)
        self.assertIn("m_Name: ViewPort", viewport)
        self.assertIn("m_Father: {fileID: 4047}", viewport_transform)
        self.assertIn("m_Name: Chatbox", chatbox)
        self.assertIn("m_Father: {fileID: 4458}", chatbox_transform)
        self.assertIn("m_Name: Canvas", canvas)
        self.assertIn("- component: {fileID: 5764}", canvas)
        self.assertNotRegex(manager, r"(?m)^  (?:ChatBox|OutChatBox):")
        self.assertIn("m_IsActive: 1", chatbox)
        self.assertIn("m_IsActive: 1", game_object)

    def test_editor_validator_and_playmode_smoke_test_cover_lifecycle(self):
        self.assertIn("ValidateRegistryLifecycle()", self.editor)
        self.assertIn("ValidateSceneBindings()", self.editor)
        self.assertIn("ChatTextPrefabGuid", self.editor)
        self.assertNotIn("provider.InputContent(", self.editor)
        self.assertIn("[UnityTest]", self.playmode)
        enter_play_mode = self.playmode.index("yield return new EnterPlayMode();")
        resolve_prefab = self.playmode.index("AssetDatabase.GUIDToAssetPath(ChatTextPrefabGuid)")
        load_prefab = self.playmode.index("AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)")
        prefab_assertion = self.playmode.index("Assert.IsNotNull(prefab.GetComponent<ChatText>()")
        self.assertLess(enter_play_mode, resolve_prefab)
        self.assertLess(resolve_prefab, load_prefab)
        self.assertLess(load_prefab, prefab_assertion)
        self.assertIn("Assert.IsFalse(string.IsNullOrEmpty(prefabPath),", self.playmode)
        self.assertIn("parent.SetActive(false)", self.playmode)
        self.assertIn("provider.InputContent(\"history message \" + i)", self.playmode)
        self.assertIn("ChatTextGroupPresentationAdapter", self.playmode)
        self.assertIn('"old_source": ("ChatTextGroup", _old_field)', self.inventory_refresh)
        self.assertIn('"new_source": ("ChatTextGroupPresentationAdapter", _new_field)', self.inventory_refresh)
        self.assertIn("provider.InputContent(\"colored history message\", new Color32", self.playmode)
        self.assertIn("parent.SetActive(true)", self.playmode)
        self.assertIn("MaxMessages", self.provider)
        self.assertIn("provider.Clear()", self.playmode)
        self.assertIn("new ExitPlayMode()", self.playmode)


if __name__ == "__main__":
    unittest.main()
