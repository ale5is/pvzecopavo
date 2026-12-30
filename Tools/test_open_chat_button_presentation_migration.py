import re
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"


def yaml_block(text, class_id, file_id):
    match = re.search(
        rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
        text,
    )
    if not match:
        raise AssertionError(f"Missing YAML block {class_id}/{file_id}")
    return match.group(0)


class OpenChatButtonPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/OpenChatButtonPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/IOpenChatButtonPresentation.cs").read_text(encoding="utf-8")
        cls.validator = (ROOT / "Assets/Editor/OpenChatButtonPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = SCENE.read_text(encoding="utf-8")

    def test_adapter_is_a_non_serialized_visibility_owner(self):
        self.assertIn("public interface IOpenChatButtonPresentation", self.contract)
        self.assertIn("void SetVisible(bool visible);", self.contract)
        self.assertIn("OpenChatButtonPresentationAdapter : MonoBehaviour, IOpenChatButtonPresentation", self.adapter)
        self.assertIn("gameObject.SetActive(visible);", self.adapter)
        self.assertNotIn("[SerializeField]", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable|OnDisable)\s*\(")

    def test_uimanager_discovers_provider_and_preserves_android_visibility_gate(self):
        self.assertIn("private IOpenChatButtonPresentation openChatButtonPresentationOwner;", self.manager)
        self.assertIn("ResolveOpenChatButtonPresentation();", self.manager)
        self.assertIn("OfType<IOpenChatButtonPresentation>().ToArray()", self.manager)
        self.assertIn("openChatButtonPresentationOwner?.SetVisible(gameManager != null && gameManager.isAndroid);", self.manager)
        self.assertNotRegex(self.manager, r"(?m)^\s*\[SerializeField\]\s+public\s+GameObject\s+OpenChatButton\s*;")
        self.assertNotIn("UIManager.Instance.OpenChatButton", "\n".join(
            p.read_text(encoding="utf-8", errors="ignore")
            for p in (ROOT / "Assets/Scripts").rglob("*.cs")
        ))

    def test_original_button_object_component_and_persistent_callback_are_preserved(self):
        game_object = yaml_block(self.scene, 1, 539)
        button = yaml_block(self.scene, 114, 173571582)
        adapter = yaml_block(self.scene, 114, 196580121)
        manager = yaml_block(self.scene, 114, 5764)
        self.assertIn("m_Name: OpenChatBtn", game_object)
        self.assertIn("- component: {fileID: 173571582}", game_object)
        self.assertIn("- component: {fileID: 196580121}", game_object)
        self.assertIn("guid: defd4b2662f34162babb042da9a0a7f5", adapter)
        self.assertIn("m_GameObject: {fileID: 539}", adapter)
        self.assertNotRegex(manager, r"(?m)^  OpenChatButton:")
        self.assertEqual(1, len(re.findall(r"(?m)^      - m_Target: \{fileID: 5764\}$", button)))
        self.assertIn("m_TargetAssemblyTypeName: UIManager, Assembly-CSharp", button)
        self.assertIn("m_MethodName: OpenChatBtn", button)

    def test_editor_validator_checks_runtime_toggle_and_is_registered(self):
        self.assertIn("OpenChatButtonPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateSavedSceneYaml()", self.validator)
        self.assertIn("ValidateLoadedScene(scene)", self.validator)
        self.assertIn("GetPersistentMethodName(0) != \"OpenChatBtn\"", self.validator)
        self.assertIn("adapters[0].SetVisible(!wasActive)", self.validator)
        self.assertIn("adapters[0].SetVisible(wasActive)", self.validator)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.validator)

    def test_android_platform_flag_is_initialized_in_gamemanager_awake(self):
        game_manager = (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
        self.assertIn("isAndroid =\n            Application.platform == RuntimePlatform.Android;", game_manager)
        self.assertIn("private void Awake()", game_manager)
        self.assertIn("private void Start()", self.manager)


if __name__ == "__main__":
    unittest.main()
