#!/usr/bin/env python3
"""Tests for the read-only StatsRecorder architecture validator."""

import importlib.util
import unittest
from pathlib import Path


MODULE_PATH = Path(__file__).with_name("centralize_stats_recording.py")
SPEC = importlib.util.spec_from_file_location("centralize_stats_recording", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


def fixtures():
    callsites = "\n".join(
        "StatsRecorder.AddStatsNum(StatsEnum.GameTime);" for _ in range(21)
    )
    return {
        "Assets/Scripts/00_Core/GameManager.cs":
            "public StatsAndAcvSave StatsAcvSave;\n"
            "void Initialize() { }\n",
        "Assets/Scripts/00_Core/GameManager.Startup.cs":
            "public partial class GameManager { void PrepareEmptySaveState() { StatsRecorder.EnsureStatsCapacity(); } }\n",
        "Assets/Scripts/00_Core/StatsManager.cs":
            "public void AddStatsNum(StatsEnum stats, int addNum = 1) { StatsRecorder.AddStatsNum(stats, addNum); }\n"
            "public void ClearStatsNum(StatsEnum stats) { StatsRecorder.ClearStatsNum(stats); }\n",
        "Assets/Scripts/00_Core/StatsRecorder.cs":
            "public static class StatsRecorder {\n"
            "public static void EnsureStatsCapacity() {}\n"
            "public static void AddStatsNum(StatsEnum stats, int addNum = 1) {}\n"
            "public static void ClearStatsNum(StatsEnum stats) {}\n}\n",
        "Assets/Scripts/01_Gameplay/World/SkyManager.cs":
            "void Update() { StatsRecorder.AddStatsNum(StatsEnum.GameTime); }\n",
        "Assets/Scripts/01_Gameplay/World/CallsiteFixture.cs": callsites + "\n",
    }


class StatsRecorderArchitectureTests(unittest.TestCase):
    def test_completed_service_and_22_gameplay_callsites_validate(self):
        source = fixtures()
        updated, errors = TOOL.transform(source)
        self.assertFalse(errors, errors)
        self.assertEqual(source, updated)
        self.assertEqual(22, TOOL.gameplay_callsite_count(updated))

    def test_missing_gameplay_callsite_is_reported(self):
        source = fixtures()
        source["Assets/Scripts/01_Gameplay/World/CallsiteFixture.cs"] = "\n".join(
            source["Assets/Scripts/01_Gameplay/World/CallsiteFixture.cs"].splitlines()[:-1]
        )
        _, errors = TOOL.transform(source)
        self.assertTrue(any("expected 22 StatsRecorder gameplay callsites" in error for error in errors))

    def test_legacy_serialized_game_manager_view_field_is_rejected(self):
        source = fixtures()
        source["Assets/Scripts/00_Core/GameManager.cs"] += "public StatsManager StatsManager;\n"
        _, errors = TOOL.transform(source)
        self.assertTrue(any("serialized StatsManager view field" in error for error in errors))

    def test_legacy_view_singleton_calls_are_rejected(self):
        source = fixtures()
        source["Assets/Scripts/01_Gameplay/World/CallsiteFixture.cs"] += "StatsManager.Instance.AddStatsNum(StatsEnum.GameTime);\n"
        _, errors = TOOL.transform(source)
        self.assertTrue(any("legacy StatsManager.Instance.AddStatsNum" in error for error in errors))

    def test_missing_compatibility_forwarder_is_rejected(self):
        source = fixtures()
        source["Assets/Scripts/00_Core/StatsManager.cs"] = "public class StatsManager {}\n"
        _, errors = TOOL.transform(source)
        self.assertTrue(any("facade" in error for error in errors))

    def test_stats_capacity_initializer_is_found_in_game_manager_partial(self):
        source = fixtures()
        source["Assets/Scripts/00_Core/GameManager.cs"] = "public partial class GameManager {}\n"
        source["Assets/Scripts/00_Core/GameManager.Startup.cs"] = (
            "public partial class GameManager { void PrepareEmptySaveState() { StatsRecorder.EnsureStatsCapacity(); } }\n"
        )
        _, errors = TOOL.transform(source)
        self.assertFalse(any("does not initialize stats capacity" in error for error in errors), errors)

    def test_missing_stats_capacity_initializer_across_all_game_manager_partials_is_rejected(self):
        source = fixtures()
        source["Assets/Scripts/00_Core/GameManager.Startup.cs"] = "public partial class GameManager {}\n"
        _, errors = TOOL.transform(source)
        self.assertTrue(any("does not initialize stats capacity" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
