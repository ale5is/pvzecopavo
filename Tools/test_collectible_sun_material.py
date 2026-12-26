#!/usr/bin/env python3
"""Keep collectible suns on the 2D-lit radian shader used by their animation."""
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
SUN_MATERIAL = ROOT / "Assets/Material/CollectibleSunLitRadians.mat"
SUN_PREFAB = ROOT / "Assets/GameObject/Sun.prefab"
SUN_SHADER = ROOT / "Assets/Shader/LitPlantShader2.shader"
SUN_SHADER_GUID = "5f08538bc3ba7c04d9dcc3c540ed7e38"
SUN_MATERIAL_GUID = "9dbb8bdf2d444838ac52cc76e580b795"


class CollectibleSunMaterialTests(unittest.TestCase):
    def test_sun_material_keeps_radian_3d_animation_and_urp_2d_lighting(self):
        material = SUN_MATERIAL.read_text(encoding="utf-8")
        shader_ref = re.search(
            r"m_Shader:\s*\{fileID:\s*4800000,\s*guid:\s*([0-9a-f]+)",
            material,
        )
        self.assertIsNotNone(shader_ref)
        self.assertEqual(shader_ref.group(1), SUN_SHADER_GUID)

        shader = SUN_SHADER.read_text(encoding="utf-8")
        for contract in (
            'Tags { "LightMode" = "Universal2D" }',
            'Tags { "LightMode" = "NormalsRendering" }',
            'Tags { "LightMode" = "UniversalForward" }',
            "float3 TransformPlantVertex(float3 position)",
            "sin(_AngleX)",
            "sin(_AngleY)",
        ):
            with self.subTest(contract=contract):
                self.assertIn(contract, shader)

    def test_all_three_collectible_sun_layers_use_the_dedicated_material(self):
        prefab = SUN_PREFAB.read_text(encoding="utf-8")
        self.assertEqual(prefab.count(f"guid: {SUN_MATERIAL_GUID}, type: 2"), 3)


if __name__ == "__main__":
    unittest.main()
