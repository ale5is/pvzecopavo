#!/usr/bin/env python3
"""Export exact MultiplayerUI/CodeUI presentation-port bindings."""

import csv
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
OUTPUT = ROOT / "AuditReports/57-multiplayer-code-presentation-port-bindings.csv"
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
    scene_rows = [row for row in rows if row["scene_path"] == "Assets/Scenes/level0.unity"]
    specifications = [
        ("MultiplayerUI", "codePresentationComponent", "MultiplayerCodePresentationAdapter", "196579827", None),
        ("MultiplayerCodePresentationAdapter", "codeUI", "CodeUI", None, "205016629"),
    ]
    output = []
    adapter_local_id = None
    for source_type, property_path, target_type, source_local_id, target_local_id in specifications:
        matches = [row for row in scene_rows
                   if row["source_component_type"] == source_type and row["property_path"] == property_path]
        if len(matches) != 1:
            raise ValueError("Expected exactly one %s.%s binding; found %d" % (source_type, property_path, len(matches)))
        row = matches[0]
        if row["target_type"] != target_type or row["source_root"] != "Canvas":
            raise ValueError("Unexpected target/root for %s.%s" % (source_type, property_path))
        source_id = local_id(row["source_component_file_id"])
        target_id = local_id(row["target_component_file_id"])
        if source_local_id and source_id != source_local_id:
            raise ValueError("MultiplayerUI component identity changed")
        if target_local_id and target_id != target_local_id:
            raise ValueError("CodeUI component identity changed")
        if source_type == "MultiplayerUI":
            adapter_local_id = target_id
            if row["target_gameobject_path"] != "Canvas":
                raise ValueError("Multiplayer code adapter must be on Canvas root")
        elif source_id != adapter_local_id or row["target_gameobject_path"] != "Canvas/CodeButton":
            raise ValueError("Multiplayer code adapter no longer owns the original CodeButton")
        output.append({
            "scene_path": row["scene_path"],
            "source_root": row["source_root"],
            "source_gameobject_path": row["source_gameobject_path"],
            "source_component_type": row["source_component_type"],
            "source_component_file_id": row["source_component_file_id"],
            "source_component_local_file_id": source_id,
            "property_path": row["property_path"],
            "target_type": row["target_type"],
            "target_name": row["target_name"],
            "target_gameobject_path": row["target_gameobject_path"],
            "target_global_object_id": row["target_component_file_id"],
            "target_local_file_id": target_id,
            "port_contract": "IMultiplayerCodePresentation",
        })

    legacy = [row for row in scene_rows
              if row["source_component_type"] == "MultiplayerUI" and row["property_path"] == "codeUI"]
    if legacy:
        raise ValueError("Legacy MultiplayerUI.codeUI field remains in the scene graph")
    return output


def main():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    output = build_report(rows)
    with OUTPUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(output)
    print("Multiplayer code presentation bindings:", len(output))


if __name__ == "__main__":
    main()
