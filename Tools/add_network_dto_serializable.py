#!/usr/bin/env python3
"""Opt-in [System.Serializable] patch for the 25 audited network DTOs.

Default is dry-run. No field, namespace, type, enum, payload or callsite is changed.
"""
from __future__ import annotations
import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DTO_DIR = ROOT / "Assets" / "Scripts" / "03_Multiplayer" / "Messages"
DTO_TYPES = [
    'AddCardBag',
    'CardSpawn',
    'ClickedSun',
    'ConnectInfo',
    'FallHailSpawn',
    'FlagMeterSyn',
    'GetAcvment',
    'JoinSpecApply',
    'JoinTeamApply',
    'MeltSpawn',
    'PlayerMap',
    'PortalSpawn',
    'PrivateChatMsg',
    'PvPModeSyn',
    'PvPTeamList',
    'ReConnectInfo',
    'SelectCard',
    'SelectPrepare',
    'SpectList',
    'SynBooty',
    'SynGrid',
    'TimetableSyn',
    'VaseSpawn',
    'SlotMchBag',
    'WaitReconnectBag'
]
CLASS_RE = re.compile(r"(?m)^(?P<indent>[ \t]*)(?:public|internal)\s+(?:sealed\s+)?class\s+(?P<name>[A-Za-z_]\w*)\b")


def patch_source(source: str, type_name: str):
    matches = [m for m in CLASS_RE.finditer(source) if m.group("name") == type_name]
    if len(matches) != 1:
        raise ValueError(f"{type_name}: expected one class declaration, found {len(matches)}")
    match = matches[0]
    prefix = source[:match.start()]
    previous_lines = prefix.splitlines()
    previous = previous_lines[-1].strip() if previous_lines else ""
    if previous in ("[Serializable]", "[System.Serializable]", "[SerializableAttribute]", "[System.SerializableAttribute]"):
        return source
    indent = match.group("indent")
    insertion = indent + "[System.Serializable]\n"
    return source[:match.start()] + insertion + source[match.start():]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true", help="write files; default is dry-run")
    args = parser.parse_args()
    changes = []
    errors = []
    validated = 0
    for name in DTO_TYPES:
        path = DTO_DIR / (name + ".cs")
        if not path.is_file():
            errors.append(f"missing DTO source: {path.relative_to(ROOT)}")
            continue
        source = path.read_text(encoding="utf-8")
        try:
            updated = patch_source(source, name)
            validated += 1
            if updated != source:
                changes.append((path, source, updated))
                print(f"{path.relative_to(ROOT)}: add [System.Serializable] to {name}")
            else:
                print(f"{path.relative_to(ROOT)}: [System.Serializable] already present")
        except ValueError as error:
            errors.append(str(error))
    if validated != len(DTO_TYPES):
        errors.append(f"expected {len(DTO_TYPES)} validated DTO files, found {validated}")
    if errors:
        for error in errors:
            print("ERROR:", error, file=sys.stderr)
        return 2
    print(f"Summary: {validated}/{len(DTO_TYPES)} DTO declarations validated; {len(changes)} changes required")
    if not args.apply:
        print("DRY RUN: no C# files written.")
        return 0
    for path, _, updated in changes:
        path.write_text(updated, encoding="utf-8", newline="")
    print(f"APPLIED: updated {len(changes)} DTO source files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
