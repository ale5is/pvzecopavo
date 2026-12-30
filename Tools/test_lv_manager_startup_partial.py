#!/usr/bin/env python3
"""Guards the source-only LVManager startup partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"
METHODS = (
    "StartGame", "StartGameRoutine", "TryFinalizeLevelStart", "WaitForBattleUI", "StartLv",
    "StartPendingLevelActions", "FailLevelStart", "LoadBattlePlayerList", "CalculatePvPCardNumbers",
    "CalculateNormalCardNumbers", "CreateLoadLVBag", "PlayChooseCardBgAudio", "PLayChooseCard", "LoadFixedCard",
    "SetChoosers", "StartRunLv", "LVStartCameraAction", "LVStartCameraBackAction", "LVStartEFOver",
    "AddLVStartActionListenr",
)


class LVManagerStartupPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (WORLD / "LVManager.cs").read_text(encoding="utf-8")
        cls.startup = (WORLD / "LVManager.Startup.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/LVManagerStartupPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_all_startup_methods_moved_once(self):
        self.assertIn("public partial class LVManager : MonoBehaviour", self.main)
        self.assertIn("public partial class LVManager", self.startup)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.startup)), 1, name)

    def test_editor_contract_checks_compiled_type(self):
        self.assertIn("LVManagerStartupPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
