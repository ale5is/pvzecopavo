#!/usr/bin/env python3
"""Guards the source-only ZombieBase status-effects partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ZOMBIES = ROOT / "Assets/Scripts/01_Gameplay/Zombies"
METHODS = (
    "Hypno", "RatThis", "hypZombie", "Frozen", "UnFrozen", "UnFrozenOne", "Ice",
    "UnIce", "Butter", "UnButter", "Yuck", "Dizzy", "DeDizzy", "UnDizzy",
    "DoFuncWait", "GameOverFakeDeath",
)


class ZombieBaseStatusEffectsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ZOMBIES / "ZombieBase.cs").read_text(encoding="utf-8")
        cls.status = (ZOMBIES / "ZombieBase.StatusEffects.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ZombieBaseStatusEffectsPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_all_status_methods_moved_once(self):
        self.assertIn("public abstract partial class ZombieBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class ZombieBase", self.status)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.status)), 1, name)

    def test_editor_contract_checks_compiled_type(self):
        self.assertIn("ZombieBaseStatusEffectsPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
