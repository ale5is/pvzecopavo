"""Protect OnlineSeedBank host-side remote card authority and cooldown methods."""

import hashlib
from pathlib import Path
import unittest
from online_seed_bank_source import read_online_seed_bank_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer"
MAIN = DIRECTORY / "OnlineSeedBank.cs"
PARTIAL = DIRECTORY / "OnlineSeedBank.AuthoritativeCards.cs"
VALIDATOR = ROOT / "Assets/Editor/OnlineSeedBankCardAuthorityPartialMigration.cs"
EXPECTED_HASHES = {
    "UpdateCD": "00b7fdb1a42857aa00b39bf49acedf007d4b4a2c90703e3404450eb479df743b",
    "CanUsePlantCard": "f4d395bcb0dbb6f97d8e7d5deee38a7b159107beb44d1573993d666d617a8c0e",
    "CanUseZombieCard": "d02e3f31c8501bbc8ed3e3243f8bce3ee64eb916a646a8dbdcab7705baee487f",
    "ClearCD": "c1e4f02155d768a2f0302c560dfd29dc912cfa0a04cea8931312c510f7be8111"
}
SIGNATURES = {
    "UpdateCD": "public void UpdateCD(",
    "CanUsePlantCard": "public bool CanUsePlantCard(",
    "CanUseZombieCard": "public bool CanUseZombieCard(",
    "ClearCD": "public bool ClearCD(",
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineSeedBankAuthoritativeCardsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.combined = read_online_seed_bank_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_four_method_bodies_match_the_pre_extraction_head(self):
        for name, expected in EXPECTED_HASHES.items():
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, SIGNATURES[name]).encode()).hexdigest())
                self.assertNotIn(SIGNATURES[name], self.main)

    def test_remote_card_authority_keeps_identity_selection_type_and_cooldown_guards(self):
        plant = method_body(self.partial, "public bool CanUsePlantCard(")
        zombie = method_body(self.partial, "public bool CanUseZombieCard(")
        for token in ("localCardId < 0", "localCardToOnlineSlot.TryGetValue(", "card == null", "!card.isChoosed", "card.CanPlace", "card.currTimeForCd <= 0f"):
            self.assertIn(token, plant)
            self.assertIn(token, zombie)
        self.assertIn("card.CardPlantType == plantType", plant)
        self.assertIn("card.isImitater == isImitater", plant)
        self.assertIn("card.CardZombieType == zombieType", zombie)

    def test_cooldown_updates_and_host_clear_remain_mapped_to_online_slots(self):
        update = method_body(self.partial, "public void UpdateCD(")
        clear = method_body(self.partial, "public bool ClearCD(")
        self.assertIn("localCardToOnlineSlot.TryGetValue(", update)
        self.assertIn("card.CDEnter()", update)
        self.assertIn("card.currTimeForCd = 0f", update)
        self.assertIn("card.CardPlantType == type", clear)
        self.assertIn("return false", clear)

    def test_editor_validator_is_registered_and_other_online_seedbank_contracts_use_composite_source(self):
        for token in ("MethodNames", "GetMethods", "CanUsePlantCard", "CanUseZombieCard"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("OnlineSeedBankCardAuthorityPartialMigration.ValidateCurrentProject()", runner)
        self.assertIn("OnlineSeedBank.CardSelection.cs", self.validator)
        self.assertIn("GetComponents<MonoBehaviour>()", self.combined)
        self.assertIn("public Transform group", self.combined)


if __name__ == "__main__":
    unittest.main()
