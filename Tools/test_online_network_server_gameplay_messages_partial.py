"""Protect the authoritative gameplay-message handlers on OnlineNetworkServer."""

import hashlib
from pathlib import Path
import re
import unittest
from online_network_server_source import read_online_network_server_source

ROOT = Path(__file__).resolve().parents[1]
SERVER_DIR = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
SERVER_PATH = SERVER_DIR / "OnlineNetworkServer.cs"
PARTIAL_PATH = SERVER_DIR / "OnlineNetworkServer.GameplayMessages.cs"
MIGRATION_PATH = ROOT / "Assets/Editor/OnlineNetworkServerGameplayMessagesPartialMigration.cs"

METHOD_NAMES = (
    "ProcessGameMessage",
    "IsFinitePosition",
    "ReversePvP",
    "ApplyTool",
    "ChangeMap",
    "SelectCard",
    "SelectPrepare",
    "HandleChatMessage",
)
STATIC_METHOD_NAMES = ("IsFinitePosition",)
EXPECTED_BLOCK_SHA256 = "5cee572018cbf97f6f4578d06cc2c8bf6f8cc6d6ca46d7dc17703a853422581f"


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening + 1:index]
    raise AssertionError(f"Unclosed method body: {signature}")


class OnlineNetworkServerGameplayMessagesPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = SERVER_PATH.read_text(encoding="utf-8")
        cls.ingress = (SERVER_DIR / "OnlineNetworkServer.Ingress.cs").read_text(encoding="utf-8")
        cls.partial = PARTIAL_PATH.read_text(encoding="utf-8")
        cls.authoritative_placement = (SERVER_DIR / "OnlineNetworkServer.AuthoritativePlacement.cs").read_text(encoding="utf-8")
        cls.migration = MIGRATION_PATH.read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_gameplay_handler_block_matches_the_frozen_rate_service_facade_contract(self):
        start = self.partial.index("    private void ProcessGameMessage(")
        end = self.partial.rindex("}\n")
        block = self.partial[start:end]
        self.assertEqual(EXPECTED_BLOCK_SHA256, hashlib.sha256(block.encode("utf-8")).hexdigest())
        declarations = re.findall(r"(?m)^    private\s+(?:static\s+)?[\w<>,\[\]?]+\s+(\w+)\s*\(", block)
        self.assertEqual(METHOD_NAMES, tuple(declarations))

    def test_private_handlers_exist_only_in_gameplay_partial(self):
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.server)
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.partial)
        for name in METHOD_NAMES:
            pattern = r"(?m)^\s*private\s+(?:static\s+)?[\w<>,\[\]?]+\s+" + re.escape(name) + r"\s*\("
            self.assertRegex(self.partial, pattern, name)
            self.assertNotRegex(self.server, pattern, name)

    def test_ingress_authentication_moves_to_partial_while_transport_stays_in_main(self):
        for signature in ("private void HandleClientMessage(", "private void HandleConnectionMessage(", "private bool ValidatePlayer(", "private bool ConsumeMessageRate("):
            self.assertIn(signature, self.ingress)
            self.assertNotIn(signature, self.server)
        for signature in ("public void ReceiveMessageServerRpc(", "private void SendMessage("):
            self.assertIn(signature, self.server)
            self.assertNotIn(signature, self.ingress)

    def test_placement_and_chat_handlers_keep_authority_and_validation(self):
        process = method_body(self.partial, "private void ProcessGameMessage(")
        for handler in ("PlacePlant(", "PlaceZombie(", "ApplyTool(", "ChangeMap(", "SelectCard(", "SelectPrepare("):
            self.assertIn(handler, process)
        plant = method_body(self.authoritative_placement, "private void PlacePlant(")
        self.assertIn("!IsFinitePosition(spawn.GridPos)", plant)
        self.assertIn("TryResolveServerPlacementGrid(", plant)
        self.assertIn("PlantPlacementService.CanPlacePlant(", plant)
        self.assertIn("PlantPlacementService.TryPlacePlant(", plant)
        zombie = method_body(self.authoritative_placement, "private void PlaceZombie(")
        self.assertIn("!IsFinitePosition(spawn.GridPos)", zombie)
        self.assertIn("TryResolveServerPlacementGrid(", zombie)
        self.assertIn("ZombiePlacementService.CanPlaceZombie(", zombie)
        self.assertIn("ZombiePlacementService.TryPlaceZombie(", zombie)
        tool = method_body(self.partial, "private void ApplyTool(")
        self.assertIn("float.IsNaN(apply.GridPos.x)", tool)
        self.assertIn("float.IsInfinity(apply.GridPos.y)", tool)
        chat = method_body(self.partial, "private void HandleChatMessage(")
        self.assertIn("playerName", chat)

    def test_editor_validator_checks_all_private_signatures_and_is_registered(self):
        self.assertIn("BindingFlags.NonPublic", self.migration)
        self.assertIn("StaticMethodNames", self.migration)
        self.assertIn("MethodNames.Length", self.migration)
        self.assertIn("OnlineNetworkServerGameplayMessagesPartialMigration.ValidateCurrentProject()", self.runner)

    def test_composite_source_reader_includes_all_server_partials(self):
        combined = read_online_network_server_source(ROOT)
        self.assertIn("private void HandleClientMessage(", combined)
        self.assertIn("private void ProcessGameMessage(", combined)
        self.assertIn("public void SendFailConnectMsg(", combined)
        self.assertIn("private void StartDiscovery()", combined)


if __name__ == "__main__":
    unittest.main()
