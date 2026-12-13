#!/usr/bin/env python3
"""Tests for GLES2 conversion of the two active TMP exporter shader copies."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("generate_tmp_gles2_drafts.py")
SPEC = importlib.util.spec_from_file_location("tmp_gles2_generator", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class TmpGles2DraftTests(unittest.TestCase):
    def make_source(self, name, output_expression):
        return f'''Shader "{name}"
{{
    Properties
    {{
        _MainTex ("Texture", 2D) = "white" {{}}
        _Color ("Color", Color) = (1,1,1,1)
    }}
    SubShader
    {{
        Tags {{ "RenderType"="Opaque" }}
        Pass
        {{
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Texture2D<float4> _MainTex;
            SamplerState sampler_MainTex;
            float4 frag(Fragment_Stage_Input input) : SV_TARGET
            {{
                return {output_expression};
            }}
            ENDHLSL
        }}
    }}
}}'''

    def test_mobile_and_sprite_sources_convert_to_gles2_sampler(self):
        cases = (
            ("TextMeshPro/Mobile/Distance Field",
             "_MainTex.Sample(sampler_MainTex, input.uv.xy)",
             "tex2D(_MainTex, input.uv.xy)"),
            ("TextMeshPro/Sprite",
             "_MainTex.Sample(sampler_MainTex, input.uv.xy) * _Color",
             "tex2D(_MainTex, input.uv.xy) * _Color"),
        )
        for shader_name, expression, expected in cases:
            with self.subTest(shader=shader_name):
                source = self.make_source(shader_name, expression)
                draft = TOOL.transform(source, shader_name)
                self.assertEqual(draft.split("SubShader", 1)[0],
                                 source.split("SubShader", 1)[0])
                self.assertIn("#pragma target 2.0", draft)
                self.assertIn('Tags { "LightMode" = "SRPDefaultUnlit" }', draft)
                self.assertIn(expected, draft)
                self.assertNotIn("Texture2D", draft)
                self.assertNotIn("SamplerState", draft)
                self.assertNotIn(".Sample(", draft)
                self.assertEqual(draft.count("Stencil"), source.count("Stencil"))
                self.assertEqual(draft.count("Blend"), source.count("Blend"))
                self.assertEqual(draft.count("ZWrite"), source.count("ZWrite"))

    def test_existing_target_two_is_preserved(self):
        source = self.make_source(
            "TextMeshPro/Sprite",
            "_MainTex.Sample(sampler_MainTex, input.uv.xy) * _Color",
        )
        source = source.replace(
            "#pragma vertex vert",
            "#pragma target 2.0\n            #pragma vertex vert",
        )
        draft = TOOL.transform(source, "TextMeshPro/Sprite")
        self.assertEqual(draft.count("#pragma target 2.0"), 1)

    def test_rejects_unexpected_source_or_shader_name(self):
        source = self.make_source(
            "TextMeshPro/Sprite",
            "_MainTex.Sample(sampler_MainTex, input.uv.xy) * _Color",
        )
        with self.assertRaises(ValueError):
            TOOL.transform(source, "Wrong/Shader")
        with self.assertRaises(ValueError):
            TOOL.transform(source.replace(
                "_MainTex.Sample(sampler_MainTex, input.uv.xy) * _Color",
                "tex2D(_MainTex, input.uv.xy)",
            ), "TextMeshPro/Sprite")


if __name__ == "__main__":
    unittest.main()
