import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class ChooseSavePresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/00_Core/ChooseSave.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IChooseSavePresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/00_Core/ChooseSavePresentationAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ChooseSavePresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.yaml = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_contract_covers_profile_forms_panel_and_option_lifecycle(self):
        for member in (
            "bool CanLoadSaveOptions", "void HideAll()", "void ShowPanel()",
            "void HideAddUser()", "void HideEditUser()", "void ShowAddUser(bool canCancel)",
            "void ShowEditUser(bool setPlayerName, string playerName)",
            "SaveOption CreateSaveOption()", "void AttachSaveOption(SaveOption option)",
            "void DestroySaveOption(SaveOption option)", "void SetContentHeight(float height)",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.contract)

    def test_adapter_owns_exact_five_serialized_view_references(self):
        for declaration in (
            "[SerializeField] private GameObject saveOptionPrefab;",
            "[SerializeField] private GameObject content;",
            "[SerializeField] private AddUser addUser;",
            "[SerializeField] private EditUser editUser;",
            "[SerializeField] private GameObject showCanvas;",
        ):
            with self.subTest(declaration=declaration):
                self.assertIn(declaration, self.adapter)
        self.assertIn("Instantiate(saveOptionPrefab)", self.adapter)
        self.assertIn("option.transform.SetParent(content.transform, false)", self.adapter)

    def test_controller_has_no_serialized_view_fields_and_uses_contract(self):
        for field in ("SaveOption", "Content", "AddUser", "EditUser", "ShowCanvas"):
            with self.subTest(field=field):
                self.assertNotRegex(self.controller, rf"(?m)^\s*public\s+\w+\s+{field}\s*;")
        self.assertIn("public SaveOption SelectedSaveOption;", self.controller)
        self.assertIn("OfType<IChooseSavePresentation>()", self.controller)
        self.assertIn("presentation.CreateSaveOption()", self.controller)
        self.assertIn("presentation.AttachSaveOption(component)", self.controller)
        self.assertIn("presentation.DestroySaveOption(saveOptions[i])", self.controller)

    def test_scene_moves_exact_references_to_canvas_adapter(self):
        canvas = self._block(1, 914)
        controller = self._block(114, 1776070183)
        adapter = self._block(114, 196579841)
        self.assertIn("- component: {fileID: 196579841}", canvas)
        self.assertIn("guid: 2d2a9f5717819d1e64d9df4f0ecf43de", controller)
        self.assertRegex(controller, r"(?m)^  SelectedSaveOption: \{fileID: 0\}$")
        for field in ("SaveOption", "Content", "AddUser", "EditUser", "ShowCanvas"):
            self.assertNotRegex(controller, rf"(?m)^  {field}:")
        self.assertIn("guid: b13e5f9d2a7c4486c0e1d3f4259b8a76", adapter)
        self.assertRegex(adapter, r"(?m)^  saveOptionPrefab: \{fileID: 1709254077376921, guid: b4fb95f620e442b43bb75532b577e204, type: 3\}$")
        self.assertRegex(adapter, r"(?m)^  content: \{fileID: 1075\}$")
        self.assertRegex(adapter, r"(?m)^  addUser: \{fileID: 5290\}$")
        self.assertRegex(adapter, r"(?m)^  editUser: \{fileID: 5904\}$")
        self.assertRegex(adapter, r"(?m)^  showCanvas: \{fileID: 383\}$")

    def test_two_persistent_profile_entry_events_remain_runtime_only(self):
        events = re.findall(
            r"(?ms)^      - m_Target: \{fileID: 1776070183\}\r?\n"
            r"        m_TargetAssemblyTypeName: ChooseSave, Assembly-CSharp\r?\n"
            r"        m_MethodName: (ShowAddUser|ShowEditUser)\r?\n"
            r"        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$",
            self.yaml,
        )
        self.assertCountEqual(events, ["ShowAddUser", "ShowEditUser"])

    def test_editor_validator_is_registered_and_reopens_scene(self):
        self.assertIn("ChooseSavePresentationMigration.ValidateCurrentProject();", self.runner)
        validate = self.migration.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("if (scene.isDirty)", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn("CanLoadSaveOptions", self.migration)
        self.assertIn('File.ReadAllText(ScenePath).Replace("\\r\\n", "\\n")', self.migration)
        self.assertIn("persistent Button entrypoint was not preserved", self.migration)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.yaml,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
