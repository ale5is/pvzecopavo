#!/usr/bin/env python3
"""Unit tests for the Renderer2D-compatible unlit shader drafts."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("generate_unlit_renderer2d_drafts.py")
SPEC = importlib.util.spec_from_file_location("unlit_renderer2d_generator", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class UnlitRenderer2DDraftTests(unittest.TestCase):
    def test_each_draft_changes_only_the_pass_tag(self):
        samples = {
            "MyBaseShader": 'Shader "MyBaseShader" { SubShader { Pass { Tags { "LightMode" = "UniversalForward" } HLSLPROGRAM float4 Frag() : SV_Target { return 1; } ENDHLSL } } }',
            "LitBaseShader": 'Shader "LitBaseShader" { SubShader { Pass { Tags { "LightMode" = "UniversalForward" } HLSLPROGRAM float4 Frag() : SV_Target { return 1; } ENDHLSL } } }',
            "Unlit_GameUnitShader": 'Shader "Unlit/GameUnitShader" { SubShader { Pass { Tags { "LightMode" = "UniversalForward" } HLSLPROGRAM float4 Frag() : SV_Target { return 1; } ENDHLSL } } }',
        }
        for key, source in samples.items():
            shader_name = TOOL.SHADERS[key][1]
            draft = TOOL.transform(source, shader_name)
            self.assertEqual(draft.count('"LightMode" = "SRPDefaultUnlit"'), 1)
            self.assertNotIn('"LightMode" = "UniversalForward"', draft)
            self.assertEqual(
                draft.replace('"LightMode" = "SRPDefaultUnlit"', '"LightMode" = "UniversalForward"'),
                source,
            )

    def test_rejects_missing_or_duplicate_pass_tag(self):
        with self.assertRaises(ValueError):
            TOOL.transform('Shader "MyBaseShader" { SubShader {} }', "MyBaseShader")
        with self.assertRaises(ValueError):
            TOOL.transform(
                'Shader "MyBaseShader" { SubShader { Pass { Tags { "LightMode" = "UniversalForward" } Pass { Tags { "LightMode" = "UniversalForward" } } } }',
                "MyBaseShader",
            )


if __name__ == "__main__":
    unittest.main()
