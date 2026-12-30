#!/usr/bin/env python3
"""Guards the lifecycle and death-event partial extraction from ZombieManager."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "Assets/Scripts/00_Core"
METHODS = (
    "ResetAllSpeedRate", "GameOverPause", "ClearAllZombie", "LvReset", "BigHurtAllZombie",
    "BigHurtMapZombie", "ZombieStartIdel", "CheckAllZombieDeadForLV", "AddAllZombieDeadAction",
    "RemoveAllZombieDeadAction", "Yell", "DoYell",
)


class ZombieManagerLifecyclePartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (CORE / "ZombieManager.cs").read_text(encoding="utf-8")
        cls.partial = (CORE / "ZombieManager.Lifecycle.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ZombieManagerLifecyclePartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_lifecycle_methods_moved_once_without_replacing_the_component(self):
        self.assertIn("public partial class ZombieManager : MonoBehaviour", self.main)
        self.assertIn("public partial class ZombieManager", self.partial)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.partial)), name)
        self.assertIn("private void Start()", self.main)
        self.assertIn("Yell();", self.main)

    def test_editor_contract_checks_compiled_type(self):
        self.assertIn("ZombieManagerLifecyclePartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
