#!/usr/bin/env python3
"""Build the current script migration map from source and audit evidence.

The map is an index, not an instruction to move files. It deliberately keeps
ambiguous textual references labelled as candidates and retains every current
C# source path (including colliding basenames) as a distinct row.
"""
import argparse
import csv
import re
from collections import defaultdict
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
REPORTS = ROOT / "AuditReports"
OUTPUT = ASSETS / "SCRIPT_MAP.csv"


def read_csv(path):
    with path.open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def join_unique(values):
    return ";".join(sorted({value for value in values if value}))


def parse_source(path):
    source = path.read_text(encoding="utf-8", errors="replace")
    namespaces = re.findall(r"(?m)^\s*namespace\s+([\w.]+)", source)
    types = []
    type_pattern = re.compile(
        r"\b(class|struct|interface|enum)\s+(\w+)"
        r"(?:\s*:\s*([^\n{]+))?"
    )
    for match in type_pattern.finditer(source):
        kind, name, bases = match.groups()
        types.append("%s %s%s" % (
            kind, name,
            " : " + re.sub(r"\s+", " ", bases.strip()) if bases else ""))
    return source, join_unique(namespaces), ";".join(types)


def build_map():
    catalog = {row["script"]: row for row in read_csv(REPORTS / "28-script-migration-catalog.csv")}
    ownership = {row["script"]: row for row in read_csv(REPORTS / "36-script-migration-ownership-review.csv")}
    crossref = {row["script_path"]: row for row in read_csv(REPORTS / "21-script-scene-prefab-crossref.csv")}
    scene_instances = defaultdict(list)
    for row in read_csv(REPORTS / "43-scene-component-fileid-index.csv"):
        if row["script_path"]:
            scene_instances[row["script_path"]].append(
                "%s|root=%s|path=%s|go=%s|component=%s|order=%s|active=%s/%s" % (
                    row["scene_path"], row["root_name"], row["gameobject_path"],
                    row["gameobject_file_id"], row["component_file_id"],
                    row["component_order"], row["active_self"], row["active_in_hierarchy"]))
    prefab_instances = defaultdict(list)
    for row in read_csv(REPORTS / "20-prefab-script-usage.csv"):
        if row["script_path"]:
            prefab_instances[row["script_path"]].append(
                "%s|%s|go=%s|component=%s|guid=%s" % (
                    row["prefab_path"], row["gameobject_name"], row["gameobject_file_id"],
                    row["component_file_id"], row["script_guid"]))
    scene_serialized_refs = defaultdict(list)
    for row in read_csv(REPORTS / "32-scene-serialized-reference-index.csv"):
        if row["issue"] == "serialized-reference" and row["guid"]:
            # Keep the original scene/property/reference tuple. The component
            # owner is resolved below through the exact scene path and object path.
            scene_serialized_refs[(row["scene"], row["object_path"], row["component_type"])].append(
                "%s=>%s|%s|guid=%s|fileID=%s|%s" % (
                    row["property_path"], row["reference_type"], row["reference_name"],
                    row["guid"], row["local_file_id"], row["path_match"]))
    serialized_by_script = defaultdict(list)
    for row in read_csv(REPORTS / "43-scene-component-fileid-index.csv"):
        if not row["script_path"]:
            continue
        key = (row["scene_path"], row["gameobject_path"], row["component_type"])
        serialized_by_script[row["script_path"]].extend(scene_serialized_refs.get(key, []))
    fields = defaultdict(list)
    for row in read_csv(REPORTS / "22-unity-serialized-field-candidates.csv"):
        fields[row["script_path"]].append(
            "%s:%s:%s:%s" % (row["field"], row["type"], row["serialization_kind"], row["line"]))

    methods = defaultdict(list)
    for row in read_csv(REPORTS / "17-script-method-reference-map.csv"):
        methods[row["script_path"]].append(
            "%s %s" % (row["signature"], row["line"]))

    api_calls = defaultdict(list)
    for row in read_csv(REPORTS / "23-public-api-callsite-candidates.csv"):
        callers = row["callsite_candidates"]
        if callers:
            api_calls[row["declaring_script"]].append(
                "%s => %s (textual candidate; %s)" % (
                    row["method"], callers, row["interpretation"]))

    outgoing = defaultdict(list)
    incoming = defaultdict(list)
    for row in read_csv(REPORTS / "18-script-dependency-edges.csv"):
        edge = "%s:%s x%s" % (row["relationship"], row["symbol"], row["occurrences"])
        outgoing[row["source_script"]].append(row["target_script"] + " [" + edge + "]")
        incoming[row["target_script"]].append(row["source_script"] + " [" + edge + "]")

    rows = []
    source_paths = sorted(ASSETS.rglob("*.cs"))
    for path in source_paths:
        relative = path.relative_to(ROOT).as_posix()
        source, namespaces, type_declarations = parse_source(path)
        meta_path = Path(str(path) + ".meta")
        meta = meta_path.read_text(encoding="utf-8", errors="replace") if meta_path.exists() else ""
        guid_match = re.search(r"(?m)^guid:\s*([0-9a-fA-F]{32})\s*$", meta)
        guid = guid_match.group(1).lower() if guid_match else ""
        catalog_row = catalog.get(relative, {})
        owner_row = ownership.get(relative, {})
        ref_row = crossref.get(relative, {})
        rows.append({
            "script_path": relative,
            "guid": guid,
            "meta_status": "present" if guid else "MISSING .meta/GUID",
            "namespace": namespaces,
            "types_and_bases": type_declarations,
            "area": catalog_row.get("area", owner_row.get("area", "unclassified")),
            "destination_candidate": owner_row.get("destination_candidate", "Needs semantic ownership review"),
            "migration_risk": owner_row.get("migration_risk", "Not assessed"),
            "attachment_status": owner_row.get("attachment_status", "Not indexed"),
            "scene_component_instances": ref_row.get("scene_component_instances", "0"),
            "scene_usage": ref_row.get("scene_usage", ""),
            "exact_scene_component_instances_fileids": join_unique(scene_instances[relative]),
            "prefab_component_instances": ref_row.get("prefab_component_instances", "0"),
            "prefab_usage": ref_row.get("prefab_usage", ""),
            "exact_prefab_component_instances_fileids": join_unique(prefab_instances[relative]),
            "scene_serialized_reference_edges_gameobject_scoped_candidates": join_unique(serialized_by_script[relative]),
            "serialized_fields_candidates": join_unique(fields[relative]),
            "method_signatures_and_lines": join_unique(methods[relative]),
            "public_api_callers_textual_candidates": join_unique(api_calls[relative]),
            "outgoing_dependency_edges": join_unique(outgoing[relative]),
            "incoming_dependency_edges": join_unique(incoming[relative]),
            "risk_tags": catalog_row.get("risk_tags", owner_row.get("risk_tags", "")),
            "refactor_direction": owner_row.get("refactor_direction", catalog_row.get("refactor_direction", "")),
            "source_bytes_current": str(path.stat().st_size),
        })

    if len(rows) != len(source_paths):
        raise RuntimeError("Internal map row count mismatch")
    with OUTPUT.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)

    missing_meta = [row["script_path"] for row in rows if not row["guid"]]
    stale_catalog = sorted(set(catalog) - {row["script_path"] for row in rows})
    missing_catalog = sorted({row["script_path"] for row in rows} - set(catalog))
    duplicate_basenames = defaultdict(list)
    for row in rows:
        duplicate_basenames[Path(row["script_path"]).name].append(row["script_path"])
    collisions = {name: paths for name, paths in duplicate_basenames.items() if len(paths) > 1}
    print("SCRIPT_MAP=%s" % OUTPUT.relative_to(ROOT).as_posix())
    print("CURRENT_CS_FILES=%d" % len(rows))
    print("MISSING_META_GUID=%d" % len(missing_meta))
    print("MISSING_CATALOG_ROWS=%d" % len(missing_catalog))
    print("STALE_CATALOG_ROWS=%d" % len(stale_catalog))
    print("DUPLICATE_BASENAMES=%d" % len(collisions))
    for name, paths in sorted(collisions.items()):
        print("BASENAME_COLLISION %s: %s" % (name, " | ".join(paths)))
    return rows


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.parse_args()
    build_map()
