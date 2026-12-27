#!/usr/bin/env python3
"""Guards the source-only LVManager game-over partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"
METHODS = ("ZombieGameOver", "GameOver2", "PvPGameOver", "OverPanelEvent", "GameWin")


class LVManagerGameOverPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (WORLD / "LVManager.cs").read_text(encoding="utf-8")
        cls.game_over = (WORLD / "LVManager.GameOver.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/LVManagerGameOverPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_game_over_methods_moved(self):
        self.assertIn("public partial class LVManager : MonoBehaviour", self.main)
        self.assertIn("public partial class LVManager", self.game_over)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(1, len(re.findall(pattern, self.game_over)), name)

    def test_editor_contract_checks_compiled_methods(self):
        self.assertIn("LVManagerGameOverPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
