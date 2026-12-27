#!/usr/bin/env python3
"""Guards the more-options controller partial extraction from SetPanel."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHODS = (
    "SetMorePage", "InitMoreOption", "OpenMoreOption", "MoreOptionBack", "OpenQuickChatPage",
    "OpenStatisticsPage", "OpenHardPage", "OpenGraphicsPage", "MoreOptionRead", "CDDownBtn",
    "LightningBtn", "NormalSunBtn", "SunUpBtn", "SlowSunBtn", "RainFogBtn", "CardSlectorBtn",
)


class SetPanelMoreOptionsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SetPanel.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SetPanel.MoreOptions.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SetPanelMoreOptionsPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_more_options_methods_moved_without_replacing_component(self):
        self.assertIn("public partial class SetPanel : MonoBehaviour", self.main)
        self.assertIn("public partial class SetPanel", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.partial)), name)
        self.assertIn("moreOptionPresentation.AllMoreOptionPage", self.partial)
        self.assertIn("private IMoreOptionPresentation moreOptionPresentation;", self.main)

    def test_editor_contract_checks_compiled_type_and_existing_gameplay_contexts(self):
        self.assertIn("SetPanelMoreOptionsPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)
        for marker in (
            "GlobalLightContextRegistry.Current", "seedBankSettingsContext.IsCooldownDown",
            "PlayerManager.Instance.NormalSunUp", "SkyManager.Instance.SlowSunAutoCollect",
        ):
            self.assertIn(marker, self.partial)


if __name__ == "__main__":
    unittest.main()
