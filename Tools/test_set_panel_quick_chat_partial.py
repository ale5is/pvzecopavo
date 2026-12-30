#!/usr/bin/env python3
"""Guards quick-chat extraction from the original SetPanel MonoBehaviour."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHODS = (
    "QuickChat1Btn", "QuickChat2Btn", "QuickChat3Btn", "SendQuickChat",
    "WaitLimit", "OpenQuickChatBtn",
)


class SetPanelQuickChatPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SetPanel.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SetPanel.QuickChat.cs").read_text(encoding="utf-8")
        cls.helpers = (UI / "SetPanel.SettingsActions.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SetPanelQuickChatPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_six_quick_chat_actions_move_without_replacing_component(self):
        self.assertIn("public partial class SetPanel : MonoBehaviour", self.main)
        self.assertIn("public partial class SetPanel", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.partial)), name)

    def test_throttle_dispatch_presentation_bridges_and_delivery_are_preserved(self):
        for marker in (
            "private bool QuickChatLimit;", "private static readonly WaitForSeconds QuickChatWait",
            "public bool TryGetQuickChatText(int slot, out string text)",
            "public void SetQuickChatGroupActive(bool active)",
        ):
            self.assertIn(marker, self.main)
        for marker in (
            "SendQuickChat(1)", "SendQuickChat(2)", "SendQuickChat(3)",
            "StartCoroutine(WaitLimit())", "ChatInput.Instance.SendMessageToAll(",
            "yield return QuickChatWait", "OpenQuickChat = !OpenQuickChat",
        ):
            self.assertIn(marker, self.partial)
        self.assertIn("private void SetCheck(Image image, bool value)", self.helpers)
        self.assertIn("private void PlayButtonSound()", self.helpers)

    def test_editor_migration_checks_compiled_contract_and_is_registered(self):
        self.assertIn("SetPanelQuickChatPartialMigration.ValidateCurrentProject();", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn("typeof(SetPanel).IsSubclassOf(typeof(MonoBehaviour))", self.migration)
        self.assertIn("compiledCount == 1", self.migration)


if __name__ == "__main__":
    unittest.main()
