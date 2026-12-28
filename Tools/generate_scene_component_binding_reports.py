#!/usr/bin/env python3
"""Build exact serialized binding inventories for Managers, GameManager and Canvas-owned ChooseSave."""

import csv
from collections import defaultdict
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[1]
REPORTS = ROOT / "AuditReports"
SCENE_GRAPH = REPORTS / "42-scene-reference-graph.csv"
SCENE_PATH = ROOT / "Assets/Scenes/GameplayUI.unity"
SCRIPT_EDGES = REPORTS / "18-script-dependency-edges.csv"
MANAGER_SCRIPTS = {
    "PlayerManager", "PlantManager", "ZombieManager", "LVManager", "LV",
    "SkyManager", "NormalSprite", "LvItemManager", "GlobalEffectStateService",
}
# These manager types were split into named partial files. Include their
# method-level dependencies while excluding the LV content-definition files.
MANAGER_PARTIAL_TYPES = {"LVManager", "SkyManager", "ZombieManager", "PlayerManager"}
FIELDS = [
    "source_scene", "source_root", "source_gameobject_path", "source_gameobject_file_id",
    "source_component_type", "source_component_file_id", "source_component_local_file_id",
    "source_script_path", "property_path", "target_kind", "target_name", "target_type",
    "target_scene_path", "target_root", "target_gameobject_path", "target_gameobject_file_id",
    "target_component_file_id", "target_asset_path", "target_asset_guid", "target_local_file_id",
    "migration_boundary",
]
CODE_FIELDS = ["source_script", "target_script", "relationship", "symbol", "occurrences", "source_lines"]


def read_csv(path):
    with path.open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def write_csv(path, fields, rows):
    with path.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fields, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def local_file_id(global_object_id):
    match = re.search(r"-(\d+)-0$", global_object_id or "")
    return match.group(1) if match else ""


def scene_component_owner(scene_text, component_file_id):
    component = re.search(
        rf"(?ms)^--- !u!114 &{re.escape(str(component_file_id))}\nMonoBehaviour:\n(.*?)(?=^--- !u!|\Z)",
        scene_text,
    )
    if not component:
        raise ValueError(f"Scene component {component_file_id} is missing.")
    owner = re.search(r"(?m)^  m_GameObject: \{fileID: (\d+)\}$", component.group(1))
    if not owner:
        raise ValueError(f"Scene component {component_file_id} has no GameObject owner.")
    owner_id = owner.group(1)
    game_object = re.search(
        rf"(?ms)^--- !u!1 &{re.escape(owner_id)}\nGameObject:\n(.*?)(?=^--- !u!|\Z)",
        scene_text,
    )
    if not game_object:
        raise ValueError(f"Scene GameObject {owner_id} for component {component_file_id} is missing.")
    name = re.search(r"(?m)^  m_Name: (.+)$", game_object.group(1))
    if not name:
        raise ValueError(f"Scene GameObject {owner_id} has no name.")
    return owner_id, name.group(1).strip()


def target_root(path):
    return path.split("/", 1)[0] if path else ""


def migration_boundary(row):
    if row["target_kind"] == "asset":
        return "CONTENT_ASSET: preserve asset GUID and local fileID; do not copy assets into a scene"
    root = row["target_root"]
    if root == "Canvas":
        return "PRESENTATION_PORT: replace serialized view reference with a scene/session presentation contract"
    if root in {"MultiplayerScene", "ServerOnlineHost", "ServerOnlineClient", "ServerOnlineManager"}:
        return "MULTIPLAYER_PORT: separate network authority/session lifecycle from world simulation"
    if root == "GameManager":
        return "CORE_APPLICATION_PORT: depend on profile/session API, not the persistent MonoBehaviour"
    if root == "AudioManager":
        return "AUDIO_PORT: depend on audio commands/events, not a scene component"
    if root in {"Main Camera", "GobalLight", "Lightning"}:
        return "WORLD_PRESENTATION_PORT: isolate camera, lighting and weather presentation"
    if root in {"Managers", "MapManager"}:
        return "WORLD_DOMAIN_PORT: separate level, map, registry and item ownership"
    return "EXACT_SCENE_BINDING: resolve component fileID and lifecycle before moving"


