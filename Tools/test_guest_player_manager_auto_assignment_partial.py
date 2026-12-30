#!/usr/bin/env python3
"""Guards keyboard/gamepad auto-assignment extraction from GuestPlayerManager."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
BASE = "Assets/Scripts/03_Multiplayer/local/"
METHODS = (
    "UpdateAutoAssignment", "CleanupAssignments", "IsGuestSlotActive",
    "FindFreeGuestSlot", "ActivateKeyboardAssignment", "DeactivateKeyboardAssignment",
    "IsAssignedGamepad", "DeactivateSlot",
)


class GuestPlayerManagerAutoAssignmentPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ROOT / (BASE + "GuestPlayerManager.cs")).read_text(encoding="utf-8")
        cls.partial = (ROOT / (BASE + "GuestPlayerManager.AutoAssignment.cs")).read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GuestPlayerManagerAutoAssignmentPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_auto_assignment_methods_move_without_replacing_component(self):
        self.assertIn("public partial class GuestPlayerManager : MonoBehaviour", self.main)
        self.assertIn("public partial class GuestPlayerManager", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.partial)), name)

    def test_serialized_bindings_and_runtime_assignment_behavior_are_preserved(self):
        for marker in (
            "private int assignedWasdSlot = -1;", "private int assignedArrowsSlot = -1;",
            "private readonly Dictionary<string, int> assignedGamepadSlots",
            "public bool autoAssignGuests = true;", "UpdateAutoAssignment();",
        ):
            self.assertIn(marker, self.main)
        for marker in (
            "CleanupAssignments();", "InputCompat.GetKeyDown(wasdBinding.activateKey)",
            "InputCompat.GetKeyDown(arrowsBinding.activateKey)", "GamepadGuestInput.Pads",
            "GamepadGuestInput.PadId(pad)", "GamepadGuestInput.SelectButtonPressed(pad)",
            "GamepadGuestInput.StartButtonPressed(pad)", "slot.controls.SetWASD()",
            "slot.controls.SetArrows()", "slot.controls.SetGamepad(",
            "assignedGamepadSlots.Remove(id)", "BuildPlayers();",
        ):
            self.assertIn(marker, self.partial)

    def test_editor_migration_checks_compiled_contract_and_is_registered(self):
        self.assertIn("GuestPlayerManagerAutoAssignmentPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn("typeof(GuestPlayerManager).IsSubclassOf(typeof(MonoBehaviour))", self.migration)
        self.assertIn("count == 1", self.migration)


if __name__ == "__main__":
    unittest.main()
