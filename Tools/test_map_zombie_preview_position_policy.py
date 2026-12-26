#!/usr/bin/env python3
"""Guards extraction of randomized zombie preview positions."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapZombiePreviewPositionPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_base = (ASSETS / "Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.policy = (ASSETS / "Scripts/01_Gameplay/World/MapZombiePreviewPositionPolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapZombiePreviewPositionPolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_base_keeps_virtual_facade(self):
        self.assertIn("public virtual List<Vector2> GetShowZombiePos(int PosNum)", self.map_base)
        self.assertIn("MapZombiePreviewPositionPolicy.GetPositions(transform.position, PosNum)", self.map_base)

    def test_policy_preserves_ranges_and_sort(self):
        self.assertIn("Random.Range(9.5f, 13f)", self.policy)
        self.assertIn("Random.Range(-5f, 3.2f)", self.policy)
        self.assertIn("positions.Sort((x, y) => -x.y.CompareTo(y.y))", self.policy)
        self.assertIn("Mathf.Max(0, positionCount)", self.policy)

    def test_editor_migration_compares_seeded_random_stream(self):
        for marker in ("LegacyGetPositions", "Random.InitState(seed)", "expectedNextRandom", "negativeNextRandom"):
            self.assertIn(marker, self.migration)
        self.assertIn("MapZombiePreviewPositionPolicyMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
