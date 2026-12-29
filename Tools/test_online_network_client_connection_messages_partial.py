"""Protect OnlineNetworkClient type-0 connection responses and pending player lists."""

import hashlib
from pathlib import Path
import unittest
from online_network_client_source import read_online_network_client_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
MAIN = DIRECTORY / "OnlineNetworkClient.cs"
PARTIAL = DIRECTORY / "OnlineNetworkClient.ConnectionMessages.cs"
VALIDATOR = ROOT / "Assets/Editor/OnlineNetworkClientConnectionMessagesPartialMigration.cs"
EXPECTED_HASHES = {
    "ProcessConnection": "3d869ab2028cef8e7e75c83a9e2aa9055754aa7849d7615c5e03ae6135232dfe",
    "ProcessPendingOnlinePlayerInfo": "1516ca763623f79e1af75c2f497175f70a55fc3204f4c5e5e766fea113ccc14f",
    "ClearPendingPlayerInfo": "73dc8c9db5e613701a2cc71fcc99c526c3f263b3b09d8c3ee104d8b35e865436",
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineNetworkClientConnectionMessagesPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.dispatch = (DIRECTORY / "OnlineNetworkClient.MessageDispatch.cs").read_text(encoding="utf-8")
        cls.combined = read_online_network_client_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_three_method_bodies_match_the_pre_extraction_source(self):
        for name, expected in EXPECTED_HASHES.items():
            signature = "private void " + name + "("
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())
                self.assertNotIn(signature, self.main)

    def test_type_zero_dispatch_and_update_still_reach_extracted_handlers(self):
        dispatch = method_body(self.dispatch, "private void ProcessMessage(")
        update = method_body(self.main, "private void Update(")
        self.assertIn("ClientMessageRouter.TryResolve(type1, out ClientMessageRoute route)", dispatch)
        self.assertIn("case ClientMessageRoute.Connection:", dispatch)
        self.assertIn("ProcessConnection(", dispatch)
        self.assertIn("ProcessPendingOnlinePlayerInfo()", update)
        dispatch = method_body(self.dispatch, "private void ProcessMessage(")
        self.assertEqual("9cc5dfccba99ac5889ea3cb6272d7e052d25e6792c961134772203bdaddcb3ae", hashlib.sha256(dispatch.encode()).hexdigest())

    def test_reconnect_and_dual_player_list_delivery_are_preserved(self):
        connection = method_body(self.partial, "private void ProcessConnection(")
        pending = method_body(self.partial, "private void ProcessPendingOnlinePlayerInfo(")
        clear = method_body(self.partial, "private void ClearPendingPlayerInfo(")
        for token in ("ConnectSuccess()", "ReconnectToken", "ReConnect.Instance.LoadPlayerList("):
            self.assertIn(token, connection)
        for token in ("PlayerList.Instance.UpdatePlayerList(", "BattlePlayerList.Instance.UpdatePlayerList(", "ClearPendingPlayerInfo()"):
            self.assertIn(token, pending)
        for token in ("pendingOnlinePlayerInfo = null", "hasPendingOnlinePlayerInfo = false", "pendingPlayerListDone = false", "pendingBattlePlayerListDone = false"):
            self.assertIn(token, clear)

    def test_editor_validator_is_registered(self):
        for token in ("MethodNames", "GetMethods", "ProcessMessage", "ProcessPendingOnlinePlayerInfo"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("OnlineNetworkClientConnectionMessagesPartialMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
