#!/usr/bin/env python3
"""Validate the completed StatsRecorder extraction and its 22 gameplay callsites.

This replaces the retired opt-in patcher that used GameManager.StatsManager.
The default and --apply modes are both verification-only; no source files are written.
"""
from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = {
    "Assets/Scripts/00_Core/GameManager.cs",
    "Assets/Scripts/00_Core/GameManager.Startup.cs",
    "Assets/Scripts/00_Core/StatsManager.cs",
    "Assets/Scripts/00_Core/StatsRecorder.cs",
    "Assets/Scripts/01_Gameplay/World/SkyManager.cs",
}


def gameplay_callsite_count(files: dict[str, str]) -> int:
    total = sum(source.count("StatsRecorder.AddStatsNum(") for source in files.values())
    # StatsManager intentionally keeps one compatibility-forwarder call.
    presenter = files.get("Assets/Scripts/00_Core/StatsManager.cs", "")
    return total - presenter.count("StatsRecorder.AddStatsNum(")


def transform(files: dict[str, str]):
    """Return the unchanged source map and any invariant violations."""
    updated = dict(files)
    errors = []
    missing = sorted(REQUIRED - set(updated))
    if missing:
        errors.append("missing required source files: " + ", ".join(missing))
        return updated, errors

    game_manager = "\n".join(
        source
        for path, source in updated.items()
        if path.startswith("Assets/Scripts/00_Core/GameManager") and path.endswith(".cs")
    )
    stats_manager = updated["Assets/Scripts/00_Core/StatsManager.cs"]
    stats_recorder = updated["Assets/Scripts/00_Core/StatsRecorder.cs"]
    sky_manager = updated["Assets/Scripts/01_Gameplay/World/SkyManager.cs"]

    if re.search(r"\b(?:public|private|protected)\s+StatsManager\s+StatsManager\s*;", game_manager):
        errors.append("GameManager still declares the serialized StatsManager view field")
    if "GameManager.Instance.StatsManager" in game_manager:
        errors.append("GameManager still reads its removed StatsManager field")
    if "StatsManager.Instance.AddStatsNum" in "\n".join(updated.values()):
        errors.append("legacy StatsManager.Instance.AddStatsNum callsites remain")
    if "GameManager.Instance.StatsManager" in "\n".join(updated.values()):
        errors.append("legacy GameManager.Instance.StatsManager callsites remain")

    if "public static class StatsRecorder" not in stats_recorder:
        errors.append("StatsRecorder static service is missing")
    for signature in (
        "public static void EnsureStatsCapacity()",
        "public static void AddStatsNum(StatsEnum stats, int addNum = 1)",
        "public static void ClearStatsNum(StatsEnum stats)",
    ):
        if signature not in stats_recorder:
            errors.append("StatsRecorder method missing: " + signature)

    if not re.search(
        r"public void AddStatsNum\(StatsEnum stats, int addNum = 1\)\s*\{\s*StatsRecorder\.AddStatsNum\(stats, addNum\);\s*\}",
        stats_manager,
    ):
        errors.append("StatsManager legacy AddStatsNum facade does not delegate to StatsRecorder")
    if not re.search(
        r"public void ClearStatsNum\(StatsEnum stats\)\s*\{\s*StatsRecorder\.ClearStatsNum\(stats\);\s*\}",
        stats_manager,
    ):
        errors.append("StatsManager legacy ClearStatsNum facade does not delegate to StatsRecorder")

    if "StatsRecorder.EnsureStatsCapacity()" not in game_manager:
        errors.append("GameManager does not initialize stats capacity through StatsRecorder")
    if re.search(r"\[SerializeField\]\s+private\s+StatsManager\s+statsManager", sky_manager):
        errors.append("SkyManager still serializes the inactive StatisticsPage component")
    if "StatsRecorder.AddStatsNum(StatsEnum.GameTime)" not in sky_manager:
        errors.append("SkyManager does not record game time through StatsRecorder")

    callsites = gameplay_callsite_count(updated)
    if callsites != 22:
        errors.append("expected 22 StatsRecorder gameplay callsites, found %d" % callsites)

    return updated, errors


def read_sources():
    sources = {}
    for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
        relative = path.relative_to(ROOT).as_posix()
        sources[relative] = path.read_text(encoding="utf-8-sig", errors="replace")
    return sources


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true", help="deprecated; validation is now read-only")
    args = parser.parse_args()

    sources = read_sources()
    _, errors = transform(sources)
    if errors:
        for error in errors:
            print("ERROR:", error, file=sys.stderr)
        return 2

    count = gameplay_callsite_count(sources)
    print("Validated StatsRecorder service and %d gameplay write callsites." % count)
    print("Legacy StatsManager view dependencies in gameplay recording: 0")
    if args.apply:
        print("--apply is retained for compatibility; validation is read-only and no files were written.")
    else:
        print("VALIDATION: no source files written.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
