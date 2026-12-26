#!/usr/bin/env python3
"""Export the runtime weather presentation providers and their same-scene bindings."""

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


def build_report(rows):
    ui_scene = "Assets/Scenes/GameplayUI.unity"
    camera_scene = "Assets/Scenes/CameraPresentation.unity"
    expected = [
        ("WeatherPresentationAdapter", "timetable", "Timetable", "6193", "196579829", "IWeatherPresentation", ui_scene),
        ("WeatherWorldPresentationAdapter", "normalLightning", "UnityEngine.GameObject", "308", "5185", "IWeatherWorldPresentation", camera_scene),
        ("WeatherWorldPresentationAdapter", "scrollFog", "UnityEngine.SpriteRenderer", "2807", "5185", "IWeatherWorldPresentation", camera_scene),
        ("WeatherWorldPresentationAdapter", "rainParticle", "UnityEngine.ParticleSystem", "2384", "5185", "IWeatherWorldPresentation", camera_scene),
        ("WeatherWorldPresentationAdapter", "snowParticle", "UnityEngine.ParticleSystem", "2386", "5185", "IWeatherWorldPresentation", camera_scene),
        ("WeatherWorldPresentationAdapter", "hailParticle", "UnityEngine.ParticleSystem", "2385", "5185", "IWeatherWorldPresentation", camera_scene),
        ("CameraVolumePresentationAdapter", "volume", "UnityEngine.Rendering.Volume", "5183", "5186", "ICameraVolumePresentation", camera_scene),
    ]
    output = []
    for source_type, property_path, target_type, target_id, source_id, contract, scene_path in expected:
        scene_rows = [row for row in rows if row["scene_path"] == scene_path]
        matches = [
            row for row in scene_rows
            if row["source_component_type"] == source_type and row["property_path"] == property_path
        ]
        if len(matches) != 1:
            raise ValueError("Expected exactly one %s.%s binding; found %d" % (source_type, property_path, len(matches)))
        row = matches[0]
        if row["target_type"] != target_type or local_id(row["source_component_file_id"]) != source_id:
            raise ValueError("%s.%s source or target type changed" % (source_type, property_path))
        target_local_id = local_id(row["target_component_file_id"] or row["target_gameobject_file_id"])
        if target_local_id != target_id:
            raise ValueError("%s.%s target identity changed; expected %s, got %s" % (source_type, property_path, target_id, target_local_id))
        if row["source_root"] != ("Canvas" if source_type == "WeatherPresentationAdapter" else "Main Camera"):
            raise ValueError("%s.%s provider moved outside its owning presentation root" % (source_type, property_path))
        if row["target_scene_path"] != row["scene_path"]:
            raise ValueError("%s.%s must retain a same-scene serialized target" % (source_type, property_path))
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
            "target_component_local_file_id": target_local_id,
            "port_contract": contract,
        })

    forbidden = {
        ("SkyManager", "weatherPresentationComponent"), ("SkyManager", "gameplayPortsComponent"),
        ("SkyManager", "NormalLightning"), ("SkyManager", "ScrollFog"),
        ("SkyManager", "RainParticle"), ("SkyManager", "SnowParticle"), ("SkyManager", "HailParticle"),
        ("SkyManager", "timetable"), ("Timetable", "skyManager"),
    }
    legacy = [row for row in rows if (row["source_component_type"], row["property_path"]) in forbidden]
    if legacy:
        raise ValueError("SkyManager/Timetable still has serialized cross-owner weather presentation fields")
    return output


def main():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    output = build_report(rows)
    with OUTPUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(output)
    print("Weather presentation provider bindings:", len(output))


if __name__ == "__main__":
    main()
