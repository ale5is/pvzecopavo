#!/usr/bin/env python3
"""Guards the source-only ZombieBase combat/death partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ZOMBIES = ROOT / "Assets/Scripts/01_Gameplay/Zombies"
METHODS = (
    "AnimAttack", "GetAttack", "Attack", "Hurt", "BoomHurt", "BoomDeadEvent",
    "HammerHurt", "PlaceCharred", "CleanerDead", "DirectDead", "ReturnToPool",
    "Dead", "DeadWait", "DropEquip", "DropArm", "DropHead", "TangkleStopAction",
    "TangkleStopActionVirtual", "HandleBoomHurt", "HandleHurt", "AttackEvent",
    "HpReduceEvent", "DoorHpReduceEvent", "DeadStateGetStaticBuff",
)


class ZombieBaseCombatPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ZOMBIES / "ZombieBase.cs").read_text(encoding="utf-8")
        cls.combat = (ZOMBIES / "ZombieBase.Combat.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ZombieBaseCombatPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_all_combat_methods_moved_once(self):
        self.assertIn("public abstract partial class ZombieBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class ZombieBase", self.combat)
        for name in METHODS:
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(len(re.findall(pattern, self.combat)), 1, name)

    def test_editor_contract_checks_compiled_type(self):
        self.assertIn("ZombieBaseCombatPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
