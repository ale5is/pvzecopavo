"""Protect the pure PvP team/mode rules service and its legacy facade."""

from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
SERVICE = ROOT / "Assets/Scripts/00_Core/PvPTeamRules.cs"
SELECTOR = ROOT / "Assets/Scripts/03_Multiplayer/PvPSelector.cs"
VALIDATOR = ROOT / "Assets/Editor/PvPTeamRulesMigration.cs"


class PvPTeamRulesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = SERVICE.read_text(encoding="utf-8")
        cls.selector = SELECTOR.read_text(encoding="utf-8")
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_rules_service_is_pure_and_owns_only_mode_membership_and_capacity(self):
        self.assertIn("public static class PvPTeamRules", self.service)
        self.assertNotIn("UnityEngine", self.service)
        self.assertNotIn("MonoBehaviour", self.service)
        for signature in ("SeedBankType GetSeedBankType(", "bool AreSameTeam(", "bool TryJoinTeam("):
            self.assertIn(signature, self.service)

    def test_seedbank_mode_mapping_is_preserved(self):
        for token in ("PvPMode.PlantVsPlant", "PvPMode.PlantVsZomibe", "PvPMode.ZombieVsZombie", "PvPMode.PlZomVsPlZom", "SeedBankType.SunAndMoonBank", "!localIsRedTeam"):
            self.assertIn(token, self.service)
        self.assertIn("PvPTeamRules.GetSeedBankType(CurrMode, LocalIsRedTeam)", self.selector)

    def test_two_player_membership_and_join_capacity_keep_legacy_semantics(self):
        self.assertIn("redTeamNames.Contains(playerName) && redTeamNames.Contains(otherPlayerName)", self.service)
        self.assertIn("blueTeamNames.Contains(playerName) && blueTeamNames.Contains(otherPlayerName)", self.service)
        self.assertIn("!targetTeam.Contains(playerName) && targetTeam.Count <= 2", self.service)
        self.assertIn("otherTeam.Remove(playerName)", self.service)
        self.assertIn("targetTeam.Add(playerName)", self.service)
        self.assertIn("PvPTeamRules.AreSameTeam(", self.selector)
        self.assertIn("PvPTeamRules.TryJoinTeam(playerName, RedTeamNames, BlueTeamNames)", self.selector)
        self.assertIn("PvPTeamRules.TryJoinTeam(playerName, BlueTeamNames, RedTeamNames)", self.selector)

    def test_spectator_and_host_aware_one_player_resolver_stays_in_selector(self):
        self.assertIn("public bool IsSameTeam(string PlayerName)", self.selector)
        self.assertIn("SpectatorList.Instance.LocalIsSpectator", self.selector)
        self.assertIn("GameManager.Instance.HostName", self.selector)

    def test_editor_validator_executes_behavioral_characterization(self):
        for token in ("LegacySeedBankType", "LegacySameTeam", "TryJoinTeam", "redMask", "blueMask", "count <= 2"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("PvPTeamRulesMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
