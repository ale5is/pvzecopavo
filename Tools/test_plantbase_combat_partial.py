#!/usr/bin/env python3
"""Guards the source-only PlantBase combat/death partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
PLANTS = ROOT / "Assets/Scripts/01_Gameplay/Plants"
METHODS = (
    "Hurt", "Dead", "ClearGrid", "CreateFlatDead", "WaitDead", "HandleHurt",
    "HurtAudio", "OnClearGrid", "HpUpdateEvents", "DeadEvent", "DeadrattleEvent",
)


class PlantBaseCombatPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (PLANTS / "PlantBase.cs").read_text(encoding="utf-8")
        cls.combat = (PLANTS / "PlantBase.Combat.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantBaseCombatPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_all_combat_methods_moved_once(self):
        self.assertIn("public abstract partial class PlantBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class PlantBase", self.combat)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.combat)), 1, name)

    def test_editor_contract_checks_compiled_type(self):
        self.assertIn("PlantBaseCombatPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
