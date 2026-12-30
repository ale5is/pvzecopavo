#!/usr/bin/env python3
"""Guards the source-only PlantBase status-effects partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
PLANTS = ROOT / "Assets/Scripts/01_Gameplay/Plants"
METHODS = (
    "Hypno", "RatThis", "hypPlant", "UnFrozen", "UnFrozenOne", "Ice", "UnIce",
    "UnIceTimer", "ClearIce", "Butter", "UnButter", "DoFuncWait", "Dizzy",
    "DeDizzy", "UnDizzy", "GoAwake", "GoSleep", "GameOverFakeDeath",
    "OnIceEvent", "GoAwakeSpecial", "GoSleepSpecial", "GameOverSpecial",
)


class PlantBaseStatusEffectsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (PLANTS / "PlantBase.cs").read_text(encoding="utf-8")
        cls.status = (PLANTS / "PlantBase.StatusEffects.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantBaseStatusEffectsPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_all_status_methods_moved_once(self):
        self.assertIn("public abstract partial class PlantBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class PlantBase", self.status)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.status)), 1, name)

    def test_frozen_evolution_remains_in_main_file(self):
        self.assertRegex(self.main, r"(?m)^\s*public\s+void\s+Frozen\s*\(")
        self.assertNotRegex(self.status, r"(?m)^\s*public\s+void\s+Frozen\s*\(")

    def test_editor_contract_checks_compiled_type(self):
        self.assertIn("PlantBaseStatusEffectsPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
