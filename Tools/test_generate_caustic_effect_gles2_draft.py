#!/usr/bin/env python3
"""Unit tests for the non-imported CausticEffect GLES2 fallback draft."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("generate_caustic_effect_gles2_draft.py")
SPEC = importlib.util.spec_from_file_location("caustic_gles2_generator", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


SAMPLE = '''Shader "Shader Graphs/CausticEffect"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _WorldSpace ("WorldSpace", Float) = 0
        [HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        LOD 200
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            ENDHLSL
        }
    }
    FallBack Off
}
'''


class CausticGLES2DraftTests(unittest.TestCase):
    def test_preserves_original_and_adds_gles2_subshader(self):
        draft = TOOL.generate(SAMPLE)
        self.assertEqual(draft.count("SubShader"), 2)
        self.assertIn("#pragma target 3.5", draft)
        self.assertIn("#pragma exclude_renderers gles", draft)
        self.assertIn("#pragma target 2.0", draft)
        self.assertIn("#pragma only_renderers gles", draft)
        self.assertEqual(draft.count("LOD 200"), 2)
        self.assertEqual(draft.count('"LightMode" = "SRPDefaultUnlit"'), 2)
        self.assertNotIn('"LightMode" = "UniversalForward"', draft)
        self.assertIn("FallBack Off", draft)

    def test_removes_array_properties_and_uses_two_2d_samplers(self):
        draft = TOOL.generate(SAMPLE)
        self.assertNotIn("2DArray", draft)
        self.assertIn("sampler2D _MainTex;", draft)
        self.assertIn(f"sampler2D {TOOL.TEXTURE_2};", draft)
        self.assertIn("tex2D(_MainTex, uv1)", draft)
        self.assertIn(f"tex2D({TOOL.TEXTURE_2}, uv2)", draft)
        fallback = draft.split("GLES2 fallback:", 1)[1]
        self.assertNotIn('#include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl\"', fallback)
        self.assertIn("UnityCG.cginc", fallback)

    def test_rejects_unexpected_shader_structure(self):
        with self.assertRaises(ValueError):
            TOOL.generate('Shader "Wrong" { SubShader {} }')

    def test_integrated_shader_is_idempotent(self):
        source = TOOL.generate(SAMPLE)
        self.assertEqual(TOOL.generate(source), source)


if __name__ == "__main__":
    unittest.main()
