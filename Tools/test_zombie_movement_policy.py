#!/usr/bin/env python3
"""Guards extraction of zombie movement speed modifiers."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ZombieMovementPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.zombie_base = (
            (ASSETS / "Scripts/01_Gameplay/Zombies/ZombieBase.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/Zombies/ZombieBase.Presentation.cs").read_text(encoding="utf-8")
        )
        cls.policy = (ASSETS / "Scripts/01_Gameplay/Zombies/ZombieMovementPolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ZombieMovementPolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_zombie_base_keeps_reset_and_animation_sync(self):
        self.assertIn("public void ResetSpeedRate()", self.zombie_base)
        self.assertIn("ZombieMovementPolicy.CalculateSpeedRate(", self.zombie_base)
        self.assertIn("ResetAnimationSpeed();", self.zombie_base)

    def test_policy_preserves_modifier_order_and_floor(self):
        for marker in (
            "(float)(-frozenLevel) * 0.05f", "rainCool ? 0.1f : 0f",
            "if (speedRate <= 0f)", "speedRate = 0.1f",
            "if (quickZombie)", "speedRate *= 2f",
            "float sizeModifier = -1f * bodyScale + 1f",
            "return speedRate * customSpeed",
        ):
            self.assertIn(marker, self.policy)

    def test_editor_migration_exhausts_boolean_modifier_combinations(self):
        self.assertIn("mask < 8", self.migration)
        self.assertIn("ZombieMovementPolicyMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
