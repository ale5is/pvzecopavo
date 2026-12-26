#!/usr/bin/env python3
"""Guards the source-only extraction of LVManager wave lifecycle methods."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"
METHODS = (
    "OnAllZombieDeadAction", "StartLastStand", "startRunLV", "RunLv",
    "AutoStartNextWave", "OnZombieDeadEvent", "CheckNextWaveBtn",
    "NextWaveBtnEvent", "AutoNextWave", "AllTime", "WaitTimeDo",
    "ZombieNumChange", "SumWeight", "SettleLv", "GoNextSubLv",
    "GoNextSubLvRoutine", "SkipRest", "ClientShowBigWave", "RestZombie", "NextWave",
)


class LVManagerWavesPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (WORLD / "LVManager.cs").read_text(encoding="utf-8")
        cls.partial = (WORLD / "LVManager.Waves.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/LVManagerWavesPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_single_monobehaviour_partial_and_all_methods_moved_once(self):
        self.assertIn("public partial class LVManager : MonoBehaviour", self.main)
        self.assertIn("public partial class LVManager", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.partial)), 1, name)

    def test_compiled_contract_is_registered_in_editor_audit(self):
        self.assertIn("LVManagerWavesPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
