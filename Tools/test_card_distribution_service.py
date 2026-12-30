#!/usr/bin/env python3
"""Guards extraction of normal/PvP card distribution from LVManager."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class CardDistributionServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/00_Core/CardDistributionService.cs").read_text(encoding="utf-8")
        cls.manager = (
            (ASSETS / "Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.migration = (ASSETS / "Editor/CardDistributionServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_lv_manager_keeps_compatibility_and_side_effect_facades(self):
        self.assertIn("CardDistributionService.CalculatePvpCardCounts(", self.manager)
        self.assertIn("CardDistributionService.CalculateNormalCardCounts(cardNum, players.Count)", self.manager)
        self.assertIn("seedBankContext.CardNum =", self.manager)
        self.assertIn("cardNums[i]", self.manager)
        self.assertIn("distributedCounts[0]", self.manager)

    def test_service_preserves_team_and_even_remainder_algorithms(self):
        self.assertIn("redTeamNames.Contains(player)", self.service)
        self.assertIn("blueTeamNames.Contains(player)", self.service)
        self.assertIn("redBase + redExtra", self.service)
        self.assertIn("blueBase + blueExtra", self.service)
        self.assertIn("i < extraCards", self.service)
        self.assertIn("ArgumentOutOfRangeException", self.service)

    def test_editor_migration_checks_distribution_fixtures(self):
        self.assertIn("new[] { 4, 2, 2, 4, 4, 0 }", self.migration)
        self.assertIn("new[] { 3, 3, 2 }", self.migration)
        self.assertIn("CardDistributionServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
