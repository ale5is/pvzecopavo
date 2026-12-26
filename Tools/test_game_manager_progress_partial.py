#!/usr/bin/env python3
"""Guards the source-only GameManager progression partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "Assets/Scripts/00_Core"
METHODS = ("AddNewPlant", "GetLvSave", "LoadLvInfo", "TryGetSelectedSeriesCounts", "SaveLvInfo")


class GameManagerProgressPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (CORE / "GameManager.cs").read_text(encoding="utf-8")
        cls.progress = (CORE / "GameManager.Progress.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GameManagerProgressPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_progress_facades_moved(self):
        self.assertIn("public partial class GameManager : MonoBehaviour", self.main)
        self.assertIn("public partial class GameManager", self.progress)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(1, len(re.findall(pattern, self.progress)), name)

    def test_editor_contract_checks_compiled_methods(self):
        self.assertIn("GameManagerProgressPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
