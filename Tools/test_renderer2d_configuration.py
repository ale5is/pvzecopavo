#!/usr/bin/env python3
"""Guard the URP 2D renderer asset wiring and Editor audit gate."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
CONFIGURATOR = ROOT / "Assets/Editor/ConfigurePvZRenderer2D.cs"
RUNNER = ROOT / "Assets/Editor/ProjectAuditRunner.cs"


class Renderer2DConfigurationTests(unittest.TestCase):
    def test_configurator_preserves_forward_default_and_assigns_gameplay_camera(self):
        source = CONFIGURATOR.read_text(encoding="utf-8")
        self.assertIn("t:UniversalRenderPipelineAsset", source)
        self.assertIn("pipelineGuids.Length != 6", source)
        self.assertIn("m_RendererDataList", source)
        self.assertIn("m_DefaultRendererIndex", source)
        self.assertIn("defaultIndex.intValue != 0", source)
        self.assertIn("rendererIndex.intValue = 1", source)
        self.assertIn('"Assets/Scenes/CameraPresentation.unity"', source)
        self.assertIn('renderer2D.lightBlendStyles[0].name != "Multiply"', source)
        self.assertIn("blendMode.enumValueIndex != 1", source)

    def test_editor_audit_requires_renderer_data_and_camera_selection(self):
        source = RUNNER.read_text(encoding="utf-8")
        self.assertIn("AuditRenderer2DConfiguration();", source)
        self.assertIn("renderer2DConfigurationFailures > 0", source)
        self.assertIn("Renderer2DData", source)
        self.assertIn("rendererIndex.intValue != 1", source)
        self.assertIn('"Assets/Scenes/CameraPresentation.unity"', source)


if __name__ == "__main__":
    unittest.main()
