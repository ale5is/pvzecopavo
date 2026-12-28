"""Protect OnlineNetworkClient public outbound APIs and their wire message pairs."""

import hashlib
from pathlib import Path
import unittest
from online_network_client_source import read_online_network_client_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
MAIN = DIRECTORY / "OnlineNetworkClient.cs"
PARTIAL = DIRECTORY / "OnlineNetworkClient.OutboundMessages.cs"
VALIDATOR = ROOT / "Assets/Editor/OnlineNetworkClientOutboundMessagesPartialMigration.cs"
EXPECTED_HASHES = {
    "SendChatMsg": "44722dc00ac2a532f02bdb20ba8537909c8fb167b1d36ab6a907ae3c45392ab7",
    "SendPrivateChatMsg": "bc788445d771933be5fd83338d66144a881259feab94374239851b4b358d8813",
    "ChangeMap": "11905581d12bb378411c621be26303c760aa1893bb22c9dc84bf8315c67bbc33",
    "SelectCard": "c0abcff89e62eab25d223d8f2a9fec0c3569b95059e01b10b4c5d721ba772a43",
    "SelectPrepare": "e0406f499ae6e88965f3c3e42eff17f6df1c1e8dd1b623b4f8e089ffb4da0d32",
    "ApplyTool": "d357ac74955006f9a7d40c9ac012fc1dc1fecd367d7984493370b370206dde6b",
    "ClickedSun": "8b6737d7ed715514bdf53eb6f1647c4b4055b1aefa97407fb1d3c58e5e638d74",
    "ApplyPlacePlant": "86212d4e14fb82da11591b5dc3425a15ef7d6c97c7c6de1ae57d4cf08561b545",
    "ApplyPlaceZombie": "cd83331e32ec5cbc2b5d3fd40a92c627355548489ed26e3887b1084c53071c07",
    "ApplyPlacePreview": "7f493a04a0cbae79c87aa557fb54b4f6a923982e1202d199f391d70a6deb4fea",
    "ApplyShovelPreview": "5e60d6d8d7b682e9ef18c62ec924044143ef758cd883b3152fd86da394b6424f",
    "ApplyZombiePreview": "a0091cc5f55b01a0e7f6036ec2bbb33538aa74b90bff52828a68fbcde9733233",
    "ApplyJoinTeam": "4a3ecd5242badf63760014887450aa628fd12228b6f7d83f093a6df5e5116705",
    "ApplyJoinSpect": "2842f3fb8d0991ea50d9b97bd06b5cdd9b258d4c042acdb14bb58f94eac4ea57",
    "SendSynBag": "139e6a91b09020856a8bbac517d5c537cecb382c2399324ae1aae3dbfaed5ac9"
}
EXPECTED_WIRE_PAIRS = {
    "SendChatMsg": (2, 0), "SendPrivateChatMsg": (2, 1), "ChangeMap": (1, 3),
    "SelectCard": (1, 4), "SelectPrepare": (1, 5), "ApplyTool": (1, 1),
    "ClickedSun": (1, 2), "ApplyPlacePlant": (1, 0), "ApplyPlaceZombie": (1, 10),
    "ApplyPlacePreview": (1, 7), "ApplyShovelPreview": (1, 9),
    "ApplyZombiePreview": (1, 11), "ApplyJoinTeam": (1, 12),
    "ApplyJoinSpect": (1, 13), "SendSynBag": (1, 6),
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineNetworkClientOutboundMessagesPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.transport = (DIRECTORY / "OnlineNetworkClient.Transport.cs").read_text(encoding="utf-8")
        cls.combined = read_online_network_client_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_fifteen_public_method_bodies_match_the_pre_extraction_source(self):
        for name, expected in EXPECTED_HASHES.items():
            signature = "public void " + name + "("
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())
                self.assertNotIn(signature, self.main)

    def test_all_message_category_and_subtype_pairs_are_preserved(self):
        for name, pair in EXPECTED_WIRE_PAIRS.items():
            body = method_body(self.partial, "public void " + name + "(")
            self.assertIn(f"SendMsg(", body)
            self.assertIn(str(pair[0]), body)
            self.assertIn(str(pair[1]), body)
        self.assertIn("OnlineNetworkClient.OutboundMessages.cs", str(PARTIAL))

    def test_sendmsg_transport_and_host_loopback_remain_in_main_component(self):
        self.assertIn("private void SendMsg(", self.transport)
        send = method_body(self.transport, "private void SendMsg(")
        self.assertIn("OnlineNetworkServer.Instance?", send)
        self.assertIn("ReceiveClientMessage(", send)
        self.assertIn("SendNamedMessage(", send)
        self.assertIn("public partial class OnlineNetworkClient : MonoBehaviour", self.main)
        self.assertIn("public partial class OnlineNetworkClient : MonoBehaviour", self.partial)

    def test_compiled_api_validator_is_registered(self):
        for token in ("MethodNames", "GetMethods", "IsPublic", "ReceiveClientMessage"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("OnlineNetworkClientOutboundMessagesPartialMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
