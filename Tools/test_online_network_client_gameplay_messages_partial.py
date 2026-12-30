"""Protect OnlineNetworkClient message routing and exact gameplay receiver extraction."""

import hashlib
from pathlib import Path
import unittest
from online_network_client_source import read_online_network_client_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
MAIN = DIRECTORY / "OnlineNetworkClient.cs"
PARTIAL = DIRECTORY / "OnlineNetworkClient.GameplayMessages.cs"
VALIDATOR = ROOT / "Assets/Editor/OnlineNetworkClientGameplayMessagesPartialMigration.cs"

EXPECTED_HASHES = {
    "ProcessGame": "e012f96fea6feb8d0e0b78442d0cfe9ddf528fa6a968d4e79273c2f5a996b2c8",
    "ProcessSpawn": "95bd8417fab2ec6a94a19176572a15c07a6526fa94dab85599a67b2ed0f9f7e2",
    "ProcessWorld": "4a9ed0b60cc4441b16118e3cea8539f13256d5db0f8fbbfcbd1750e49b041d49",
    "CreatePuddle": "4688c6a10af75fe796424d70ddaccda2b8f85fc5fe70e887edaa169f70ba411e",
    "SynGrid": "626a9f7e88314f2c71d7c28008ab4e0f22ba184848159d44ae0266dc72dc7f10",
    "ProcessCommand": "fc02c2b9cfa1d03641242c9441d040f2fd554cef67e1c0a1bb1b02acd92c1994",
    "ReversePvP": "fdf166361ba70bd3e7cb8686f7548bd88269591e7d97f7bf3494c3cdcc7dbca0",
    "SynItem": "6d175e83b3fd3723d610360048f443007374b1413de56fd9225eed4fc19b764e",
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineNetworkClientGameplayMessagesPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.dispatch = (DIRECTORY / "OnlineNetworkClient.MessageDispatch.cs").read_text(encoding="utf-8")
        cls.transport = (DIRECTORY / "OnlineNetworkClient.Transport.cs").read_text(encoding="utf-8")
        cls.combined = read_online_network_client_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_eight_method_bodies_match_the_pre_extraction_source_exactly(self):
        for name, expected in EXPECTED_HASHES.items():
            signature = ("public void " if name == "SynItem" else "private void ") + name + "("
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())
                self.assertNotIn(signature, self.main)

    def test_receive_callback_stays_in_main_while_dispatch_and_registration_are_separate(self):
        dispatch = method_body(self.dispatch, "private void ProcessMessage(")
        for name in ("ProcessGame", "ProcessSpawn", "ProcessWorld", "ProcessCommand"):
            self.assertIn(name + "(", dispatch)
        self.assertIn("catch (Exception exception)", dispatch)
        self.assertIn("RegisterNamedMessageHandler(", self.transport)
        self.assertIn("ReceiveMessage", self.main)
        self.assertIn("public partial class OnlineNetworkClient : MonoBehaviour", self.main)
        self.assertIn("public partial class OnlineNetworkClient : MonoBehaviour", self.partial)

    def test_public_synitem_api_and_existing_gameplay_contracts_are_preserved(self):
        self.assertIn("public void SynItem(", self.partial)
        self.assertIn("seedBankNetworkContext.PlantConfirm(", self.partial)
        self.assertIn("seedBankNetworkContext?.SynDropCard(syn)", self.partial)
        self.assertIn("LoadLVBagValidator.TryValidate(", self.partial)
        self.assertIn("JsonUtility.FromJson<LoadLVBag>(", self.partial)
        self.assertIn("plant.SPcode == 2", self.partial)
        self.assertIn("plant.SPcode == 3 ? -2 : -1", self.partial)

    def test_editor_validator_checks_compiled_signatures_and_is_registered(self):
        for token in ("PrivateMethods", "typeof(OnlineNetworkClient).GetMethods", "SynItem", "ProcessMessage", "Rejected malformed server message"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("OnlineNetworkClientGameplayMessagesPartialMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
