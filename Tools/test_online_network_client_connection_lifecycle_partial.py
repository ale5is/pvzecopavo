"""Protect OnlineNetworkClient join, reconnect and connection lifecycle extraction."""

import hashlib
from pathlib import Path
import unittest
from online_network_client_source import read_online_network_client_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
MAIN = DIRECTORY / "OnlineNetworkClient.cs"
PARTIAL = DIRECTORY / "OnlineNetworkClient.ConnectionLifecycle.cs"
VALIDATOR = ROOT / "Assets/Editor/OnlineNetworkClientConnectionLifecyclePartialMigration.cs"
SIGNATURES = {
    "JoinGame": "public bool JoinGame(",
    "JoinRelay": "public void JoinRelay(",
    "JoinRelayGame": "public async System.Threading.Tasks.Task<bool> JoinRelayGame(",
    "IsRelayJoinCurrent": "private bool IsRelayJoinCurrent(",
    "PrepareConnection": "private void PrepareConnection(",
    "OnClientConnected": "private void OnClientConnected(",
    "SendConnectionInfo": "private void SendConnectionInfo(",
    "OnClientDisconnect": "private void OnClientDisconnect(",
    "SendHeartbeat": "private IEnumerator SendHeartbeat(",
    "CheckConnect": "private IEnumerator CheckConnect(",
    "WaitLog": "private IEnumerator WaitLog(",
    "ConnectSuccess": "private void ConnectSuccess(",
    "CloseClient": "public void CloseClient(",
    "CancelPendingClientJoin": "public void CancelPendingClientJoin(",
    "ReConnectGiveUp": "public void ReConnectGiveUp(",
    "ConnectOver": "private void ConnectOver(",
    "StopWaitConnect": "private void StopWaitConnect(",
    "CleanupFailedClientStart": "private void CleanupFailedClientStart(",
    "ConnectOverDone": "private void ConnectOverDone(",
}
EXPECTED_HASHES = {
    "JoinGame": "cf2d644bb5eeaaa3bbe0cb212d1cce8a2ef5515773d575e6264a39044aad8dfb",
    "JoinRelay": "c5a82d6d7694ba962c05cb87fcdfa2f77b5ac5e01b3511497cc3da63615b1301",
    "JoinRelayGame": "b6beff2f97e3951bc8a1b3e050554458136a0649a9239d618c1695952c482d9d",
    "IsRelayJoinCurrent": "be8dc7afa5591e2ae17a3722dfa0916dffcbb0bf1a482534acd58cf200e943b7",
    "PrepareConnection": "234de63981d90caacaebc6f6918f82a186fd7bda22d500071c15f0604adc5238",
    "OnClientConnected": "3ba829c58d263314ac8f7671260c13737c5127baa04e965b8407b7c6a6c0a48b",
    "SendConnectionInfo": "fb11cf768f7b97d2b219ce27fe39328936d51f1a096b843fd58129bd1d4ea697",
    "OnClientDisconnect": "fc185197887b2dd8a6480948fa08faf06310ebc0f55f5a4e05e1500a3366a7c5",
    "SendHeartbeat": "f7b9417e2d0500ec74c34b6b0f1632fd6d4ff88947976da2c344625ea6eb3074",
    "CheckConnect": "6e525bc9fa059521df8d17a75d6e307cdc7daa2e15f1ce9db31cb7fe1d4d7cb3",
    "WaitLog": "cc6ec9158fb1225b392d688a449e6698f65bd9a58c56e97e0cdd3d3b5394297b",
    "ConnectSuccess": "24c940b1408e63c7d2c83ecf93607b0cd18f14c89dcbdda339db4033bb3b407b",
    "CloseClient": "2d47dbc4a994a14a80293a5f2caf473308fd1b2d21b93b7ba617caf55f5236eb",
    "CancelPendingClientJoin": "1f93ebb547b88d0ccccdd8e7883f227638336b007ba19b641efa637104eae6b2",
    "ReConnectGiveUp": "b682b1e3c3509101460ebe94d5799aa073066600a2242189b7e7d0042ec7d5cb",
    "ConnectOver": "c058bd7d1710d1cbf7f36fd86bea80142f36d155c2335df6ff7f2564b3c5eb8b",
    "StopWaitConnect": "378e91787dc87ef91996e078aa47b314dd3191ec6bb009d0b897e0405f8c3a74",
    "CleanupFailedClientStart": "0577216473f62d30c68c5230997641788ad4b69e900247ecab220c686794e7e2",
    "ConnectOverDone": "3db390bb86e6d31437d2466c543658043f40918e524d6d8c91b946501f66576c"
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineNetworkClientConnectionLifecyclePartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.combined = read_online_network_client_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_all_nineteen_method_bodies_match_the_pre_extraction_source(self):
        for name, expected in EXPECTED_HASHES.items():
            with self.subTest(method=name):
                body = method_body(self.partial, SIGNATURES[name])
                self.assertEqual(expected, hashlib.sha256(body.encode()).hexdigest())
                self.assertNotIn(SIGNATURES[name], self.main)

    def test_public_join_and_lifecycle_api_signatures_remain_available(self):
        for signature in (
            "public bool JoinGame(", "public void JoinRelay(",
            "public async System.Threading.Tasks.Task<bool> JoinRelayGame(",
            "public void CloseClient(", "public void CancelPendingClientJoin(",
            "public void ReConnectGiveUp(",
        ):
            self.assertIn(signature, self.partial)
        self.assertIn("public void CancelRelayJoin() => CancelPendingClientJoin();", self.main)
        self.assertIn("private void Awake(", self.main)
        self.assertIn("private void OnDestroy(", self.main)

    def test_handshake_relay_and_reconnect_guards_are_preserved(self):
        relay = method_body(self.partial, "public async System.Threading.Tasks.Task<bool> JoinRelayGame(")
        handshake = method_body(self.partial, "private void SendConnectionInfo(")
        cancel = method_body(self.partial, "public void CancelPendingClientJoin(")
        for token in ("RelayConnectionType", "relayJoinGeneration", "IsRelayJoinCurrent(", "SetRelayServerData(", "StartClient("):
            self.assertIn(token, relay)
        self.assertIn("AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion", handshake)
        self.assertIn("ReconnectToken", handshake)
        self.assertIn("relayJoinGeneration++", cancel)
        self.assertIn("StopWaitConnect()", cancel)

    def test_compiled_signature_validator_is_registered(self):
        for token in ("PublicMethods", "PrivateMethods", "Task<bool>", "GetMethods", "CancelRelayJoin"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("OnlineNetworkClientConnectionLifecyclePartialMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
