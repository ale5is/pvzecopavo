#!/usr/bin/env python3
"""Export exact SkyManager/Timetable bindings after the weather presentation port."""

import csv
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
OUTPUT = ROOT / "AuditReports/54-weather-presentation-port-bindings.csv"
FIELDS = [
    "scene_path", "source_root", "source_gameobject_path", "source_component_type",
    "source_component_file_id", "source_component_local_file_id", "property_path",
    "target_type", "target_name", "target_gameobject_path", "target_component_file_id",
    "target_component_local_file_id", "port_contract",
]


def local_id(global_id):
    parts = (global_id or "").split("-")
    return parts[-2] if len(parts) >= 3 else ""


def read_graph():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def build_report(rows):
    scene_rows = [row for row in rows if row["scene_path"] == "Assets/Scenes/level0.unity"]
    expected = [
        ("SkyManager", "weatherPresentationComponent", "WeatherPresentationAdapter", "196579829", "IWeatherPresentation"),
        ("SkyManager", "weatherAudioCommandsComponent", "AudioManager", "6149", "ISkyWeatherAudioCommands"),
        ("WeatherPresentationAdapter", "timetable", "Timetable", "6193", "IWeatherPresentation adapter target"),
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
        if row["target_type"] != target_type or local_id(row["target_component_file_id"]) != target_id:
            raise ValueError("%s.%s target identity changed; expected %s/%s" % (source_type, property_path, target_type, target_id))
        if source_type == "SkyManager" and local_id(row["source_component_file_id"]) != "5456":
            raise ValueError("SkyManager component identity changed")
        if source_type == "WeatherPresentationAdapter" and local_id(row["source_component_file_id"]) != "196579829":
            raise ValueError("WeatherPresentationAdapter component identity changed")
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
        if (row["source_component_type"], row["property_path"]) in {
            ("SkyManager", "timetable"), ("Timetable", "skyManager"),
            ("SkyManager", "audioManager")
        }
    ]
    if legacy:
        raise ValueError("Legacy concrete weather bindings remain in the scene graph")
    return output


def main():
    rows = build_report(read_graph())
    with OUTPUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
    print("Weather presentation port bindings:", len(rows))


if __name__ == "__main__":
    main()
