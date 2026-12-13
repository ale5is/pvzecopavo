#!/usr/bin/env python3
"""Unit tests for the opt-in StatsManager callsite centralization."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("centralize_stats_recording.py")
SPEC = importlib.util.spec_from_file_location("centralize_stats_recording", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


def fixtures():
    return {
        "Assets/Scripts/00_Core/GameManager.cs":
            "public StatsManager StatsManager;\n\n    private bool TryWriteSaveFile(\n",
        "Assets/Scripts/05_UI/Shovel.cs":
            "StatsManager.Instance.AddStatsNum(StatsEnum.ShovelOffNum);\n"
            "GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ShovelOffNum);\n",
        "Assets/Scripts/05_UI/SeedBank.cs":
            "StatsManager.Instance.AddStatsNum(\n"
            "    StatsEnum.NutFirstAidNum\n"
            ");\n" * 3,
        "Assets/Scripts/01_Gameplay/World/GoOtherMap.cs":
            "StatsManager.Instance.AddStatsNum(StatsEnum.ChangeMapNum);\n",
        "Assets/Scripts/01_Gameplay/Plants/Magnetshroom.cs":
            "StatsManager.Instance.AddStatsNum(StatsEnum.AbsorbEquipNum);\n",
        "Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs":
            "StatsManager.Instance.AddStatsNum(StatsEnum.AbsorbEquipNum, Equips.Count);\n",
    }


class StatsCentralizationTests(unittest.TestCase):
    def test_exact_eight_callsites_and_helper_are_prepared(self):
        updated, errors = TOOL.transform(fixtures())
        self.assertFalse(errors)
        self.assertIn("public static bool TryRecordStat", updated["Assets/Scripts/00_Core/GameManager.cs"])
        all_changed = "\n".join(updated.values())
        self.assertEqual(all_changed.count("GameManager.TryRecordStat("), 8)
        self.assertIn(
            "GameManager.TryRecordStat(StatsEnum.AbsorbEquipNum, Equips.Count);",
            updated["Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs"],
        )
        self.assertNotIn("StatsManager.Instance.AddStatsNum", all_changed)
        self.assertNotIn("GameManager.Instance.StatsManager.AddStatsNum", all_changed)

    def test_missing_callsite_aborts_the_patch(self):
        source = fixtures()
        source["Assets/Scripts/05_UI/SeedBank.cs"] = ""
        _, errors = TOOL.transform(source)
        self.assertTrue(any("expected 3 matches" in error for error in errors))

    def test_duplicate_helper_aborts_the_patch(self):
        source = fixtures()
        source["Assets/Scripts/00_Core/GameManager.cs"] += "public static bool TryRecordStat() {}\n"
        _, errors = TOOL.transform(source)
        self.assertTrue(any("already contains TryRecordStat" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
