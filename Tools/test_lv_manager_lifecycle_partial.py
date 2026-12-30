#!/usr/bin/env python3
"""Guards the source-only LVManager reset/restart lifecycle partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"
METHODS = ("QuitBattleGame", "ReStartGame", "StopLevelCoroutines", "ResetScence", "ClearRuntimeObjects", "ResetLv")


class LVManagerLifecyclePartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (WORLD / "LVManager.cs").read_text(encoding="utf-8")
        cls.lifecycle = (WORLD / "LVManager.Lifecycle.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/LVManagerLifecyclePartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_lifecycle_methods_moved(self):
        self.assertIn("public partial class LVManager : MonoBehaviour", self.main)
        self.assertIn("public partial class LVManager", self.lifecycle)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(1, len(re.findall(pattern, self.lifecycle)), name)

    def test_editor_contract_checks_compiled_methods(self):
        self.assertIn("LVManagerLifecyclePartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
