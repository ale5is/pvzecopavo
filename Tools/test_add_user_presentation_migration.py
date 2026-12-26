import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"


class AddUserPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.add_user = (ROOT / "Assets/Scripts/00_Core/AddUser.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IAddUserPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/00_Core/AddUserPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/AddUserPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.yaml = SCENE.read_text(encoding="utf-8")

    def test_contract_is_narrow_and_preserves_view_types(self):
        self.assertIn("InputField InputField { get; }", self.contract)
        self.assertIn("Text ErrorText { get; }", self.contract)
        self.assertNotIn("AddUserController", self.contract)

    def test_adapter_owns_exactly_two_serialized_view_bindings(self):
        self.assertIn("[SerializeField] private InputField inputField;", self.adapter)
        self.assertIn("[SerializeField] private Text errorText;", self.adapter)
        self.assertIn("IAddUserPresentation.InputField => inputField", self.adapter)
        self.assertIn("IAddUserPresentation.ErrorText => errorText", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_keeps_commands_and_resolves_same_object_provider(self):
        self.assertIn("OfType<IAddUserPresentation>()", self.add_user)
        self.assertIn("presentation = providers[0];", self.add_user)
        self.assertIn("private InputField inputField =>", self.add_user)
        self.assertIn("private Text Errortext =>", self.add_user)
        self.assertRegex(self.add_user, r"public\s+void\s+Confirm\s*\(")
        self.assertRegex(self.add_user, r"public\s+void\s+Cancel\s*\(")
        self.assertNotRegex(self.add_user, r"(?m)^\s*public\s+(?:InputField|Text)\s+(?:inputField|Errortext)\s*;")

    def test_scene_moves_only_the_two_exact_references(self):
        controller = self._block(114, 5290)
        adapter = self._block(114, 196579839)
        game_object = self._block(1, 449)
        self.assertIn("- component: {fileID: 196579839}", game_object)
        self.assertIn("guid: 355e0184cbcd6013be9199542c87f39b", controller)
        self.assertNotRegex(controller, r"(?m)^  (?:inputField|Errortext):")
        self.assertIn("guid: 5b8e0f3d7c2a4196b6d4e8f1027a5c93", adapter)
        self.assertRegex(adapter, r"(?m)^  inputField: \{fileID: 1952922996\}$")
        self.assertRegex(adapter, r"(?m)^  errorText: \{fileID: 83239908\}$")

    def test_both_persistent_events_still_target_controller(self):
        events = re.findall(
            r"(?ms)^      - m_Target: \{fileID: 5290\}\r?\n"
            r"        m_TargetAssemblyTypeName: AddUser, Assembly-CSharp\r?\n"
            r"        m_MethodName: (Confirm|Cancel)\r?\n"
            r"        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$",
            self.yaml,
        )
        self.assertCountEqual(events, ["Confirm", "Cancel"])

    def test_editor_validator_is_registered_and_checks_reopen(self):
        self.assertIn("AddUserPresentationMigration.ValidateCurrentProject();", self.runner)
        validate = self.migration.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("if (scene.isDirty)", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn('File.ReadAllText(ScenePath).Replace("\\r\\n", "\\n")', self.migration)
        self.assertIn("persistentCalls != 2", self.migration)
        self.assertIn("InputFieldId = 1952922996", self.migration)
        self.assertIn("ErrorTextId = 83239908", self.migration)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.yaml,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
