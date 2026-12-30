#!/usr/bin/env python3
"""Export the exact scene ownership boundary between world effect state and HUD icons."""

import csv
from pathlib import Path
import re
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from skymanager_source import read_sky_manager_source


ROOT = Path(__file__).resolve().parents[1]
GRAPH = ROOT / "AuditReports/42-scene-reference-graph.csv"
OUTPUT = ROOT / "AuditReports/60-global-effect-state-service-ownership.csv"
FIELDS = [
    "scene_path", "owner", "owner_component_type", "owner_component_file_id", "owner_gameobject_path",
    "relationship", "target_component_type", "target_component_file_id", "target_gameobject_path", "contract_or_evidence",
]
HUD_SCENE = "Assets/Scenes/GameplayUI.unity"
MANAGERS_SCENE = "Assets/Scenes/GameplayWorld.unity"


def local_id(global_id):
    match = re.search(r"-(\d+)-0$", global_id or "")
    return match.group(1) if match else ""


def component_owner(rows, component_type, scene_path=None):
    matches = [
        row for row in rows
        if row["source_component_type"] == component_type and row["property_path"] == "m_GameObject"
        and (scene_path is None or row["scene_path"] == scene_path)
    ]
    if len(matches) != 1:
        raise ValueError("Expected exactly one scene-owned %s component; found %d" % (component_type, len(matches)))
    row = matches[0]
    return {
        "component_type": component_type,
        "component_id": local_id(row["source_component_file_id"]),
        "gameobject_path": row["source_gameobject_path"],
        "gameobject_id": local_id(row["source_gameobject_file_id"]),
    }


