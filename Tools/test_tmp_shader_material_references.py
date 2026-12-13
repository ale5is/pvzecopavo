#!/usr/bin/env python3
"""Guard TMP materials against DummyShaderTextExporter shader references."""
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
EXPECTED = {
    "Assets/Resources/fonts & materials/LiberationSans SDF Material_0.mat": "fe393ace9b354375a9cb14cdbbc28be4",
    "Assets/Resources/fonts & materials/LiberationSans SDF Material.mat": "fe393ace9b354375a9cb14cdbbc28be4",
    "Assets/Resources/fonts & materials/LiberationSans SDF - Drop Shadow.mat": "fe393ace9b354375a9cb14cdbbc28be4",
    "Assets/Resources/fonts & materials/LiberationSans SDF - Outline.mat": "fe393ace9b354375a9cb14cdbbc28be4",
    "Assets/Material/TextMeshPro_Sprite.mat": "cf81c85f95fe47e1a27f6ae460cf182c",
    "Assets/Material/字魂扁桃体 Atlas Material.mat": "68e6db2ebdc24f95958faec2be5558d6",
    "Assets/Material/字魂扁桃体 Atlas Material_0.mat": "68e6db2ebdc24f95958faec2be5558d6",
    "Assets/Material/字魂扁桃体 Atlas Material_1.mat": "68e6db2ebdc24f95958faec2be5558d6",
    "Assets/Material/字魂扁桃体 Atlas Material_2.mat": "68e6db2ebdc24f95958faec2be5558d6",
}


class TMPShaderMaterialReferenceTests(unittest.TestCase):
    def test_tmp_materials_reference_functional_shaders(self):
        for relative_path, expected_guid in EXPECTED.items():
            with self.subTest(material=relative_path):
                source = (ROOT / relative_path).read_text(encoding="utf-8")
                match = re.search(r"m_Shader:\s*\{fileID:\s*4800000,\s*guid:\s*([0-9a-f]+)", source)
                self.assertIsNotNone(match)
                self.assertEqual(match.group(1), expected_guid)

    def test_dummy_textmeshpro_shader_assets_are_removed(self):
        self.assertFalse((ROOT / "Assets/Shader/TextMeshPro_Mobile_Distance Field.shader").exists())
        self.assertFalse((ROOT / "Assets/Shader/TextMeshPro_Sprite.shader").exists())
        self.assertFalse((ROOT / "Assets/Shader/TextMeshPro_Distance Field.shader").exists())

    def test_mobile_sdf_and_sprite_shaders_are_explicitly_gles2_compatible(self):
        sdf = (ROOT / "Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader").read_text(encoding="utf-8")
        sprite = (ROOT / "Assets/TextMesh Pro/Shaders/TMP_Sprite.shader").read_text(encoding="utf-8")
        for shader_name, source in (("TMP SDF Mobile", sdf), ("TMP Sprite", sprite)):
            with self.subTest(shader=shader_name):
                self.assertIn("#pragma target 2.0", source)
                self.assertIn("tex2D(", source)
                self.assertNotIn("Texture2D", source)
                self.assertNotIn("SamplerState", source)
                self.assertNotIn(".Sample(", source)
        self.assertIn("OUTLINE_ON", sdf)
        self.assertIn("UNDERLAY_ON UNDERLAY_INNER", sdf)
        self.assertIn("UNITY_UI_CLIP_RECT", sdf)
        self.assertIn("UNITY_UI_ALPHACLIP", sdf)
        self.assertIn("UNITY_UI_CLIP_RECT", sprite)
        self.assertIn("UNITY_UI_ALPHACLIP", sprite)

    def test_orphan_smiley_font_material_no_longer_references_deleted_shader(self):
        source = (ROOT / "Assets/Font/SmileySans-Oblique SDF.asset").read_text(encoding="utf-8")
        self.assertNotIn("e9411320ec4bdad408a39bd9ade59dda", source)
        self.assertIn("68e6db2ebdc24f95958faec2be5558d6", source)


if __name__ == "__main__":
    unittest.main()
