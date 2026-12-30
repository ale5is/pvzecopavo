#!/usr/bin/env python3
"""Guards battle-flow extraction from the original SetPanel MonoBehaviour."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHODS = (
    "SetGameSpeed", "ShowPanel", "LvReset", "RestartScene", "BackMainScene",
    "DoClientQuit", "CloseSetPanel", "XSpeedButton",
)


class SetPanelBattleFlowPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SetPanel.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SetPanel.BattleFlow.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SetPanelBattleFlowPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_battle_flow_methods_move_without_replacing_component(self):
        self.assertIn("public partial class SetPanel : MonoBehaviour", self.main)
        self.assertIn("public partial class SetPanel", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.partial)), name)

    def test_original_battle_pause_authority_and_confirmation_paths_remain(self):
        for marker in (
            "UIManager.Instance.ConfirmPanelPresentation.InitEvent(",
            "GameManager.Instance.isClient", "GameManager.Instance.isOnline",
            "OnlineNetworkClient.Instance.CloseClient()", "Time.timeScale = 0f",
            "Time.timeScale = 1f", "AudioManager.Instance.StopBgAudio()",
            "AudioManager.Instance.ResumeBgAudio()", "LVManager.Instance.ReStartGame()",
            "LVManager.Instance.QuitBattleGame()",
        ):
            self.assertIn(marker, self.partial)

    def test_editor_migration_is_registered_and_checks_compiled_contract(self):
        self.assertIn("SetPanelBattleFlowPartialMigration.ValidateCurrentProject();", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn("typeof(SetPanel).IsSubclassOf(typeof(MonoBehaviour))", self.migration)
        self.assertIn("partialSource.Contains(\"GameManager.Instance.isClient\")", self.migration)


if __name__ == "__main__":
    unittest.main()
