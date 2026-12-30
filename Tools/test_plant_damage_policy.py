#!/usr/bin/env python3
"""Guards extraction of pure plant environmental/dizzy damage arithmetic."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
PLANTS = ROOT / "Assets/Scripts/01_Gameplay/Plants"


class PlantDamagePolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.base = (
            (PLANTS / "PlantBase.cs").read_text(encoding="utf-8")
            + (PLANTS / "PlantBase.Combat.cs").read_text(encoding="utf-8")
        )
        cls.policy = (PLANTS / "PlantDamagePolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantDamagePolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_base_keeps_virtual_damage_hooks_and_delegates_pure_math(self):
        self.assertIn("PlantDamagePolicy.ApplyEnvironmentalModifiers(", self.base)
        self.assertEqual(self.base.count("PlantDamagePolicy.ScaleDizzyDamage(hurtValue)"), 1)
        for name in ("Pumpkin.cs", "SpikeRock.cs", "Tallnut.cs", "WallNut.cs"):
            self.assertIn("override float HandleHurt(", (PLANTS / name).read_text(encoding="utf-8"))

    def test_policy_preserves_additive_multipliers_and_integer_cast(self):
        self.assertIn("if (isSleeping)\n            multiplier++;", self.policy)
        self.assertIn("if (isIceTrap)\n            multiplier++;", self.policy)
        self.assertIn("multiplier += 0.2f * (float)hailScale;", self.policy)
        self.assertIn("return (int)(1.5f * incomingDamage);", self.policy)

    def test_editor_fixtures_cover_damage_combinations_and_derived_overrides(self):
        self.assertIn("PlantDamagePolicyMigration.ValidateCurrentProject()", self.runner)
        for marker in ("Sleeping and ice-trap damage modifiers", "Uncovered-grid hail damage",
                       "integer cast toward zero", "must retain its specialized virtual damage override"):
            self.assertIn(marker, self.migration)


if __name__ == "__main__":
    unittest.main()
