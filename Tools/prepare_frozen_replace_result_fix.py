#!/usr/bin/env python3
"""Prepare a result-aware FrozenEvolution replacement and suppress stale old-ID sync.

The generator is audit-only: it emits a diff and never writes into Assets.
"""
from __future__ import annotations

import argparse
import difflib
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PLANT_BASE = ROOT / "Assets/Scripts/01_Gameplay/Plants/PlantBase.cs"
PLANT_BASE_PLACEMENT = ROOT / "Assets/Scripts/01_Gameplay/Plants/PlantBase.Placement.cs"
SEED_BANK = ROOT / "Assets/Scripts/05_UI/SeedBank.Placement.cs"
PLANT_PLACEMENT_SERVICE = ROOT / "Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs"

SEED_REPLACEMENT = """    public enum PlantReplaceResult
    {
        NotStarted,
        Replaced,
        OldPlantRemoved
    }

    public void ReplacePlant(
        PlantBase plant,
        PlantType type)
    {
        TryReplacePlant(plant, type);
    }

    public PlantReplaceResult TryReplacePlant(
        PlantBase plant,
        PlantType type)
    {
        PlantPlacementService.PlantReplaceResult result =
            PlantPlacementService.TryReplacePlant(plant, type, this);

        switch (result)
        {
            case PlantPlacementService.PlantReplaceResult.Replaced:
                return PlantReplaceResult.Replaced;
            case PlantPlacementService.PlantReplaceResult.OldPlantRemoved:
                return PlantReplaceResult.OldPlantRemoved;
            default:
                return PlantReplaceResult.NotStarted;
        }
    }"""

SERVICE_REPLACEMENT = """    public enum PlantReplaceResult
    {
        NotStarted,
        Replaced,
        OldPlantRemoved
    }

    public static PlantReplaceResult TryReplacePlant(
        PlantBase plant,
        PlantType type,
        IPlantPlacementContext placementContext)
    {
        if (plant == null ||
            !plant.gameObject.activeInHierarchy ||
            plant.currGrid == null ||
            placementContext == null ||
            PlantManager.Instance == null ||
            PlayerManager.Instance == null ||
            LV.Instance == null ||
            GameManager.Instance == null ||
            MapManager.Instance == null)
        {
            return PlantReplaceResult.NotStarted;
        }

        bool sendOnlineSpawn =
            GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null;

        if (sendOnlineSpawn &&
            LV.Instance.CurrLVType == LVType.PvP &&
            (PvPSelector.Instance == null || SpectatorList.Instance == null))
        {
            return PlantReplaceResult.NotStarted;
        }

        PlantBase newPlant = PlantManager.Instance.GetNewPlant(type);
        if (newPlant == null)
            return PlantReplaceResult.NotStarted;

        newPlant.PlacePlayer = plant.PlacePlayer;
        Grid currentGrid = plant.currGrid;
        plant.Dead();

        if (!TryPlacePlant(newPlant, currentGrid, -2, 3, newPlant.PlacePlayer, placementContext))
        {
            if (newPlant != null)
                Object.Destroy(newPlant.gameObject);
            return PlantReplaceResult.OldPlantRemoved;
        }

        return PlantReplaceResult.Replaced;
    }"""

PLANT_FROZEN_REPLACEMENT = """\t\t\t\tif (PlantManager.Instance != null &&
\t\t\t\t\tPlantManager.Instance.SeedBankPlantTransformationContext != null)
\t\t\t\t{
\t\t\t\t\tPlantPlacementService.PlantReplaceResult result =
\t\t\t\t\t\tPlantPlacementService.TryReplacePlant(
\t\t\t\t\t\t\tthis,
\t\t\t\t\t\t\tFrozenEvolution,
\t\t\t\t\t\t\tPlantManager.Instance.SeedBankPlantTransformationContext);

\t\t\t\t\tif (result != PlantPlacementService.PlantReplaceResult.NotStarted)
\t\t\t\t\t\treturn;
\t\t\t\t}
\t\t\t\telse
\t\t\t\t{
					Debug.LogWarning("[PlantBase] Cannot replace frozen plant because the placement context is unavailable.", this);
\t\t\t\t}"""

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


