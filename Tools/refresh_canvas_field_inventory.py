#!/usr/bin/env python3
"""Refresh the BackPanel owner row in the curated Canvas field inventory from Unity's exact graph."""

import csv
import io
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
INVENTORY = ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv"
OLD_SOURCE = ("UIManager", "UIBackground")
NEW_SOURCE = ("UIFocusOverlayAdapter", "overlayRoot")
FIELDS = [
    "scene", "source_subtree", "source_gameobject_file_id", "source_gameobject_path",
    "source_component", "source_property", "reference_name", "reference_type",
    "reference_path", "target_paths", "target_fileids", "target_root_candidates",
    "target_canvas_subtree_candidates", "target_type_match_count", "target_name_match_count",
    "target_match_status", "dependency_class",
]


def local_id(global_id):
    parts = (global_id or "").split("-")
    return parts[-2] if len(parts) >= 3 else ""


def refreshed_row(graph_row):
    if (graph_row["scene_path"] != "Assets/Scenes/level0.unity" or
            graph_row["source_root"] != "Canvas" or
            graph_row["source_gameobject_path"] != "Canvas" or
            graph_row["source_component_type"] != NEW_SOURCE[0] or
            graph_row["property_path"] != NEW_SOURCE[1] or
            graph_row["target_type"] != "UnityEngine.GameObject" or
            graph_row["target_gameobject_path"] != "Canvas/BackPanel" or
            local_id(graph_row["target_gameobject_file_id"]) != "1243"):
        raise ValueError("Exact Unity graph no longer describes the expected Canvas/BackPanel overlay binding")
    return {
        "scene": graph_row["scene_path"],
        "source_subtree": "<CanvasRoot>",
        "source_gameobject_file_id": local_id(graph_row["source_gameobject_file_id"]),
        "source_gameobject_path": graph_row["source_gameobject_path"],
        "source_component": graph_row["source_component_type"],
        "source_property": graph_row["property_path"],
        "reference_name": graph_row["target_name"],
        "reference_type": graph_row["target_type"],
        "reference_path": graph_row["target_asset_path"],
        "target_paths": graph_row["target_gameobject_path"],
        "target_fileids": local_id(graph_row["target_gameobject_file_id"]),
        "target_root_candidates": "Canvas",
        "target_canvas_subtree_candidates": "BackPanel",
        "target_type_match_count": "1",
        "target_name_match_count": "1",
        "target_match_status": "unique type match",
        "dependency_class": "other Canvas subtree",
    }


def refresh_text(raw_inventory, graph_rows):
    has_bom = raw_inventory.startswith(b"\xef\xbb\xbf")
    text = raw_inventory.decode("utf-8-sig")
    lines = text.splitlines(keepends=True)
    if not lines:
        raise ValueError("Canvas field inventory is empty")
    header = next(csv.reader([lines[0]]))
    if header != FIELDS:
        raise ValueError("Canvas field inventory schema changed")

    old_rows = []
    new_rows = []
    parsed_rows = {}
    for index, line in enumerate(lines[1:], start=1):
        values = next(csv.reader([line]))
        if len(values) != len(FIELDS):
            raise ValueError("Canvas field inventory row has an unexpected column count at line %d" % (index + 1))
        row = dict(zip(FIELDS, values))
        parsed_rows[index] = row
        key = (row["source_component"], row["source_property"])
        if key == OLD_SOURCE:
            old_rows.append(index)
        elif key == NEW_SOURCE:
            new_rows.append(index)

    exact = [row for row in graph_rows
             if row["scene_path"] == "Assets/Scenes/level0.unity"
             and row["source_component_type"] == NEW_SOURCE[0]
             and row["property_path"] == NEW_SOURCE[1]]
    if len(exact) != 1:
        raise ValueError("Expected exactly one exact graph binding for UIFocusOverlayAdapter.overlayRoot")
    expected = refreshed_row(exact[0])
    if len(old_rows) == 1 and not new_rows:
        replace_index = old_rows[0]
    if not old_rows and len(new_rows) == 1:
        if parsed_rows[new_rows[0]] != expected:
            raise ValueError("Canvas field inventory has a stale UIFocusOverlayAdapter.overlayRoot row")
        return raw_inventory, False
    elif not (len(old_rows) == 1 and not new_rows):
        raise ValueError("Canvas field inventory has duplicate, missing or mixed BackPanel ownership rows")

    ending = "\r\n" if lines[replace_index].endswith("\r\n") else "\n"
    buffer = io.StringIO()
    writer = csv.writer(buffer, quoting=csv.QUOTE_ALL, lineterminator=ending)
    writer.writerow([expected[field] for field in FIELDS])
    lines[replace_index] = buffer.getvalue()
    output = "".join(lines).encode("utf-8")
    if has_bom:
        output = b"\xef\xbb\xbf" + output
    return output, True


def main():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        graph_rows = list(csv.DictReader(stream))
    updated, changed = refresh_text(INVENTORY.read_bytes(), graph_rows)
    if changed:
        INVENTORY.write_bytes(updated)
    print("Canvas BackPanel owner row:", "updated" if changed else "already current")


if __name__ == "__main__":
    main()
