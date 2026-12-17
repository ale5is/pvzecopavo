#!/usr/bin/env python3
"""Generate a manual GLES2 fallback draft for the Shader Graph CausticEffect.

The generated draft is stored outside Assets and is not imported by Unity.
"""
from __future__ import annotations
import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/Shader/Shader Graphs_CausticEffect.shader"
OUTPUT = ROOT / "Tools/MigrationDrafts/CausticEffect_GLES2.shader"
TEXTURE_2 = "_SampleTexture2D_d8d34466f5714a48a7a8cb8d46a4e209_Texture_1"

FALLBACK_SUBSHADER = f'''\n\n    // GLES2 fallback: two 2D samplers; no Shader Graph lightmap arrays or URP Core.hlsl.\n    SubShader\n    {{\n        Tags\n        {{\n            "RenderPipeline" = "UniversalPipeline"\n            "RenderType" = "Opaque"\n            "Queue" = "Geometry"\n        }}\n\n        LOD 200\n        Cull Back\n        ZWrite On\n        ZTest LEqual\n\n        Pass\n        {{\n            Name "CausticEffect_GLES2"\n            Tags {{ "LightMode" = "SRPDefaultUnlit" }}\n\n            CGPROGRAM\n            #pragma vertex VertGLES2\n            #pragma fragment FragGLES2\n            #pragma target 2.0\n            #pragma only_renderers gles\n\n            #include "UnityCG.cginc"\n\n            sampler2D _MainTex;\n            sampler2D {TEXTURE_2};\n\n            float _WorldSpace;\n            float _FogSize;\n            float4 _FogColor;\n            float4 _Fog_Speed;\n            float4 _Speed2;\n            float4 _Scale;\n\n            struct AttributesGLES2\n            {{\n                float4 positionOS : POSITION;\n                float2 uv : TEXCOORD0;\n            }};\n\n            struct VaryingsGLES2\n            {{\n                float4 positionHCS : SV_POSITION;\n                float2 uv : TEXCOORD0;\n                float3 positionWS : TEXCOORD1;\n            }};\n\n            VaryingsGLES2 VertGLES2(AttributesGLES2 input)\n            {{\n                VaryingsGLES2 output;\n                output.positionHCS = UnityObjectToClipPos(input.positionOS);\n                output.positionWS = mul(unity_ObjectToWorld, input.positionOS).xyz;\n                output.uv = input.uv;\n                return output;\n            }}\n\n            float2 GetCausticUVGLES2(float2 uv, float3 positionWS)\n            {{\n                float scaleX = abs(_Scale.x) > 0.0001 ? _Scale.x : 1.0;\n                float scaleY = abs(_Scale.y) > 0.0001 ? _Scale.y : 1.0;\n                float fogSize = max(abs(_FogSize), 0.001);\n                float2 uvLocal = uv * float2(scaleX, scaleY);\n                float2 uvWorld = positionWS.xz / fogSize;\n                return lerp(uvLocal, uvWorld, saturate(_WorldSpace));\n            }}\n\n            half4 FragGLES2(VaryingsGLES2 input) : SV_Target\n            {{\n                float2 baseUV = GetCausticUVGLES2(input.uv, input.positionWS);\n                float time = _Time.y;\n                float2 uv1 = baseUV + _Fog_Speed.xy * time;\n                float2 uv2 = baseUV + _Speed2.xy * time;\n                half4 tex1 = tex2D(_MainTex, uv1);\n                half4 tex2 = tex2D({TEXTURE_2}, uv2);\n                half3 caustics = tex1.rgb * tex2.rgb;\n                half3 result = caustics * _FogColor.rgb;\n                return half4(result, 1.0);\n            }}\n\n            ENDCG\n        }}\n    }}\n'''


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
    raise ValueError("Unbalanced ShaderLab braces")


def generate(source: str):
    if source.count('Shader "Shader Graphs/CausticEffect"') != 1:
        raise ValueError("Unexpected shader name")
    existing_subshaders = list(re.finditer(r"\bSubShader\s*\{", source))
    if len(existing_subshaders) == 2:
        if (
            source.count("#pragma exclude_renderers gles") == 1
            and source.count("#pragma only_renderers gles") == 1
            and source.count("#pragma target 2.0") == 1
            and "2DArray" not in source
        ):
            return source
        raise ValueError("Two SubShaders found, but the integrated GLES2 fallback is incomplete")
    light_mode_old = 'Tags { "LightMode" = "UniversalForward" }'
    light_mode_new = 'Tags { "LightMode" = "SRPDefaultUnlit" }'
    light_mode_count = source.count(light_mode_old)
    if light_mode_count != 1:
        raise ValueError(f"Expected one original UniversalForward pass, found {light_mode_count}")
    source = source.replace(light_mode_old, light_mode_new, 1)
    matches = list(re.finditer(r"\bSubShader\s*\{", source))
    if len(matches) != 1:
        raise ValueError(f"Expected one original SubShader, found {len(matches)}")
    match = matches[0]
    opening = source.find("{", match.start())
    closing = matching_brace(source, opening)
    original = source[match.start():closing + 1]
    target, count = re.subn(
        r"(?m)^([ \t]*)#pragma target 3\.5[ \t]*$",
        r"\1#pragma target 3.5\n\1#pragma exclude_renderers gles",
        original,
    )
    if count != 1:
        raise ValueError(f"Expected one target 3.5 pragma, found {count}")
    properties_start = source.index("    Properties")
    properties_open = source.index("{", properties_start)
    properties_close = matching_brace(source, properties_open)
    properties = source[properties_start:properties_close + 1]
    properties, removed = re.subn(
        r"(?m)^[ \t]*\[HideInInspector\] \[NoScaleOffset\] unity_(?:Lightmaps|LightmapsInd|ShadowMasks) \([^\n]+\n",
        "",
        properties,
    )
    if removed != 3:
        raise ValueError(f"Expected three unused hidden lightmap array properties, removed {removed}")
    source = source[:properties_start] + properties + source[properties_close + 1:]
    # Re-find the subshader after the property block length changed.
    match = re.search(r"\bSubShader\s*\{", source)
    opening = source.find("{", match.start())
    closing = matching_brace(source, opening)
    return source[:match.start()] + target + FALLBACK_SUBSHADER + source[closing + 1:]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true", help="write draft under Tools/MigrationDrafts")
    args = parser.parse_args()
    if not SOURCE.is_file():
        print(f"ERROR: missing source {SOURCE.relative_to(ROOT)}", file=sys.stderr)
        return 2
    try:
        draft = generate(SOURCE.read_text(encoding="utf-8"))
    except ValueError as error:
        print(f"ERROR: {error}", file=sys.stderr)
        return 2
    if "TEXTURE2D_ARRAY" in draft or "2DArray" in draft:
        print("ERROR: texture-array declaration remains in draft", file=sys.stderr)
        return 2
    if draft.count("#pragma only_renderers gles") != 1 or draft.count("#pragma target 2.0") != 1:
        print("ERROR: GLES2 fallback pragmas missing or duplicated", file=sys.stderr)
        return 2
    if not args.write:
        if not OUTPUT.is_file():
            print("DRY RUN: draft would be created; no file written.")
            return 0
        if OUTPUT.read_text(encoding="utf-8") != draft:
            print("ERROR: committed draft differs from generated output.", file=sys.stderr)
            return 2
        print("DRY RUN: committed GLES2 draft matches generated output; no file written.")
        return 0
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(draft, encoding="utf-8", newline="")
    print(f"WROTE: {OUTPUT.relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
