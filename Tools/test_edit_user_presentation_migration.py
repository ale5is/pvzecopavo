import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class EditUserPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/00_Core/EditUser.cs").read_text(encoding="utf-8")
        cls.choose_save = (ROOT / "Assets/Scripts/00_Core/ChooseSave.cs").read_text(encoding="utf-8")
        cls.choose_save_adapter = (ROOT / "Assets/Scripts/00_Core/ChooseSavePresentationAdapter.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IEditUserPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/00_Core/EditUserPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/EditUserPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.yaml = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_contract_contains_only_input_and_delete_panel_views(self):
        self.assertIn("InputField InputField { get; }", self.contract)
        self.assertIn("GameObject ConfirmDelete { get; }", self.contract)
        self.assertNotIn("SaveOption", self.contract)

    def test_adapter_owns_exactly_two_serialized_bindings(self):
        self.assertIn("[SerializeField] private InputField inputField;", self.adapter)
        self.assertIn("[SerializeField] private GameObject confirmDelete;", self.adapter)
        self.assertIn("IEditUserPresentation.InputField => inputField", self.adapter)
        self.assertIn("IEditUserPresentation.ConfirmDelete => confirmDelete", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_resolves_same_object_provider_and_keeps_commands(self):
        self.assertIn("OfType<IEditUserPresentation>()", self.controller)
        self.assertIn("presentation = providers[0];", self.controller)
        self.assertRegex(self.controller, r"public\s+void\s+SetPlayerName\s*\(string playerName\)")
        for method in ("EditConfirm", "EditCancel", "OpenDelete", "DeleteConfirm", "DeleteCancel"):
            with self.subTest(method=method):
                self.assertRegex(self.controller, rf"public\s+void\s+{method}\s*\(")
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+(?:InputField|GameObject)\s+(?:inputField|ConfirmDelete)\s*;")

    def test_choose_save_uses_facade_instead_of_inputfield(self):
        self.assertIn("presentation.ShowEditUser(", self.choose_save)
        self.assertIn("editUser.SetPlayerName(playerName)", self.choose_save_adapter)
        self.assertNotIn("EditUser.inputField", self.choose_save)

    def test_scene_moves_exact_bindings_and_preserves_five_button_events(self):
        controller = self._block(114, 5904)
        adapter = self._block(114, 196579840)
        game_object = self._block(1, 1061)
        self.assertIn("- component: {fileID: 196579840}", game_object)
        self.assertIn("guid: d0ce1f07496a95dadf2d0fd390a06d44", controller)
        self.assertNotRegex(controller, r"(?m)^  (?:ConfirmDelete|inputField):")
        self.assertIn("guid: 8e1b3c6a0f5d4492b7e8c3d2109a6f52", adapter)
        self.assertRegex(adapter, r"(?m)^  inputField: \{fileID: 1944933426\}$")
        self.assertRegex(adapter, r"(?m)^  confirmDelete: \{fileID: 1298\}$")
        events = re.findall(
            r"(?m)^        m_MethodName: (EditConfirm|EditCancel|OpenDelete|DeleteConfirm|DeleteCancel)$",
            self.yaml,
        )
        self.assertCountEqual(events, ["EditConfirm", "EditCancel", "OpenDelete", "DeleteConfirm", "DeleteCancel"])

    def test_editor_validator_checks_exact_ids_events_and_scene_reopen(self):
        self.assertIn("EditUserPresentationMigration.ValidateCurrentProject();", self.runner)
        validate = self.migration.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("if (scene.isDirty)", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn("persistent Button event was not preserved", self.migration)
        self.assertIn('File.ReadAllText(ScenePath).Replace("\\r\\n", "\\n")', self.migration)
        self.assertIn("InputFieldId = 1944933426", self.migration)
        self.assertIn("ConfirmDeleteId = 1298", self.migration)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.yaml,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
