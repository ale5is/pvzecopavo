#!/usr/bin/env python3
"""Guards extraction of pure plant gameplay predicates and integer policies."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class PlantBehaviorPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plant_base = (ASSETS / "Scripts/01_Gameplay/Plants/PlantBase.cs").read_text(encoding="utf-8")
        cls.policy = (ASSETS / "Scripts/01_Gameplay/Plants/PlantBehaviorPolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/PlantBehaviorPolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_plant_base_keeps_protected_facades(self):
        for marker in (
            "protected bool NormalProduceCondition()",
            "protected bool NormalDontAttackCondition()",
            "protected int GetBulletSortOrder(int line = 0)",
            "protected int GetAttackValue()",
            "PlantBehaviorPolicy.CanProduce(",
            "PlantBehaviorPolicy.ShouldBlockAttack(",
            "PlantBehaviorPolicy.GetBulletSortOrder(",
            "PlantBehaviorPolicy.GetAttackValue(",
        ):
            self.assertIn(marker, self.plant_base)

    def test_policy_preserves_short_circuit_predicates_and_integer_math(self):
        self.assertIn("!isSleeping &&", self.policy)
        self.assertIn("!isIceTrap &&", self.policy)
        self.assertIn("gameIsStarted &&", self.policy)
        self.assertIn("!isIZombie &&", self.policy)
        self.assertIn("!bootyIsAppeared &&", self.policy)
        self.assertIn("!lastStandNoCooldown", self.policy)
        self.assertIn("isSleeping || isIceTrap || !hasGrid || !gameIsStarted", self.policy)
        self.assertIn("(sortingOrder / 200 + line) * 200 + bulletSort", self.policy)
        self.assertIn("(int)((float)attackValue * customAttack)", self.policy)

    def test_editor_migration_exhausts_boolean_inputs(self):
        self.assertIn("mask < 64", self.migration)
        self.assertIn("mask < 16", self.migration)
        self.assertIn("PlantBehaviorPolicyMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
