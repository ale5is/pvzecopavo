#!/usr/bin/env python3
"""Guards extraction of weather-driven gameplay policy from SkyManager."""
from pathlib import Path
from skymanager_source import read_sky_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class SkyWeatherPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.sky_manager = read_sky_manager_source(ROOT)
        cls.policy = (ASSETS / "Scripts/01_Gameplay/World/SkyWeatherPolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/SkyWeatherPolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_sky_manager_keeps_public_facades(self):
        self.assertIn("public int GetWeatherTempt()", self.sky_manager)
        self.assertIn("SkyWeatherPolicy.GetTemperatureContribution(RainScale, SnowScale, HailScale)", self.sky_manager)
        self.assertIn("public int GetShadowNum(\n        Grid grid)", self.sky_manager)
        self.assertIn("SkyWeatherPolicy.GetShadowCount(GetIsDay(), RainScale, grid.isShadow)", self.sky_manager)
        self.assertIn("public bool GetIsDay(int time)", self.sky_manager)
        self.assertIn("SkyWeatherPolicy.IsDay(time)", self.sky_manager)

    def test_policy_preserves_priority_and_thresholds(self):
        for marker in (
            "if (rainScale > 0)", "return -rainScale", "if (snowScale > 0)",
            "return -snowScale - 10", "return -hailScale / 2",
            "time < 1110 && time > 360", "if (rainScale > 6)",
            "if (gridIsShadow)",
        ):
            self.assertIn(marker, self.policy)

    def test_editor_migration_checks_boundary_fixtures(self):
        for marker in ("SkyWeatherPolicy.IsDay(360)", "SkyWeatherPolicy.IsDay(1110)",
                       "GetTemperatureContribution(3, 8, 10)", "GetShadowCount(false, 7, true)"):
            self.assertIn(marker, self.migration)
        self.assertIn("SkyWeatherPolicyMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
