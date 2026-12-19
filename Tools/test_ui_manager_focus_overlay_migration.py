import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class UIManagerFocusOverlayMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IUIFocusOverlay.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/UIFocusOverlayAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/UIManagerFocusOverlayMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_manager_resolves_existing_interface_provider_without_serialized_component_pointer(self):
        self.assertIn("private IUIFocusOverlay focusOverlayOwner;", self.manager)
        self.assertIn("private IUIFocusOverlay FocusOverlay => focusOverlayOwner;", self.manager)
        self.assertIn("ResolveFocusOverlay();", self.manager)
        self.assertIn("OfType<IUIFocusOverlay>().ToArray()", self.manager)
        self.assertIn("focusOverlays.Length != 1", self.manager)
        self.assertIn("focusOverlayOwner = null;", self.manager)
        self.assertNotIn("focusOverlayComponent", self.manager)

    def test_existing_overlay_adapter_remains_the_only_view_provider(self):
        self.assertIn("interface IUIFocusOverlay", self.contract)
        self.assertIn("MonoBehaviour, IUIFocusOverlay", self.adapter)
        self.assertIn("[SerializeField] private GameObject overlayRoot;", self.adapter)
        self.assertIn("[SerializeField] private Image overlayImage;", self.adapter)
        self.assertIn("overlayRoot.SetActive(true)", self.adapter)
        self.assertIn("overlayRoot.SetActive(false)", self.adapter)

    def test_scene_removes_only_manager_pointer_and_preserves_adapter_binding(self):
        manager = self._block(114, 5764)
        overlay = self._block(114, 196579831)
        self.assertNotRegex(manager, r"(?m)^  focusOverlayComponent:")
        self.assertIn("guid: 8fee9c72e836bc0b2aee6c80f9b602fb", manager)
        self.assertIn("m_GameObject: {fileID: 914}", manager)
        self.assertIn("guid: 839d81c53cbd428b852f39520f9870f6", overlay)
        self.assertIn("m_GameObject: {fileID: 914}", overlay)
        self.assertIn("overlayRoot: {fileID: 1243}", overlay)
        self.assertIn("overlayImage: {fileID: 0}", overlay)

    def test_other_manager_controller_references_remain_untouched(self):
        manager = self._block(114, 5764)
        for field in ("BattleUI", "SetPanel", "LastStandBtn", "chatInput", "ChatBox", "OutChatBox", "OpenChatButton", "QuickChatGroup"):
            self.assertRegex(manager, rf"(?m)^  {field}: \{{fileID: 0\}}$")
        self.assertIn("UIManager.Instance.BattleUI", (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8"))

    def test_editor_validator_is_registered_and_checks_runtime_interface_and_reopen(self):
        self.assertIn("UIManagerFocusOverlayMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateBindingFixture()", self.editor)
        self.assertIn("ReferenceEquals(ownerField.GetValue(manager), adapter)", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.scene,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
