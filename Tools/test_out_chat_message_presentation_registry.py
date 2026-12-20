#!/usr/bin/env python3
"""Guard the OutChat presentation contract, scene identity and inactive-parent semantics."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class OutChatMessagePresentationRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ui_manager = (ASSETS / "Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8")
        cls.chat_input = (ASSETS / "Scripts/03_Multiplayer/ChatInput.cs").read_text(encoding="utf-8")
        cls.provider = (ASSETS / "Scripts/03_Multiplayer/OutChatTextGroup.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/IOutChatMessagePresentation.cs").read_text(encoding="utf-8")
        cls.registry = (ASSETS / "Scripts/00_Core/OutChatMessagePresentationRegistry.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/OutChatMessagePresentationRegistryMigration.cs").read_text(encoding="utf-8")
        cls.playmode = (ASSETS / "Editor/OutChatMessagePresentationPlayModeSmokeTest.cs").read_text(encoding="utf-8")

    def test_contract_and_identity_safe_scene_lifetime_registry(self):
        self.assertIn("interface IOutChatMessagePresentation", self.contract)
        self.assertIn("void InputContent(string content);", self.contract)
        self.assertIn("void InputContent(string content, UnityEngine.Color32 color);", self.contract)
        self.assertIn("private static IOutChatMessagePresentation current", self.registry)
        self.assertIn("ReferenceEquals(current, provider)", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)
        self.assertIn("MonoBehaviour, IOutChatMessagePresentation", self.provider)
        self.assertNotIn("static OutChatTextGroup Instance", self.provider)
        self.assertNotRegex(self.provider, r"\bvoid Awake\s*\(")

    def test_ui_manager_discovers_inactive_provider_and_tears_down_only_on_destroy(self):
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.ui_manager)
        self.assertIn("OfType<IOutChatMessagePresentation>()", self.ui_manager)
        self.assertIn("OutChatMessagePresentationRegistry.Register", self.ui_manager)
        self.assertIn("outChatMessagePresentationOwner", self.ui_manager)
        self.assertIn("OutChatMessagePresentationRegistry.Unregister(outChatMessagePresentationOwner)", self.ui_manager)
        self.assertIn("OutChatMessagePresentationRegistry.Unregister(outChatMessagePresentationOwner)", self.ui_manager)
        destroy = self.ui_manager[self.ui_manager.index("private void OnDestroy()") :]
        self.assertIn("OutChatMessagePresentationRegistry.Unregister(outChatMessagePresentationOwner)", destroy)
        self.assertNotRegex(self.ui_manager, r"private void OnDisable\s*\(")

    def test_both_chat_input_overloads_preserve_order_and_color(self):
        plain = self.chat_input[self.chat_input.index("public void AddMessage(string content)") :
                                self.chat_input.index("public void AddMessage(string content, Color32 color)")]
        colored = self.chat_input[self.chat_input.index("public void AddMessage(string content, Color32 color)") :
                                  self.chat_input.index("private void Command(")]
        self.assertLess(plain.index("ChatTextHistoryPresentationRegistry.Current.InputContent(content)"),
                        plain.index("OutChatMessagePresentationRegistry.Current.InputContent(content)"))
        self.assertLess(colored.index("ChatTextHistoryPresentationRegistry.Current.InputContent(content, color)"),
                        colored.index("OutChatMessagePresentationRegistry.Current.InputContent(content, color)"))
        self.assertEqual(2, len(re.findall(r"OutChatMessagePresentationRegistry\.Current\.InputContent\(", self.chat_input)))
        self.assertNotIn("OutChatTextGroup.Instance", self.chat_input)

    def test_existing_message_creation_behavior_and_prefab_instantiation_remain(self):
        self.assertIn("Instantiate(ChatTextPrefab, transform)", self.provider)
        self.assertIn("chatText.GetContent(content, color)", self.provider)
        self.assertIn("MaxMessages = 5", self.provider)
        self.assertIn("MessageLifetime = 5f", self.provider)
        self.assertIn("while (chatTexts.Count > MaxMessages)", self.provider)
        self.assertIn("Destroy(chatText.gameObject, MessageLifetime)", self.provider)

    def test_original_scene_provider_identity_prefab_and_inactive_parent_are_preserved(self):
        provider = re.search(r"(?ms)^--- !u!114 &6035\n.*?(?=^--- !u!|\Z)", self.scene)
        provider_object = re.search(r"(?ms)^--- !u!1 &1200\n.*?(?=^--- !u!|\Z)", self.scene)
        provider_transform = re.search(r"(?ms)^--- !u!224 &4652\n.*?(?=^--- !u!|\Z)", self.scene)
        parent = re.search(r"(?ms)^--- !u!1 &771\n.*?(?=^--- !u!|\Z)", self.scene)
        parent_transform = re.search(r"(?ms)^--- !u!224 &4359\n.*?(?=^--- !u!|\Z)", self.scene)
        manager = re.search(r"(?ms)^--- !u!114 &5764\n.*?(?=^--- !u!|\Z)", self.scene)
        for block in (provider, provider_object, provider_transform, parent, parent_transform, manager):
            self.assertIsNotNone(block)
        self.assertIn("guid: e0f4955e6d2dc1892de41250d376f548, type: 3}", provider.group(0))
        self.assertIn("m_GameObject: {fileID: 1200}", provider.group(0))
        self.assertIn("ChatTextPrefab: {fileID: 1709254077376921, guid: be2bbbedf8f3a19478081b8a11f7ae61, type: 3}", provider.group(0))
        self.assertIn("m_Name: ChatTextGroup", provider_object.group(0))
        self.assertIn("- component: {fileID: 6035}", provider_object.group(0))
        self.assertIn("m_Father: {fileID: 4359}", provider_transform.group(0))
        self.assertIn("m_Name: OutChatView", parent.group(0))
        self.assertIn("m_IsActive: 1", parent.group(0))
        self.assertIn("- {fileID: 4652}", parent_transform.group(0))
        self.assertNotRegex(manager.group(0), r"(?m)^  OutChatBox:")
        self.assertNotRegex(self.scene, r"(?m)^  m_Target: \{fileID: 6035\}")

    def test_editmode_validator_never_invokes_runtime_message_delivery(self):
        self.assertIn("ValidateRegistryLifecycle()", self.editor)
        self.assertIn("ChatTextPrefabGuid", self.editor)
        self.assertIn("OutChatMessagePresentationRegistry.Register", self.editor)
        self.assertNotIn("ValidateInactiveParentDelivery", self.editor)
        self.assertNotIn("provider.InputContent(", self.editor)
        self.assertNotIn("DestroyImmediate", self.editor)

    def test_actual_prefab_delivery_is_only_exercised_in_playmode(self):
        self.assertIn("[UnityTest]", self.playmode)
        enter_play_mode = self.playmode.index("yield return new EnterPlayMode();")
        resolve_prefab = self.playmode.index("AssetDatabase.GUIDToAssetPath(ChatTextPrefabGuid)")
        load_prefab = self.playmode.index("AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)")
        prefab_assertion = self.playmode.index("Assert.IsNotNull(prefab.GetComponent<ChatText>()")
        self.assertLess(enter_play_mode, resolve_prefab)
        self.assertLess(resolve_prefab, load_prefab)
        self.assertLess(load_prefab, prefab_assertion)
        self.assertIn("Assert.IsFalse(string.IsNullOrEmpty(prefabPath),", self.playmode)
        self.assertIn("provider.InputContent(\"queued while inactive\")", self.playmode)
        self.assertIn("provider.InputContent(\"colored while inactive\", new Color32", self.playmode)
        self.assertIn("parent.SetActive(false)", self.playmode)
        self.assertIn("parent.SetActive(true)", self.playmode)
        self.assertIn("new ExitPlayMode()", self.playmode)
        self.assertNotIn("DestroyImmediate", self.playmode)


if __name__ == "__main__":
    unittest.main()