def transform_seed_bank(source: str, placement_service_source: str) -> str:
    has_result = "public enum PlantReplaceResult" in source
    has_try_replace = "public PlantReplaceResult TryReplacePlant(" in source
    if has_result or has_try_replace:
        if not (has_result and has_try_replace) or source.count("public enum PlantReplaceResult") != 1:
            raise ValueError("PlantReplaceResult/TryReplacePlant is partial or duplicated")
        wrapper = method_body(source, "public void ReplacePlant(")
        try_replace = method_body(source, "public PlantReplaceResult TryReplacePlant(")
        service_replace = method_body(placement_service_source, "public static PlantReplaceResult TryReplacePlant(")
        plant_confirm = method_body(placement_service_source, "public static bool TryPlacePlant(")
        if (
            "TryReplacePlant(plant, type);" not in wrapper or
            "PlantPlacementService.TryReplacePlant(plant, type, this)" not in try_replace or
            "PlantReplaceResult.OldPlantRemoved" not in service_replace or
            "SpectatorList.Instance != null" not in plant_confirm
        ):
            raise ValueError("Existing FrozenEvolution replacement does not satisfy the current contract")
        return source

    start, end = method_span(source, "public void ReplacePlant(")
    replacement = SEED_REPLACEMENT
    source = (
        source[:start]
        + replacement
        + source[end:]
    )

    plant_confirm_start, plant_confirm_end = method_span(
        source,
        "public bool PlantConfirm(",
    )
    plant_confirm_body = source[plant_confirm_start:plant_confirm_end]
    rat_this_guard = re.compile(
        r"if \(LV\.Instance\.CurrLVType == LVType\.PvP &&\s*"
        r"PvPSelector\.Instance != null &&\s*"
        r"!\s*PvPSelector\.Instance\.IsSameTeam\(PlacePlayer\)\)"
    )
    guarded_body, rat_this_count = rat_this_guard.subn(
        "if (LV.Instance.CurrLVType == LVType.PvP &&\n"
        "            PvPSelector.Instance != null &&\n"
        "            SpectatorList.Instance != null &&\n"
        "            !PvPSelector.Instance.IsSameTeam(PlacePlayer))",
        plant_confirm_body,
    )
    if rat_this_count != 1:
        raise ValueError(f"Expected one PvP RatThis guard, found {rat_this_count}")
    source = (
        source[:plant_confirm_start]
        + guarded_body
        + source[plant_confirm_end:]
    )

    enum_anchor = "    public void ReplacePlant("
    enum_text = """    public enum PlantReplaceResult
    {
        NotStarted,
        Replaced,
        OldPlantRemoved
    }

"""
    if source.count(enum_anchor) != 1:
        raise ValueError("Expected one compatibility ReplacePlant wrapper after replacement")
    return source.replace(enum_anchor, enum_text + enum_anchor, 1)


