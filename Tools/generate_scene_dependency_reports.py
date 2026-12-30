#!/usr/bin/env python3
"""Regenerate exact scene-root and Canvas dependency summaries from Unity IDs."""

import csv
from collections import defaultdict
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
REPORTS = ROOT / "AuditReports"
SOURCE = REPORTS / "42-scene-reference-graph.csv"

EDGE_FIELDS = [
    "source_scene", "source_root", "source_subtree", "source_gameobject_path",
    "source_gameobject_id", "source_component", "source_component_id",
    "property_path", "edge_kind", "target_scene", "target_root",
    "target_subtree", "target_gameobject_path", "target_gameobject_id",
    "target_component", "target_component_id", "cross_scene", "cross_root",
]
ROOT_FIELDS = [
    "source_scene", "source_root", "target_scene", "target_root", "edge_count",
    "cross_scene_edges", "source_gameobjects", "source_components",
    "source_subtrees", "target_subtrees", "property_paths",
]
CANVAS_FIELDS = [
    "source_subtree", "target_root", "edge_count", "source_gameobjects",
    "source_components", "target_subtrees", "property_paths",
]
STRUCTURAL_CHILD = "m_Children.Array.data["


def csv_read(path):
    with path.open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def csv_write(path, fields, rows):
    with path.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fields, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def root_of(path):
    return path.split("/", 1)[0] if path else ""


def subtree_of(path, root):
    parts = path.split("/") if path else []
    if root == "Canvas":
        return parts[1] if len(parts) > 1 else "Canvas"
    return root


def edge_kind(property_path):
    if property_path == "m_GameObject":
        return "component-owner"
    if property_path == "m_Father" or property_path.startswith(STRUCTURAL_CHILD):
        return "hierarchy"
    return "functional"


def sorted_join(values):
    return ";".join(sorted(values, key=lambda value: (value.casefold(), value)))


def build_reports(graph_rows):
    scene_rows = [row for row in graph_rows if row["target_kind"] == "scene-object"]
    edges = []
    for row in scene_rows:
        target_root = root_of(row["target_gameobject_path"])
        edges.append({
            "source_scene": row["scene_path"],
            "source_root": row["source_root"],
            "source_subtree": subtree_of(row["source_gameobject_path"], row["source_root"]),
            "source_gameobject_path": row["source_gameobject_path"],
            "source_gameobject_id": row["source_gameobject_file_id"],
            "source_component": row["source_component_type"],
            "source_component_id": row["source_component_file_id"],
            "property_path": row["property_path"],
            "edge_kind": edge_kind(row["property_path"]),
            "target_scene": row["target_scene_path"],
            "target_root": target_root,
            "target_subtree": subtree_of(row["target_gameobject_path"], target_root),
            "target_gameobject_path": row["target_gameobject_path"],
            "target_gameobject_id": row["target_gameobject_file_id"],
            "target_component": row["target_type"],
            "target_component_id": row["target_component_file_id"],
            "cross_scene": str(row["scene_path"] != row["target_scene_path"]),
            "cross_root": str(row["source_root"] != target_root),
        })

    root_groups = defaultdict(list)
    for edge in edges:
        key = (edge["source_scene"], edge["source_root"], edge["target_scene"], edge["target_root"])
        root_groups[key].append(edge)

    root_rows = []
    for key, group in sorted(root_groups.items()):
        root_rows.append({
            "source_scene": key[0], "source_root": key[1],
            "target_scene": key[2], "target_root": key[3],
            "edge_count": str(len(group)),
            "cross_scene_edges": str(sum(edge["cross_scene"] == "True" for edge in group)),
            "source_gameobjects": str(len({edge["source_gameobject_id"] for edge in group})),
            "source_components": str(len({edge["source_component_id"] for edge in group if edge["source_component_id"]})),
            "source_subtrees": sorted_join({edge["source_subtree"] for edge in group}),
            "target_subtrees": sorted_join({edge["target_subtree"] for edge in group}),
            "property_paths": sorted_join({edge["property_path"] for edge in group}),
        })

    canvas_groups = defaultdict(list)
    for edge in edges:
        if edge["source_root"] != "Canvas":
            continue
        if edge["edge_kind"] == "component-owner" or edge["property_path"] == "m_Father":
            continue
        key = (edge["source_subtree"], edge["target_root"])
        canvas_groups[key].append(edge)

    canvas_rows = []
    for key, group in sorted(canvas_groups.items()):
        canvas_rows.append({
            "source_subtree": key[0], "target_root": key[1],
            "edge_count": str(len(group)),
            "source_gameobjects": str(len({edge["source_gameobject_id"] for edge in group})),
            "source_components": str(len({edge["source_component_id"] for edge in group if edge["source_component_id"]})),
            "target_subtrees": sorted_join({edge["target_subtree"] for edge in group}),
            "property_paths": sorted_join({edge["property_path"] for edge in group}),
        })

    return edges, root_rows, canvas_rows


def main():
    if not SOURCE.is_file():
        raise SystemExit("Missing exact Unity source graph: " + str(SOURCE))
    graph = csv_read(SOURCE)
    required = {
        "scene_path", "source_root", "source_gameobject_path", "source_gameobject_file_id",
        "source_component_type", "source_component_file_id", "property_path", "target_kind",
        "target_scene_path", "target_gameobject_path", "target_gameobject_file_id", "target_type",
        "target_component_file_id",
    }
    if not graph or not required.issubset(graph[0]):
        raise SystemExit("Exact Unity graph is empty or has an unexpected schema.")
    edges, roots, canvas = build_reports(graph)
    csv_write(REPORTS / "45-scene-object-reference-edges.csv", EDGE_FIELDS, edges)
    csv_write(REPORTS / "46-scene-root-dependency-summary.csv", ROOT_FIELDS, roots)
    csv_write(REPORTS / "47-canvas-subtree-exact-dependency-summary.csv", CANVAS_FIELDS, canvas)

    cross_root = [row for row in roots if row["source_scene"] == row["target_scene"] and row["source_root"] != row["target_root"]]
    cross_root_edges = sum(int(row["edge_count"]) for row in cross_root)
    scene_paths = sorted({row["scene_path"] for row in graph})
    print("Exact graph rows:", len(graph))
    print("Scene paths:", ", ".join(scene_paths))
    print("Scene-object edges:", len(edges))
    print("Root dependency groups:", len(roots))
    print("Cross-root pairs/edges:", len(cross_root), "/", cross_root_edges)
    print("Canvas subtree/root groups:", len(canvas))


if __name__ == "__main__":
    main()
