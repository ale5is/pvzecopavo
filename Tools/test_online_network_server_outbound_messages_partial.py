"""Protect the OnlineNetworkServer public outbound message compatibility partial."""

import hashlib
from pathlib import Path
import re
import unittest
from online_network_server_source import read_online_network_server_source

ROOT = Path(__file__).resolve().parents[1]
SERVER_DIR = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
SERVER_PATH = SERVER_DIR / "OnlineNetworkServer.cs"
PARTIAL_PATH = SERVER_DIR / "OnlineNetworkServer.OutboundMessages.cs"
MIGRATION_PATH = ROOT / "Assets/Editor/OnlineNetworkServerOutboundMessagesPartialMigration.cs"

METHOD_NAMES = (
    "SendFailConnectMsg",
    "SendHostCD",
    "SendChatMsg",
    "SendPrivateChatMsg",
    "KickPlayer",
    "LoadLv",
    "SendAddCard",
    "StartRunLv",
    "BigWaveComing",
    "UpdateSunNum",
    "SendSynBag",
    "ChangeMap",
    "SelectCard",
    "SelectPrepare",
    "GameOver",
    "SynTeamList",
    "SynPvPMode",
    "SynSpectList",
    "SynFlagMeter",
    "SynTimeTable",
    "SpawnSun",
    "ClickedSun",
    "SpawnPlant",
    "PlacePreview",
    "ZombiePreview",
    "ShovelPreview",
    "SpawnZombie",
    "SpawnGraveStone",
    "SpawnPuddle",
    "SpawnPortal",
    "SpawnVase",
    "SpawnDropCard",
    "SpawnMelt",
    "SpawnFallHail",
    "SpawnLightning",
    "SendShovelAnim",
    "SendGridState",
    "SendWeatherCmd",
    "SendTimeCmd",
    "SendMapSyn",
    "SendSynBooty",
    "SendAcvmentGet",
    "SendCommandBag",
)

EXPECTED_BLOCK_SHA256 = "c0327706d72f439533ea6a002701d2de5469de5364eff6c63d3a6463b72196db"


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
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method body: {signature}")


class OnlineNetworkServerOutboundMessagesPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = SERVER_PATH.read_text(encoding="utf-8")
        cls.partial = PARTIAL_PATH.read_text(encoding="utf-8")
        cls.migration = MIGRATION_PATH.read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_original_outbound_method_block_is_byte_identical(self):
        start = self.partial.index("    public void SendFailConnectMsg(")
        end = self.partial.rindex("}\n")
        block = self.partial[start:end]
        self.assertEqual(EXPECTED_BLOCK_SHA256, hashlib.sha256(block.encode("utf-8")).hexdigest())
        declarations = re.findall(r"(?m)^    public\s+[\w<>,\[\]?]+\s+(\w+)\s*\(", block)
        self.assertEqual(METHOD_NAMES, tuple(declarations))

    def test_public_methods_exist_only_in_the_outbound_partial_source(self):
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.server)
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.partial)
        for name in METHOD_NAMES:
            pattern = r"(?m)^\s*public\s+[\w<>,\[\]?]+\s+" + re.escape(name) + r"\s*\("
            self.assertRegex(self.partial, pattern, name)
            self.assertNotRegex(self.server, pattern, name)

    def test_reconnect_token_and_command_payload_facades_keep_their_contracts(self):
        load = method_body(self.partial, "public void LoadLv(")
        self.assertIn("playerLoad.ReconnectToken = IssueReconnectToken(playerName)", load)
        self.assertIn("SendJsonToClient(", load)
        self.assertIn("playerLoad.ReCntCode = 0", load)
        command = method_body(self.partial, "public void SendCommandBag(")
        for dependency in ("PlantManager.Instance", "ZombieManager.Instance", "SkyManager.Instance", "PlayerManager.Instance", "seedBankNetworkContext", "LvItemManager.Instance"):
            self.assertIn(dependency, command)
        self.assertIn("SendJson(4, 3, bag)", command)

    def test_editor_validator_checks_the_compiled_component_and_is_registered(self):
        self.assertIn("MethodNames.Length", self.migration)
        self.assertIn("GetMethods(", self.migration)
        self.assertIn("OnlineNetworkServerOutboundMessagesPartialMigration.ValidateCurrentProject()", self.runner)

    def test_composite_source_reader_includes_main_and_all_partial_files(self):
        combined = read_online_network_server_source(ROOT)
        self.assertIn("private bool ValidatePlayer(", combined)
        self.assertIn("public void SendFailConnectMsg(", combined)
        self.assertIn("private void StartDiscovery()", combined)


if __name__ == "__main__":
    unittest.main()
