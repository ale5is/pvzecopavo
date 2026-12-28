#!/usr/bin/env python3
"""Guards extraction of slash-command tokenization from ChatInput."""
from pathlib import Path
import re
import unittest
from chat_input_source import read_chat_input_source

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ChatCommandParserTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.parser = (ASSETS / "Scripts/03_Multiplayer/ChatCommandParser.cs").read_text(encoding="utf-8")
        cls.controller = read_chat_input_source(ROOT)
        cls.editor = (ASSETS / "Editor/ChatInputPresentationMigration.cs").read_text(encoding="utf-8")

    def test_all_original_slash_commands_map_to_stable_kinds(self):
        expected = {
            "test": "Test", "sun": "Sun", "summon": "Summon", "time": "Time", "cd": "Cooldown",
            "weather": "Weather", "fill": "Fill", "msg": "Message", "kick": "Kick", "kill": "Kill",
            "gamerule": "GameRule", "win": "Win", "card": "Card", "open": "Open", "money": "Money",
            "unlock": "Unlock", "create": "Create",
        }
        for command, kind in expected.items():
            with self.subTest(command=command):
                self.assertIn(f'case "{command}": kind = ChatCommandKind.{kind}; break;', self.parser)
                self.assertIn(f"case ChatCommandKind.{kind}:", self.controller)

    def test_parser_preserves_original_remove_split_and_case_behavior(self):
        self.assertIn("input.Remove(0, 1)", self.parser)
        self.assertIn('commandText.Split(" ")', self.parser)
        self.assertIn("arguments[0].ToLower()", self.parser)
        self.assertIn("ChatCommandKind.Unknown", self.parser)
        self.assertIn("ChatCommandParser.Parse(InputText)", self.controller)
        self.assertNotIn("switch (array[0].ToLower())", self.controller)

    def test_controller_keeps_existing_command_handlers_and_error_boundary(self):
        for handler in ("TestCommand", "SunCommand", "TimeCommand", "CDCommand", "WeatherCommand",
                        "FillCommand", "MsgCommand", "KickCommand", "KillCommand", "GameruleCommand",
                        "WinCommand", "CardCommand", "OpenCommand", "MoneyCommand", "UnLockCmd", "CreateCmd"):
            self.assertIn(handler + "(array)", self.controller)
        command_method = self.controller.split("private void Command(string InputText)", 1)[1].split("private void TestCommand", 1)[0]
        self.assertIn("try", command_method)
        self.assertIn("catch", command_method)
        self.assertIn("CommandError();", command_method)

    def test_editor_audit_exercises_mapping_casing_spaces_and_unknowns(self):
        self.assertIn("ValidateCommandParserBehavior()", self.editor)
        self.assertIn("ChatCommandParser.Parse(\"/TeSt alpha\")", self.editor)
        self.assertIn("ChatCommandParser.Parse(\"/test  alpha\")", self.editor)
        self.assertIn("ChatCommandKind.Unknown", self.editor)


if __name__ == "__main__":
    unittest.main()
