"""Guards PlantCard's card-selection facade extraction."""
import hashlib
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "public void WantPlaceThis()",
    "public void AddChoose(UIPlantCardNC nC)",
    "public void ClearChoose()",
    "public void ClearChoose(bool noAnimation)",
    "public void ClearChooseOk()",
)
BODY_HASHES = (
    "dea2f264672979d2ae31477de38975d66d15feaa298869e37bda3769d114c164",
    "037317eb99a82aaab8c8c0697ab05985a3ed38e23696e88f65aad769b93d38dc",
    "5b03c8d15d41ec13208cbc100e1885e81c9cd2ae185d697333260526c77d1965",
    "59f4753ac39c7dab15da21dc3c7f72db247d086e391e6e832c8b8eee81b7fe84",
    "cb0c9e21fe37dd7b7b216bcffb32f2609937da73c5cf1007e567dff53403ebf9",
)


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


class PlantCardSelectionPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "PlantCard.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "PlantCard.Selection.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantCardSelectionPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_selection_methods_moved_without_changing_their_bodies(self):
        self.assertIn("public partial class PlantCard : MonoBehaviour", self.main)
        self.assertIn("public partial class PlantCard", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())

    def test_editor_migration_checks_component_api_and_seedbank_contracts(self):
        self.assertIn("PlantCardSelectionPartialMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "typeof(PlantCard).GetMethod(\"WantPlaceThis\"",
            "typeof(PlantCard).GetMethod(\"ClearChoose\"",
            "SeedBankSelectionMessageFactory.CreateClientMessage(",
            "SeedBankSelectionMessageFactory.CreateHostMessage(",
            "seedBankContext.CancelAllCardPlacement(cancelSelection: false)",
        ):
            self.assertIn(marker, self.migration if marker.startswith("typeof(") else self.partial)


if __name__ == "__main__":
    unittest.main()
