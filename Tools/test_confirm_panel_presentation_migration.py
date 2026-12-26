import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class ConfirmPanelPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/05_UI/ConfirmPanel.cs").read_text(encoding="utf-8")
        cls.command_contract = (ROOT / "Assets/Scripts/00_Core/IConfirmPanelPresentation.cs").read_text(encoding="utf-8")
        cls.view_contract = (ROOT / "Assets/Scripts/05_UI/IConfirmPanelView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/ConfirmPanelViewAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ConfirmPanelPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.yaml = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_command_contract_is_retained_and_view_contract_is_text_only(self):
        self.assertIn("interface IConfirmPanelPresentation", self.command_contract)
        self.assertIn("Text TitleText { get; }", self.view_contract)
        self.assertIn("Text ContentText { get; }", self.view_contract)
        self.assertIn("Text WarnText { get; }", self.view_contract)

    def test_adapter_owns_three_exact_text_bindings_without_lifecycle(self):
        for declaration in (
            "[SerializeField] private Text titleText;",
            "[SerializeField] private Text contentText;",
            "[SerializeField] private Text warnText;",
        ):
            with self.subTest(declaration=declaration):
                self.assertIn(declaration, self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_resolves_inactive_same_object_view_and_keeps_callback(self):
        self.assertIn("OfType<IConfirmPanelView>()", self.controller)
        self.assertIn("IConfirmPanelView panelView = ResolveView();", self.controller)
        self.assertIn("action?.Invoke()", self.controller)
        self.assertRegex(self.controller, r"public\s+void\s+InitEvent\s*\(")
        self.assertRegex(self.controller, r"public\s+void\s+Confirm\s*\(")
        self.assertRegex(self.controller, r"public\s+void\s+Cancel\s*\(")
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+(?:Text|Transform)\s+(?:TitleText|ContentText|WarnText|focusOn)\s*;")
        self.assertIn("[System.NonSerialized] private Transform focusOn;", self.controller)

    def test_scene_moves_three_texts_and_removes_runtime_focus_field(self):
        game_object = self._block(1, 498)
        controller = self._block(114, 5344)
        adapter = self._block(114, 196579843)
        self.assertIn("- component: {fileID: 196579843}", game_object)
        self.assertIn("guid: 14045d1d488a417617e3e4249cc3ab7c", controller)
        for field in ("TitleText", "ContentText", "WarnText", "focusOn"):
            self.assertNotRegex(controller, rf"(?m)^  {field}:")
        self.assertIn("guid: 1b2d4f6a8c0e4397b5d1f3a5260c8e74", adapter)
        self.assertRegex(adapter, r"(?m)^  titleText: \{fileID: 1359486280\}$")
        self.assertRegex(adapter, r"(?m)^  contentText: \{fileID: 142026205\}$")
        self.assertRegex(adapter, r"(?m)^  warnText: \{fileID: 286437799\}$")

    def test_confirm_cancel_events_still_target_original_controller(self):
        events = re.findall(
            r"(?ms)^      - m_Target: \{fileID: 5344\}\r?\n"
            r"        m_TargetAssemblyTypeName: ConfirmPanel, Assembly-CSharp\r?\n"
            r"        m_MethodName: (Confirm|Cancel)\r?\n"
            r"        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$",
            self.yaml,
        )
        self.assertCountEqual(events, ["Confirm", "Cancel"])

    def test_editor_validator_is_registered_and_reopens_scene(self):
        self.assertIn("ConfirmPanelPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.migration)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.migration)
        self.assertIn("commandProviders.Length != 1", self.migration)
        self.assertIn("TitleTextId = 1359486280", self.migration)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.yaml,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
