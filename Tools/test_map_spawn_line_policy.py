#!/usr/bin/env python3
"""Guards extraction of the randomized map spawn-line policy."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapSpawnLinePolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_base = (ASSETS / "Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.policy = (ASSETS / "Scripts/01_Gameplay/World/MapSpawnLinePolicy.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapSpawnLinePolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_base_keeps_public_spawn_line_facade_and_state(self):
        self.assertIn("public int GetRandomLine(int spCode)", self.map_base)
        self.assertIn("ref SpawnZombieLine", self.map_base)
        self.assertIn("SpawnLimitLine", self.map_base)
        self.assertIn("MapSpawnLinePolicy.GetRandomLine(", self.map_base)

    def test_policy_keeps_legacy_shuffle_and_exclusion_rules(self):
        self.assertIn("remainingLines.Shuffle()", self.policy)
        self.assertIn("remainingLines.RemoveAt(0)", self.policy)
        self.assertIn("spawnCode != 1", self.policy)
        self.assertIn("spawnLimitLines.Contains(candidate)", self.policy)
        self.assertIn("attempts < lineCount", self.policy)

    def test_editor_migration_compares_seeded_legacy_sequence(self):
        for marker in ("LegacyGetRandomLine", "Random.InitState(seed)", "expectedRemaining", "allLimits"):
            self.assertIn(marker, self.migration)
        self.assertIn("MapSpawnLinePolicyMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
