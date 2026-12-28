#!/usr/bin/env python3
"""Guards the pure resource ledger behind PlayerManager's compatibility API."""
from pathlib import Path
import unittest
from player_manager_source import read_player_manager_source

ROOT = Path(__file__).resolve().parents[1]
PLAYER = ROOT / "Assets/Scripts/03_Multiplayer/PlayerManager.cs"
LEDGER = ROOT / "Assets/Scripts/00_Core/PlayerResourceLedger.cs"


class PlayerResourceLedgerTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.player = read_player_manager_source(ROOT)
        cls.ledger = LEDGER.read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlayerResourceLedgerMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_player_manager_keeps_private_balance_names_as_ledger_facades(self):
        self.assertIn("private readonly PlayerResourceLedger resourceLedger", self.player)
        for marker in (
            "get => resourceLedger.GetRawResource(true, false)",
            "get => resourceLedger.GetRawResource(false, false)",
            "get => resourceLedger.GetRawResource(true, true)",
            "get => resourceLedger.GetRawResource(false, true)",
            "get => resourceLedger.SunInfinite",
            "set => resourceLedger.SunInfinite = value",
            "get => resourceLedger.Money",
            "set => resourceLedger.SetMoney(value)",
        ):
            self.assertIn(marker, self.player)

    def test_ledger_preserves_limits_and_separates_team_pools(self):
        for marker in (
            "value == 1000000f ? 1000000f : 10000f",
            "return amount < 10000f ? amount : 10000f",
            "if (isBlueTeam) sunNumTeam = clamped",
            "if (isBlueTeam) moonNumTeam = clamped",
            "Clamp(value, 0, 9999999)",
        ):
            self.assertIn(marker, self.ledger)

    def test_editor_fixtures_cover_balance_wallet_and_infinite_contract(self):
        self.assertIn("PlayerResourceLedgerMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "Normal sun/moon balances", "Blue-team balances", "infinite sentinel",
            "Wallet balance must clamp negative", "9,999,999 cap",
        ):
            self.assertIn(marker, self.migration)


if __name__ == "__main__":
    unittest.main()
