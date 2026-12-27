#!/usr/bin/env python3
"""Guard the OverPanel interface registry and original animation wiring."""
from pathlib import Path
import importlib.util
import re
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class OverPanelPresentationRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ui_manager = (ASSETS / "Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ASSETS / "Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.level_manager = (
            (ASSETS / "Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.GameOver.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Lifecycle.cs").read_text(encoding="utf-8")
        )
        cls.panel = (ASSETS / "Scripts/05_UI/OverPanel.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/IOverPanelPresentation.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.clip = (ASSETS / "AnimationClip/OverPanel.anim").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/OverPanelPresentationRegistryMigration.cs").read_text(encoding="utf-8")
        cls.migration_path = ROOT / "Tools/migrate_over_panel_registry_scene_field.py"
        cls.migration_source = cls.migration_path.read_text(encoding="utf-8")
        spec = importlib.util.spec_from_file_location("over_panel_scene_migration", cls.migration_path)
        cls.migration = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(cls.migration)

    def test_ui_manager_discovers_exactly_one_inactive_interface_provider(self):
        self.assertIn("public IOverPanelPresentation OverPanelPresentation => overPanelPresentationOwner", self.ui_manager)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.ui_manager)
        self.assertIn("OfType<IOverPanelPresentation>()", self.ui_manager)
        self.assertIn("ResolveOverPanelPresentation();", self.ui_manager)
        self.assertNotIn("OverPanelPresentationRegistry", self.ui_manager)
        self.assertNotIn("[SerializeField] public OverPanel OverPanel", self.ui_manager)
        self.assertIn("MonoBehaviour, IOverPanelPresentation", self.panel)

    def test_cached_provider_is_cleared_with_uimanager_lifetime(self):
        self.assertIn("overPanelPresentationOwner", self.ui_manager)
        destroy = self.ui_manager[self.ui_manager.index("private void OnDestroy()") :]
        self.assertIn("overPanelPresentationOwner = null", destroy)

    def test_panel_preserves_activation_animation_and_completion_callback(self):
        over = self.panel[self.panel.index("public void Over()") : self.panel.index("public void Hide()")]
        self.assertLess(over.index("SetActive(value: true)"), over.index('animator.Play("OverPanel", 0, 0f)'))
        hide = self.panel[self.panel.index("public void Hide()") : self.panel.index("public void AnimtionOver()")]
        self.assertIn("SetActive(value: false)", hide)
        animation_end = self.panel[self.panel.index("public void AnimtionOver()") :]
        self.assertIn("LVManager.Instance.OverPanelEvent()", animation_end)
        self.assertIn("functionName: AnimtionOver", self.clip)
        self.assertIn("UIManager.Instance.OverPanelPresentation?.Hide()", self.level_manager)
        self.assertIn("UIManager.Instance?.OverPanelPresentation?.Over()", self.level_manager)
        self.assertNotRegex(self.level_manager, r"UIManager\.Instance\.OverPanel\b")

    def test_original_scene_objects_and_component_bindings_are_unchanged(self):
        manager = re.search(r"(?ms)^--- !u!114 &5764\n.*?(?=^--- !u!|\Z)", self.scene)
        panel = re.search(r"(?ms)^--- !u!114 &6199\n.*?(?=^--- !u!|\Z)", self.scene)
        animator = re.search(r"(?ms)^--- !u!95 &2295\n.*?(?=^--- !u!|\Z)", self.scene)
        canvas_renderer = re.search(r"(?ms)^--- !u!222 &3751\n.*?(?=^--- !u!|\Z)", self.scene)
        image = re.search(r"(?ms)^--- !u!114 &4452\n.*?(?=^--- !u!|\Z)", self.scene)
        image_object = re.search(r"(?ms)^--- !u!1 &898\n.*?(?=^--- !u!|\Z)", self.scene)
        black_panel = re.search(r"(?ms)^--- !u!114 &4146\n.*?(?=^--- !u!|\Z)", self.scene)
        black_panel_object = re.search(r"(?ms)^--- !u!1 &457\n.*?(?=^--- !u!|\Z)", self.scene)
        panel_object = re.search(r"(?ms)^--- !u!1 &1372\n.*?(?=^--- !u!|\Z)", self.scene)
        for match in (manager, panel, animator, canvas_renderer, image, image_object, black_panel, black_panel_object, panel_object):
            self.assertIsNotNone(match)
        self.assertNotRegex(manager.group(0), r"(?m)^  OverPanel:")
        self.assertIn("m_GameObject: {fileID: 1372}", panel.group(0))
        self.assertIn("m_GameObject: {fileID: 1372}", animator.group(0))
        self.assertIn("m_GameObject: {fileID: 1372}", canvas_renderer.group(0))
        self.assertIn("m_GameObject: {fileID: 898}", image.group(0))
        self.assertIn("guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}", image.group(0))
        self.assertIn("guid: 7f557398425f1e147bd28bd517eca774, type: 2}", image.group(0))
        self.assertIn("m_Name: Image", image_object.group(0))
        self.assertIn("m_GameObject: {fileID: 457}", black_panel.group(0))
        self.assertIn("guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}", black_panel.group(0))
        self.assertIn("guid: 46eff2bfa5ff457479bd977946ae1287, type: 2}", black_panel.group(0))
        self.assertIn("m_Name: BlackPanel", black_panel_object.group(0))
        self.assertIn("m_Name: OverPanel", panel_object.group(0))
        self.assertIn("m_IsActive: 0", panel_object.group(0))
        for file_id in (6199, 3751, 2295):
            self.assertIn(f"- component: {{fileID: {file_id}}}", panel_object.group(0))

    def test_editor_validator_checks_scene_and_registry_contract(self):
        self.assertNotIn("ValidateRegistryLifecycle()", self.editor)
        self.assertIn("AnimationUtility.GetAnimationEvents", self.editor)
        self.assertIn("ValidateCurrentProject()", self.editor)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.editor)

    def test_scene_field_migration_is_identity_checked_atomic_and_idempotent(self):
        migration = self.migration
        original_scene = migration.SCENE
        try:
            with tempfile.TemporaryDirectory() as directory:
                temporary_scene = Path(directory) / "GameplayUI.unity"
                manager_block = re.compile(rb"(?ms)(^--- !u!114 &5764\r?\n.*?)(?=^--- !u!|\Z)")
                injected, count = manager_block.subn(
                    lambda match: match.group(1).replace(
                        b"  m_GameObject: {fileID: 914}",
                        b"  m_GameObject: {fileID: 914}\n  OverPanel: {fileID: 6199}", 1),
                    self.scene.encode("utf-8"), count=1)
                self.assertEqual(count, 1)
                temporary_scene.write_bytes(injected)
                migration.SCENE = temporary_scene
                self.assertTrue(migration.migrate())
                migrated = temporary_scene.read_bytes()
                self.assertFalse(migration.migrate())
                self.assertEqual(temporary_scene.read_bytes(), migrated)
                self.assertIn(b"m_Name: OverPanel", migrated)
                self.assertIn(b"m_Events:", self.clip.encode("utf-8"))
        finally:
            migration.SCENE = original_scene
        self.assertIn("os.replace(temporary, SCENE)", self.migration_source)
        self.assertIn("Expected one YAML block", self.migration_source)


if __name__ == "__main__":
    unittest.main()
