#!/usr/bin/env python3
"""Export exact SkyManager gameplay-port bindings from the Unity scene graph."""

import csv
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
OUTPUT = ROOT / "AuditReports/55-sky-manager-gameplay-port-bindings.csv"
FIELDS = [
    "scene_path", "source_root", "source_gameobject_path", "source_component_type",
    "source_component_file_id", "source_component_local_file_id", "property_path",
    "target_type", "target_name", "target_gameobject_path", "target_component_file_id",
    "target_component_local_file_id", "port_contract",
]


def local_id(global_id):
    parts = (global_id or "").split("-")
    return parts[-2] if len(parts) >= 3 else ""


def build_report(rows):
    scene_rows = [row for row in rows if row["scene_path"] == "Assets/Scenes/level0.unity"]
    expected = [
        ("SkyManager", "gameplayPortsComponent", "SkyManagerGameplayPortsAdapter", "", "IPvpTeamResolver"),
        ("SkyManagerGameplayPortsAdapter", "pvpSelector", "PvPSelector", "6292", "IPvpTeamResolver"),
        ("SkyManager", "networkCommandsComponent", "OnlineNetworkServer", "1604552144", "ISkyManagerNetworkCommands"),
        ("SkyManager", "spectatorStateComponent", "SpectatorList", "5671", "ISkySpectatorState"),
    ]
    output = []
    for source_type, property_path, target_type, target_id, contract in expected:
        matches = [
            row for row in scene_rows
            if row["source_component_type"] == source_type and row["property_path"] == property_path
        ]
        if len(matches) != 1:
            raise ValueError("Expected exactly one %s.%s binding; found %d" % (source_type, property_path, len(matches)))
        row = matches[0]
        if row["target_type"] != target_type or (target_id and local_id(row["target_component_file_id"]) != target_id):
            raise ValueError("%s.%s target identity changed" % (source_type, property_path))
        expected_source_id = "5456" if source_type == "SkyManager" else local_id(next(
            item["target_component_file_id"] for item in scene_rows
            if item["source_component_type"] == "SkyManager" and item["property_path"] == "gameplayPortsComponent"
        ))
        if local_id(row["source_component_file_id"]) != expected_source_id:
            raise ValueError("%s component identity changed" % source_type)
        output.append({
            "scene_path": row["scene_path"],
            "source_root": row["source_root"],
            "source_gameobject_path": row["source_gameobject_path"],
            "source_component_type": row["source_component_type"],
            "source_component_file_id": row["source_component_file_id"],
            "source_component_local_file_id": local_id(row["source_component_file_id"]),
            "property_path": row["property_path"],
            "target_type": row["target_type"],
            "target_name": row["target_name"],
            "target_gameobject_path": row["target_gameobject_path"],
            "target_component_file_id": row["target_component_file_id"],
            "target_component_local_file_id": local_id(row["target_component_file_id"]),
            "port_contract": contract,
        })

    legacy = [
        row for row in scene_rows
        if row["source_component_type"] == "SkyManager" and row["property_path"] in {
            "gobalEffManager", "pvpSelector", "globalEffectPresentationComponent",
            "pvpTeamResolverComponent", "socketServer", "spectatorList"
        }
    ]
    if legacy:
        raise ValueError("Legacy concrete SkyManager fields remain in the exact scene graph")

    adapter_effect_bindings = [
        row for row in scene_rows
        if row["source_component_type"] == "SkyManagerGameplayPortsAdapter"
        and row["property_path"] == "globalEffectManager"
    ]
    if adapter_effect_bindings:
        raise ValueError("Canvas PvP adapter still owns a serialized global-effect presenter reference")
    return output


def main():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    output = build_report(rows)
    with OUTPUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(output)
    print("SkyManager gameplay port bindings:", len(output))


if __name__ == "__main__":
    main()
