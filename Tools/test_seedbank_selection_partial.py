#!/usr/bin/env python3
"""Guards the card-selection/inventory partial extraction from SeedBank."""
from pathlib import Path
import hashlib
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHODS = (
    "SaveSelectedCard", "LoadLastCard", "ClickSelect", "CancelSelect", "PlantFailClearCD",
    "ChangeCard", "AddCards", "GetSelectedCardId", "SendSelect", "AddCard", "SpawnCardSlot", "ClearCardSlot",
    "AllCancelPlace", "ChooseCard", "GetPreCard", "ClearChoose", "AllNoSunPlace",
    "GetPlantNc", "GetZombieNc", "ClearCD", "StartAllCD", "ClearAllCD",
)
BODY_HASHES = {
    "SpawnCardSlot": "9852f7ed4901bd57475262ad6b9821bdb4d42b36ceb6f1c1fe512584cf7a433e",
    "AllNoSunPlace": "9c4cd7ca4a4977c3e7af5f337e44464f867d7dec16555f021da36b4b2e88d30a",
    "GetPlantNc": "dce7345418201dcb83a747c946f0b1f55c7dae2d81c577fb16c56491773c97fd",
    "GetZombieNc": "d66aa264062e5d0b2de91eed90e03305bde798b20d79e07060ac4d699b584ddf",
    "ClearCD": "589b0ea9838c7bb5502554fd033509b55325cb7c6c7eecb049efe2ad6ae7e662",
    "StartAllCD": "844ff425b60cf0497b279287faaad731f8b2776d7ba7eff2c8d172e893ab16b7",
    "ClearAllCD": "882518bf1c55c918789c001022760d9f98c300d357b940a33e7d8ed95e7bd9c6",
}


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return "".join(source[opening:index + 1].split())
    raise AssertionError(f"Unclosed method: {signature}")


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

    def test_card_inventory_facades_keep_their_original_bodies_in_selection_partial(self):
        signatures = {
            "SpawnCardSlot": "public void SpawnCardSlot()",
            "AllNoSunPlace": "public bool AllNoSunPlace()",
            "GetPlantNc": "public UIPlantCardNC GetPlantNc(PlantType type)",
            "GetZombieNc": "public UIPlantCardNC GetZombieNc(ZombieType type)",
            "ClearCD": "public bool ClearCD(PlantType type)",
            "StartAllCD": "public void StartAllCD()",
            "ClearAllCD": "public void ClearAllCD()",
        }
        for name, signature in signatures.items():
            self.assertNotIn(signature, self.main)
            body = method_body(self.partial, signature)
            self.assertEqual(BODY_HASHES[name], hashlib.sha256(body.encode()).hexdigest(), name)


if __name__ == "__main__":
    unittest.main()
