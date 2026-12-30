import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class ChatInputPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/03_Multiplayer/ChatInput.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/03_Multiplayer/IChatInputPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/03_Multiplayer/ChatInputPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ChatInputPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.yaml = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_contract_is_single_inputfield_binding(self):
        self.assertIn("InputField InputField { get; }", self.contract)

    def test_adapter_owns_exact_serialized_inputfield(self):
        self.assertIn("[SerializeField] private InputField inputField;", self.adapter)
        self.assertIn("IChatInputPresentation.InputField => inputField", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_resolves_provider_and_keeps_chat_commands(self):
        self.assertIn("OfType<IChatInputPresentation>()", self.controller)
        self.assertIn("presentation = providers[0];", self.controller)
        self.assertIn("private InputField InputField =>", self.controller)
        self.assertRegex(self.controller, r"public\s+void\s+SendContent\s*\(")
        self.assertRegex(self.controller, r"public\s+void\s+SlashOpen\s*\(")
        self.assertRegex(self.controller, r"public\s+void\s+FocusInputField\s*\(")
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+InputField\s+InputField\s*;")

    def test_chat_input_is_hidden_without_disabling_its_controller(self):
        self.assertIn("private CanvasGroup inputCanvasGroup", self.controller)
        self.assertIn("SetInputVisible(UIManager.Instance != null && UIManager.Instance.IsChatBoxOpen);", self.controller)
        self.assertIn("inputCanvasGroup.alpha = visible ? 1f : 0f;", self.controller)
        self.assertIn("inputCanvasGroup.interactable = visible;", self.controller)
        self.assertIn("inputCanvasGroup.blocksRaycasts = visible;", self.controller)
        self.assertIn("public void HideInputField()", self.controller)
        self.assertIn("InputField.DeactivateInputField();", self.controller)
        self.assertNotIn("InputField.gameObject.SetActive(false)", self.controller)
        ui_manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        self.assertIn("chatInput.HideInputField()", ui_manager)

    def test_no_external_script_reads_the_removed_public_field(self):
        scripts = [p for p in (ROOT / "Assets/Scripts").rglob("*.cs") if p != ROOT / "Assets/Scripts/03_Multiplayer/ChatInput.cs"]
        self.assertFalse(any(re.search(r"(?:ChatInput\.Instance|chatInput)\.InputField", p.read_text(encoding="utf-8", errors="ignore")) for p in scripts))

    def test_scene_moves_exact_binding_to_same_object_adapter(self):
        game_object = self._block(1, 2015389939)
        controller = self._block(114, 2015389941)
        adapter = self._block(114, 196579842)
        self.assertIn("- component: {fileID: 196579842}", game_object)
        self.assertIn("guid: 1d6426bb21f22f0f16a425102bd671d9", controller)
        self.assertNotRegex(controller, r"(?m)^  InputField:")
        self.assertIn("guid: e46a8b0d3f7c4291b5e6d8a2039c7f14", adapter)
        self.assertRegex(adapter, r"(?m)^  inputField: \{fileID: 2015389942\}$")

    def test_uimanager_does_not_keep_null_chatbox_serialized_bindings(self):
        ui_manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        self.assertIn("private ChatInput chatInput => ChatInput.Instance;", ui_manager)
        self.assertNotRegex(ui_manager, r"(?m)^\s*\[SerializeField\]\s+public\s+ChatInput\s+chatInput\s*;")
        self.assertNotRegex(ui_manager, r"(?m)^\s*\[SerializeField\]\s+public\s+GameObject\s+(?:ChatBox|OutChatBox)\s*;")
        self.assertNotRegex(ui_manager, r"\b(?:ChatBox|OutChatBox)\s*\.")
        ui_manager_yaml = self._block(114, 5764)
        self.assertNotRegex(ui_manager_yaml, r"(?m)^  (?:chatInput|ChatBox|OutChatBox):")
        self.assertIn("must resolve ChatInput through its singleton", self.migration)

    def test_editor_validator_is_registered_and_reopens_scene(self):
        self.assertIn("ChatInputPresentationMigration.ValidateCurrentProject();", self.runner)
        validate = self.migration.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("if (scene.isDirty)", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn("InputFieldComponentId = 2015389942", self.migration)
        self.assertIn('File.ReadAllText(ScenePath).Replace("\\r\\n", "\\n")', self.migration)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.yaml,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
