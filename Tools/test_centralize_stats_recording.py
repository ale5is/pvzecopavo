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
            "public StatsAndAcvSave StatsAcvSave;\n"
            "public StatsManager StatsManager;\n\n"
            "        if (StatsManager.Instance != null)\n        {\n"
            "            StatsManager.Instance.AddStatsNum(\n"
            "                StatsEnum.GameOpenNum\n            );\n        }\n\n"
            "    private bool TryWriteSaveFile(\n",
        "Assets/Scripts/05_UI/Shovel.cs":
            "StatsManager.Instance.AddStatsNum(StatsEnum.ShovelOffNum);\n"
            "GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ShovelOffNum);\n",
        "Assets/Scripts/05_UI/SeedBank.cs":
            "StatsManager.Instance.AddStatsNum(\n"
            "    StatsEnum.NutFirstAidNum\n"
            ");\n" * 3,
        "Assets/Scripts/01_Gameplay/World/GoOtherMap.cs":
            "GameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ChangeMapNum);\n"
            "StatsManager.Instance.AddStatsNum(StatsEnum.ChangeMapNum);\n",
        "Assets/Scripts/01_Gameplay/Plants/Magnetshroom.cs":
            "StatsManager.Instance.AddStatsNum(StatsEnum.AbsorbEquipNum);\n",
        "Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs":
            "StatsManager.Instance.AddStatsNum(StatsEnum.AbsorbEquipNum, Equips.Count);\n",
        "Assets/Scripts/03_Multiplayer/PlayerManager.cs":
            "                if (GameManager.Instance != null && GameManager.Instance.StatsManager != null)\n"
            "                    GameManager.Instance.StatsManager.AddStatsNum(\n"
            "                        StatsEnum.EarnMoney,\n"
            "                        clampedValue - money\n                    );\n",
        "Assets/Scripts/00_Core/Sun.cs":
            ("                if (StatsManager.Instance != null)\n"
             "                {\n"
             "                    StatsManager.Instance.AddStatsNum(\n"
             "                        StatsEnum.ClickSunNum\n"
             "                    );\n"
             "                }\n") * 2,
        "Assets/Scripts/00_Core/Allcoin.cs":
            "\t\tif (GameManager.Instance != null &&\n"
            "\t\t\tGameManager.Instance.StatsManager != null)\n"
            "\t\t{\n"
            "\t\t\tGameManager.Instance.StatsManager.AddStatsNum(StatsEnum.ClickMoney);\n"
            "\t\t}\n",
        "Assets/Scripts/05_UI/AcvmentManager.cs":
            "            if (StatsManager.Instance != null)\n"
            "            {\n"
            "                StatsManager.Instance.AddStatsNum(\n"
            "                    StatsEnum.OverAcvNum\n"
            "                );\n            }\n",
        "Assets/Scripts/02_StartScene/StoreGoods.cs":
            "\t\t\t\tif (StatsManager.Instance != null)\n"
            "\t\t\t\t\tStatsManager.Instance.AddStatsNum(StatsEnum.SpendMoney, Price);\n",
        "Assets/Scripts/01_Gameplay/World/LVManager.cs":
            "        if (StatsManager.Instance != null)\n"
            "        {\n"
            "            StatsManager.Instance.AddStatsNum(\n"
            "                StatsEnum.ReStartNum\n            );\n        }\n"
            "        if (StatsManager.Instance != null)\n"
            "        {\n"
            "            StatsManager.Instance.AddStatsNum(\n"
            "                StatsEnum.FailNum\n            );\n        }\n"
            "        if (StatsManager.Instance != null)\n"
            "            StatsManager.Instance.AddStatsNum(StatsEnum.WinNum);\n",
        "Assets/Scripts/01_Gameplay/World/Vase.cs":
            "\t\tif (StatsManager.Instance != null)\n"
            "\t\t\tStatsManager.Instance.AddStatsNum(StatsEnum.VaseBreakNum);\n",
        "Assets/Scripts/01_Gameplay/World/LawnMower.cs":
            "\t\t\tif (StatsManager.Instance != null)\n"
            "\t\t\t\tStatsManager.Instance.AddStatsNum(StatsEnum.MowerStartNum);\n",
        "Assets/Scripts/01_Gameplay/World/SkyManager.cs":
            "            if (statsManager != null)\n"
            "                statsManager.AddStatsNum(StatsEnum.GameTime);\n",
    }


class StatsCentralizationTests(unittest.TestCase):
    def test_all_22_callsites_and_helper_are_prepared(self):
        updated, errors = TOOL.transform(fixtures())
        self.assertFalse(errors, errors)
        self.assertIn("public static bool TryRecordStat", updated["Assets/Scripts/00_Core/GameManager.cs"])
        self.assertIn("if (manager.StatsAcvSave == null)", updated["Assets/Scripts/00_Core/GameManager.cs"])
        self.assertIn("Stats save is not initialized", updated["Assets/Scripts/00_Core/GameManager.cs"])
        all_changed = "\n".join(updated.values())
        self.assertEqual(all_changed.count("GameManager.TryRecordStat("), 21)
        self.assertIn(
            "TryRecordStat(StatsEnum.GameOpenNum);",
            updated["Assets/Scripts/00_Core/GameManager.cs"],
        )
        self.assertIn(
            "GameManager.TryRecordStat(StatsEnum.AbsorbEquipNum, Equips.Count);",
            updated["Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs"],
        )
        self.assertNotIn("StatsManager.Instance.AddStatsNum", all_changed)
        self.assertNotIn("GameManager.Instance.StatsManager.AddStatsNum", all_changed)
        self.assertNotIn("statsManager.AddStatsNum(StatsEnum.GameTime)", all_changed)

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
