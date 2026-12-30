#!/usr/bin/env python3
"""Guards extraction of pure damage arithmetic from ZombieBase."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ZombieDamagePolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.zombie = (
            (ASSETS / "Scripts/01_Gameplay/Zombies/ZombieBase.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/Zombies/ZombieBase.Combat.cs").read_text(encoding="utf-8")
        )
        cls.policy = (ASSETS / "Scripts/01_Gameplay/Zombies/ZombieDamagePolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ZombieDamagePolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_attack_and_dizzy_arithmetic_are_delegated(self):
        self.assertIn("ZombieDamagePolicy.CalculateAttack(attackValue, customAttack)", self.zombie)
        self.assertEqual(self.zombie.count("ZombieDamagePolicy.ScaleDizzyDamage(attackValue)"), 2)
        self.assertIn("return (int)(baseAttack * customAttack);", self.policy)
        self.assertIn("return (int)(1.5f * (float)damage);", self.policy)

    def test_armor_and_hammer_threshold_arithmetic_are_delegated(self):
        self.assertEqual(self.zombie.count("ZombieDamagePolicy.ApplyArmorAbsorption("), 2)
        self.assertEqual(self.zombie.count("ZombieDamagePolicy.CalculateHammerDamage("), 2)
        self.assertNotIn("for (int i = 0; i < HammerDoorHpState.Count", self.zombie)
        self.assertNotIn("for (int j = 0; j < HammerHpState.Count", self.zombie)
        self.assertIn("return damage < 1 ? 500 : damage;", self.policy)

    def test_editor_migration_covers_truncation_armor_and_fallback(self):
        self.assertIn("ZombieDamagePolicyMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "CalculateAttack(7f, 0.5f) == 3", "ScaleDizzyDamage(-5) == -7",
            "ApplyArmorAbsorption(-2, 5", "CalculateHammerDamage(1001, thresholds) == 500",
        ):
            self.assertIn(marker, self.migration)


if __name__ == "__main__":
    unittest.main()
