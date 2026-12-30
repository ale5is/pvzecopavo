#!/usr/bin/env python3
"""Guards the source-only ZombieBase network synchronization partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ZOMBIES = ROOT / "Assets/Scripts/01_Gameplay/Zombies"
METHOD_COUNTS = {
    "ServerSendSyn": 2,
    "OnlineSyn": 1,
    "OnlineSynZombie": 1,
    "CustomHp": 1,
    "CustomSpeed": 1,
    "CustomAttack": 1,
}


class ZombieBaseNetworkPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ZOMBIES / "ZombieBase.cs").read_text(encoding="utf-8")
        cls.network = (ZOMBIES / "ZombieBase.Network.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ZombieBaseNetworkPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_sync_methods_moved_with_overloads(self):
        self.assertIn("public abstract partial class ZombieBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class ZombieBase", self.network)
        for name, expected in METHOD_COUNTS.items():
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(expected, len(re.findall(pattern, self.network)), name)

    def test_editor_contract_checks_compiled_overloads(self):
        self.assertIn("ZombieBaseNetworkPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHOD_COUNTS:
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn('NetworkMethods[i] == "ServerSendSyn" ? 2 : 1', self.migration)


if __name__ == "__main__":
    unittest.main()
