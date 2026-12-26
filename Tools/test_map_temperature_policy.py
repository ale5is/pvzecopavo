#!/usr/bin/env python3
"""Guards extraction of pure map temperature policy from MapBase."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapTemperaturePolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_base = (ASSETS / "Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.policy = (ASSETS / "Scripts/01_Gameplay/World/MapTemperaturePolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapTemperaturePolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_base_retains_state_and_coroutine_ownership(self):
        self.assertIn("private IEnumerator GoTargetTempt()", self.map_base)
        self.assertIn("MapTemperaturePolicy.MoveTowardsTarget(CurrTempt, targetTempt)", self.map_base)
        self.assertIn("MapTemperaturePolicy.AdvanceFade(CurrTempt, FadeTempt)", self.map_base)
        self.assertIn("MapTemperaturePolicy.CalculateTargets(", self.map_base)
        self.assertNotIn("private float CalculateTemperature(", self.map_base)

    def test_policy_preserves_piecewise_formulas_and_clamps(self):
        for marker in (
            "tens >= 3f",
            "15f + remainder / 5f",
            "fade ? remainder / 2f : remainder",
            "targetTemperature > 30f",
            "targetTemperature < -30f",
            "Mathf.Clamp(fadeAmount, 0.2f, 1.8f)",
            "difference / 20f",
        ):
            self.assertIn(marker, self.policy)

    def test_editor_migration_covers_both_signs_and_boundaries(self):
        for marker in ("CalculateContribution(-35f", "CalculateTargets(40f", "CalculateTargets(-40f",
                       "AdvanceFade(50f", "AdvanceFade(-50f"):
            self.assertIn(marker, self.migration)
        self.assertIn("MapTemperaturePolicyMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
