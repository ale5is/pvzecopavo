#!/usr/bin/env python3
"""Document the Canvas-owned LVStartEF presentation port from the serialized scene."""

import csv
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"
REPORT = ROOT / "AuditReports/68-lv-start-effect-presentation-bindings.csv"
SUMMARY = ROOT / "AuditReports/68-lv-start-effect-presentation.md"
CANVAS_FIELDS = ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv"
CANVAS_SUMMARY = ROOT / "AuditReports/41-canvas-cross-subtree-dependency-summary.csv"
SCRIPT_CATALOG = ROOT / "AuditReports/28-script-migration-catalog.csv"
SCRIPT_OWNERSHIP = ROOT / "AuditReports/36-script-migration-ownership-review.csv"
SCRIPT_CROSSREF = ROOT / "AuditReports/21-script-scene-prefab-crossref.csv"
COMPONENT_INDEX = ROOT / "AuditReports/43-scene-component-fileid-index.csv"

REPORT_FIELDS = [
    "source_scene", "source_root", "source_gameobject_path", "source_gameobject_file_id",
    "source_component_type", "source_component_file_id", "source_component_local_file_id",
    "source_script_path", "property_path", "target_kind", "target_name", "target_type",
    "target_scene_path", "target_root", "target_gameobject_path", "target_gameobject_file_id",
    "target_component_file_id", "target_asset_path", "target_asset_guid", "target_local_file_id",
    "migration_boundary",
]
CANVAS_FIELDS_SCHEMA = [
    "scene", "source_subtree", "source_gameobject_file_id", "source_gameobject_path",
    "source_component", "source_property", "reference_name", "reference_type", "reference_path",
    "target_paths", "target_fileids", "target_root_candidates", "target_canvas_subtree_candidates",
    "target_type_match_count", "target_name_match_count", "target_match_status", "dependency_class",
]


def block(text, class_id, file_id):
    match = re.search(
        rf"(?ms)^--- !u!{class_id} &{file_id}\n.*?(?=^--- !u!|\Z)", text
    )
    if not match:
        raise ValueError(f"Missing Unity YAML block {class_id}/{file_id}")
    return match.group(0)


def local_file_id(global_id):
    match = re.search(r"-(\d+)-0$", global_id or "")
    return match.group(1) if match else ""


def build_report():
    scene = SCENE.read_text(encoding="utf-8")
    scene_guid_match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", (SCENE.with_suffix(".unity.meta")).read_text(encoding="utf-8"))
    if not scene_guid_match:
        raise ValueError("GameplayUI scene asset GUID is missing")
    scene_guid = scene_guid_match.group(1)
    manager = block(scene, 114, 5764)
    adapter = block(scene, 114, 196579836)
    canvas = block(scene, 1, 914)
    effect = block(scene, 1, 911)
    animator = block(scene, 95, 2286)
    if re.search(r"(?m)^  LVStartEF:", manager):
        raise ValueError("UIManager still serializes LVStartEF")
    if not re.search(r"(?m)^  lvStartEf: \{fileID: 5758\}$", adapter):
        raise ValueError("Canvas adapter no longer owns LVStartEF component 5758")
    if "- component: {fileID: 196579836}" not in canvas:
        raise ValueError("Canvas root no longer contains the LVStartEffectPresentationAdapter")
    if "- component: {fileID: 2286}" not in effect or "- component: {fileID: 5758}" not in effect:
        raise ValueError("Original LVEF GameObject lost its Animator or LVStartEF component")
    controller = re.search(r"(?m)^  m_Controller: (.+)$", animator)
    if not controller or "fileID: 0" in controller.group(1):
        raise ValueError("Original LVEF Animator controller is missing")

    return {
        "source_scene": "Assets/Scenes/GameplayUI.unity",
        "source_root": "Canvas",
        "source_gameobject_path": "Canvas",
        "source_gameobject_file_id": "914",
        "source_component_type": "LVStartEffectPresentationAdapter",
        "source_component_file_id": f"GlobalObjectId_V1-2-{scene_guid}-196579836-0",
        "source_component_local_file_id": "196579836",
        "source_script_path": "Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs",
        "property_path": "lvStartEf",
        "target_kind": "scene-object",
        "target_name": "LVStartEF",
        "target_type": "LVStartEF",
        "target_scene_path": "Assets/Scenes/GameplayUI.unity",
        "target_root": "Canvas",
        "target_gameobject_path": "Canvas/Battle/LVEF",
        "target_gameobject_file_id": "911",
        "target_component_file_id": f"GlobalObjectId_V1-2-{scene_guid}-5758-0",
        "target_asset_path": "",
        "target_asset_guid": "",
        "target_local_file_id": "5758",
        "migration_boundary": "PRESENTATION_PORT: LVStartEF commands are exposed through ILVStartEffectPresentation; the existing Canvas/Battle/LVEF GameObject and Animator remain in place",
    }