def transform_placement_service(source: str) -> str:
    signature = "public static bool TryPlacePlant("
    start, end = method_span(source, signature)
    body = source[start:end]
    safe_guard = re.compile(
        r"if \(LV\.Instance\.CurrLVType == LVType\.PvP &&\s*"
        r"PvPSelector\.Instance != null &&\s*"
        r"SpectatorList\.Instance != null &&\s*"
        r"!\s*PvPSelector\.Instance\.IsSameTeam\(placePlayer\)\)"
    )
    if len(safe_guard.findall(body)) != 1:
        old_guard = re.compile(
            r"if \(LV\.Instance\.CurrLVType == LVType\.PvP &&\s*"
            r"PvPSelector\.Instance != null &&\s*"
            r"!\s*PvPSelector\.Instance\.IsSameTeam\(placePlayer\)\)"
        )
        updated, count = old_guard.subn(
            "if (LV.Instance.CurrLVType == LVType.PvP &&\n"
            "            PvPSelector.Instance != null &&\n"
            "            SpectatorList.Instance != null &&\n"
            "            !PvPSelector.Instance.IsSameTeam(placePlayer))",
            body,
        )
        if count != 1:
            raise ValueError(f"Expected one PlantPlacementService PvP RatThis guard, found {count}")
        source = source[:start] + updated + source[end:]

    replacement_signature = "public static PlantReplaceResult TryReplacePlant("
    if replacement_signature not in source:
        anchor = "    public static void ApplyGridInfo("
        if source.count(anchor) != 1:
            raise ValueError("Expected one PlantPlacementService ApplyGridInfo insertion point")
        source = source.replace(anchor, SERVICE_REPLACEMENT + "\n\n" + anchor, 1)
    elif source.count(replacement_signature) != 1:
        raise ValueError("PlantPlacementService replacement transaction is duplicated")
    return source


def transform_plant_base(source: str) -> str:
    signature = "public void Frozen(Vector2 dirction, bool isAudio = true, int frozenLvl = 1)"
    start, end = method_span(source, signature)
    body = source[start:end]
    if "TryReplacePlant(" in body and "FrozenEvolution" in body:
        result_guard = "result != PlantPlacementService.PlantReplaceResult.NotStarted"
        if (
            result_guard in body and
            "PlantManager.Instance.SeedBankPlantTransformationContext" in body and
            "PlantPlacementService.TryReplacePlant(" in body and
            "synItem2.SynCode[1] = 3" in body and
            body.index(result_guard) < body.index("synItem2.SynCode[1] = 3")
        ):
            return source
        raise ValueError("Existing FrozenEvolution replacement result handling is incomplete")
    old = """\t\t\t\tif (SeedBank.Instance != null)
\t\t\t\t\tSeedBank.Instance.ReplacePlant(this, FrozenEvolution);
\t\t\t\telse
\t\t\t\t\tDebug.LogWarning("[PlantBase] Cannot replace frozen plant because SeedBank is unavailable.", this);"""
    if body.count(old) != 1:
        raise ValueError(
            "Expected exactly one FrozenEvolution callsite block; "
            f"found {body.count(old)}"
        )
    updated = body.replace(old, PLANT_FROZEN_REPLACEMENT, 1)
    return source[:start] + updated + source[end:]


