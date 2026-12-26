#!/usr/bin/env python3
"""Export the Canvas PvP adapter binding after Managers extraction."""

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
    scene_rows = [row for row in rows if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"]
    expected = ("SkyManagerGameplayPortsAdapter", "pvpSelector", "PvPSelector", "6292", "196579830", "IPvpTeamResolver")
    source_type, property_path, target_type, target_id, source_id, contract = expected
    matches = [row for row in scene_rows if row["source_component_type"] == source_type and row["property_path"] == property_path]
    if len(matches) != 1:
        raise ValueError("Expected exactly one %s.%s binding; found %d" % (source_type, property_path, len(matches)))
    row = matches[0]
    if row["target_type"] != target_type or local_id(row["target_component_file_id"]) != target_id:
        raise ValueError("%s.%s target identity changed" % (source_type, property_path))
    if local_id(row["source_component_file_id"]) != source_id or row["source_root"] != "Canvas":
        raise ValueError("SkyManagerGameplayPortsAdapter identity or owner changed")

    forbidden = {
        "gameplayPortsComponent", "weatherPresentationComponent", "gobalEffManager", "pvpSelector",
        "globalEffectPresentationComponent", "pvpTeamResolverComponent", "socketServer",
        "spectatorList", "networkCommandsComponent", "spectatorStateComponent",
        "NormalLightning", "ScrollFog", "RainParticle", "SnowParticle", "HailParticle",
    }
    legacy = [row for row in rows if row["source_component_type"] == "SkyManager" and row["property_path"] in forbidden]
    if legacy:
        raise ValueError("SkyManager still serializes a Canvas, Multiplayer or camera presentation reference")
    adapter_effect_bindings = [
        row for row in scene_rows
        if row["source_component_type"] == "SkyManagerGameplayPortsAdapter" and row["property_path"] == "globalEffectManager"
    ]
    if adapter_effect_bindings:
        raise ValueError("Canvas PvP adapter still owns a serialized global-effect presenter reference")

    return [{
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
    }]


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
