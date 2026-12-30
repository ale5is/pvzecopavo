#!/usr/bin/env python3
"""Verify and export the exact Canvas adapter binding for the battle roster port."""

import csv
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
OUTPUT = ROOT / "AuditReports/53-battle-player-roster-presentation-binding.csv"
FIELDS = [
    "scene_path", "source_root", "source_gameobject_path", "source_gameobject_file_id",
    "source_component_type", "source_component_file_id", "source_component_local_file_id",
    "property_path", "target_kind", "target_name", "target_type", "target_gameobject_path",
    "target_gameobject_file_id", "target_component_file_id", "target_component_local_file_id",
    "migration_boundary",
]


def read_graph():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def local_id(global_id):
    parts = (global_id or "").split("-")
    return parts[-2] if len(parts) >= 3 else ""


def build_report(rows):
    manager_source = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8")
    shovel_source = (ROOT / "Assets/Scripts/05_UI/Shovel.cs").read_text(encoding="utf-8")
    scene_source = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
    if "BattlePlayerList" in manager_source:
        raise ValueError("UIManager must no longer declare or consume BattlePlayerList")
    if "BattlePlayerList: {fileID: 5914}" in scene_source:
        raise ValueError("UIManager's duplicate BattlePlayerList scene binding remains")
    dispatch = "UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation("
    if shovel_source.count(dispatch) != 2 or "UIManager.Instance.BattlePlayerList" in shovel_source:
        raise ValueError("Both Shovel animation callsites must dispatch through UIManager's cached Canvas presentation provider")

    matches = [
        row for row in rows
        if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"
        and row["source_gameobject_path"] == "Canvas"
        and row["source_component_type"] == "BattlePlayerListPresentationAdapter"
        and row["property_path"] == "battlePlayerList"
    ]
    if len(matches) != 1:
        raise ValueError("Expected exactly one Canvas battlePlayerList adapter binding; found %d" % len(matches))
    row = matches[0]
    if row["target_type"] != "BattlePlayerList" or local_id(row["target_component_file_id"]) != "5914":
        raise ValueError("Adapter no longer targets the verified BattlePlayerList component fileID 5914")
    if local_id(row["source_component_file_id"]) != "196579828":
        raise ValueError("Adapter component fileID changed; refresh the reviewed migration identity")
    return [{
        "scene_path": row["scene_path"],
        "source_root": row["source_root"],
        "source_gameobject_path": row["source_gameobject_path"],
        "source_gameobject_file_id": local_id(row["source_gameobject_file_id"]),
        "source_component_type": row["source_component_type"],
        "source_component_file_id": row["source_component_file_id"],
        "source_component_local_file_id": local_id(row["source_component_file_id"]),
        "property_path": row["property_path"],
        "target_kind": row["target_kind"],
        "target_name": row["target_name"],
        "target_type": row["target_type"],
        "target_gameobject_path": row["target_gameobject_path"],
        "target_gameobject_file_id": local_id(row["target_gameobject_file_id"]),
        "target_component_file_id": row["target_component_file_id"],
        "target_component_local_file_id": local_id(row["target_component_file_id"]),
        "migration_boundary": "PRESENTATION_PORT: active Canvas adapter is cached by UIManager; LVManager and both Shovel animation callsites dispatch via IBattlePlayerRosterPresentation",
    }]


def main():
    rows = build_report(read_graph())
    with OUTPUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
    print("Battle roster presentation adapter bindings:", len(rows))


if __name__ == "__main__":
    main()
