#!/usr/bin/env python3
"""Opt-in centralization of the eight audited StatsManager callsites.

Default is dry-run. Only the helper method and exact AddStatsNum call expressions change.
"""
from __future__ import annotations
import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FILES = {
    "Assets/Scripts/00_Core/GameManager.cs": {
        "helper_marker": "    private bool TryWriteSaveFile(",
        "insert_helper": True,
    },
    "Assets/Scripts/05_UI/Shovel.cs": {"insert_helper": False},
    "Assets/Scripts/05_UI/SeedBank.cs": {"insert_helper": False},
    "Assets/Scripts/01_Gameplay/World/GoOtherMap.cs": {"insert_helper": False},
    "Assets/Scripts/01_Gameplay/Plants/Magnetshroom.cs": {"insert_helper": False},
    "Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs": {"insert_helper": False},
}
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
}


def transform(files: dict[str, str]):
    updated = dict(files)
    errors = []
    game_manager = updated["Assets/Scripts/00_Core/GameManager.cs"]
    marker = FILES["Assets/Scripts/00_Core/GameManager.cs"]["helper_marker"]
    if "TryRecordStat(" in game_manager:
        errors.append("GameManager already contains TryRecordStat")
    if game_manager.count(marker) != 1:
        errors.append("GameManager helper insertion marker must occur exactly once")
    if "public StatsManager StatsManager;" not in game_manager:
        errors.append("GameManager serialized StatsManager field not found")
    if not errors:
        updated["Assets/Scripts/00_Core/GameManager.cs"] = game_manager.replace(
            marker, HELPER + marker, 1
        )

    for path, operations in REPLACEMENTS.items():
        source = updated[path]
        for pattern, replacement, expected in operations:
            matches = list(re.finditer(pattern, source))
            if len(matches) != expected:
                errors.append(
                    f"{path}: expected {expected} matches for {pattern}, found {len(matches)}"
                )
                continue
            source = re.sub(pattern, replacement, source)
        updated[path] = source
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
    for relative, content in updated.items():
        if content != sources[relative]:
            print(f"{relative}: prepared")
    print("Summary: 8 AddStatsNum callsites + 1 central helper validated")
    if not args.apply:
        print("DRY RUN: no gameplay source files written.")
        return 0
    for relative, content in updated.items():
        if content != sources[relative]:
            (ROOT / relative).write_text(content, encoding="utf-8", newline="")
    print("APPLIED: updated 6 C# files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
