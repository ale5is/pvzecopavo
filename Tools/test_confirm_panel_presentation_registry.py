#!/usr/bin/env python3
"""Guard the inactive ConfirmPanel interface registry and persistent UnityEvents."""
from pathlib import Path
import importlib.util
import re
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
CALLERS = (
    "Scripts/00_Core/EditUser.cs",
    "Scripts/01_Gameplay/World/CustomMapPanel.cs",
    "Scripts/02_StartScene/Quit.cs",
    "Scripts/02_StartScene/StoreGoods.cs",
    "Scripts/05_UI/CustomLevelPanel.cs",
    "Scripts/05_UI/SetPanel.cs",
)


class ConfirmPanelPresentationRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ui_manager = (ASSETS / "Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ASSETS / "Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.panel = (ASSETS / "Scripts/05_UI/ConfirmPanel.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/IConfirmPanelPresentation.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/ConfirmPanelPresentationRegistryMigration.cs").read_text(encoding="utf-8")
        cls.callers = {
            path: (ASSETS / path).read_text(encoding="utf-8") + (
                (ASSETS / "Scripts/05_UI/SetPanel.BattleFlow.cs").read_text(encoding="utf-8")
                if path.endswith("SetPanel.cs") else ""
            )
            for path in CALLERS
        }
        cls.scene_migration_path = ROOT / "Tools/migrate_confirm_panel_registry_scene_field.py"
        cls.scene_migration_source = cls.scene_migration_path.read_text(encoding="utf-8")
        spec = importlib.util.spec_from_file_location("confirm_panel_scene_migration", cls.scene_migration_path)
        cls.scene_migration = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(cls.scene_migration)

    def test_ui_manager_discovers_exactly_one_inactive_interface_provider(self):
        self.assertIn("public IConfirmPanelPresentation ConfirmPanelPresentation => confirmPanelPresentationOwner", self.ui_manager)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.ui_manager)
        self.assertIn("OfType<IConfirmPanelPresentation>()", self.ui_manager)
        self.assertIn("ResolveConfirmPanelPresentation();", self.ui_manager)
        self.assertNotIn("ConfirmPanelPresentationRegistry", self.ui_manager)
        self.assertNotIn("[SerializeField] public ConfirmPanel ConfirmPanel", self.ui_manager)
        self.assertIn("MonoBehaviour, IConfirmPanelPresentation", self.panel)
        self.assertIn("UnityAction action", self.contract)

    def test_cached_provider_is_cleared_with_uimanager_lifetime(self):
        self.assertIn("confirmPanelPresentationOwner", self.ui_manager)
        self.assertNotIn("ConfirmPanelPresentationRegistry.Register", self.panel)
        self.assertNotIn("ConfirmPanelPresentationRegistry.Unregister", self.panel)
        destroy = self.ui_manager[self.ui_manager.index("private void OnDestroy()") :]
        self.assertIn("confirmPanelPresentationOwner = null", destroy)

    def test_all_six_source_callers_use_the_interface_property(self):
        total = 0
        for path, source in self.callers.items():
            self.assertIn("ConfirmPanelPresentation", source, path)
            self.assertNotIn("UIManager.Instance.ConfirmPanel.", source, path)
            total += source.count("UIManager.Instance.ConfirmPanelPresentation")
        self.assertEqual(total, 23)

    def test_original_component_text_focus_and_inactive_object_are_preserved(self):
        manager = re.search(r"(?ms)^--- !u!114 &5764\n.*?(?=^--- !u!|\Z)", self.scene)
        panel = re.search(r"(?ms)^--- !u!114 &5344\n.*?(?=^--- !u!|\Z)", self.scene)
        panel_view = re.search(r"(?ms)^--- !u!114 &196579843\n.*?(?=^--- !u!|\Z)", self.scene)
        inactive = re.search(r"(?ms)^--- !u!1 &498\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(manager)
        self.assertIsNotNone(panel)
        self.assertIsNotNone(panel_view)
        self.assertIsNotNone(inactive)
        self.assertNotRegex(manager.group(0), r"(?m)^  ConfirmPanel:")
        for field in ("TitleText", "ContentText", "WarnText", "focusOn"):
            self.assertNotRegex(panel.group(0), rf"(?m)^  {field}:")
        self.assertIn("- component: {fileID: 196579843}", inactive.group(0))
        self.assertIn("titleText: {fileID: 1359486280}", panel_view.group(0))
        self.assertIn("contentText: {fileID: 142026205}", panel_view.group(0))
        self.assertIn("warnText: {fileID: 286437799}", panel_view.group(0))
        self.assertRegex(inactive.group(0), r"(?m)^  m_IsActive: 0$")

    def test_both_persistent_button_events_still_target_original_component(self):
        for file_id, method in ((604086571, "Confirm"), (1386838706, "Cancel")):
            block = re.search(rf"(?ms)^--- !u!114 &{file_id}\n.*?(?=^--- !u!|\Z)", self.scene)
            self.assertIsNotNone(block)
            self.assertIn("m_Target: {fileID: 5344}", block.group(0))
            self.assertRegex(block.group(0), rf"(?m)^        m_MethodName: {method}$")

    def test_editor_validator_covers_registry_behavior_and_scene_events(self):
        self.assertNotIn("ValidateRegistryLifecycle()", self.editor)
        self.assertIn("ValidatePanelBehavior()", self.editor)
        self.assertIn("ValidateButtonEvent(confirmButton, \"Confirm\")", self.editor)
        self.assertIn("ValidateButtonEvent(cancelButton, \"Cancel\")", self.editor)
        self.assertIn("callbackSawClearedState", self.editor)
        self.assertIn("focusObject.SetActive(false)", self.editor)
        self.assertIn("ConfirmPanelViewAdapter", self.editor)
        self.assertIn("focusField.GetValue(panel)", self.editor)

    def test_scene_field_migration_is_identity_checked_atomic_and_idempotent(self):
        migration = self.scene_migration
        original_scene = migration.SCENE
        try:
            with tempfile.TemporaryDirectory() as directory:
                temporary_scene = Path(directory) / "GameplayUI.unity"
                manager_block = re.compile(rb"(?ms)(^--- !u!114 &5764\r?\n.*?)(?=^--- !u!|\Z)")
                injected, count = manager_block.subn(
                    lambda match: match.group(1).replace(
                        b"  m_GameObject: {fileID: 914}",
                        b"  m_GameObject: {fileID: 914}\n  ConfirmPanel: {fileID: 5344}",
                        1,
                    ),
                    self.scene.encode("utf-8"),
                    count=1,
                )
                self.assertEqual(count, 1)
                temporary_scene.write_bytes(injected)
                migration.SCENE = temporary_scene
                self.assertTrue(migration.migrate())
                migrated = temporary_scene.read_bytes()
                self.assertFalse(migration.migrate())
                self.assertEqual(temporary_scene.read_bytes(), migrated)
                self.assertIn(b"m_Target: {fileID: 5344}", migrated)
                self.assertIn(b"m_MethodName: Confirm", migrated)
                self.assertIn(b"m_MethodName: Cancel", migrated)
        finally:
            migration.SCENE = original_scene
        self.assertIn("def block(data: bytes, class_id: int, file_id: int)", self.scene_migration_source)
        self.assertIn("os.replace(temporary, SCENE)", self.scene_migration_source)
        self.assertIn("Expected one YAML block", self.scene_migration_source)


if __name__ == "__main__":
    unittest.main()
