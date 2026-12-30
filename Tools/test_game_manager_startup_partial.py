#!/usr/bin/env python3
"""Guards the source-only extraction of GameManager startup/lifecycle methods."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "Assets/Scripts/00_Core"
METHODS = (
    "Start", "OnApplicationPause", "OnApplicationQuit", "InitializeStartup",
    "TryLoadSaveFile", "TryLoadLastSave", "TryLoadFirstAvailableSave",
    "PrepareEmptySaveState", "LoadStatsAndAchievements", "FirstLoadLvSeries",
)


class GameManagerStartupPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (CORE / "GameManager.cs").read_text(encoding="utf-8")
        cls.startup = (CORE / "GameManager.Startup.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GameManagerStartupPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_single_monobehaviour_partial_and_all_methods_moved_once(self):
        self.assertIn("public partial class GameManager : MonoBehaviour", self.main)
        self.assertIn("public partial class GameManager", self.startup)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.startup)), 1, name)

    def test_editor_contract_checks_the_compiled_type(self):
        self.assertIn("GameManagerStartupPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
