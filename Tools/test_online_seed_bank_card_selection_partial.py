"""Protect OnlineSeedBank slot lifecycle and selection extraction."""

import hashlib
from pathlib import Path
import unittest
from online_seed_bank_source import read_online_seed_bank_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer"
MAIN = DIRECTORY / "OnlineSeedBank.cs"
PARTIAL = DIRECTORY / "OnlineSeedBank.CardSelection.cs"
VALIDATOR = ROOT / "Assets/Editor/OnlineSeedBankCardSelectionPartialMigration.cs"
EXPECTED_HASHES = {
    "SpawnCardSlot": "6be89f829457f9e6e8ba3493fd86d047197dfe7382c928d4abd4371553d04cc8",
    "UpdateSeedBankSize": "12206bdfbae69f8fc382a225a0437a3c271e3035d102774e5741e9d791c51015",
    "ClearCardSlot": "70faf78c1195c23d2da4e66dfbf1ec442cc6be9d635c9efa44e35f74069f1a60",
    "ChooseCard2": "16bf748fb62199071d4ae75ceed13fe345988255c897e351978a92e896f2c9b4",
    "ChooseCard3": "300c3f0bab7097cb3a3f513ab917507254703dcc030fb3dd828ad4c34b304124",
    "ClearChoose": "0077ba986db2990e11b6f63a8e65722f89aa63cd315a7a10a5bad537bb2842d5"
}
SIGNATURES = {
    "SpawnCardSlot": "public void SpawnCardSlot(",
    "UpdateSeedBankSize": "private void UpdateSeedBankSize(",
    "ClearCardSlot": "public void ClearCardSlot(",
    "ChooseCard2": "public void ChooseCard(\n        UIPlantCardNC nC,\n        bool needAnim)",
    "ChooseCard3": "public void ChooseCard(\n        UIPlantCardNC nC,\n        bool needAnim,\n        int localCardId)",
    "ClearChoose": "public void ClearChoose(",
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineSeedBankCardSelectionPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.combined = read_online_seed_bank_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_six_method_bodies_match_the_pre_extraction_head(self):
        for name, expected in EXPECTED_HASHES.items():
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, SIGNATURES[name]).encode()).hexdigest())
                self.assertNotIn(SIGNATURES[name], self.main)

    def test_slot_creation_and_selection_preserve_owner_view_and_mapping(self):
        spawn = method_body(self.partial, SIGNATURES["SpawnCardSlot"])
        choose = method_body(self.partial, SIGNATURES["ChooseCard3"])
        for token in ("EnsureInitialized()", "Object.Instantiate(", "component.transform.SetParent(", "component.ownerSeedBank =\n                this;"):
            self.assertIn(token, spawn)
        for token in ("localCardToOnlineSlot[", "selectedCard.isChoosed = true", "nC.IsChoosed = true", "OwnerShow.transform.position", "PoolManager.Instance.GetObj("):
            self.assertIn(token, choose)

    def test_component_state_and_view_contract_remain_on_the_original_type(self):
        for token in ("private void ResolveView(", "private void Awake(", "private bool EnsureInitialized(", "public Transform group", "public PlayerShow OwnerShow;", "private List<UIPlantCard> slotList", "localCardToOnlineSlot"):
            self.assertIn(token, self.main)
        self.assertIn('"OnlineSeedBank.*.cs"', (ROOT / "Assets/Editor/OnlineSeedBankPresentationMigration.cs").read_text(encoding="utf-8"))
        self.assertIn("OnlineSeedBankCardSelectionPartialMigration.ValidateCurrentProject()", (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8"))
        self.assertIn("GetComponents<MonoBehaviour>()", self.combined)


if __name__ == "__main__":
    unittest.main()
