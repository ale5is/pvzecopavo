#!/usr/bin/env python3
"""Guards the source-only ZombieBase movement partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ZOMBIES = ROOT / "Assets/Scripts/01_Gameplay/Zombies"
METHODS = (
    "ContainLine", "ResetMoveTarget", "Move", "EatEnterCheck", "EatOutCheck",
    "MoveInWater", "DirctInWater", "DirctOutWater", "MoveOutWater", "UpLadder",
    "ChangeLine", "MovetoLine", "TeleportTo",
)


class ZombieBaseMovementPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ZOMBIES / "ZombieBase.cs").read_text(encoding="utf-8")
        cls.movement = (ZOMBIES / "ZombieBase.Movement.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ZombieBaseMovementPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_all_movement_methods_moved_once(self):
        self.assertIn("public abstract partial class ZombieBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class ZombieBase", self.movement)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.movement)), 1, name)

    def test_editor_contract_checks_compiled_type(self):
        self.assertIn("ZombieBaseMovementPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
