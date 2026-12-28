"""Protect PlayerManager resource facade extraction over the existing pure ledger."""

import hashlib
from pathlib import Path
import unittest
from player_manager_source import read_player_manager_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer"
MAIN = DIRECTORY / "PlayerManager.cs"
PARTIAL = DIRECTORY / "PlayerManager.Resources.cs"
VALIDATOR = ROOT / "Assets/Editor/PlayerManagerResourcesPartialMigration.cs"
EXPECTED_HASHES = {
    "SetMoney": "27a02376a4749ee9a73f1644995d975f9c72130c44fbfd177a14273af231fdb0",
    "ReadSave": "07c63c5eaa0ea030a85e657738cd1eeccb7dbdc05477ad53b0b8b921bd32bb47",
    "GetSunNum": "5ca9b94616e09fb6baf79d5d7915c600601091c1df0cd94cdfacef98c49b792a",
    "AddSunNum": "989dc4fcc132d26bfdc6023c8d2c7c4dd14562062eb056850d0c63398247049f",
    "SetSunNum": "2bc9fce894e03287f202bab954ff16a3d10b5fbbbccec76c652b4f2c34c99121",
    "ClientUpdateSunNum": "9d4666710ca3664fd97ddc81ae80ee02382c002774be173dc2c13e2d514da005",
    "ClearCardUpdateEvent": "3654d04e16e77470e9f67527b81accfa26fdd5cb366023c93702ddd7ed68e91f",
    "ResetSunNum": "0dfd8d59b94e13326b7f605fa84ee275d7cc74f1cd8f8746fd51dc7f222c5d08",
    "ClearMoney": "691d6459e96d213219d297e6be9dfaf07c66be44877fea713c090db2118eff75",
    "AddSunNumUpdateActionListener": "4b215e243a2971fe390eb8694a0cfefa49ea32c4881c468c2c4a7f66cd94d6af",
    "LvReset": "a16fbb705bef184ada1cfe5e1effaa826f81d394c15697469a68d07164ae2307",
    "BindSeedBankResourcePresentation": "1e41195030ce96647dfa321ab80f2d9bb018bf7fdd6ac613d36d18264853d8f4",
    "UnbindSeedBankResourcePresentation": "ab59e41b4d020ceb1141f8c77589237be53223cb34a0bf10d51199a9637e0d5a",
    "BindSeedBankCardInventoryContext": "b6998e63abdf480b9ef62d528273a0a5791333091fe15330fbe18dae536d0a92",
    "UnbindSeedBankCardInventoryContext": "d8725bdbefbe0c1553d52e8857a7d8b4f1efeca6f26bbf841f57203267066540"
}
SIGNATURES = {
    "SetMoney": "private void SetMoney(",
    "ReadSave": "public void ReadSave(",
    "GetSunNum": "public float GetSunNum(",
    "AddSunNum": "public void AddSunNum(",
    "SetSunNum": "public void SetSunNum(",
    "ClientUpdateSunNum": "public void ClientUpdateSunNum(",
    "ClearCardUpdateEvent": "public void ClearCardUpdateEvent(",
    "ResetSunNum": "public void ResetSunNum(",
    "ClearMoney": "public void ClearMoney(",
    "AddSunNumUpdateActionListener": "public void AddSunNumUpdateActionListener(",
    "LvReset": "public void LvReset(",
    "BindSeedBankResourcePresentation": "public void BindSeedBankResourcePresentation(",
    "UnbindSeedBankResourcePresentation": "public void UnbindSeedBankResourcePresentation(",
    "BindSeedBankCardInventoryContext": "public void BindSeedBankCardInventoryContext(",
    "UnbindSeedBankCardInventoryContext": "public void UnbindSeedBankCardInventoryContext("
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class PlayerManagerResourcesPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.combined = read_player_manager_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_fifteen_method_bodies_match_the_pre_extraction_head(self):
        for name, expected in EXPECTED_HASHES.items():
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, SIGNATURES[name]).encode()).hexdigest())
                self.assertNotIn(SIGNATURES[name], self.main)

    def test_resource_properties_remain_on_the_same_compiled_component(self):
        for signature in ("private float sunNum", "private float moonNum", "private float sunNumTeam", "private float moonNumTeam", "private bool sunInfinite", "private int money", "private float SunNum", "private float MoonNum", "private float SunNumTeam", "private float MoonNumTeam", "public int Money", "public bool SunInfinite", "public ISeedBankCardInventoryContext SeedBankCardInventoryContext"):
            self.assertIn(signature, self.partial)
        self.assertIn("public partial class PlayerManager : MonoBehaviour", self.main)
        self.assertIn("public partial class PlayerManager : MonoBehaviour", self.partial)

    def test_storage_hud_statistics_and_network_side_effects_remain_separated(self):
        self.assertIn("private readonly PlayerResourceLedger resourceLedger", self.main)
        for token in ("resourceLedger.GetRawResource", "seedBankResourcePresentation?.SetSunAmount", "seedBankResourcePresentation?.SetMoonAmount", "StatsRecorder.AddStatsNum(", "OnlineNetworkServer.Instance.UpdateSunNum("):
            self.assertIn(token, self.partial)
        self.assertIn("private void Awake(", self.main)
        self.assertIn("private void OnDestroy(", self.main)
        self.assertIn("public bool EnableCreate", self.main)

    def test_existing_ledger_validator_reads_the_composite_type(self):
        ledger = (ROOT / "Assets/Editor/PlayerResourceLedgerMigration.cs").read_text(encoding="utf-8")
        self.assertIn("PlayerManager.Resources.cs", ledger)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("PlayerManagerResourcesPartialMigration.ValidateCurrentProject()", runner)
        self.assertIn("PublicMethods", self.validator)
        self.assertIn("GetProperty(name, declared)", self.validator)


if __name__ == "__main__":
    unittest.main()
