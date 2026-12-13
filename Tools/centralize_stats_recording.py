#!/usr/bin/env python3
"""Opt-in centralization of all 22 audited StatsManager.AddStatsNum callsites.

Default is dry-run. The helper resolves the serialized GameManager.StatsManager
reference, so calls do not depend on the inactive StatisticsPage singleton.
"""
from __future__ import annotations
import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HELPER_MARKER = "    private bool TryWriteSaveFile("
HELPER = '''    public static bool TryRecordStat(StatsEnum stat, int amount = 1)
    {
        GameManager manager = Instance;
        if (manager == null)
        {
            Debug.LogError("[Stats] GameManager is not initialized; statistic was not recorded: " + stat);
            return false;
        }

        StatsManager statsManager = manager.StatsManager;
        if (statsManager == null)
        {
            Debug.LogError("[Stats] StatsManager reference is missing; statistic was not recorded: " + stat);
            return false;
        }

        if (manager.StatsAcvSave == null)
        {
            Debug.LogError("[Stats] Stats save is not initialized; statistic was not recorded: " + stat);
            return false;
        }

        statsManager.AddStatsNum(stat, amount);
        return true;
    }

'''

REPLACEMENTS = {
    "Assets/Scripts/05_UI/Shovel.cs": [
        (r"StatsManager\.Instance\.AddStatsNum\(StatsEnum\.ShovelOffNum\);",
         "GameManager.TryRecordStat(StatsEnum.ShovelOffNum);", 1),
        (r"GameManager\.Instance\.StatsManager\.AddStatsNum\(StatsEnum\.ShovelOffNum\);",
         "GameManager.TryRecordStat(StatsEnum.ShovelOffNum);", 1),
    ],
    "Assets/Scripts/05_UI/SeedBank.cs": [
        (r"StatsManager\.Instance\.AddStatsNum\(\s*StatsEnum\.NutFirstAidNum\s*\);",
         "GameManager.TryRecordStat(StatsEnum.NutFirstAidNum);", 3),
    ],
    "Assets/Scripts/01_Gameplay/World/GoOtherMap.cs": [
        (r"GameManager\.Instance\.StatsManager\.AddStatsNum\(StatsEnum\.ChangeMapNum\);",
         "GameManager.TryRecordStat(StatsEnum.ChangeMapNum);", 1),
        (r"StatsManager\.Instance\.AddStatsNum\(StatsEnum\.ChangeMapNum\);",
         "GameManager.TryRecordStat(StatsEnum.ChangeMapNum);", 1),
    ],
    "Assets/Scripts/01_Gameplay/Plants/Magnetshroom.cs": [
        (r"StatsManager\.Instance\.AddStatsNum\(StatsEnum\.AbsorbEquipNum\);",
         "GameManager.TryRecordStat(StatsEnum.AbsorbEquipNum);", 1),
    ],
    "Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs": [
        (r"StatsManager\.Instance\.AddStatsNum\(StatsEnum\.AbsorbEquipNum,\s*Equips\.Count\);",
         "GameManager.TryRecordStat(StatsEnum.AbsorbEquipNum, Equips.Count);", 1),
    ],
    "Assets/Scripts/03_Multiplayer/PlayerManager.cs": [
        (r"(?m)^([ \t]*)if \(GameManager\.Instance != null && GameManager\.Instance\.StatsManager != null\)\n\1[ \t]+GameManager\.Instance\.StatsManager\.AddStatsNum\(\s*StatsEnum\.EarnMoney,\s*clampedValue - money\s*\);",
         r"\1GameManager.TryRecordStat(StatsEnum.EarnMoney, clampedValue - money);", 1),
    ],
    "Assets/Scripts/00_Core/GameManager.cs": [
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1\{\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(\s*StatsEnum\.GameOpenNum\s*\);\n\1\}",
         r"\1TryRecordStat(StatsEnum.GameOpenNum);", 1),
    ],
    "Assets/Scripts/00_Core/Sun.cs": [
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1\{\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(\s*StatsEnum\.ClickSunNum\s*\);\n\1\}",
         r"\1GameManager.TryRecordStat(StatsEnum.ClickSunNum);", 2),
    ],
    "Assets/Scripts/00_Core/Allcoin.cs": [
        (r"(?m)^([ \t]*)if \(GameManager\.Instance != null &&\n\1[ \t]+GameManager\.Instance\.StatsManager != null\)\n\1\{\n\1[ \t]+GameManager\.Instance\.StatsManager\.AddStatsNum\(StatsEnum\.ClickMoney\);\n\1\}",
         r"\1GameManager.TryRecordStat(StatsEnum.ClickMoney);", 1),
    ],
    "Assets/Scripts/05_UI/AcvmentManager.cs": [
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1\{\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(\s*StatsEnum\.OverAcvNum\s*\);\n\1\}",
         r"\1GameManager.TryRecordStat(StatsEnum.OverAcvNum);", 1),
    ],
    "Assets/Scripts/02_StartScene/StoreGoods.cs": [
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(StatsEnum\.SpendMoney, Price\);",
         r"\1GameManager.TryRecordStat(StatsEnum.SpendMoney, Price);", 1),
    ],
    "Assets/Scripts/01_Gameplay/World/LVManager.cs": [
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1\{\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(\s*StatsEnum\.ReStartNum\s*\);\n\1\}",
         r"\1GameManager.TryRecordStat(StatsEnum.ReStartNum);", 1),
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1\{\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(\s*StatsEnum\.FailNum\s*\);\n\1\}",
         r"\1GameManager.TryRecordStat(StatsEnum.FailNum);", 1),
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(StatsEnum\.WinNum\);",
         r"\1GameManager.TryRecordStat(StatsEnum.WinNum);", 1),
    ],
    "Assets/Scripts/01_Gameplay/World/Vase.cs": [
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(StatsEnum\.VaseBreakNum\);",
         r"\1GameManager.TryRecordStat(StatsEnum.VaseBreakNum);", 1),
    ],
    "Assets/Scripts/01_Gameplay/World/LawnMower.cs": [
        (r"(?m)^([ \t]*)if \(StatsManager\.Instance != null\)\n\1[ \t]+StatsManager\.Instance\.AddStatsNum\(StatsEnum\.MowerStartNum\);",
         r"\1GameManager.TryRecordStat(StatsEnum.MowerStartNum);", 1),
    ],
    "Assets/Scripts/01_Gameplay/World/SkyManager.cs": [
        (r"(?m)^([ \t]*)if \(statsManager != null\)\n\1[ \t]+statsManager\.AddStatsNum\(StatsEnum\.GameTime\);",
         r"\1GameManager.TryRecordStat(StatsEnum.GameTime);", 1),
    ],
}

