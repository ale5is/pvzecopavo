#!/usr/bin/env python3
"""Unit tests for the non-imported LitPlantShader2 GLES2 draft generator."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("generate_litplantshader2_gles2_draft.py")
SPEC = importlib.util.spec_from_file_location("litplant_gles2_generator", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


SAMPLE = '''Shader "Example/LitPlant"
{
    Properties { _MainTex ("Diffuse", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_1 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_2 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_3 __
            #pragma multi_compile _ DEBUG_DISPLAY
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/NormalsRenderingShared.hlsl"
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
'''


class LitPlantGLES2DraftTests(unittest.TestCase):
    def test_creates_two_subshaders_with_platform_restrictions(self):
        draft = TOOL.generate(SAMPLE)
        self.assertEqual(draft.count("SubShader"), 2)
        self.assertEqual(draft.count("#pragma exclude_renderers gles"), 3)
        self.assertEqual(draft.count("#pragma only_renderers gles"), 3)
        self.assertEqual(draft.count("#pragma target 3.0"), 3)
        self.assertEqual(draft.count("#pragma target 2.0"), 3)
        self.assertEqual(draft.count('Fallback "Sprites/Default"'), 1)

    def test_gles2_subshader_removes_instancing_and_styles_1_to_3(self):
        draft = TOOL.generate(SAMPLE)
        fallback = draft.split("GLES2 fallback draft", 1)[1]
        self.assertNotIn("#pragma multi_compile_instancing", fallback)
        for style in (1, 2, 3):
            self.assertNotIn(f"#pragma multi_compile USE_SHAPE_LIGHT_TYPE_{style}", fallback)
        self.assertIn("#pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __", fallback)
        self.assertNotIn("#pragma multi_compile _ DEBUG_DISPLAY", fallback)

    def test_preserves_property_block_and_high_quality_variants(self):
        draft = TOOL.generate(SAMPLE)
        source_properties = SAMPLE.split("    SubShader", 1)[0]
        draft_properties = draft.split("    SubShader", 1)[0]
        self.assertEqual(draft_properties, source_properties)

        high_quality = draft.split("GLES2 fallback:", 1)[0]
        self.assertEqual(high_quality.count("#pragma multi_compile_instancing"), 3)
        for style in (1, 2, 3):
            self.assertEqual(
                high_quality.count(f"#pragma multi_compile USE_SHAPE_LIGHT_TYPE_{style} __"),
                1,
            )
        self.assertIn("#pragma exclude_renderers gles", high_quality)
        self.assertIn("#pragma multi_compile _ DEBUG_DISPLAY", high_quality)

    def test_records_probe_evidence_and_preserves_urp_dependencies(self):
        draft = TOOL.generate(SAMPLE)
        self.assertIn("Android/GLES2 shader compilation has not been verified", draft)
        self.assertNotIn("compiled with Unity 2022.3.62f3", draft)
        fallback = draft.split("GLES2 fallback draft", 1)[1]
        self.assertIn("Core.hlsl", fallback)
        self.assertIn("CombinedShapeLightShared.hlsl", fallback)
        self.assertIn("NormalsRenderingShared.hlsl", fallback)

    def test_integrated_shader_is_idempotent(self):
        draft = TOOL.generate(TOOL.SOURCE.read_text(encoding="utf-8"))
        self.assertEqual(draft, TOOL.SOURCE.read_text(encoding="utf-8"))

    def test_rejects_unexpected_source_structure(self):
        with self.assertRaises(ValueError):
            TOOL.generate('Shader "Bad" { SubShader { Pass {} } }')


if __name__ == "__main__":
    unittest.main()