def build_scene_bindings(graph_rows, scene_text=None):
    if scene_text is None:
        scene_text = SCENE_PATH.read_text(encoding="utf-8")
    choose_save_owner = scene_component_owner(scene_text, 1776070183)
    if choose_save_owner != ("914", "Canvas"):
        raise ValueError(f"ChooseSave scene owner changed unexpectedly: {choose_save_owner}")
    choose_save_adapter_owner = scene_component_owner(scene_text, 196579841)
    if choose_save_adapter_owner != choose_save_owner:
        raise ValueError(f"ChooseSave presentation adapter owner changed unexpectedly: {choose_save_adapter_owner}")
    result = []
    for row in graph_rows:
        if row["source_component_type"] == "SkyManager" and row["property_path"] in {"lv", "lvManager"}:
            # These same-root dependencies are now resolved from the LV singletons.
            # Ignore stale Editor graph rows until the next Unity inventory refresh.
            continue
        if row["source_root"] == "Managers" and row["scene_path"] != "Assets/Scenes/GameplayWorld.unity":
            continue
        if row["source_root"] == "GameManager" and row["scene_path"] != "Assets/Scenes/Boot.unity":
            continue
        if row["source_component_type"] == "ChooseSavePresentationAdapter" and row["scene_path"] != "Assets/Scenes/GameplayUI.unity":
            continue
        if row["source_root"] not in {"Managers", "GameManager"} and row["source_component_type"] != "ChooseSavePresentationAdapter":
            continue
        if row["property_path"] in {"m_GameObject", "m_Script", "m_Father"}:
            continue
        if row["property_path"].startswith("m_Children.Array.data["):
            continue
        target_path = row["target_gameobject_path"]
        source_root = row["source_root"]
        source_path = row["source_gameobject_path"]
        source_gameobject_id = local_file_id(row["source_gameobject_file_id"])
        if row["source_component_type"] == "ChooseSavePresentationAdapter":
            source_gameobject_id, source_root = choose_save_adapter_owner
            source_path = choose_save_owner[1]
        result.append({
            "source_scene": row["scene_path"],
            "source_root": source_root,
            "source_gameobject_path": source_path,
            "source_gameobject_file_id": source_gameobject_id,
            "source_component_type": row["source_component_type"],
            "source_component_file_id": row["source_component_file_id"],
            "source_component_local_file_id": local_file_id(row["source_component_file_id"]),
            "source_script_path": row["source_script_path"],
            "property_path": row["property_path"],
            "target_kind": row["target_kind"],
            "target_name": row["target_name"],
            "target_type": row["target_type"],
            "target_scene_path": row["target_scene_path"],
            "target_root": target_root(target_path),
            "target_gameobject_path": target_path,
            "target_gameobject_file_id": local_file_id(row["target_gameobject_file_id"]),
            "target_component_file_id": row["target_component_file_id"],
            "target_asset_path": row["target_asset_path"],
            "target_asset_guid": row["target_asset_guid"],
            "target_local_file_id": row["target_local_file_id"],
            "migration_boundary": migration_boundary({**row, "target_root": target_root(target_path)}),
        })
    return sorted(result, key=lambda row: (
        row["source_root"], row["source_component_type"], row["source_component_local_file_id"],
        row["property_path"], row["target_gameobject_file_id"], row["target_asset_path"],
    ))


def build_code_edges(rows):
    result = [row for row in rows if manager_type_for_source(row["source_script"])]
    return sorted(result, key=lambda row: (
        row["source_script"], row["target_script"], row["relationship"], row["symbol"], row["source_lines"]
    ))


def manager_type_for_source(source_script):
    stem = Path(source_script).stem
    if stem in MANAGER_SCRIPTS:
        return stem
    for manager_type in MANAGER_PARTIAL_TYPES:
        if stem.startswith(manager_type + "."):
            return manager_type
    return ""


def main():
    graph = read_csv(SCENE_GRAPH)
    code_edges = read_csv(SCRIPT_EDGES)
    if not graph or not code_edges:
        raise SystemExit("Required exact scene graph or script dependency index is missing/empty.")
    bindings = build_scene_bindings(graph)
    dependencies = build_code_edges(code_edges)
    manager = [row for row in bindings if row["source_root"] == "Managers"]
    game_manager = [row for row in bindings if row["source_root"] == "GameManager"]
    choose_save = [row for row in bindings if row["source_component_type"] == "ChooseSavePresentationAdapter"]
    write_csv(REPORTS / "50-manager-component-binding-inventory.csv", FIELDS, manager)
    write_csv(REPORTS / "51-persistent-game-manager-binding-inventory.csv", FIELDS, game_manager)
    write_csv(REPORTS / "52-manager-script-dependency-edges.csv", CODE_FIELDS, dependencies)
    write_csv(REPORTS / "56-choose-save-presentation-bindings.csv", FIELDS, choose_save)
    print("Managers exact serialized bindings:", len(manager))
    print("Persistent GameManager exact serialized bindings:", len(game_manager))
    print("Canvas-owned ChooseSave presentation bindings:", len(choose_save))
    print("Nine manager components code dependency edges:", len(dependencies))


if __name__ == "__main__":
    main()