FILES = list(dict.fromkeys(["Assets/Scripts/00_Core/GameManager.cs", *REPLACEMENTS.keys()]))


def transform(files: dict[str, str]):
    updated = dict(files)
    errors = []
    game_manager = updated["Assets/Scripts/00_Core/GameManager.cs"]
    if "TryRecordStat(" in game_manager:
        errors.append("GameManager already contains TryRecordStat")
    if game_manager.count(HELPER_MARKER) != 1:
        errors.append("GameManager helper insertion marker must occur exactly once")
    if "public StatsManager StatsManager;" not in game_manager:
        errors.append("GameManager serialized StatsManager field not found")
    if "public StatsAndAcvSave StatsAcvSave;" not in game_manager:
        errors.append("GameManager StatsAcvSave field not found")
    if not errors:
        updated["Assets/Scripts/00_Core/GameManager.cs"] = game_manager.replace(
            HELPER_MARKER, HELPER + HELPER_MARKER, 1
        )

    total = 0
    for relative, operations in REPLACEMENTS.items():
        source = updated[relative]
        for pattern, replacement, expected in operations:
            count = len(list(re.finditer(pattern, source)))
            if count != expected:
                errors.append(
                    f"{relative}: expected {expected} matches for pattern, found {count}"
                )
                continue
            source, replaced = re.subn(pattern, replacement, source)
            if replaced != expected:
                errors.append(
                    f"{relative}: replacement count changed during transform ({replaced}/{expected})"
                )
            total += replaced
        updated[relative] = source
    if total != 22:
        errors.append(f"expected 22 total callsite replacements, found {total}")
    return updated, errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true", help="write C# files; default is dry-run")
    args = parser.parse_args()
    sources = {}
    for relative in FILES:
        path = ROOT / relative
        if not path.is_file():
            print(f"ERROR: missing source {relative}", file=sys.stderr)
            return 2
        sources[relative] = path.read_text(encoding="utf-8")
    updated, errors = transform(sources)
    if errors:
        for error in errors:
            print("ERROR:", error, file=sys.stderr)
        return 2
    changed = [p for p in FILES if updated[p] != sources[p]]
    for relative in changed:
        print(f"{relative}: prepared")
    print("Summary: 22 AddStatsNum callsites + 1 central helper validated")
    if not args.apply:
        print("DRY RUN: no gameplay source files written.")
        return 0
    for relative in changed:
        (ROOT / relative).write_text(updated[relative], encoding="utf-8", newline="")
    print(f"APPLIED: updated {len(changed)} C# files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
