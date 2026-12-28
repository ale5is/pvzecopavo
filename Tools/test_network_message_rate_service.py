"""Protect the pure per-client, per-channel network message rate-limit service."""

from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
SERVICE = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkMessageRateService.cs"
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
INGRESS = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Ingress.cs"
GAMEPLAY = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.GameplayMessages.cs"
MIGRATION = ROOT / "Assets/Editor/NetworkMessageRateServiceMigration.cs"


def body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class NetworkMessageRateServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = SERVICE.read_text(encoding="utf-8")
        cls.server = SERVER.read_text(encoding="utf-8")
        cls.ingress = INGRESS.read_text(encoding="utf-8")
        cls.gameplay = GAMEPLAY.read_text(encoding="utf-8")
        cls.migration = MIGRATION.read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_service_owns_one_independent_window_dictionary_per_channel_and_client(self):
        for channel in ("Connection", "Game", "Chat", "Tool", "Item"):
            self.assertIn(channel, self.service)
        self.assertIn("Dictionary<NetworkMessageRateChannel, Dictionary<ulong, Window>>", self.service)
        self.assertNotIn("UnityEngine", self.service)
        self.assertNotIn("MonoBehaviour", self.service)

    def test_fixed_window_boundary_rollback_and_limit_order_are_preserved(self):
        consume = body(self.service, "public bool TryConsume(")
        self.assertIn("now - window.WindowStarted >= windowSeconds", consume)
        self.assertIn("now < window.WindowStarted", consume)
        self.assertLess(consume.index("window.Count >= limit"), consume.index("window.Count++"))
        self.assertIn("WindowStarted = now", consume)
        self.assertIn("Count = 0", consume)

    def test_remove_client_and_clear_release_all_channel_state(self):
        remove = body(self.service, "public void RemoveClient(")
        clear = body(self.service, "public void Clear(")
        self.assertIn("windowsByChannel.Values", remove)
        self.assertIn("windows.Remove(clientId)", remove)
        self.assertIn("windowsByChannel.Clear()", clear)
        self.assertIn("rateLimitService.Clear()", body(self.server, "private void ClearServerState("))
        self.assertIn("rateLimitService.RemoveClient(clientId)", body(self.server, "private void RemovePlayer("))
        self.assertIn("rateLimitService.RemoveClient(clientId)", body(self.server, "public void HandleClientDisconnected("))

    def test_server_keeps_only_a_thin_unscaled_time_compatibility_facade(self):
        self.assertIn("private readonly NetworkMessageRateService rateLimitService = new()", self.server)
        self.assertNotIn("MessageRateWindow", self.server)
        for old in ("connectionMessageRates", "gameMessageRates", "chatMessageRates", "toolMessageRates", "itemMessageRates"):
            self.assertNotIn(old, self.server)
        facade = body(self.ingress, "private bool ConsumeMessageRate(")
        self.assertIn("rateLimitService.TryConsume(", facade)
        self.assertIn("Time.unscaledTime", facade)

    def test_all_five_channels_keep_the_original_limits_and_dispatch_order(self):
        dispatch = body(self.ingress, "private void HandleClientMessage(")
        for contract in (
            "NetworkMessageRateChannel.Connection, clientId, 30, 10f",
            "NetworkMessageRateChannel.Game,",
            "NetworkMessageRateChannel.Chat,",
        ): self.assertIn(contract, dispatch)
        self.assertLess(dispatch.index("NetworkMessageRateChannel.Connection"), dispatch.index("HandleConnectionMessage("))
        self.assertLess(dispatch.index("NetworkMessageRateChannel.Game"), dispatch.index("ProcessGameMessage("))
        self.assertLess(dispatch.index("content.Length > MaxChatPayloadCharacters"), dispatch.index("NetworkMessageRateChannel.Chat"))
        self.assertIn("NetworkMessageRateChannel.Item, clientId, 6, 1f", self.gameplay)
        self.assertIn("NetworkMessageRateChannel.Tool,", self.gameplay)
        self.assertIn("6,", self.gameplay)

    def test_editor_validator_executes_runtime_contract_and_is_registered(self):
        self.assertIn("new NetworkMessageRateService()", self.migration)
        self.assertIn("service.RemoveClient(7)", self.migration)
        self.assertIn("service.Clear()", self.migration)
        self.assertIn("NetworkMessageRateServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
