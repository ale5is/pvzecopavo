#!/usr/bin/env python3
"""Guards GuestPlayerManager slot configuration and roster extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / "Assets/Scripts/03_Multiplayer/local"
SLOT_METHODS = (
    "CreatePlayer1", "CreatePlayer2", "CreatePlayer3", "CreatePlayer4",
    "EnsureFourSlots", "ResetControlsToDefaults", "SetPlayerKeyboard",
    "SetPlayerGamepad", "SetPlayerMouse", "DisablePlayer", "ApplyKeyboardPreset",
    "GetSlot", "IsPlayer1MouseMode", "ResolveControls",
)
ROSTER_METHODS = ("BuildPlayers", "RemovePlayerFromSlot", "ProfilesMatch")


class GuestPlayerManagerRosterPartialsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (BASE / "GuestPlayerManager.cs").read_text(encoding="utf-8")
        cls.slots = (BASE / "GuestPlayerManager.SlotConfiguration.cs").read_text(encoding="utf-8")
        cls.roster = (BASE / "GuestPlayerManager.PlayerRoster.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GuestPlayerManagerRosterPartialsMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_slot_configuration_methods_move_without_replacing_component(self):
        self.assertIn("public partial class GuestPlayerManager : MonoBehaviour", self.main)
        self.assertIn("public partial class GuestPlayerManager", self.slots)
        for name in SLOT_METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.slots)), name)

    def test_roster_lifecycle_methods_move_and_keep_public_contract(self):
        self.assertIn("public partial class GuestPlayerManager", self.roster)
        for name in ROSTER_METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.roster)), name)
        for public_api in ("public void SetPlayerKeyboard(", "public void SetPlayerGamepad(", "public void SetPlayerMouse(", "public void DisablePlayer(", "public void BuildPlayers()"):
            self.assertIn(public_api, self.slots + self.roster)

    def test_default_slots_and_roster_rebuild_semantics_are_preserved(self):
        for marker in (
            "public List<Slot> slots = new List<Slot>", "CreatePlayer1()", "CreatePlayer2()",
            "CreatePlayer3()", "CreatePlayer4()", "private void Awake()", "EnsureFourSlots();",
            "BuildPlayers();", "private void Update()",
        ):
            self.assertIn(marker, self.main)
        for marker in (
            '"Jugador 1"', '"Jugador 2"', '"Jugador 3"', '"Jugador 4"',
            "slot.controls.SetMouse()", "slot.controls.SetWASD()", "slot.controls.SetArrows()",
            "slot.controls.SetGamepad(1)", "GuestControlMode.Disabled", "assignedGamepadSlots.Clear()",
        ):
            self.assertIn(marker, self.slots)
        for marker in (
            "GuestInput.Create(profile)", "player.ConfirmRequested +=", "playersBySlot[i] = player",
            "playerProfilesBySlot[i] = profile.Clone()", "Players.Clear()",
            "Players.AddRange(rebuiltPlayers)", "player.Destroy()",
        ):
            self.assertIn(marker, self.roster)

    def test_editor_migration_checks_compiled_contract_and_is_registered(self):
        self.assertIn("GuestPlayerManagerRosterPartialsMigration.ValidateCurrentProject()", self.runner)
        for name in SLOT_METHODS + ROSTER_METHODS:
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn("typeof(GuestPlayerManager).IsSubclassOf(typeof(MonoBehaviour))", self.migration)
        self.assertIn("count == 1", self.migration)


if __name__ == "__main__":
    unittest.main()