def build_report(graph_rows):
    rows = graph_rows
    service = component_owner(rows, "GlobalEffectStateService", MANAGERS_SCENE)
    presenter = component_owner(rows, "GobalEffManager", HUD_SCENE)
    view = component_owner(rows, "GlobalEffectViewAdapter", HUD_SCENE)
    sky = component_owner(rows, "SkyManager", MANAGERS_SCENE)
    adapter = component_owner(rows, "SkyManagerGameplayPortsAdapter", HUD_SCENE)

    if service["gameobject_path"] != "GlobalEffectStateService":
        raise ValueError("GlobalEffectStateService must own its independent GameplayWorld root")
    if presenter["gameobject_path"] != "Canvas/Battle/EffPanel" or presenter["component_id"] != "5086":
        raise ValueError("GobalEffManager presenter identity or hierarchy changed")
    if view["gameobject_path"] != presenter["gameobject_path"] or view["component_id"] != "196579864":
        raise ValueError("GlobalEffectViewAdapter must remain on the original EffPanel GameObject")
    if adapter["gameobject_path"] != "Canvas" or adapter["component_id"] != "196579830":
        raise ValueError("SkyManager PvP adapter identity or hierarchy changed")

    image_refs = [
        row for row in rows
        if row["scene_path"] == HUD_SCENE and row["source_component_type"] == "GlobalEffectViewAdapter"
        and re.fullmatch(r"effImages\.Array\.data\[\d+\]", row["property_path"])
    ]
    image_refs.sort(key=lambda row: int(re.search(r"\[(\d+)\]", row["property_path"]).group(1)))
    if len(image_refs) != 6 or any(row["target_type"] != "UnityEngine.UI.Image" for row in image_refs):
        raise ValueError("Expected the six original GlobalEffectViewAdapter.effImages Image references")
    if [int(re.search(r"\[(\d+)\]", row["property_path"]).group(1)) for row in image_refs] != list(range(6)):
        raise ValueError("GlobalEffectViewAdapter.effImages indices are not contiguous 0..5")
    if any(row["source_component_type"] == "GobalEffManager" and row["property_path"].startswith("EffImages") for row in rows):
        raise ValueError("GobalEffManager still serializes its icon Image references")

    if any(row["source_component_type"] == "SkyManagerGameplayPortsAdapter" and row["property_path"] == "globalEffectManager" for row in rows):
        raise ValueError("Canvas adapter still has a serialized global effect reference")

    service_source = (ROOT / "Assets/Scripts/00_Core/GlobalEffectStateService.cs").read_text(encoding="utf-8")
    presenter_source = (ROOT / "Assets/Scripts/00_Core/GobalEffManager.cs").read_text(encoding="utf-8")
    view_source = (ROOT / "Assets/Scripts/00_Core/GlobalEffectViewAdapter.cs").read_text(encoding="utf-8")
    sky_source = read_sky_manager_source(ROOT)
    adapter_source = (ROOT / "Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs").read_text(encoding="utf-8")
    if "UnityEngine.UI" in service_source or "Canvas" in service_source:
        raise ValueError("World effect state service has a presentation dependency")
    if any(token in service_source for token in ("CameraControl.Instance", "MapManager.Instance", "PlantManager.Instance", "ZombieManager.Instance")):
        raise ValueError("World effect state service still reaches world owners through static singletons")
    if "[SerializeField] private PlantManager plantManager" not in service_source or "[SerializeField] private ZombieManager zombieManager" not in service_source:
        raise ValueError("World effect state service must expose its plant/zombie consequences as Inspector dependencies")
    if "GlobalEffectStateRegistry.StateChanged" not in presenter_source:
        raise ValueError("EffPanel presenter is not subscribed to the state-change event")
    if "IGlobalEffectView" not in view_source or "[SerializeField] private List<Image> effImages" not in view_source:
        raise ValueError("GlobalEffectViewAdapter does not own its six serialized Image slots")
    if "GlobalEffectStateRegistry.RefreshFromWeather(this)" not in sky_source:
        raise ValueError("SkyManager does not refresh the world state registry directly")
    if "GobalEffManager" in adapter_source or "globalEffectManager" in adapter_source:
        raise ValueError("Canvas PvP adapter still depends on the effect presenter")

    output = []

    def add(owner, owner_type, owner_id, owner_path, relationship, target_type, target_id, target_path, evidence, scene_path):
        output.append({
            "scene_path": scene_path,
            "owner": owner,
            "owner_component_type": owner_type,
            "owner_component_file_id": owner_id,
            "owner_gameobject_path": owner_path,
            "relationship": relationship,
            "target_component_type": target_type,
            "target_component_file_id": target_id,
            "target_gameobject_path": target_path,
            "contract_or_evidence": evidence,
        })

    add("GlobalEffectStateService", service["component_type"], service["component_id"], service["gameobject_path"],
        "owns-active-world-effect-state-and-rules", "IGlobalEffectState + IGlobalEffectStateUpdater", "", "",
        "Serialized activeEffects; weather thresholds; plant/zombie speed reset", MANAGERS_SCENE)
    for property_path, target_type in (("plantManager", "PlantManager"), ("zombieManager", "ZombieManager")):
        matches = [
            row for row in rows
            if row["source_component_type"] == "GlobalEffectStateService" and row["property_path"] == property_path
        ]
        expected_path = "Managers/" + target_type
        if len(matches) != 1 or matches[0]["target_type"] != target_type or matches[0]["target_gameobject_path"] != expected_path:
            raise ValueError("GlobalEffectStateService.%s must reference the individually owned %s at %s" % (property_path, target_type, expected_path))
        target = matches[0]
        add("GlobalEffectStateService", service["component_type"], service["component_id"], service["gameobject_path"],
            "serializes-manager-dependency", target_type, local_id(target["target_component_file_id"]),
            target["target_gameobject_path"], property_path, MANAGERS_SCENE)
    add("Canvas/Battle/EffPanel", presenter["component_type"], presenter["component_id"], presenter["gameobject_path"],
        "subscribes-to-state-change-event", "GlobalEffectStateRegistry.StateChanged", "", "",
        "Event-driven presentation; no serialized state-service reference", HUD_SCENE)
    add("Canvas/Battle/EffPanel", view["component_type"], view["component_id"], view["gameobject_path"],
        "same-object-view-adapter-for", presenter["component_type"], presenter["component_id"], presenter["gameobject_path"],
        "IGlobalEffectView; serialized icon ownership removed from controller", HUD_SCENE)
    for row in image_refs:
        add("Canvas/Battle/EffPanel", view["component_type"], view["component_id"], view["gameobject_path"],
            "serializes-icon-image", row["target_type"], local_id(row["target_component_file_id"]), row["target_gameobject_path"],
            row["property_path"], HUD_SCENE)
    add("Managers", sky["component_type"], sky["component_id"], sky["gameobject_path"],
        "refreshes-world-effect-state", "GlobalEffectStateRegistry", "", "",
        "SkyManager.RefreshGlobalEffects -> RefreshFromWeather(this); no Canvas effect port", MANAGERS_SCENE)
    add("Canvas", adapter["component_type"], adapter["component_id"], adapter["gameobject_path"],
        "retains-pvp-only-boundary", "PvPSelector", "6292", "Canvas/PvPSelector",
        "IPvpTeamResolver; globalEffectManager removed", HUD_SCENE)

    consumer_count = 0
    for folder in (ROOT / "Assets/Scripts/01_Gameplay/Plants", ROOT / "Assets/Scripts/01_Gameplay/Zombies"):
        for path in sorted(folder.rglob("*.cs")):
            source = path.read_text(encoding="utf-8-sig", errors="replace")
            calls = source.count("GlobalEffectStateRegistry.IsActive(")
            if calls:
                consumer_count += calls
                add(path.relative_to(ROOT).as_posix(), "Gameplay consumer", "", path.parent.name,
                    "queries-active-effect-state", "IGlobalEffectState", service["component_id"], "GlobalEffectStateService",
                    "GlobalEffectStateRegistry.IsActive; %d callsite(s)" % calls, MANAGERS_SCENE)
    if consumer_count != 6:
        raise ValueError("Expected six plant/zombie state queries; found %d" % consumer_count)

    return output


def main():
    with GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
        graph = list(csv.DictReader(stream))
    if not graph:
        raise SystemExit("Exact scene reference graph is missing or empty")
    rows = build_report(graph)
    with OUTPUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
    print("Global effect state ownership records:", len(rows))


if __name__ == "__main__":
    main()
