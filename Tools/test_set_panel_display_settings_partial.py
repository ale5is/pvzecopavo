#!/usr/bin/env python3
"""Guards display/performance settings partial extraction from SetPanel."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHODS = (
    "SyncFullScreenState", "CreateMaximumPerformanceControl", "RefreshMaximumPerformanceUI",
    "ToggleMaximumPerformance", "SetFrameType", "VsyncBtn", "FrameUpBtn", "FrameDownBtn",
    "ChangeFrame", "ResolutionUpBtn", "ResolutionDownBtn", "ChangeResolution",
    "EnsureResolutionOptions", "ApplyResolution", "ApplyStartupResolution", "FrameDisplayBtn",
    "FullScreenButton", "IsMobileResolutionPlatform",
)


class SetPanelDisplaySettingsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SetPanel.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SetPanel.DisplaySettings.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SetPanelDisplaySettingsPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_display_methods_and_properties_moved_without_replacing_component(self):
        self.assertIn("public partial class SetPanel : MonoBehaviour", self.main)
        self.assertIn("public partial class SetPanel", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+(?:(?:static)\s+)?[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.partial)), name)
        self.assertIn("public int ResolutionWidth => resolutionWidth;", self.partial)
        self.assertIn("public int ResolutionHeight => resolutionHeight;", self.partial)
        self.assertIn("private int resolutionWidth = 1920;", self.main)
        self.assertIn("private int resolutionHeight = 1080;", self.main)

    def test_editor_contract_checks_compiled_type_and_original_policy_services(self):
        self.assertIn("SetPanelDisplaySettingsPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)
        for marker in (
            "DisplayResolutionOptionsCatalog.Build(", "DisplayResolutionOptionsCatalog.TryCycle(",
            "FrameRateCatalog.Resolve(frameType)", "MobileDisplayResolution.TryApply(",
            "PerformanceMode.SetMaximumPerformance(isMaxPerformance)",
        ):
            self.assertIn(marker, self.partial)


if __name__ == "__main__":
    unittest.main()