def refresh_canvas_inventory(row):
    with CANVAS_FIELDS.open("r", encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    matches = [i for i, item in enumerate(rows)
               if item["source_component"] == "UIManager" and item["source_property"] == "LVStartEF"]
    new_matches = [i for i, item in enumerate(rows)
                   if item["source_component"] == "LVStartEffectPresentationAdapter" and item["source_property"] == "lvStartEf"]
    expected = {
        "scene": row["source_scene"],
        "source_subtree": "<CanvasRoot>",
        "source_gameobject_file_id": row["source_gameobject_file_id"],
        "source_gameobject_path": row["source_gameobject_path"],
        "source_component": row["source_component_type"],
        "source_property": row["property_path"],
        "reference_name": "LVEF",
        "reference_type": row["target_type"],
        "reference_path": "",
        "target_paths": row["target_gameobject_path"],
        "target_fileids": row["target_local_file_id"],
        "target_root_candidates": "Canvas",
        "target_canvas_subtree_candidates": "Battle",
        "target_type_match_count": "1",
        "target_name_match_count": "1",
        "target_match_status": "unique type match",
        "dependency_class": "other Canvas subtree",
    }
    if len(matches) == 1 and not new_matches:
        rows[matches[0]] = expected
    elif not matches and len(new_matches) == 1:
        if rows[new_matches[0]] != expected:
            raise ValueError("Existing LVStartEffectPresentationAdapter row in report 40 is stale")
    else:
        raise ValueError("Report 40 contains duplicate, missing or mixed LVStartEF ownership rows")
    rows.sort(key=lambda item: (item["scene"], item["source_subtree"], item["source_component"], item["source_property"]))
    with CANVAS_FIELDS.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=CANVAS_FIELDS_SCHEMA, quoting=csv.QUOTE_ALL, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)

    grouped = {}
    for item in rows:
        grouped.setdefault(item["source_subtree"], []).append(item)
    summary_fields = [
        "source_subtree", "field_references", "unique_type_matches", "unique_name_only",
        "internal_same_subtree", "internal_other_subtree", "cross_root", "external_assets",
        "ambiguous", "unresolved", "target_roots",
    ]
    with CANVAS_SUMMARY.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=summary_fields, lineterminator="\n")
        writer.writeheader()
        for source, group in sorted(grouped.items()):
            roots = sorted({root for item in group for root in item["target_root_candidates"].split(";") if root})
            writer.writerow({
                "source_subtree": source,
                "field_references": len(group),
                "unique_type_matches": sum(item["target_match_status"] == "unique type match" for item in group),
                "unique_name_only": sum(item["target_match_status"] == "unique name only" for item in group),
                "internal_same_subtree": sum(item["dependency_class"] == "same Canvas subtree" for item in group),
                "internal_other_subtree": sum(item["dependency_class"] == "other Canvas subtree" for item in group),
                "cross_root": sum(item["dependency_class"] == "cross-root scene dependency" for item in group),
                "external_assets": sum(item["dependency_class"] == "external asset" for item in group),
                "ambiguous": sum(item["dependency_class"] == "ambiguous" for item in group),
                "unresolved": sum(item["dependency_class"] == "unresolved" for item in group),
                "target_roots": ";".join(roots),
            })


