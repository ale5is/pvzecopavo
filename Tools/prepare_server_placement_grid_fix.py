#!/usr/bin/env python3
"""Prepare (without applying) strict server-side map/grid resolution for plant/zombie placement."""
from __future__ import annotations
from map_manager_source import read_map_manager_source

import argparse
import difflib
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
MAP_MANAGER = ROOT / "Assets/Scripts/01_Gameplay/World/MapManager.cs"
MAP_BASE = ROOT / "Assets/Scripts/01_Gameplay/World/MapBase.cs"

HELPER = """    private static bool TryResolveServerPlacementGrid(
        Vector2 requestedPosition,
        out Grid grid)
    {
        grid = null;

        if (!IsFinitePosition(requestedPosition) ||
            MapManager.Instance == null)
        {
            return false;
        }

        MapBase map =
            MapManager.Instance.GetCurrMap(requestedPosition);

        if (map == null ||
            map.GridList == null ||
            map.GridList.Count == 0)
        {
            return false;
        }

        Grid resolved =
            MapManager.Instance.GetGridByWorldPos(
                map,
                requestedPosition);

        if (resolved == null ||
            !map.GridList.Contains(resolved))
        {
            return false;
        }

        grid = resolved;
        return true;
    }

"""


def matching_brace(source: str, opening: int) -> int:
    depth = 0
    quote = None
    escaped = False
    line_comment = False
    block_comment = False
    i = opening
    while i < len(source):
        ch = source[i]
        nxt = source[i + 1] if i + 1 < len(source) else ""
        if line_comment:
            if ch == "\n":
                line_comment = False
        elif block_comment:
            if ch == "*" and nxt == "/":
                block_comment = False
                i += 1
        elif quote:
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == quote:
                quote = None
        elif ch == "/" and nxt == "/":
            line_comment = True
            i += 1
        elif ch == "/" and nxt == "*":
            block_comment = True
            i += 1
        elif ch in ("'", '"'):
            quote = ch
        elif ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return i
        i += 1
    raise ValueError("Unbalanced C# braces")


def method_span(source: str, signature: str) -> tuple[int, int]:
    if source.count(signature) != 1:
        raise ValueError(f"Expected exactly one method signature {signature!r}")
    start = source.index(signature)
    opening = source.find("{", start)
    if opening < 0:
        raise ValueError(f"Method {signature!r} has no body")
    return start, matching_brace(source, opening) + 1


def method_body(source: str, signature: str) -> str:
    start, end = method_span(source, signature)
    return source[start:end]


def replace_in_method(
    source: str,
    signature: str,
    pattern: re.Pattern[str],
    replacement,
) -> tuple[str, int]:
    start, end = method_span(source, signature)
    body = source[start:end]
    updated, count = pattern.subn(replacement, body)
    return source[:start] + updated + source[end:], count


def validate_map_contract(map_manager: str, map_base: str) -> None:
    if "public MapBase GetCurrMap(Vector3 pos)" not in map_manager:
        raise ValueError("MapManager.GetCurrMap(Vector3) signature changed")
    if "public Grid GetGridByWorldPos(MapBase map, Vector2 worldPos)" not in map_manager:
        raise ValueError("MapManager map-specific grid overload changed")
    if "public abstract List<Grid> GridList { get; }" not in map_base:
        raise ValueError("MapBase.GridList contract changed")


