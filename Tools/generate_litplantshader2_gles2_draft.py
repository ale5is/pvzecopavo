#!/usr/bin/env python3
"""Generate a non-imported GLES2 fallback draft for LitPlantShader2.

The source shader and all gameplay assets remain untouched. The draft is written
under Tools/MigrationDrafts only with --write; it must be compiled in Unity before use.
"""
from __future__ import annotations
import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/Shader/LitPlantShader2.shader"
OUTPUT = ROOT / "Tools/MigrationDrafts/LitPlantShader2_GLES2.shader"


def matching_brace(text: str, opening: int) -> int:
    depth = 0
    quote = None
    escaped = False
    line_comment = False
    block_comment = False
    i = opening
    while i < len(text):
        ch = text[i]
        nxt = text[i + 1] if i + 1 < len(text) else ""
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
    raise ValueError("Unbalanced ShaderLab braces in source")


def extract_subshader(source: str):
    matches = list(re.finditer(r"\bSubShader\s*\{", source))
    if len(matches) == 2:
        if (
            source.count("#pragma exclude_renderers gles") == 3
            and source.count("#pragma only_renderers gles") == 3
            and source.count("#pragma target 2.0") == 3
            and source.count("#pragma target 3.0") == 3
        ):
            return 0, len(source), source
        raise ValueError("Two SubShaders found, but the integrated GLES2 fallback is incomplete")
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one SubShader, found {len(matches)}")
    match = matches[0]
    opening = source.find("{", match.start())
    closing = matching_brace(source, opening)
    return match.start(), closing + 1, source[match.start():closing + 1]


def add_renderer_pragma(subshader: str, directive: str, target: str):
    pattern = re.compile(r"(?m)^([ \t]*)#pragma target 3\.0[ \t]*$")
    updated, count = pattern.subn(
        lambda m: f"{m.group(1)}#pragma target {target}\n{m.group(1)}{directive}",
        subshader,
    )
    if count != 3:
        raise ValueError(f"Expected 3 target 3.0 passes, found {count}")
    return updated


def generate(source: str):
    subshaders = list(re.finditer(r"\bSubShader\s*\{", source))
    if len(subshaders) == 2:
        integrated_counts = {
            "#pragma exclude_renderers gles": 3,
            "#pragma only_renderers gles": 3,
            "#pragma target 2.0": 3,
            "#pragma target 3.0": 3,
        }
        if any(source.count(pragma) != expected for pragma, expected in integrated_counts.items()):
            raise ValueError("Two SubShaders found, but the integrated GLES2 fallback is incomplete")
        high_quality = source[:subshaders[1].start()]
        gles2 = source[subshaders[1].start():]
        if (
            high_quality.count("#pragma multi_compile_instancing") != 3
            or "#pragma multi_compile_instancing" in gles2
            or gles2.count("#pragma only_renderers gles") != 3
            or gles2.count("#pragma target 2.0") != 3
        ):
            raise ValueError("Integrated GLES2 fallback has unexpected variants or renderer restrictions")
        return source

    start, end, original_subshader = extract_subshader(source)
    if len(re.findall(r"(?m)^\s*#pragma multi_compile_instancing\s*$", original_subshader)) != 3:
        raise ValueError("Expected three instancing variants in original shader")
    if len(re.findall(r"(?m)^\s*#pragma multi_compile USE_SHAPE_LIGHT_TYPE_[123] __\s*$", original_subshader)) != 3:
        raise ValueError("Expected exactly three non-zero shape-light variants")
    high_quality = add_renderer_pragma(
        original_subshader, "#pragma exclude_renderers gles", "3.0"
    )
    gles2 = add_renderer_pragma(
        original_subshader, "#pragma only_renderers gles", "2.0"
    )
    gles2 = re.sub(r"(?m)^[ \t]*#pragma multi_compile_instancing[ \t]*\n", "", gles2)
    gles2 = re.sub(
        r"(?m)^[ \t]*#pragma multi_compile USE_SHAPE_LIGHT_TYPE_[123] __[ \t]*\n",
        "",
        gles2,
    )
    gles2 = re.sub(r"(?m)^[ \t]*#pragma multi_compile _ DEBUG_DISPLAY[ \t]*\n", "", gles2)
    if re.search(r"(?m)^\s*#pragma target 3\.0", gles2):
        raise ValueError("GLES2 subshader still contains target 3.0")
    if re.search(r"(?m)^\s*#pragma multi_compile_instancing", gles2):
        raise ValueError("GLES2 subshader still contains instancing")
    if len(re.findall(r"(?m)^\s*#pragma only_renderers gles\s*$", gles2)) != 3:
        raise ValueError("GLES2 renderer restriction missing from one or more passes")
    if len(re.findall(r"(?m)^\s*#pragma target 2\.0\s*$", gles2)) != 3:
        raise ValueError("GLES2 target missing from one or more passes")
    comment = "\n\n    // GLES2 fallback draft; Android/GLES2 shader compilation has not been verified.\n    // Light2D blend style 0 and the normal-rendering pass are retained.\n    // Device rendering and visual parity still require runtime validation.\n"
    return source[:start] + high_quality + comment + gles2 + source[end:]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true", help="write the draft under Tools/MigrationDrafts")
    args = parser.parse_args()
    if not SOURCE.is_file():
        print(f"ERROR: missing source {SOURCE.relative_to(ROOT)}", file=sys.stderr)
        return 2
    try:
        draft = generate(SOURCE.read_text(encoding="utf-8"))
    except ValueError as error:
        print(f"ERROR: {error}", file=sys.stderr)
        return 2
    print("Validated: 1 original SubShader, 3 passes, 3 GLES2 target-2.0 passes, style 0 only.")
    if not args.write:
        if not OUTPUT.is_file():
            print("DRY RUN: draft would be created; no file written.")
            return 0
        existing = OUTPUT.read_text(encoding="utf-8")
        if existing != draft:
            print("ERROR: committed draft differs from generated output.", file=sys.stderr)
            return 2
        print("DRY RUN: committed draft matches source transformation; no file written.")
        return 0
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(draft, encoding="utf-8", newline="")
    print(f"WROTE: {OUTPUT.relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
