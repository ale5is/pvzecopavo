#!/usr/bin/env python3
"""Export exact UIManager/BackPanel focus-overlay port bindings."""

import csv
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
OUTPUT = ROOT / "AuditReports/56-ui-focus-overlay-port-bindings.csv"
FIELDS = [
    "scene_path", "source_root", "source_gameobject_path", "source_component_type",
    "source_component_file_id", "source_component_local_file_id", "property_path",
    "target_type", "target_name", "target_gameobject_path", "target_global_object_id",
    "target_local_file_id", "port_contract",
]


def local_id(global_id):
    parts = (global_id or "").split("-")
    return parts[-2] if len(parts) >= 3 else ""


def build_report(rows):
    scene_rows = [row for row in rows if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"]
    adapter_rows = [
        row for row in scene_rows
        if row["source_component_type"] == "UIFocusOverlayAdapter" and row["property_path"] == "overlayRoot"
    ]
    if len(adapter_rows) != 1:
        raise ValueError("Expected exactly one UIFocusOverlayAdapter.overlayRoot binding; found %d" % len(adapter_rows))
    adapter = adapter_rows[0]
    if (local_id(adapter["source_component_file_id"]) != "196579831" or
            adapter["target_type"] != "UnityEngine.GameObject" or
            local_id(adapter["target_global_object_id"]) != "1243"):
        raise ValueError("Overlay adapter no longer owns the original BackPanel GameObject")

    legacy = [
        row for row in scene_rows
        if row["source_component_type"] == "UIManager" and row["property_path"] in {"focusOverlayComponent", "UIBackground", "UIBackgroundImage"}
    ]
    if legacy:
        raise ValueError("Legacy UIManager focus-overlay fields remain in the scene graph")

    output = [{
            "scene_path": adapter["scene_path"],
            "source_root": adapter["source_root"],
            "source_gameobject_path": adapter["source_gameobject_path"],
            "source_component_type": adapter["source_component_type"],
            "source_component_file_id": adapter["source_component_file_id"],
            "source_component_local_file_id": local_id(adapter["source_component_file_id"]),
            "property_path": adapter["property_path"],
            "target_type": adapter["target_type"],
            "target_name": adapter["target_name"],
            "target_gameobject_path": adapter["target_gameobject_path"],
            "target_global_object_id": adapter["target_global_object_id"],
            "target_local_file_id": local_id(adapter["target_global_object_id"]),
            "port_contract": "IUIFocusOverlay",
        }]
    return output


def main():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    output = build_report(rows)
    with OUTPUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(output)
    print("UI focus overlay port bindings:", len(output))


if __name__ == "__main__":
    main()