def validate_contract(
    plant_base: str,
    seed_bank: str,
    placement_service: str,
    plant_placement_source: str | None = None,
) -> None:
    replace = method_body(seed_bank, "public void ReplacePlant(")
    if "TryReplacePlant(plant, type);" not in replace:
        raise ValueError("ReplacePlant compatibility wrapper is missing")

    try_replace = method_body(seed_bank, "public PlantReplaceResult TryReplacePlant(")
    service_replace = method_body(placement_service, "public static PlantReplaceResult TryReplacePlant(")
    required = (
        "plant.gameObject.activeInHierarchy",
        "plant.currGrid == null",
        "PvPSelector.Instance == null",
        "SpectatorList.Instance == null",
        "plant.Dead();",
        "TryPlacePlant(",
        "PlantReplaceResult.OldPlantRemoved",
        "PlantReplaceResult.Replaced",
    )
    for token in required:
        if token not in service_replace:
            raise ValueError(f"PlantPlacementService.TryReplacePlant missing required contract: {token}")
    if service_replace.index("GetNewPlant(type)") > service_replace.index("plant.Dead();"):
        raise ValueError("The replacement prefab must be obtained before consuming the old plant")
    if service_replace.index("SpectatorList.Instance == null") > service_replace.index("plant.Dead();"):
        raise ValueError("PvP preflight must run before the old plant is killed")
    if "PlantPlacementService.TryReplacePlant(plant, type, this)" not in try_replace:
        raise ValueError("SeedBank TryReplacePlant compatibility facade is missing")
    plant_confirm = method_body(placement_service, "public static bool TryPlacePlant(")
    if "SpectatorList.Instance != null" not in plant_confirm:
        raise ValueError("PlantPlacementService RatThis guard must be safe when SpectatorList is unavailable")

    if not re.search(
        r"TryPlacePlant\s*\(\s*newPlant\s*,\s*currentGrid\s*,\s*-2\s*,\s*3\s*,\s*newPlant\.PlacePlayer\s*,\s*placementContext\s*\)",
        service_replace,
        re.S,
    ):
        raise ValueError("Frozen replacement must remain cost-free SPcode=3")

    frozen = method_body(
        plant_base,
        "public void Frozen(Vector2 dirction, bool isAudio = true, int frozenLvl = 1)",
    )
    result_guard = "result != PlantPlacementService.PlantReplaceResult.NotStarted"
    if result_guard not in frozen or "return;" not in frozen:
        raise ValueError("Frozen must return after Replaced/OldPlantRemoved")
    if (
        "PlantManager.Instance.SeedBankPlantTransformationContext" not in frozen or
        "PlantPlacementService.TryReplacePlant(" not in frozen
    ):
        raise ValueError("Frozen replacement must use the bound placement context")
    stale_sync = frozen.find("synItem2.SynCode[1] = 3")
    guard = frozen.find(result_guard)
    if stale_sync < 0 or guard < 0 or guard > stale_sync:
        raise ValueError("Old OnlineId FrozenLevel sync is not guarded by the replacement result")

    placement_source = plant_placement_source or plant_base
    init_for_place = method_body(placement_source, "public bool InitForPlace(")
    init_for_all = method_body(placement_source, "protected void InitForAll(")
    if "InitForAll();" not in init_for_place or "FrozenLevel = 0;" not in init_for_all:
        raise ValueError("The replacement plant's current FrozenLevel reset behavior changed")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--write", action="store_true", help="print the proposed two-file unified diff")
    args = parser.parse_args()
    try:
        plant_base = PLANT_BASE.read_text(encoding="utf-8")
        plant_placement = PLANT_BASE_PLACEMENT.read_text(encoding="utf-8")
        seed_bank = SEED_BANK.read_text(encoding="utf-8")
        placement_service = PLANT_PLACEMENT_SERVICE.read_text(encoding="utf-8")
        new_placement_service = transform_placement_service(placement_service)
        new_seed_bank = transform_seed_bank(seed_bank, new_placement_service)
        new_plant_base = transform_plant_base(plant_base)
        validate_contract(new_plant_base, new_seed_bank, new_placement_service, plant_placement)
    except (OSError, ValueError) as exc:
        print(f"FrozenEvolution replacement-result validation failed: {exc}", file=sys.stderr)
        return 1

    patch = "".join(
        difflib.unified_diff(
            seed_bank.splitlines(keepends=True),
            new_seed_bank.splitlines(keepends=True),
            fromfile="a/Assets/Scripts/05_UI/SeedBank.Placement.cs",
            tofile="b/Assets/Scripts/05_UI/SeedBank.Placement.cs",
        )
    )
    patch += "".join(
        difflib.unified_diff(
            plant_base.splitlines(keepends=True),
            new_plant_base.splitlines(keepends=True),
            fromfile="a/Assets/Scripts/01_Gameplay/Plants/PlantBase.cs",
            tofile="b/Assets/Scripts/01_Gameplay/Plants/PlantBase.cs",
        )
    )
    patch += "".join(
        difflib.unified_diff(
            placement_service.splitlines(keepends=True),
            new_placement_service.splitlines(keepends=True),
            fromfile="a/Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs",
            tofile="b/Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs",
        )
    )
    if not patch:
        print("FrozenEvolution replacement-result patch is already present; no replacement needed.")
        return 0
    if args.write:
        sys.stdout.write(patch)
    else:
        print("FrozenEvolution replacement result contract verified; exact two-file patch available with --write.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
