import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class UIManagerFocusOverlayMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IUIFocusOverlay.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/UIFocusOverlayAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/UIManagerFocusOverlayMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_manager_resolves_existing_interface_provider_without_serialized_component_pointer(self):
        self.assertIn("private IUIFocusOverlay focusOverlayOwner;", self.manager)
        self.assertIn("private IUIFocusOverlay FocusOverlay => focusOverlayOwner;", self.manager)
        self.assertIn("ResolveFocusOverlay();", self.manager)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.manager)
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
        self.assertNotRegex(self.adapter, r"(?m)\b(?:Awake|OnEnable|OnDisable)\s*\(")

    def test_scene_moves_adapter_to_inactive_backpanel_and_preserves_self_binding(self):
        manager = self._block(114, 5764)
        overlay = self._block(114, 196579831)
        canvas = self._block(1, 914)
        back_panel = self._block(1, 1243)
        self.assertNotRegex(manager, r"(?m)^  focusOverlayComponent:")
        self.assertIn("guid: 8fee9c72e836bc0b2aee6c80f9b602fb", manager)
        self.assertIn("m_GameObject: {fileID: 914}", manager)
        self.assertIn("guid: 839d81c53cbd428b852f39520f9870f6", overlay)
        self.assertIn("m_GameObject: {fileID: 1243}", overlay)
        self.assertIn("overlayRoot: {fileID: 1243}", overlay)
        self.assertIn("overlayImage: {fileID: 0}", overlay)
        self.assertNotIn("- component: {fileID: 196579831}", canvas)
        self.assertIn("- component: {fileID: 196579831}", back_panel)
        self.assertIn("m_IsActive: 0", back_panel)

    def test_remaining_manager_bindings_restore_the_original_scene_targets(self):
        manager = self._block(114, 5764)
        expected = {}
        for field, file_id in expected.items():
            self.assertIn(f"{field}: {{fileID: {file_id}}}", manager)
        self.assertNotIn("QuickChatGroup:", manager)
        self.assertIn('FindProperty("QuickChatGroup") != null', self.editor)
        self.assertNotRegex(manager, r"(?m)^  (?:SetPanel|chatInput|ChatBox|OutChatBox|OpenChatButton):")
        self.assertIn('manager.FindProperty("SetPanel") != null', self.editor)
        self.assertIn('manager.FindProperty("OpenChatButton") != null', self.editor)
        self.assertNotIn('RequireReference(manager, "BattleUI"', self.editor)
        self.assertNotIn('RequireReference(manager, "LastStandBtn"', self.editor)
        self.assertIn("public bool HasLastStandButton => battleEntryPresentationOwner != null && battleEntryPresentationOwner.HasLastStandButton;", self.manager)
        self.assertNotIn("public GameObject BattleUI", self.manager)
        self.assertNotIn("public GameObject LastStandBtn", self.manager)
        self.assertIn("managers[0].HasLastStandButton", self.editor)
        self.assertIn('FindProperty("LastStandBtn") != null', self.editor)
        self.assertIn('manager.FindProperty("chatInput") != null', self.editor)
        self.assertNotIn('RequireReference(manager, "OpenChatButton"', self.editor)
        self.assertIn('GetPersistentMethodName(0) != "StartLastStand"', self.editor)
        lv_manager = (
            (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.Waves.cs").read_text(encoding="utf-8")
        )
        self.assertIn("!UIManager.Instance.HasLastStandButton", lv_manager)
        self.assertIn("UIManager.Instance.SetLastStandButtonActive(false)", lv_manager)
        self.assertIn("UIManager.Instance.SetLastStandButtonActive(true)", lv_manager)
        self.assertNotIn("UIManager.Instance.BattleUI", lv_manager)
        self.assertNotIn("UIManager.Instance.LastStandBtn", lv_manager)

    def test_editor_validator_is_registered_and_checks_runtime_interface_and_reopen(self):
        self.assertIn("UIManagerFocusOverlayMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateBindingFixture()", self.editor)
        self.assertIn("MigrateAdapterToOverlayRoot();", self.editor)
        self.assertIn("File.Replace(temporaryPath, ScenePath, null)", self.editor)
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", self.editor)
        self.assertIn("ReferenceEquals(ownerField.GetValue(manager), adapter)", self.editor)
        self.assertIn("ReferenceEquals(overlayProperty.GetValue(manager), adapter)", self.editor)
        self.assertIn("adapters[0].isActiveAndEnabled", self.editor)
        self.assertIn("overlayRoot.AddComponent<UIFocusOverlayAdapter>()", self.editor)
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
