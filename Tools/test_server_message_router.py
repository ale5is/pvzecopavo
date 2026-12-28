"""Protect the pure server envelope router and its OnlineNetworkServer adapter."""

from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ROUTER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ServerMessageRouter.cs"
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
INGRESS = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Ingress.cs"
MIGRATION = ROOT / "Assets/Editor/ServerMessageRouterMigration.cs"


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


class ServerMessageRouterTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.router = ROUTER.read_text(encoding="utf-8")
        cls.server = SERVER.read_text(encoding="utf-8")
        cls.ingress = INGRESS.read_text(encoding="utf-8")
        cls.migration = MIGRATION.read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_router_is_a_pure_service_with_unchanged_wire_category_ids(self):
        self.assertIn("public sealed class ServerMessageRouter", self.router)
        self.assertIn("ConnectionMessageType = 0", self.router)
        self.assertIn("GameplayMessageType = 1", self.router)
        self.assertIn("ChatMessageType = 2", self.router)
        self.assertNotIn("UnityEngine", self.router)
        self.assertNotIn("MonoBehaviour", self.router)

    def test_router_dispatches_connection_gameplay_and_chat_to_separate_callbacks(self):
        route = body(self.router, "public bool TryRoute(")
        for category, handler in (("ConnectionMessageType", "connectionHandler"), ("GameplayMessageType", "gameplayHandler"), ("ChatMessageType", "chatHandler")):
            self.assertIn("case " + category + ":", route)
            self.assertIn(handler + "(", route)
        self.assertIn("authenticatedPlayer == null", route)
        self.assertIn("default:", route)
        self.assertIn("return false", route)

    def test_server_owns_router_and_routes_connection_before_player_lookup(self):
        self.assertIn("private readonly ServerMessageRouter serverMessageRouter = new()", self.server)
        dispatch = body(self.ingress, "private void HandleClientMessage(")
        rate = dispatch.index("NetworkMessageRateChannel.Connection")
        route = dispatch.index("serverMessageRouter.TryRoute(")
        lookup = dispatch.index("clientPlayers.TryGetValue(")
        self.assertLess(rate, route)
        self.assertLess(route, lookup)
        self.assertIn("HandleConnectionMessage", dispatch)

    def test_player_resolution_and_all_rate_guards_precede_player_routes(self):
        dispatch = body(self.ingress, "private void HandleClientMessage(")
        lookup = dispatch.index("clientPlayers.TryGetValue(")
        game_rate = dispatch.index("NetworkMessageRateChannel.Game")
        chat_size = dispatch.index("content.Length > MaxChatPayloadCharacters")
        chat_rate = dispatch.index("NetworkMessageRateChannel.Chat")
        player_route = dispatch.rindex("serverMessageRouter.TryRoute(")
        self.assertLess(lookup, game_rate)
        self.assertLess(game_rate, player_route)
        self.assertLess(chat_size, chat_rate)
        self.assertLess(chat_rate, player_route)
        self.assertIn("ProcessGameMessage(", dispatch)
        self.assertIn("HandleChatMessage(", dispatch)

    def test_malformed_payload_exception_boundaries_remain_in_the_server_callbacks(self):
        dispatch = body(self.ingress, "private void HandleClientMessage(")
        self.assertIn("Rejected malformed game message", dispatch)
        self.assertIn("Rejected malformed chat message", dispatch)
        self.assertGreaterEqual(dispatch.count("catch (Exception exception)"), 2)

    def test_editor_validator_exercises_routes_and_is_registered(self):
        for token in ("new ServerMessageRouter()", "ConnectionMessageType", "GameplayMessageType", "ChatMessageType", "unknown", "authenticatedPlayer"):
            self.assertIn(token, self.migration)
        self.assertIn("ServerMessageRouterMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