def transform(server_source: str) -> str:
    if "TryResolveServerPlacementGrid(" in server_source:
        validate_transformed(server_source)
        return server_source

    plant_pattern = re.compile(
        r"(?P<indent>^[ \t]*)var plant\s*=\s*PlantManager\.Instance\.GetNewPlant\(\s*"
        r"spawn\.plantType\s*\);\s*"
        r"var grid\s*=\s*MapManager\.Instance\.GetGridByWorldPos\(\s*"
        r"spawn\.GridPos\s*\);\s*"
        r"if \(plant == null\)\s*return;\s*"
        r"if \(grid == null\)\s*\{\s*Destroy\(plant\.gameObject\);\s*return;\s*\}",
        re.M | re.S,
    )
    zombie_pattern = re.compile(
        r"(?P<indent>^[ \t]*)var zombie\s*=\s*ZombieManager\.Instance\.GetNewZombie\(\s*"
        r"spawn\.Type\s*\);\s*"
        r"var grid\s*=\s*MapManager\.Instance\.GetGridByWorldPos\(\s*"
        r"spawn\.GridPos\s*\);\s*"
        r"if \(zombie == null\)\s*return;\s*"
        r"if \(grid == null\)\s*\{\s*Destroy\(zombie\.gameObject\);\s*return;\s*\}",
        re.M | re.S,
    )

    def replace_placement(match: re.Match[str], variable: str, create: str) -> str:
        indent = match.group("indent")
        unit = "\t" if "\t" in indent else "    "
        inner = indent + unit
        return (
            f"{indent}if (!TryResolveServerPlacementGrid(\n"
            f"{inner}spawn.GridPos,\n"
            f"{inner}out Grid grid))\n"
            f"{indent}{{\n"
            f"{inner}Debug.LogWarning(\n"
            f'{inner}{unit}"[OnlineNetworkServer] Rejected placement outside a map.");\n'
            f"{inner}return;\n"
            f"{indent}}}\n\n"
            f"{indent}var {variable} =\n"
            f"{create}\n\n"
            f"{indent}if ({variable} == null)\n"
            f"{inner}return;"
        )

    plant_create = (
        "            PlantManager.Instance.GetNewPlant(\n"
        "                spawn.plantType);"
    )
    zombie_create = (
        "            ZombieManager.Instance.GetNewZombie(\n"
        "                spawn.Type);"
    )

    server, plant_count = replace_in_method(
        server_source,
        "private void PlacePlant(",
        plant_pattern,
        lambda m: replace_placement(m, "plant", plant_create),
    )
    if plant_count != 1:
        raise ValueError(f"Expected one PlacePlant nearest-grid block, found {plant_count}")

    server, zombie_count = replace_in_method(
        server,
        "private void PlaceZombie(",
        zombie_pattern,
        lambda m: replace_placement(m, "zombie", zombie_create),
    )
    if zombie_count != 1:
        raise ValueError(f"Expected one PlaceZombie nearest-grid block, found {zombie_count}")

    place_plant_start = server.rfind("\n", 0, server.index("private void PlacePlant(")) + 1
    server = server[:place_plant_start] + HELPER + server[place_plant_start:]
    return server


def validate_transformed(server: str) -> None:
    helper = method_body(server, "private static bool TryResolveServerPlacementGrid(")
    for required in (
        "IsFinitePosition(requestedPosition)",
        "MapManager.Instance.GetCurrMap(requestedPosition)",
        "map.GridList == null",
        "MapManager.Instance.GetGridByWorldPos(",
        "!map.GridList.Contains(resolved)",
        "grid = resolved;",
        "return true;",
    ):
        if required not in helper:
            raise ValueError(f"Grid resolver is missing required guard: {required}")

    for signature, variable, create_marker in (
        ("private void PlacePlant(", "plant", "PlantManager.Instance.GetNewPlant("),
        ("private void PlaceZombie(", "zombie", "ZombieManager.Instance.GetNewZombie("),
    ):
        body = method_body(server, signature)
        resolve_at = body.find("TryResolveServerPlacementGrid(")
        create_at = body.find(create_marker)
        if resolve_at < 0 or create_at < 0 or resolve_at > create_at:
            raise ValueError(f"{signature} must resolve map/grid before creating {variable}")
        if "MapManager.Instance.GetGridByWorldPos(\n" in body:
            raise ValueError(f"{signature} still uses nearest-map grid resolution")
        if "ReversePvP(" not in body or body.find("ReversePvP(") > resolve_at:
            raise ValueError(f"{signature} must preserve ReversePvP before map resolution")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--write", action="store_true", help="print the proposed unified patch")
    args = parser.parse_args()
    try:
        server = SERVER.read_text(encoding="utf-8")
        map_manager = read_map_manager_source(ROOT)
        map_base = MAP_BASE.read_text(encoding="utf-8")
        validate_map_contract(map_manager, map_base)
        updated = transform(server)
        validate_transformed(updated)
    except (OSError, ValueError) as exc:
        print(f"Server placement-grid contract validation failed: {exc}", file=sys.stderr)
        return 1

    patch = "".join(
        difflib.unified_diff(
            server.splitlines(keepends=True),
            updated.splitlines(keepends=True),
            fromfile="a/Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs",
            tofile="b/Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs",
        )
    )
    if not patch:
        print("Plant/zombie server placement-grid patch is already present; no replacement needed.")
        return 0
    if args.write:
        sys.stdout.write(patch)
    else:
        print("Plant/zombie server map-boundary patch validated; exact diff available with --write.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
