import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class CodeUIPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/CodeUI.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ICodeUIPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/CodeUIPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/CodeUIPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_controller_uses_narrow_same_object_contract(self):
        self.assertIn("OfType<ICodeUIPresentation>().ToArray()", self.controller)
        self.assertIn("private ICodeUIPresentation presentation", self.controller)
        self.assertNotRegex(self.controller, r"(?m)\[SerializeField\]\s+private\s+TMP_Text\s+codeText")
        self.assertIn("bool IsAvailable { get; }", self.contract)
        self.assertIn("string Text { get; set; }", self.contract)

    def test_adapter_owns_original_tmp_text(self):
        self.assertIn("private TMP_Text codeText", self.adapter)
        self.assertIn("public bool IsAvailable => codeText != null", self.adapter)
        self.assertIn("codeText.text = value ?? string.Empty", self.adapter)

    def test_copy_button_listener_and_coroutine_lifecycle_are_preserved(self):
        self.assertIn("copyButton.onClick.AddListener(CopyCode)", self.controller)
        self.assertIn("copyButton.onClick.RemoveListener(CopyCode)", self.controller)
        self.assertIn("private void OnDisable()", self.controller)
        self.assertIn("StopCoroutine(restoreCoroutine)", self.controller)
        self.assertIn("yield return new WaitForSeconds(\n            copiedDuration)", self.controller)

    def test_copy_and_restore_behavior_uses_adapter_text(self):
        self.assertIn("presentation.Text = copiedText", self.controller)
        self.assertIn("presentation.Text = code", self.controller)
        self.assertIn("GUIUtility.systemCopyBuffer =", self.controller)
        self.assertIn("currentCode =", self.controller)

    def test_scene_preserves_original_codeui_and_text_ids(self):
        go = re.search(r"(?ms)^--- !u!1 &205016628\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        code = re.search(r"(?ms)^--- !u!114 &205016629\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        adapter = re.search(r"(?ms)^--- !u!114 &196579845\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        self.assertIn("- component: {fileID: 196579845}", go)
        self.assertIn("guid: 4b92de0d9cda35a4a95a9b6696169afb", code)
        self.assertNotRegex(code, r"(?m)^  codeText:")
        self.assertIn("guid: 9d2a5f8e7c1b4a63a0e9d5f2b8c7e614", adapter)
        self.assertIn("codeText: {fileID: 1173420129}", adapter)

    def test_editor_validator_is_registered_and_reopens_scene(self):
        self.assertIn("CodeUIPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("AdapterComponentId = 196579845", self.editor)


if __name__ == "__main__":
    unittest.main()
