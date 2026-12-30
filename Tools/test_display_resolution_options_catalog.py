#!/usr/bin/env python3
"""Guards the extraction of desktop/mobile resolution-option policy."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class DisplayResolutionOptionsCatalogTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ASSETS / "Scripts/00_Core/DisplayResolutionOptionsCatalog.cs").read_text(encoding="utf-8")
        cls.mobile = (ASSETS / "Scripts/00_Core/MobileDisplayResolution.cs").read_text(encoding="utf-8")
        cls.controller = (
            (ASSETS / "Scripts/05_UI/SetPanel.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.DisplaySettings.cs").read_text(encoding="utf-8")
        )
        cls.editor = (ASSETS / "Editor/SetPanelPresentationMigration.cs").read_text(encoding="utf-8")

    def test_set_panel_delegates_option_building_lookup_and_navigation(self):
        self.assertIn("DisplayResolutionOptionsCatalog.Build(", self.controller)
        self.assertIn("DisplayResolutionOptionsCatalog.TryCycle(", self.controller)
        self.assertIn("DisplayResolutionOptionsCatalog.FindIndex(", self.controller)
        self.assertIn("DisplayResolutionOptionsCatalog.FindClosestIndex(", self.controller)
        for method in ("AddResolution", "FindResolutionIndex", "FindClosestResolutionIndex"):
            self.assertNotRegex(self.controller, rf"(?m)^\s*private\s+int\s+{method}\s*\(")

    def test_catalog_preserves_desktop_filters_presets_sort_and_nearest_choice(self):
        for size in ("800, 600", "1024, 768", "1280, 720", "1280, 800", "1366, 768",
                     "1440, 900", "1600, 900", "1680, 1050", "1920, 1080", "2560, 1080",
                     "2560, 1440", "3440, 1440", "3840, 2160"):
            with self.subTest(size=size):
                self.assertIn(f"new Vector2Int({size})", self.catalog)
        self.assertIn("if (width < 800 || height < 600)", self.catalog)
        self.assertIn("if (!fullscreen && (width > desktopWidth || height > desktopHeight))", self.catalog)
        self.assertIn("destination.Sort", self.catalog)
        self.assertIn("long distance = System.Math.Abs", self.catalog)
        self.assertIn("if (!destination.Contains(option))", self.catalog)

    def test_mobile_presets_and_apply_path_remain_separate(self):
        self.assertIn("MobileDisplayResolution.AppendOptions(destination)", self.catalog)
        for size in ("960, 540", "1200, 675", "1440, 810", "1680, 945", "1920, 1080"):
            self.assertIn(f"new Vector2Int({size})", self.mobile)
        self.assertIn("MobileDisplayResolution.TryApply(width, height, out string error)", self.controller)
        self.assertIn("Screen.SetResolution(", self.controller)

    def test_editor_validator_exercises_modes_fallback_and_wraparound(self):
        self.assertIn("ValidateResolutionOptionsBehavior()", self.editor)
        for phrase in ("Windowed resolution options must be filtered",
                       "Fullscreen resolution options must retain supported oversized modes",
                       "Mobile resolution choices must retain the five fixed render-scale presets",
                       "Empty desktop mode lists must retain the legacy fallback choices",
                       "Resolution navigation must wrap around"):
            with self.subTest(phrase=phrase):
                self.assertIn(phrase, self.editor)


if __name__ == "__main__":
    unittest.main()
