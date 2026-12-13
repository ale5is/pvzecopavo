#!/usr/bin/env python3
"""Create GLES2-safe drafts for the two active TMP exporter shaders.

The originals are kept untouched. The transformation preserves the shader/property
contract and changes only the texture sampling syntax, target, and SRP pass tag.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
SHADERS = {
    "mobile": (
        "Assets/Shader/TextMeshPro_Mobile_Distance Field.shader",
        "Tools/MigrationDrafts/TMP_Mobile_DistanceField_GLES2.shader",
        "TextMeshPro/Mobile/Distance Field",
    ),
    "sprite": (
        "Assets/Shader/TextMeshPro_Sprite.shader",
        "Tools/MigrationDrafts/TMP_Sprite_GLES2.shader",
        "TextMeshPro/Sprite",
    ),
}


def transform(source: str, shader_name: str) -> str:
    if source.count(f'Shader "{shader_name}"') != 1:
        raise ValueError(f"{shader_name}: unexpected shader name")
    if source.count("HLSLPROGRAM") != 1 or source.count("ENDHLSL") != 1:
        raise ValueError(f"{shader_name}: expected exactly one HLSL program")
    if source.count("Texture2D<float4> _MainTex;") != 1:
        raise ValueError(f"{shader_name}: expected one main Texture2D declaration")
    if source.count("SamplerState sampler_MainTex;") != 1:
        raise ValueError(f"{shader_name}: expected one main SamplerState declaration")
    sample = "_MainTex.Sample(sampler_MainTex, input.uv.xy)"
    if source.count(sample) != 1:
        raise ValueError(f"{shader_name}: expected one main texture Sample call")

    target_pragmas = re.findall(
        r"(?m)^[ \t]*#pragma target ([0-9.]+)[ \t]*$", source
    )
    if target_pragmas and target_pragmas != ["2.0"]:
        raise ValueError(f"{shader_name}: incompatible existing target {target_pragmas}")

    source = source.replace("Texture2D<float4> _MainTex;", "sampler2D _MainTex;", 1)
    source = source.replace("SamplerState sampler_MainTex;", "", 1)
    source = source.replace(sample, "tex2D(_MainTex, input.uv.xy)", 1)

    if not target_pragmas:
        vertex = re.search(r"(?m)^([ \t]*)#pragma vertex\b", source)
        if vertex is None:
            raise ValueError(f"{shader_name}: vertex pragma not found")
        source = (
            source[:vertex.start()]
            + vertex.group(1)
            + "#pragma target 2.0\n"
            + source[vertex.start():]
        )

    if source.count('"LightMode" = "SRPDefaultUnlit"') == 0:
        pass_open = re.search(
            r"(?m)^([ \t]*)Pass[ \t]*\r?\n[ \t]*\{[ \t]*\r?\n",
            source,
        )
        pass_count = len(re.findall(r"(?m)^[ \t]*Pass[ \t]*$", source))
        if pass_open is None or pass_count != 1:
            raise ValueError(f"{shader_name}: expected one Pass block")
        indent = pass_open.group(1) + "\t"
        source = (
            source[:pass_open.end()]
            + indent + 'Tags { "LightMode" = "SRPDefaultUnlit" }\n'
            + source[pass_open.end():]
        )

    if "Texture2D" in source or "SamplerState" in source or ".Sample(" in source:
        raise ValueError(f"{shader_name}: modern texture object syntax remains")
    if source.count("tex2D(_MainTex, input.uv.xy)") != 1:
        raise ValueError(f"{shader_name}: GLES2 sampler conversion failed")
    if source.count("#pragma target 2.0") != 1:
        raise ValueError(f"{shader_name}: expected exactly one target 2.0 pragma")
    if source.count('"LightMode" = "SRPDefaultUnlit"') != 1:
        raise ValueError(f"{shader_name}: expected one SRPDefaultUnlit pass tag")
    return source


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true", help="write draft files")
    args = parser.parse_args()

    failed = False
    for _, (source_rel, draft_rel, shader_name) in SHADERS.items():
        source_path = ROOT / source_rel
        draft_path = ROOT / draft_rel
        if not source_path.is_file():
            print(f"ERROR: missing source {source_rel}", file=sys.stderr)
            failed = True
            continue

        try:
            expected = transform(source_path.read_text(encoding="utf-8-sig"), shader_name)
        except ValueError as error:
            print(f"ERROR: {error}", file=sys.stderr)
            failed = True
            continue

        if args.write:
            draft_path.parent.mkdir(parents=True, exist_ok=True)
            draft_path.write_text(expected, encoding="utf-8", newline="")
            print(f"WROTE: {draft_rel}")
        elif not draft_path.is_file():
            print(f"ERROR: missing draft {draft_rel}", file=sys.stderr)
            failed = True
        elif draft_path.read_text(encoding="utf-8-sig") != expected:
            print(f"ERROR: draft differs from source transform: {draft_rel}", file=sys.stderr)
            failed = True
        else:
            print(f"OK: {draft_rel}")

    if failed:
        return 2
    print("TMP GLES2 drafts are current. Originals were not modified.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
