#!/usr/bin/env python3
"""Guards the source-only PlantBase network synchronization partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
PLANTS = ROOT / "Assets/Scripts/01_Gameplay/Plants"
METHOD_COUNTS = {
    "ServerSendSyn": 2,
    "OnlineSyn": 1,
    "OnlineSynPlant": 1,
    "CustomHp": 1,
    "CustomSpeed": 1,
    "CustomAttack": 1,
}


class PlantBaseNetworkPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (PLANTS / "PlantBase.cs").read_text(encoding="utf-8")
        cls.network = (PLANTS / "PlantBase.Network.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantBaseNetworkPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_sync_methods_moved_with_overloads(self):
        self.assertIn("public abstract partial class PlantBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class PlantBase", self.network)
        for name, expected in METHOD_COUNTS.items():
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(expected, len(re.findall(pattern, self.network)), name)

    def test_editor_contract_checks_compiled_overloads(self):
        self.assertIn("PlantBaseNetworkPartialMigration.ValidateCurrentProject()", self.runner)
        for name, expected in METHOD_COUNTS.items():
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn('NetworkMethods[i] == "ServerSendSyn" ? 2 : 1', self.migration)


if __name__ == "__main__":
    unittest.main()
