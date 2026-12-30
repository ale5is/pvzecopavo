#!/usr/bin/env python3
"""Guards persisted FrameType values and their target FPS presets."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]


class FrameRateCatalogTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ROOT / "Assets/Scripts/00_Core/FrameRateCatalog.cs").read_text(encoding="utf-8")
        cls.controller = (
            (ROOT / "Assets/Scripts/05_UI/SetPanel.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs").read_text(encoding="utf-8")
        )
        cls.editor = (ROOT / "Assets/Editor/SetPanelPresentationMigration.cs").read_text(encoding="utf-8")

    def test_persisted_frame_type_values_keep_original_fps(self):
        expected = {0: 60, 1: 120, 2: 160, 3: 320, 4: -1, 5: 30}
        for frame_type, fps in expected.items():
            with self.subTest(frame_type=frame_type):
                self.assertRegex(self.catalog, rf"case {frame_type}:\s*return new FrameRateOption\({frame_type}, {fps},")

    def test_invalid_frame_type_falls_back_to_default_sixty(self):
        self.assertIn("default:", self.catalog)
        self.assertIn('return new FrameRateOption(0, 60, "60");', self.catalog)

    def test_set_panel_keeps_ui_label_and_delegates_preset_lookup(self):
        self.assertIn("FrameRateOption option = FrameRateCatalog.Resolve(frameType);", self.controller)
        self.assertIn("FrameType = option.FrameType;", self.controller)
        self.assertIn("FrameText.text = option.Label;", self.controller)
        self.assertIn("return option.TargetFrameRate;", self.controller)

    def test_editor_migration_checks_all_presets_and_invalid_fallback(self):
        self.assertIn("ValidateFrameRateCatalogBehavior()", self.editor)
        self.assertIn("expectedFps = { 60, 120, 160, 320, -1, 30 }", self.editor)
        self.assertIn("invalid.TargetFrameRate != 60", self.editor)


if __name__ == "__main__":
    unittest.main()
