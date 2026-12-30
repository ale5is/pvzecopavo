#!/usr/bin/env python3
"""Guard profile-stat recording independently from the inactive statistics UI."""

import csv
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]


class StatsRecorderServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ROOT / "Assets/Scripts/00_Core/StatsRecorder.cs").read_text(encoding="utf-8")
        cls.presenter = (ROOT / "Assets/Scripts/00_Core/StatsManager.cs").read_text(encoding="utf-8")
        cls.sky = (ROOT / "Assets/Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.game_manager = (
            (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.gameplay_scene = (ROOT / "Assets/Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.boot = (ROOT / "Assets/Scenes/Boot.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/UnityEditor/StatsRecorder-migration-map.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.mapping = list(csv.DictReader(stream))

    def test_service_owns_profile_stats_and_capacity_initialization(self):
        self.assertIn("public static class StatsRecorder", self.service)
        self.assertIn("GameManager.Instance.StatsAcvSave", self.service)
        self.assertIn("public static void EnsureStatsCapacity()", self.service)
        self.assertIn("public static void AddStatsNum(StatsEnum stats, int addNum = 1)", self.service)
        self.assertIn("public static void ClearStatsNum(StatsEnum stats)", self.service)

    def test_service_preserves_saturating_addition_and_achievement_thresholds(self):
        self.assertIn("long updatedValue = (long)previousValue + addNum", self.service)
        self.assertIn("updatedValue > int.MaxValue", self.service)
        self.assertIn("updatedValue < int.MinValue", self.service)
        self.assertIn("Acvname.Money100w", self.service)
        self.assertIn("Acvname.ClickMoney100", self.service)

    def test_stats_manager_is_only_a_legacy_forwarder_for_mutations(self):
        self.assertRegex(self.presenter, r"public void AddStatsNum\(StatsEnum stats, int addNum = 1\)\s*\{\s*StatsRecorder\.AddStatsNum\(stats, addNum\);\s*\}")
        self.assertRegex(self.presenter, r"public void ClearStatsNum\(StatsEnum stats\)\s*\{\s*StatsRecorder\.ClearStatsNum\(stats\);\s*\}")
        self.assertIn("StatsRecorder.EnsureStatsCapacity()", self.presenter)

    def test_gameplay_callers_no_longer_require_stats_ui_singleton(self):
        recorder_references = 0
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            source = path.read_text(encoding="utf-8-sig", errors="replace")
            recorder_references += source.count("StatsRecorder.AddStatsNum(")
            with self.subTest(path=path.relative_to(ROOT)):
                self.assertNotIn("StatsManager.Instance.AddStatsNum", source)
                self.assertNotIn("GameManager.Instance.StatsManager", source)
        # Exclude the single StatsManager compatibility-forwarder call.
        self.assertEqual(22, recorder_references - 1)
        self.assertNotRegex(self.sky, r"\[SerializeField\]\s+private\s+StatsManager\s+statsManager")
        self.assertIn("StatsRecorder.AddStatsNum(StatsEnum.GameTime)", self.sky)
        self.assertNotRegex(self.game_manager, r"\b(?:public|private|protected)\s+StatsManager\s+StatsManager\s*;")

    def test_game_manager_initializes_stats_without_ui_lifecycle(self):
        self.assertIn("StatsRecorder.EnsureStatsCapacity()", self.game_manager)
        self.assertNotIn("StatsManager.Instance.LoadStatsSave", self.game_manager)

    def test_scene_keeps_component_identity_but_removes_sky_manager_binding(self):
        sky_component = re.search(r"--- !u!114 &5456\nMonoBehaviour:\n(?P<body>.*?)(?=\n--- !u!|\Z)", self.gameplay_scene, re.S)
        self.assertIsNotNone(sky_component)
        self.assertNotRegex(sky_component.group("body"), r"(?m)^  statsManager:")
        self.assertIn("--- !u!114 &5721\nMonoBehaviour:", self.scene)
        game_manager_component = re.search(r"--- !u!114 &1776070181\nMonoBehaviour:\n(?P<body>.*?)(?=\n--- !u!|\Z)", self.boot, re.S)
        self.assertIsNotNone(game_manager_component)
        self.assertNotRegex(game_manager_component.group("body"), r"(?m)^  StatsManager:")
        self.assertEqual(2, len(self.mapping))
        self.assertEqual({"SkyManager", "GameManager"}, {row["source_component"] for row in self.mapping})
        self.assertTrue(next(row for row in self.mapping if row["source_component"] == "SkyManager")["source_global_object_id"].endswith("-5456-0"))
        self.assertTrue(next(row for row in self.mapping if row["source_component"] == "GameManager")["source_global_object_id"].endswith("-1776070181-0"))
        self.assertTrue(all(row["previous_target_global_object_id"].endswith("-5721-0") for row in self.mapping))


if __name__ == "__main__":
    unittest.main()
