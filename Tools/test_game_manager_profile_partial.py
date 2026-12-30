#!/usr/bin/env python3
"""Guards the source-only GameManager profile and persistence partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "Assets/Scripts/00_Core"
METHODS = (
    "SaveUserProfile", "TryReadUserProfile", "IsManagedProfileDirectory", "IsCurrentProfileDirectory",
    "GetLegacyWindowsInstallRoot", "MigrateLegacyWindowsStorage", "ResolveSavedProfilePath",
    "Encrypt", "Decrypt", "TrySaveSelectedCard", "TryLoadLastCard", "LoadSave",
    "LoadSaveInternal", "SaveUserInfo", "SaveSAInfo", "IsValidProfileDirectory",
)


class GameManagerProfilePartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (CORE / "GameManager.cs").read_text(encoding="utf-8")
        cls.profile = (CORE / "GameManager.Profile.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GameManagerProfilePartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_profile_facades_moved(self):
        self.assertIn("public partial class GameManager : MonoBehaviour", self.main)
        self.assertIn("public partial class GameManager", self.profile)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(1, len(re.findall(pattern, self.profile)), name)

    def test_editor_contract_checks_compiled_methods(self):
        self.assertIn("GameManagerProfilePartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
