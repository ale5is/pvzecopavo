import pathlib
import re
import tempfile
import unittest
from unittest import mock

import migrate_fps_display_view as migration


ROOT = pathlib.Path(__file__).resolve().parents[1]


def read(relative_path):
    return (ROOT / relative_path).read_text(encoding="utf-8-sig")


class FpsDisplayPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = read("Assets/Scripts/05_UI/FpsDisplay.cs")
        cls.interface = read("Assets/Scripts/05_UI/IFpsDisplayView.cs")
        cls.adapter = read("Assets/Scripts/05_UI/FpsDisplayViewAdapter.cs")
        cls.editor = read("Assets/Editor/FpsDisplayViewMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")
        cls.scene = read("Assets/Scenes/GameplayUI.unity")

    def test_controller_keeps_fps_calculation_and_warning_behavior(self):
        self.assertNotIn("fpsText", self.controller)
        self.assertIn("[System.NonSerialized] private IFpsDisplayView view", self.controller)
        for token in ("Time.deltaTime", "Time.timeScale", "_accum", "_frames", "_timeLeft", "fpsFormat", "Debug.LogWarning", "currentView.SetText(fpsFormat + \"\\n\" + PvzRunTelemetry.DisplayMetrics)"):
            self.assertIn(token, self.controller)

    def test_adapter_owns_only_same_object_text_binding_and_writes(self):
        self.assertIn("GetComponent<Text>()", self.adapter)
        self.assertIn("TextComponent.text = value", self.adapter)
        self.assertIn("HasText", self.interface)
        self.assertIn("ResolveText", self.interface)
        self.assertIn("SetText", self.interface)
        self.assertNotIn("void Update", self.adapter)

    def test_scene_preserves_original_controller_and_text_ids(self):
        migration.validate_text(self.scene)
        controller = re.search(r"(?ms)^--- !u!114 &5801\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        text = re.search(r"(?ms)^--- !u!114 &5802\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        adapter = re.search(r"(?ms)^--- !u!114 &196580120\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        self.assertIn("guid: " + migration.CONTROLLER_GUID, controller)
        self.assertIn("guid: " + migration.TEXT_GUID, text)
        self.assertIn("guid: " + migration.ADAPTER_GUID, adapter)

    def test_scene_migration_is_idempotent_and_editor_validation_is_registered(self):
        self.assertEqual(self.scene, migration.migrate_text(self.scene))
        self.assertIn("FpsDisplayViewMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ValidateSceneRoundTrip();", self.editor)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)

    def test_scene_migration_replaces_atomically_and_preserves_original_on_replace_failure(self):
        adapter = re.search(r"(?ms)^--- !u!114 &196580120\r?\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(adapter)
        original = self.scene.replace("  - component: {fileID: 196580120}\n", "", 1)
        original = original.replace(adapter.group(0), "", 1)
        expected = migration.migrate_text(original)

        with tempfile.TemporaryDirectory() as directory:
            scene_path = pathlib.Path(directory) / "GameplayUI.unity"
            scene_path.write_text(original, encoding="utf-8")
            with mock.patch.object(migration, "SCENE_PATH", scene_path):
                with mock.patch.object(migration.os, "replace", wraps=migration.os.replace) as replace:
                    self.assertEqual(0, migration.main(["--apply"]))
                    replace.assert_called_once()
            self.assertEqual(expected, scene_path.read_text(encoding="utf-8"))
            self.assertEqual(expected, migration.migrate_text(expected))
            self.assertEqual(["GameplayUI.unity"], [path.name for path in scene_path.parent.iterdir()])

            scene_path.write_text(original, encoding="utf-8")
            with mock.patch.object(migration, "SCENE_PATH", scene_path):
                with mock.patch.object(migration.os, "replace", side_effect=OSError("simulated replace failure")):
                    self.assertEqual(1, migration.main(["--apply"]))
            self.assertEqual(original, scene_path.read_text(encoding="utf-8"))
            self.assertEqual(["GameplayUI.unity"], [path.name for path in scene_path.parent.iterdir()])


if __name__ == "__main__":
    unittest.main()
