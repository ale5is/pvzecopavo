#!/usr/bin/env python3
"""Unit tests for Renderer2D-compatible GLES2 unlit shader drafts."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("generate_unlit_renderer2d_drafts.py")
SPEC = importlib.util.spec_from_file_location("unlit_renderer2d_generator", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class UnlitRenderer2DDraftTests(unittest.TestCase):
    def test_existing_target_2_is_preserved_and_pass_tag_changes(self):
        samples = {
            "MyBaseShader": """Shader "MyBaseShader"
{
    Pass
    {
        Tags { "LightMode" = "UniversalForward" }
        HLSLPROGRAM
        #pragma target 2.0
        #pragma vertex vert
        #pragma fragment frag
        ENDHLSL
    }
}""",
            "LitBaseShader": """Shader "LitBaseShader"
{
    Pass
    {
        Tags { "LightMode" = "UniversalForward" }
        HLSLPROGRAM
        #pragma target 2.0
        #pragma vertex vert
        #pragma fragment frag
        ENDHLSL
    }
}""",
        }
        for key, source in samples.items():
            with self.subTest(shader=key):
                shader_name = TOOL.SHADERS[key][1]
                draft = TOOL.transform(source, shader_name)
                self.assertEqual(draft.count('"LightMode" = "SRPDefaultUnlit"'), 1)
                self.assertNotIn('"LightMode" = "UniversalForward"', draft)
                self.assertEqual(draft.count("#pragma target 2.0"), 1)
                self.assertEqual(draft.count("#pragma vertex vert"), 1)

    def test_missing_target_2_is_inserted_for_game_unit_shader(self):
        source = """Shader "Unlit/GameUnitShader"
{
    Pass
    {
        Tags { "LightMode" = "UniversalForward" }
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        ENDHLSL
    }
}"""
        draft = TOOL.transform(source, "Unlit/GameUnitShader")
        self.assertIn("#pragma target 2.0\n        #pragma vertex vert", draft)
        self.assertEqual(draft.count("#pragma target 2.0"), 1)
        self.assertEqual(draft.count('"LightMode" = "SRPDefaultUnlit"'), 1)

    def test_integrated_shader_is_idempotent(self):
        source = """Shader "MyBaseShader"
{
    Pass
    {
        Tags { "LightMode" = "SRPDefaultUnlit" }
        HLSLPROGRAM
        #pragma target 2.0
        #pragma vertex vert
        #pragma fragment frag
        ENDHLSL
    }
}"""
        self.assertEqual(TOOL.transform(source, "MyBaseShader"), source)

    def test_rejects_non_gles2_target_and_missing_or_duplicate_pass_tag(self):
        with self.assertRaises(ValueError):
            TOOL.transform(
                """Shader "MyBaseShader"
{
    Pass
    {
        Tags { "LightMode" = "UniversalForward" }
        HLSLPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        ENDHLSL
    }
}""",
                "MyBaseShader",
            )
        with self.assertRaises(ValueError):
            TOOL.transform('Shader "MyBaseShader" { SubShader {} }', "MyBaseShader")
        with self.assertRaises(ValueError):
            TOOL.transform(
                """Shader "MyBaseShader"
{
    Pass { Tags { "LightMode" = "UniversalForward" } }
    Pass { Tags { "LightMode" = "UniversalForward" } }
}""",
                "MyBaseShader",
            )


if __name__ == "__main__":
    unittest.main()
