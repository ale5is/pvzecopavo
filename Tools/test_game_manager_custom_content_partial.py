#!/usr/bin/env python3
"""Guards the source-only GameManager custom-content partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "Assets/Scripts/00_Core"
METHOD_COUNTS = {
    "GetCustomContentPath": 1, "SaveCustomMapFile": 1, "SaveCustomLevelFile": 1,
    "DeleteManagedCustomContentFile": 1, "GetCustomMapReference": 1,
    "TryGetCustomMapReference": 1, "DeleteCustomMapFile": 2, "DeleteCustomLevelFile": 1,
    "LoadCustomMapFile": 2, "CreateNewCustomMap": 1, "LoadCustomLevelFile": 1,
    "LoadCustomLevelFileInternal": 2, "CreateNewCustomLv": 1,
}


class GameManagerCustomContentPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (CORE / "GameManager.cs").read_text(encoding="utf-8")
        cls.content = (CORE / "GameManager.CustomContent.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GameManagerCustomContentPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_custom_content_overloads_moved(self):
        self.assertIn("public partial class GameManager : MonoBehaviour", self.main)
        self.assertIn("public partial class GameManager", self.content)
        for name, expected in METHOD_COUNTS.items():
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(expected, len(re.findall(pattern, self.content)), name)

    def test_editor_contract_checks_compiled_overloads(self):
        self.assertIn("GameManagerCustomContentPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHOD_COUNTS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
