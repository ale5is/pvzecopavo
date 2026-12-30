#!/usr/bin/env python3
"""Prepare SRPDefaultUnlit drafts for active unlit shaders used by gameplay.

The drafts remain under Tools/MigrationDrafts and are not imported by Unity.
"""
from __future__ import annotations
import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SHADERS = {
    "MyBaseShader": ("Assets/Shader/MyBaseShader.shader", "MyBaseShader"),
    "LitBaseShader": ("Assets/Shader/LitBaseShader.shader", "LitBaseShader"),
    "Unlit_GameUnitShader": ("Assets/Shader/Unlit_GameUnitShader.shader", "Unlit/GameUnitShader"),
}
OUTPUTS = {
    name: ROOT / "Tools/MigrationDrafts" / f"{name}_SRPDefaultUnlit.shader"
    for name in SHADERS
}


def transform(source: str, name: str) -> str:
    if source.count(f'Shader "{name}"') != 1:
        raise ValueError(f"{name}: unexpected shader name")

    old = 'Tags { "LightMode" = "UniversalForward" }'
    new = 'Tags { "LightMode" = "SRPDefaultUnlit" }'
    count = source.count(old)
    if count == 0 and source.count(new) == 1:
        targets = re.findall(r"(?m)^[ \t]*#pragma target ([0-9.]+)[ \t]*$", source)
        if targets == ["2.0"]:
            return source
        raise ValueError(f"{name}: integrated SRPDefaultUnlit shader must declare target 2.0")
    if count != 1:
        raise ValueError(f"{name}: expected one UniversalForward tag, found {count}")
    source = source.replace(old, new, 1)

    targets = re.findall(r"(?m)^[ \t]*#pragma target ([0-9.]+)[ \t]*$", source)
    if len(targets) > 1:
        raise ValueError(f"{name}: expected at most one target pragma, found {len(targets)}")
    if targets:
        if targets[0] != "2.0":
            raise ValueError(f"{name}: target {targets[0]} is not GLES2-compatible target 2.0")
    else:
        vertex = re.search(r"(?m)^([ \t]*)#pragma vertex\b", source)
        if vertex is None:
            raise ValueError(f"{name}: vertex pragma not found for target insertion")
        source = (
            source[:vertex.start()] +
            vertex.group(1) + "#pragma target 2.0\n" +
            source[vertex.start():]
        )

    if source.count("#pragma target 2.0") != 1:
        raise ValueError(f"{name}: failed to establish exactly one target 2.0 pragma")
    return source


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true", help="write drafts under Tools/MigrationDrafts")
    args = parser.parse_args()
    drafts = {}
    for name, (relative, shader_name) in SHADERS.items():
        source_path = ROOT / relative
        if not source_path.is_file():
            print(f"ERROR: missing source {relative}", file=sys.stderr)
            return 2
        try:
            source = source_path.read_text(encoding="utf-8")
            drafts[name] = transform(source, shader_name)
        except (UnicodeError, ValueError) as error:
            print(f"ERROR: {relative}: {error}", file=sys.stderr)
            return 2
    if not args.write:
        for name, draft in drafts.items():
            output = OUTPUTS[name]
            if not output.is_file() or output.read_text(encoding="utf-8") != draft:
                print(f"ERROR: committed draft differs or is missing: {output.relative_to(ROOT)}", file=sys.stderr)
                return 2
        print("DRY RUN: three unlit shader drafts match exact one-tag transformations; no files written.")
        return 0
    for name, draft in drafts.items():
        OUTPUTS[name].parent.mkdir(parents=True, exist_ok=True)
        OUTPUTS[name].write_text(draft, encoding="utf-8", newline="")
        print(f"WROTE: {OUTPUTS[name].relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