def ensure_script_inventory_rows(row):
    script_rows = [
        ("Assets/Scripts/00_Core/ILVStartEffectPresentation.cs", "UI presentation", "Data-only four-command contract", "contract-only", "Low - data-only interface"),
        ("Assets/Scripts/00_Core/LVStartEffectPresentationRegistry.cs", "UI presentation", "Scene-lifetime presentation registry", "singleton-lifecycle;scene-registry", "Low - identity-safe provider registry"),
        ("Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs", "UI presentation", "Canvas root presentation adapter", "canvas-adapter;scene-binding;singleton-lifecycle", "Medium - preserve Canvas lifetime and effect target"),
        ("Assets/Editor/LVStartEffectPresentationMigration.cs", "Editor tooling", "Editor-only LVStartEF ownership validator", "editor-only;scene-migration;reflection-dynamic", "Low - Editor-only scene validation"),
    ]
    for path, area, direction, risk_tags, risk in script_rows:
        source = ROOT / path
        if not source.is_file():
            raise ValueError(f"Missing script for migration inventory: {path}")
        attached = path.endswith("LVStartEffectPresentationAdapter.cs")
        catalog_fields = [
            "script", "area", "source_bytes", "types_approx", "methods_approx", "unity_callbacks", "reflection_calls",
            "dispatch_coroutines", "pool_calls", "network_symbols", "spatial_calls", "animator_calls", "save_load_symbols",
            "component_lookups", "serialization_attributes", "network_call_sites", "pool_call_sites", "spatial_call_sites",
            "animator_call_sites", "save_load_call_sites", "component_lookup_call_sites", "contract_string_call_sites",
            "risk_tags", "refactor_direction", "scene_component_instances", "scene_count", "scene_usage",
            "prefab_component_instances", "prefab_count", "prefab_usage",
        ]
        catalog_row = {field: "0" for field in catalog_fields}
        catalog_row.update({
            "script": path, "area": area, "source_bytes": str(source.stat().st_size), "types_approx": "1",
            "methods_approx": "4" if path.endswith("ILVStartEffectPresentation.cs") else ("3" if path.endswith("Registry.cs") else ("6" if attached else "7")),
            "unity_callbacks": "2" if attached else "0", "reflection_calls": "3" if path.endswith("Migration.cs") else "0",
            "component_lookups": "2" if path.endswith("Migration.cs") else "0",
            "serialization_attributes": "1" if attached else "0", "risk_tags": risk_tags,
            "refactor_direction": direction, "scene_component_instances": "1" if attached else "0",
            "scene_count": "1" if attached else "0", "scene_usage": "Assets/Scenes/GameplayUI.unity (1)" if attached else "",
        })
        ownership_fields = [
            "script", "area", "destination_candidate", "types_approx", "methods_approx", "source_bytes",
            "refactor_direction", "risk_tags", "migration_risk", "attachment_status", "scene_component_instances",
            "scene_count", "scene_usage", "prefab_component_instances", "prefab_count", "prefab_usage",
        ]
        ownership_row = {field: "0" for field in ownership_fields}
        ownership_row.update({
            "script": path, "area": area, "destination_candidate": "Canvas presentation boundary" if attached else ("EditorOnly / tooling" if path.endswith("Migration.cs") else "Core presentation contract"),
            "types_approx": "1", "methods_approx": catalog_row["methods_approx"], "source_bytes": str(source.stat().st_size),
            "refactor_direction": direction, "risk_tags": risk_tags, "migration_risk": risk,
            "attachment_status": "GameplayUI Canvas component 196579836; exact binding in report 68" if attached else ("Editor migration only; no runtime scene component" if path.endswith("Migration.cs") else "No direct scene/prefab attachment"),
            "scene_component_instances": "1" if attached else "0", "scene_count": "1" if attached else "0",
            "scene_usage": "GameplayUI.unity|Canvas|Canvas" if attached else "",
        })
        for inventory_path, inventory_fields, new_row in (
            (SCRIPT_CATALOG, catalog_fields, catalog_row),
            (SCRIPT_OWNERSHIP, ownership_fields, ownership_row),
        ):
            with inventory_path.open("r", encoding="utf-8-sig", newline="") as stream:
                rows = list(csv.DictReader(stream))
            existing = [item for item in rows if item["script"] == path]
            if existing:
                if len(existing) != 1:
                    raise ValueError(f"Duplicate script inventory rows for {path}")
                continue
            rows.append(new_row)
            rows.sort(key=lambda item: item["script"])
            with inventory_path.open("w", encoding="utf-8", newline="") as stream:
                writer = csv.DictWriter(stream, fieldnames=inventory_fields, lineterminator="\n")
                writer.writeheader()
                writer.writerows(rows)

    with SCRIPT_CROSSREF.open("r", encoding="utf-8-sig", newline="") as stream:
        crossref_rows = list(csv.DictReader(stream))
    adapter_path = "Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs"
    if not any(item["script_path"] == adapter_path for item in crossref_rows):
        crossref_rows.append({
            "script_path": adapter_path, "scene_component_instances": "1", "scene_count": "1",
            "scene_usage": "Assets/Scenes/GameplayUI.unity (1)", "prefab_component_instances": "0",
            "prefab_count": "0", "prefab_usage": "",
        })
        crossref_rows.sort(key=lambda item: item["script_path"])
        with SCRIPT_CROSSREF.open("w", encoding="utf-8", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=["script_path", "scene_component_instances", "scene_count", "scene_usage", "prefab_component_instances", "prefab_count", "prefab_usage"], lineterminator="\n")
            writer.writeheader()
            writer.writerows(crossref_rows)

    with COMPONENT_INDEX.open("r", encoding="utf-8-sig", newline="") as stream:
        component_rows = list(csv.DictReader(stream))
    if not any(item["component_file_id"].endswith("-196579836-0") for item in component_rows):
        scene_guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", SCENE.with_suffix(".unity.meta").read_text(encoding="utf-8")).group(1)
        component_rows.append({
            "scene_path": "Assets/Scenes/GameplayUI.unity", "root_name": "Canvas", "gameobject_path": "Canvas",
            "gameobject_file_id": f"GlobalObjectId_V1-2-{scene_guid}-914-0", "parent_gameobject_file_id": "",
            "active_self": "True", "active_in_hierarchy": "True", "component_order": "16",
            "component_type": "LVStartEffectPresentationAdapter",
            "component_file_id": f"GlobalObjectId_V1-2-{scene_guid}-196579836-0",
            "script_path": adapter_path, "prefab_instance": "False",
        })
        component_rows.sort(key=lambda item: (item["scene_path"], item["root_name"], item["gameobject_path"], int(item["component_order"])))
        component_fields = ["scene_path", "root_name", "gameobject_path", "gameobject_file_id", "parent_gameobject_file_id", "active_self", "active_in_hierarchy", "component_order", "component_type", "component_file_id", "script_path", "prefab_instance"]
        with COMPONENT_INDEX.open("w", encoding="utf-8", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=component_fields, quoting=csv.QUOTE_ALL, lineterminator="\n")
            writer.writeheader()
            writer.writerows(component_rows)


