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
        if row["source_component_type"] == "UIManager" and row["property_path"] == "focusOverlayComponent"
    ]
    if len(adapter_rows) != 1:
        raise ValueError("Expected exactly one UIManager.focusOverlayComponent binding; found %d" % len(adapter_rows))
    adapter = adapter_rows[0]
    if adapter["target_type"] != "UIFocusOverlayAdapter" or local_id(adapter["source_component_file_id"]) != "5764":
        raise ValueError("UIManager focus overlay adapter identity changed")
    adapter_id = local_id(adapter["target_component_file_id"])
    if not adapter_id:
        raise ValueError("UIManager focus overlay adapter component fileID is missing")

    root_rows = [
        row for row in scene_rows
        if row["source_component_type"] == "UIFocusOverlayAdapter" and row["property_path"] == "overlayRoot"
    ]
    if len(root_rows) != 1:
        raise ValueError("Expected exactly one UIFocusOverlayAdapter.overlayRoot binding; found %d" % len(root_rows))
    root = root_rows[0]
    if root["target_type"] != "UnityEngine.GameObject" or local_id(root["target_global_object_id"]) != "1243":
        raise ValueError("Overlay adapter no longer owns the original BackPanel GameObject")
    if local_id(root["source_component_file_id"]) != adapter_id:
        raise ValueError("Overlay root binding belongs to a different adapter")

    legacy = [
        row for row in scene_rows
        if row["source_component_type"] == "UIManager" and row["property_path"] in {"UIBackground", "UIBackgroundImage"}
    ]
    if legacy:
        raise ValueError("Legacy UIManager background fields remain in the scene graph")

    output = []
    for row, contract in ((adapter, "IUIFocusOverlay"), (root, "IUIFocusOverlay")):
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
            "target_global_object_id": row["target_global_object_id"],
            "target_local_file_id": local_id(row["target_global_object_id"]),
            "port_contract": contract,
        })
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
