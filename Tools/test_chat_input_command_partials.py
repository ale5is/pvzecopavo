#!/usr/bin/env python3
"""Guards ChatInput command handler extraction into same-component partials."""
from pathlib import Path
import re
import unittest
from chat_input_source import read_chat_input_source

ROOT = Path(__file__).resolve().parents[1]
CHAT = ROOT / "Assets/Scripts/03_Multiplayer"
GAMEPLAY = (
    "TestCommand", "CreateCmd", "UnLockCmd", "SunCommand", "SummonCommand",
    "TimeCommand", "CDCommand", "WeatherCommand", "FillCommand", "WinCommand",
    "CardCommand", "KillCommand", "GameruleCommand", "OpenCommand", "MoneyCommand",
)
MULTIPLAYER = ("MsgCommand", "KickCommand")


class ChatInputCommandPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (CHAT / "ChatInput.cs").read_text(encoding="utf-8")
        cls.gameplay = (CHAT / "ChatInput.GameplayCommands.cs").read_text(encoding="utf-8")
        cls.multiplayer = (CHAT / "ChatInput.MultiplayerCommands.cs").read_text(encoding="utf-8")
        cls.composed = read_chat_input_source(ROOT)
        cls.migration = (ROOT / "Assets/Editor/ChatInputCommandPartialsMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_command_handlers_move_to_domain_partials_without_replacing_component(self):
        self.assertIn("public partial class ChatInput : MonoBehaviour", self.main)
        self.assertIn("public partial class ChatInput", self.gameplay)
        self.assertIn("public partial class ChatInput", self.multiplayer)
        for name in GAMEPLAY:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.gameplay)), name)
        for name in MULTIPLAYER:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.multiplayer)), name)

    def test_parser_dispatch_error_boundary_and_public_message_api_remain_in_main(self):
        for marker in (
            "private void Command(string InputText)", "ChatCommandParser.Parse(InputText)",
            "CommandError();", "private void CommandError(", "public void SendMessageToAll(",
            "public void AddMessage(", "private void Awake()", "private void Update()",
            "[NonSerialized] private ISeedBankCommandContext seedBankCommandContext",
        ):
            self.assertIn(marker, self.main)
        for name in GAMEPLAY + MULTIPLAYER:
            if name == "SummonCommand":
                continue
            self.assertIn(name + "(array)", self.composed)
        self.assertIn("case ChatCommandKind.Summon:", self.main)
        self.assertIn('CommandError("Summon暂不可用")', self.main)

    def test_gameplay_and_multiplayer_side_effect_contracts_are_preserved(self):
        for marker in (
            "seedBankCommandContext.CheckPlant(", "seedBankCommandContext.PlantConfirm(",
            "seedBankCommandContext.ChangeCard(", "OnlineNetworkServer.Instance.SendCommandBag()",
            "LVManager.Instance.OnlyBooty.CollectBooty()",
        ):
            self.assertIn(marker, self.gameplay)
        self.assertIn("OnlineNetworkServer.Instance.SendPrivateChatMsg(", self.multiplayer)
        self.assertIn("OnlineNetworkClient.Instance.SendPrivateChatMsg(", self.multiplayer)
        self.assertIn("OnlineNetworkServer.Instance.KickPlayer(", self.multiplayer)
        self.assertIn("CommandError();", self.multiplayer)

    def test_editor_migration_checks_compiled_contract_and_is_registered(self):
        self.assertIn("ChatInputCommandPartialsMigration.ValidateCurrentProject();", self.runner)
        for name in GAMEPLAY + MULTIPLAYER:
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn("typeof(ChatInput).IsSubclassOf(typeof(MonoBehaviour))", self.migration)
        self.assertIn("count == 1", self.migration)


if __name__ == "__main__":
    unittest.main()