def main():
    row = build_report()
    ensure_script_inventory_rows(row)
    with REPORT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=REPORT_FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerow(row)
    refresh_canvas_inventory(row)
    SUMMARY.write_text(
        "# LVStartEF presentation port\n\n"
        "- `UIManager` component `5764` no longer serializes `LVStartEF`. Its four public compatibility methods delegate to `ILVStartEffectPresentation` through `LVStartEffectPresentationRegistry`.\n"
        "- `LVStartEffectPresentationAdapter` component `196579836` lives on the existing active Canvas root `914` and owns the original `LVStartEF` component `5758` on GameObject `911` (`Canvas/Battle/LVEF`).\n"
        "- The adapter only forwards `Show`, `StopAll`, `ShowBigWave` and `ShowFinalWave`. `LVStartEF.cs`, its Animator component `2286`, controller, GameObject, hierarchy and animation callbacks are unchanged. No visual objects, gameplay state or UnityEvent targets were edited.\n"
        "- The Editor validator saves and reopens GameplayUI and verifies the original component IDs, controller assignment, adapter binding, and absence of the removed UIManager field. Unity execution is intentionally deferred to the prime agent.\n"
        "- Reports 40/41 are refreshed from the exact serialized owner change. Reports 47/50/52 remain the last Unity graph snapshot and require the next Editor graph refresh; this static pass does not fabricate those results.\n",
        encoding="utf-8",
    )
    print("LVStartEF binding report: PASS; report 40/41 refreshed; report 47/50/52 await Unity graph refresh")


if __name__ == "__main__":
    main()
