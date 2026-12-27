#!/usr/bin/env python3
"""Guards the card-selection/inventory partial extraction from SeedBank."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHODS = (
    "SaveSelectedCard", "LoadLastCard", "ClickSelect", "CancelSelect", "PlantFailClearCD",
    "ChangeCard", "AddCards", "GetSelectedCardId", "SendSelect", "AddCard", "ClearCardSlot",
    "AllCancelPlace", "ChooseCard", "GetPreCard", "ClearChoose",
)


class SeedBankSelectionPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SeedBank.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SeedBank.Selection.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SeedBankSelectionPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_selection_methods_moved_without_replacing_seedbank_component(self):
        self.assertIn("public partial class SeedBank : MonoBehaviour", self.main)
        self.assertIn("public partial class SeedBank", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(2 if name == "ClearChoose" else 1,
                             len(re.findall(pattern, self.partial)), name)
        self.assertIn("private List<PlantCard> slotList = new List<PlantCard>();", self.main)
        self.assertIn("ISeedBankPersistenceContext.LoadLastCard() => LoadLastCard();", self.main)

    def test_editor_contract_checks_compiled_type_and_existing_services(self):
        self.assertIn("SeedBankSelectionPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)
        for marker in (
            "SeedBankSelectionPersistenceService.Capture(", "SeedBankSelectionPersistenceService.Restore(",
            "SeedBankCardSelectionService.FindFirstAvailableIndex(",
            "SeedBankCardSlotAllocationService.FindFirstEmptySlot(",
        ):
            self.assertIn(marker, self.partial)


if __name__ == "__main__":
    unittest.main()
