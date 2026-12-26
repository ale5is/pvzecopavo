#!/usr/bin/env python3
"""Deterministic, opt-in Unity YAML script-reference repair.

Default mode is read-only. Pass --apply only after reviewing the dry-run report.
Only exact m_Script and AnimationClip script-binding references are changed;
component anchors, curve data and serialized payloads remain intact.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
MAP_PATH = ROOT / "Tools" / "debugui-script-guid-map.json"
INVENTORY_PATH = ROOT / "Tools" / "debugui-script-remap-inventory.json"
LIGHT2D_GUID = "073797afb82c5a1438f328866b10b3f0"
OLD_LIGHT2D_GUID = "c88ab7b37c4f350242674d2efd621c19"
OLD_LIGHT2D_FILE_ID = "796348501"
SCRIPT_LINE = re.compile(r"(?m)^([ \t]*m_Script:[ \t]*\{fileID:[ \t]*)(-?\d+)(,[ \t]*guid:[ \t]*)([0-9a-fA-F]{32})(,[ \t]*type:[ \t]*\d+[ \t]*\})[ \t]*$")
ANIMATION_SCRIPT_LINE = re.compile(r"(?m)^([ \t]*script:[ \t]*\{fileID:[ \t]*)(-?\d+)(,[ \t]*guid:[ \t]*)([0-9a-fA-F]{32})(,[ \t]*type:[ \t]*\d+[ \t]*\})[ \t]*$")
BLOCKS = re.compile(r"(?m)^--- !u!114 &(-?\d+)(?: stripped)?\s*$")

LIGHT2D_TARGETS = {
    "Assets/GameObject/RhombusPortal.prefab": {"114336590748365959"},
    "Assets/GameObject/SquarePortal.prefab": {"114336590748365959"},
    "Assets/GameObject/Star.prefab": {"114044625135789424"},
    "Assets/GameObject/Zombie_jackson.prefab": {
        "114009931292380359", "114799762105739359"
    },
    "Assets/GameObject/Zombie_digger.prefab": {"114808113985169905"},
}

LIGHT2D_ANIMATION_TARGET_COUNTS = {
    "Assets/AnimationClip/Boom.anim": 6,
    "Assets/AnimationClip/Doom_Normal.anim": 2,
    "Assets/AnimationClip/EnergyBall.anim": 6,
    "Assets/AnimationClip/Fire.anim": 4,
    "Assets/AnimationClip/FirePeaDead.anim": 6,
    "Assets/AnimationClip/FirePeaShark.anim": 6,
    "Assets/AnimationClip/PlanternLgiht.anim": 6,
    "Assets/AnimationClip/Shark.anim": 6,
}

DEBUGUI_ANIMATION_TARGET_COUNTS = {
    "Assets/AnimationClip/BigWave.anim": 10,
    "Assets/AnimationClip/LastWave.anim": 2,
    "Assets/AnimationClip/LVStartEF.anim": 2,
    "Assets/AnimationClip/OverPanel.anim": 2,
}
DEBUGUI_ANIMATION_SOURCE = ("d3e719b59ab71ba3f6b398058c866280", "-765806418")


def load_mapping():
    data = json.loads(MAP_PATH.read_text(encoding="utf-8"))
    if data.get("schema_version") != 1:
        raise ValueError("Unsupported DebugUI mapping schema")
    result = {}
    for old_guid, entry in data["synthetic_guids"].items():
        for old_file_id, component in entry["components"].items():
            key = (old_guid.lower(), str(old_file_id))
            if key in result:
                raise ValueError(f"Duplicate synthetic mapping: {key}")
            result[key] = component["replacement_guid"].lower()
    return result


def load_expected_targets():
    data = json.loads(INVENTORY_PATH.read_text(encoding="utf-8"))
    if data.get("schema_version") != 1:
        raise ValueError("Unsupported DebugUI component inventory schema")
    result = {}
    for item in data["components"]:
        key = (item["asset"], str(item["component_file_id"]))
        if key in result:
            raise ValueError(f"Duplicate DebugUI component inventory entry: {key}")
        result[key] = item
    if len(result) != 195:
        raise ValueError(f"Expected 195 DebugUI inventory targets, found {len(result)}")
    mapping = load_mapping()
    for item in data["components"]:
        source_key = (item["synthetic_guid"], item["synthetic_script_file_id"])
        if mapping.get(source_key) != item["replacement_guid"]:
            raise ValueError(f"DebugUI inventory replacement does not match GUID map: {source_key}")
    return result


def transform_yaml(text: str, path: str, mapping: dict):
    """Return (updated_text, changed_component_ids, errors)."""
    blocks = list(BLOCKS.finditer(text))
    changed, errors, replacements = [], [], []
    expected_targets = load_expected_targets()
    expected_for_asset = {
        component_id: item
        for (asset, component_id), item in expected_targets.items()
        if asset == path
    }
    matched_expected = set()
    for index, match in enumerate(blocks):
        end = blocks[index + 1].start() if index + 1 < len(blocks) else len(text)
        block = text[match.end():end]
        component_id = match.group(1)
        script_match = SCRIPT_LINE.search(block)
        if not script_match:
            continue
        old_file_id, old_guid = script_match.group(2), script_match.group(4).lower()
        new_guid = mapping.get((old_guid, old_file_id))
        is_light_target = component_id in LIGHT2D_TARGETS.get(path, set())
        expected = expected_for_asset.get(component_id)
        if new_guid:
            if expected and (
                expected["synthetic_guid"] != old_guid or
                expected["synthetic_script_file_id"] != old_file_id or
                expected["replacement_guid"] != new_guid
            ):
                errors.append(f"{path}: DebugUI inventory/source mismatch on component {component_id}")
                continue
            replacement = (
                script_match.group(1) + "11500000" +
                script_match.group(3) + new_guid +
                script_match.group(5)
            )
            start = match.end() + script_match.start()
            finish = match.end() + script_match.end()
            replacements.append((start, finish, replacement))
            changed.append(component_id)
            if expected:
                matched_expected.add(component_id)
        elif expected and old_file_id == "11500000" and old_guid == expected["replacement_guid"]:
            # A previous --apply already migrated this component. Count it as
            # verified so dry-run and audit remain safe and repeatable.
            changed.append(component_id)
            matched_expected.add(component_id)
        elif expected:
            errors.append(
                f"{path}: expected DebugUI replacement {expected['replacement_guid']} "
                f"on component {component_id}, found fileID={old_file_id}, guid={old_guid}"
            )
        elif is_light_target:
            if old_guid == LIGHT2D_GUID and old_file_id == "11500000":
                changed.append(component_id)
            elif old_guid != OLD_LIGHT2D_GUID or old_file_id != OLD_LIGHT2D_FILE_ID:
                errors.append(
                    f"{path}: expected obsolete Light2D script on component {component_id}, "
                    f"found fileID={old_file_id}, guid={old_guid}"
                )
            else:
                replacement = (
                    script_match.group(1) + "11500000" +
                    script_match.group(3) + LIGHT2D_GUID +
                    script_match.group(5)
                )
                start = match.end() + script_match.start()
                finish = match.end() + script_match.end()
                replacements.append((start, finish, replacement))
                changed.append(component_id)
    missing_expected = set(expected_for_asset) - matched_expected
    for component_id in sorted(missing_expected):
        errors.append(f"{path}: expected DebugUI component {component_id} was not found")
    for start, finish, replacement in reversed(replacements):
        text = text[:start] + replacement + text[finish:]
    return text, changed, errors


def transform_animation_yaml(text: str, path: str, mapping: dict):
    """Remap exact obsolete Light2D and synthetic uGUI MonoScript curve bindings."""
    replacements, errors = [], []
    matched_light, matched_debug = 0, 0
    debugui_target_guid = mapping.get(DEBUGUI_ANIMATION_SOURCE)
    synthetic_debugui_guids = {old_guid for old_guid, _ in mapping}
    for match in ANIMATION_SCRIPT_LINE.finditer(text):
        file_id, guid = match.group(2), match.group(4).lower()
        if guid == LIGHT2D_GUID and file_id == "11500000":
            matched_light += 1
            continue
        if guid == debugui_target_guid and file_id == "11500000":
            matched_debug += 1
            continue
        if guid == OLD_LIGHT2D_GUID:
            if file_id != OLD_LIGHT2D_FILE_ID:
                errors.append(
                    f"{path}: unexpected obsolete Light2D animation binding fileID={file_id}"
                )
                continue
            replacement_file_id, replacement_guid = "11500000", LIGHT2D_GUID
            matched_light += 1
        elif (guid, file_id) == DEBUGUI_ANIMATION_SOURCE:
            replacement_file_id, replacement_guid = "11500000", mapping[(guid, file_id)]
            matched_debug += 1
        elif guid in synthetic_debugui_guids:
            errors.append(
                f"{path}: unexpected synthetic DebugUI animation binding fileID={file_id}, guid={guid}"
            )
            continue
        else:
            continue
        replacement = (
            match.group(1) + replacement_file_id + match.group(3) + replacement_guid + match.group(5)
        )
        replacements.append((match.start(), match.end(), replacement))

    expected_light = LIGHT2D_ANIMATION_TARGET_COUNTS.get(path, 0)
    expected_debug = DEBUGUI_ANIMATION_TARGET_COUNTS.get(path, 0)
    if matched_light != expected_light:
        errors.append(
            f"{path}: expected {expected_light} Light2D animation bindings, found {matched_light}"
        )
    if matched_debug != expected_debug:
        errors.append(
            f"{path}: expected {expected_debug} DebugUI animation bindings, found {matched_debug}"
        )
    for start, finish, replacement in reversed(replacements):
        text = text[:start] + replacement + text[finish:]
    return text, matched_light, matched_debug, errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true", help="write changes; default is dry-run")
    args = parser.parse_args()
    mapping = load_mapping()
    load_expected_targets()
    candidates = set()
    candidates.update(p for p in ASSETS.glob("GameObject/DebugUI*.prefab"))
    candidates.update({
        ASSETS / "Resources" / "DebugUICanvas.prefab",
        ASSETS / "Resources" / "DebugUIPersistentCanvas.prefab",
    })
    candidates.update(ROOT / path for path in LIGHT2D_TARGETS)

    total_debug, total_light, total_light_animation, total_debug_animation, errors, changed_files = 0, 0, 0, 0, [], []
    for file_path in sorted(candidates):
        if not file_path.is_file():
            errors.append(f"Required prefab missing: {file_path.relative_to(ROOT)}")
            continue
        rel = file_path.relative_to(ROOT).as_posix()
        before = file_path.read_text(encoding="utf-8")
        after, changed, file_errors = transform_yaml(before, rel, mapping)
        errors.extend(file_errors)
        debug_count = sum(
            1 for component_id in changed
            if component_id not in LIGHT2D_TARGETS.get(rel, set())
        )
        light_count = len(changed) - debug_count
        total_debug += debug_count
        total_light += light_count
        if after != before:
            changed_files.append((file_path, after))
        print(f"{rel}: {len(changed)} component references matched")
    for file_path in sorted((ASSETS / "AnimationClip").glob("*.anim")):
        rel = file_path.relative_to(ROOT).as_posix()
        before = file_path.read_text(encoding="utf-8")
        after, matched_light, matched_debug, animation_errors = transform_animation_yaml(before, rel, mapping)
        errors.extend(animation_errors)
        total_light_animation += matched_light
        total_debug_animation += matched_debug
        if after != before:
            changed_files.append((file_path, after))
    expected_debug = sum(
        item["count"]
        for entry in json.loads(MAP_PATH.read_text(encoding="utf-8"))["synthetic_guids"].values()
        for item in entry["components"].values()
    )
    if total_debug != expected_debug:
        errors.append(f"DebugUI count mismatch: expected {expected_debug}, found {total_debug}")
    if total_light != 6:
        errors.append(f"Light2D count mismatch: expected 6, found {total_light}")
    expected_light_animation = sum(LIGHT2D_ANIMATION_TARGET_COUNTS.values())
    expected_debug_animation = sum(DEBUGUI_ANIMATION_TARGET_COUNTS.values())
    if total_light_animation != expected_light_animation:
        errors.append(
            f"Light2D animation binding count mismatch: expected {expected_light_animation}, found {total_light_animation}"
        )
    if total_debug_animation != expected_debug_animation:
        errors.append(
            f"DebugUI animation binding count mismatch: expected {expected_debug_animation}, found {total_debug_animation}"
        )
    print(
        f"\nSummary: DebugUI={total_debug}/{expected_debug}, "
        f"Light2D={total_light}/6, DebugUI animation bindings="
        f"{total_debug_animation}/{expected_debug_animation}, Light2D animation bindings="
        f"{total_light_animation}/{expected_light_animation}"
    )
    if errors:
        for error in errors:
            print("ERROR:", error, file=sys.stderr)
        return 2
    if not args.apply:
        print(f"DRY RUN: {len(changed_files)} asset files would be updated; no files written.")
        return 0
    for file_path, content in changed_files:
        file_path.write_text(content, encoding="utf-8", newline="")
    print(f"APPLIED: updated {len(changed_files)} asset files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
