#!/usr/bin/env python3
"""Prepare (but do not apply) the FrozenEvolution PlantSpawn receiver fix.

The audit branch must remain read-only with respect to gameplay assets. This
tool validates the producer/consumer contract and prints a minimal unified
patch for OnlineNetworkClient.GameplayMessages.cs. It never writes under Assets.
"""
from __future__ import annotations

import argparse
import difflib
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CLIENT = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.GameplayMessages.cs"
PLANT_BASE = ROOT / "Assets/Scripts/01_Gameplay/Plants/PlantBase.cs"
SEED_BANK = ROOT / "Assets/Scripts/05_UI/SeedBank.Placement.cs"
PLANT_PLACEMENT_SERVICE = ROOT / "Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs"
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"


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


def method_body(source: str, signature: str) -> str:
    if source.count(signature) != 1:
        raise ValueError(f"Expected one method signature {signature!r}")
    start = source.index(signature)
    opening = source.find("{", start)
    if opening < 0:
        raise ValueError(f"Method {signature!r} has no body")
    closing = matching_brace(source, opening)
    return source[start:closing + 1]


def validate_producer_and_authority(
    plant_base_source: str,
    seed_bank_source: str,
    placement_service_source: str,
    client_source: str,
    server_source: str,
) -> None:
    frozen = method_body(plant_base_source, "public void Frozen(")
    legacy_replace = "SeedBank.Instance.ReplacePlant(this, FrozenEvolution);" in frozen
    result_replace = (
        (
            "SeedBank.Instance.TryReplacePlant(" in frozen or
            "PlantPlacementService.TryReplacePlant(" in frozen
        ) and
        "FrozenEvolution" in frozen and
        (
            "result != SeedBank.PlantReplaceResult.NotStarted" in frozen or
            "result != PlantPlacementService.PlantReplaceResult.NotStarted" in frozen
        )
    )
    if not (legacy_replace or result_replace):
        raise ValueError("FrozenEvolution producer no longer calls SeedBank.ReplacePlant")

    replace_plant = method_body(seed_bank_source, "public void ReplacePlant(")
    result_api = "public PlantReplaceResult TryReplacePlant(" in seed_bank_source
    if not result_api or "TryReplacePlant(plant, type);" not in replace_plant:
        raise ValueError("SeedBank replacement compatibility facade is missing")
    replacement_transaction = method_body(
        placement_service_source,
        "public static PlantReplaceResult TryReplacePlant(",
    )
    if not re.search(
        r"TryPlacePlant\s*\(\s*newPlant\s*,\s*currentGrid\s*,\s*-2\s*,\s*3\s*,\s*newPlant\.PlacePlayer\s*,\s*placementContext\s*\)",
        replacement_transaction,
        re.S,
    ):
        raise ValueError("PlantPlacementService replacement no longer uses SPcode=3 with NeedSun=-2")

    plant_confirm = method_body(placement_service_source, "public static bool TryPlacePlant(")
    if "spCode != 3" not in plant_confirm or not re.search(
        r"if\s*\(needSun\s*==\s*-2\)\s*needSun\s*=\s*0\s*;",
        plant_confirm,
    ):
        raise ValueError("PlantConfirm no longer preserves the SPcode=3/no-cost contract")

    process_spawn = method_body(client_source, "private void ProcessSpawn(")
    if "plant.SPcode == 2" not in process_spawn or "obj.InitForCreate(" not in process_spawn:
        raise ValueError("The existing Imitater SPcode=2 client path changed unexpectedly")

    server_place = method_body(server_source, "private void PlacePlant(")
    if not re.search(
        r"spawn\.SPcode\s*!=\s*0\s*&&\s*spawn\.SPcode\s*!=\s*2",
        server_place,
    ):
        raise ValueError(
            "Server client-request validation changed; SPcode=3 must remain host-originated"
        )


def transform(client_source: str) -> str:
    guard_old = "(plant.SPcode != 0 && plant.SPcode != 2)"
    guard_new = "(plant.SPcode != 0 && plant.SPcode != 2 && plant.SPcode != 3)"
    old_guard_count = client_source.count(guard_old)
    new_guard_count = client_source.count(guard_new)
    if old_guard_count == 1 and new_guard_count == 0:
        result = client_source.replace(guard_old, guard_new, 1)
    elif old_guard_count == 0 and new_guard_count == 1:
        result = client_source
    else:
        raise ValueError("Expected exactly one original or migrated ProcessSpawn SPcode guard")

    call_pattern = re.compile(
        r"(?P<indent>^[ \t]*)if \(!SeedBank\.Instance\.PlantConfirm\(\s*"
        r"obj,\s*grid,\s*-1,\s*plant\.SPcode,\s*plant\.PlacePlayer\) &&",
        re.M,
    )
    replacement = (
        r"\g<indent>int needSun = plant.SPcode == 3 ? -2 : -1;\n"
        r"\g<indent>if (!SeedBank.Instance.PlantConfirm(\n"
        r"\g<indent>        obj,\n"
        r"\g<indent>        grid,\n"
        r"\g<indent>        needSun,\n"
        r"\g<indent>        plant.SPcode,\n"
        r"\g<indent>        plant.PlacePlayer) &&"
    )
    result, count = call_pattern.subn(replacement, result)
    if count == 0:
        migrated = re.compile(
            r"int needSun = plant\.SPcode == 3 \? -2 : -1;\s*"
            r"if \(!(?:SeedBank\.Instance|seedBankNetworkContext)\.PlantConfirm\(\s*"
            r"obj,\s*grid,\s*needSun,\s*plant\.SPcode,\s*plant\.PlacePlayer\) &&",
            re.S,
        )
        if len(migrated.findall(result)) != 1:
            raise ValueError("Expected exactly one original or migrated PlantConfirm receiver call")
    elif count != 1:
        raise ValueError(f"Expected exactly one PlantConfirm receiver call, found {count}")
    return result


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--write",
        action="store_true",
        help="write the proposed unified patch to stdout (default is validation only)",
    )
    args = parser.parse_args()

    try:
        plant_base = PLANT_BASE.read_text(encoding="utf-8")
        seed_bank = SEED_BANK.read_text(encoding="utf-8")
        placement_service = PLANT_PLACEMENT_SERVICE.read_text(encoding="utf-8")
        client = CLIENT.read_text(encoding="utf-8")
        server = SERVER.read_text(encoding="utf-8")
        validate_producer_and_authority(plant_base, seed_bank, placement_service, client, server)
        updated = transform(client)
        validate_producer_and_authority(plant_base, seed_bank, placement_service, updated, server)
    except (OSError, ValueError) as exc:
        print(f"FrozenEvolution contract validation failed: {exc}", file=sys.stderr)
        return 1

    patch = "".join(
        difflib.unified_diff(
            client.splitlines(keepends=True),
            updated.splitlines(keepends=True),
            fromfile="a/Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.GameplayMessages.cs",
            tofile="b/Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.GameplayMessages.cs",
        )
    )
    if not patch:
        print("FrozenEvolution patch is already present; no replacement needed.")
        return 0

    if args.write:
        sys.stdout.write(patch)
    else:
        print(
            "FrozenEvolution source contract verified. "
            "A two-hunk receiver-only patch is available with --write."
        )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
