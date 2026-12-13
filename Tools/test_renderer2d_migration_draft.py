#!/usr/bin/env python3
"""Static contract tests for the non-imported Renderer2D/GLES2 Editor migration draft."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Tools" / "MigrationDrafts" / "ConfigureRenderer2DAndGLES2.cs"


class Renderer2DMigrationDraftTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.text = SOURCE.read_text(encoding="utf-8")

    def test_targets_exact_six_pipeline_assets(self):
        paths = re.findall(r'"(Assets/Settings/[^"]+_PipelineAsset\.asset)"', self.text)
        self.assertEqual(len(paths), 6)
        self.assertEqual(len(set(paths)), 6)
        self.assertIn("Assets/Settings/Medium_PipelineAsset.asset", paths)
        self.assertIn("Assets/Settings/Very Low_PipelineAsset.asset", paths)
        self.assertIn("Assets/Settings/Very High_PipelineAsset.asset", paths)

    def test_preserves_forward_renderer_and_default_index(self):
        self.assertIn('FindProperty("m_RendererDataList")', self.text)
        self.assertIn('FindProperty("m_DefaultRendererIndex")', self.text)
        self.assertIn("defaultIndex.intValue != 0", self.text)
        self.assertIn("is UniversalRendererData", self.text)
        self.assertIn("GetArrayElementAtIndex(1).objectReferenceValue = renderer2D", self.text)

    def test_camera_uses_secondary_renderer_only_in_gameplay_scene(self):
        self.assertIn('private const string GameplayScenePath = "Assets/Scenes/level0.unity";', self.text)
        self.assertIn('FindProperty("m_RendererIndex")', self.text)
        self.assertIn("cameraRendererIndex.intValue = 1", self.text)
        self.assertIn("activeScene.path != GameplayScenePath", self.text)

    def test_renderer_asset_requires_blend_style_zero(self):
        self.assertIn('private const string Renderer2DAssetPath =', self.text)
        self.assertIn('FindProperty("m_LightBlendStyles")', self.text)
        self.assertIn("blendStyles.arraySize < 1", self.text)

    def test_gles2_is_appended_without_reordering_existing_apis(self):
        self.assertIn("PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)", self.text)
        self.assertIn("updated.Add(GraphicsDeviceType.OpenGLES2)", self.text)
        self.assertIn("PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false)", self.text)
        self.assertIn("PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, updated.ToArray())", self.text)
        self.assertIn("GraphicsDeviceType.Vulkan", self.text)
        self.assertIn("GraphicsDeviceType.OpenGLES3", self.text)

    def test_draft_is_outside_unity_assets(self):
        self.assertFalse(str(SOURCE).replace("\\", "/").startswith(
            str(ROOT / "Assets").replace("\\", "/")
        ))


if __name__ == "__main__":
    unittest.main()
