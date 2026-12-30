"""Protect BattlePlayerList remote card authority and host-origin selection methods."""

import hashlib
from pathlib import Path
import unittest
from battle_player_list_source import read_battle_player_list_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer"
MAIN = DIRECTORY / "BattlePlayerList.cs"
PARTIAL = DIRECTORY / "BattlePlayerList.CardAuthority.cs"
PRESENTATION = DIRECTORY / "BattlePlayerList.Presentation.cs"
VALIDATOR = ROOT / "Assets/Editor/BattlePlayerListCardAuthorityPartialMigration.cs"
EXPECTED_HASHES = {
    "CanUsePlayerPreview": "b21e34c5ba8af4beffea19a44e1622450f4482c16b12444d37f0430ba63efa1f",
    "ResolveSelectedCardInfo": "efb033dfa958b62faafc4bf73703112b87eed79f83083e9d639afa57765ed42c",
    "SelectCard": "2a1f69bab072267f41955e322547c7e5531acf6a83b0bd4b7a1940899930168d",
    "CanUsePlantCard": "1a6dde7a162821fbe9c7f77c722e89c199f3282219329e5856547e71b69e7406",
    "CanUseZombieCard": "313491abe3641613cece18fbec766fcc196688a344274a91ee4e48d4af9c31d4",
    "CancelCard": "247c21fa9626f0af576c88ae1fdd219926c294c3c6d034cbb3f1e5bcaa35fdc6",
    "IsLocalHostPlayer": "f587479ab63545643db79032be25660ee199eccda69d2f21c6ee4ef28ab43d76",
    "UpdateCardCD": "06a81e398593bc32b21a0e376bb065e125a6b28de69504dc27c9746416d1daa8"
}
SIGNATURES = {
    "CanUsePlayerPreview": "private bool CanUsePlayerPreview(",
    "ResolveSelectedCardInfo": "private static UIPlantCardNC ResolveSelectedCardInfo(",
    "SelectCard": "public void SelectCard(",
    "CanUsePlantCard": "public bool CanUsePlantCard(",
    "CanUseZombieCard": "public bool CanUseZombieCard(",
    "CancelCard": "public void CancelCard(",
    "IsLocalHostPlayer": "private bool IsLocalHostPlayer(",
    "UpdateCardCD": "public void UpdateCardCD("
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class BattlePlayerListCardAuthorityPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.presentation = PRESENTATION.read_text(encoding="utf-8")
        cls.combined = read_battle_player_list_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_eight_method_bodies_match_the_pre_extraction_head(self):
        for name, expected in EXPECTED_HASHES.items():
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, SIGNATURES[name]).encode()).hexdigest())
                self.assertNotIn(SIGNATURES[name], self.main)

    def test_card_authority_delegates_to_remote_seedbank_and_preserves_host_broadcast(self):
        select = method_body(self.partial, "public void SelectCard(")
        plant = method_body(self.partial, "public bool CanUsePlantCard(")
        zombie = method_body(self.partial, "public bool CanUseZombieCard(")
        cancel = method_body(self.partial, "public void CancelCard(")
        update = method_body(self.partial, "public void UpdateCardCD(")
        for token in ("show.SeedBank.ChooseCard(", "SeedBankSelectionMessageFactory.CreateHostMessage(", "OnlineNetworkServer.Instance.SelectCard("):
            self.assertIn(token, select)
        self.assertIn("show.SeedBank.CanUsePlantCard(cardId, plantType, isImitater)", plant)
        self.assertIn("show.SeedBank.CanUseZombieCard(cardId, zombieType)", zombie)
        self.assertIn("show.SeedBank.ClearChoose(", cancel)
        self.assertIn("SeedBankSelectionMessageFactory.CreateHostMessage(", cancel)
        self.assertIn("show.SeedBank.UpdateCD(", update)
        self.assertIn("cardID,", update)
        self.assertIn("isOk", update)

    def test_preview_guard_remains_shared_with_presentation_partial(self):
        preview = method_body(self.partial, "private bool CanUsePlayerPreview(")
        host = method_body(self.partial, "private bool IsLocalHostPlayer(")
        self.assertIn("PvPSelector.Instance.IsSameTeam(playerName)", preview)
        self.assertIn("GameManager.Instance.isServer", host)
        self.assertIn("CanUsePlayerPreview(playerName)", self.presentation)

    def test_editor_validator_is_registered_and_same_component_is_preserved(self):
        for token in ("MethodNames", "GetMethods", "SeedBankSelectionMessageFactory", "CanUsePlantCard", "CanUseZombieCard"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("BattlePlayerListCardAuthorityPartialMigration.ValidateCurrentProject()", runner)
        self.assertIn("public partial class BattlePlayerList : MonoBehaviour", self.main)
        self.assertIn("public partial class BattlePlayerList : MonoBehaviour", self.partial)


if __name__ == "__main__":
    unittest.main()
