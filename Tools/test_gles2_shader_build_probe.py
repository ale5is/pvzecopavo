#!/usr/bin/env python3
"""Guard the reproducible GLES2 shader-only Android build probe."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/Editor/GLES2ShaderBuildProbe.cs"


class GLES2ShaderBuildProbeTests(unittest.TestCase):
    def test_probe_compiles_both_fallbacks_for_android_gles2(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn("GraphicsDeviceType.OpenGLES2", source)
        self.assertIn("BuildTarget.Android", source)
        self.assertIn("BuildOptions.Development | BuildOptions.StrictMode", source)
        self.assertIn("PlayerSettings.colorSpace = ColorSpace.Gamma", source)
        self.assertIn("PlayerSettings.colorSpace = originalColorSpace", source)
        self.assertIn("Assets/Shader/LitPlantShader2.shader", source)
        self.assertIn("Assets/Shader/Shader Graphs_CausticEffect.shader", source)
        self.assertIn("Assets/Shader/MyBaseShader.shader", source)
        self.assertIn("Assets/Shader/LitBaseShader.shader", source)
        self.assertIn("Assets/Shader/Unlit_GameUnitShader.shader", source)
        self.assertIn("Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader", source)
        self.assertIn("Assets/TextMesh Pro/Shaders/TMP_Sprite.shader", source)
        self.assertIn('"Assets/TextMesh Pro/Shaders/TMPro_Properties.cginc"', source)
        self.assertIn("CopyProbeInclude(", source)
        self.assertIn("Assets/Material/AMaterial_Base.mat", source)
        self.assertIn("Assets/Material/AMaterial_P2Lit.mat", source)
        self.assertIn("Assets/Material/BaseUnitShader_Mat.mat", source)
        self.assertIn("BuildPipeline.BuildPlayer(options)", source)
        self.assertIn("TextMeshProUGUI", source)
        self.assertIn("text.ForceMeshUpdate()", source)
        self.assertIn('EnableKeyword("OUTLINE_ON")', source)
        self.assertIn('EnableKeyword("UNDERLAY_ON")', source)
        self.assertIn('EnableKeyword("UNDERLAY_INNER")', source)
        self.assertIn("typeof(RectMask2D)", source)
        self.assertIn("typeof(Mask)", source)
        self.assertIn("signature[0] != 0x50", source)
        self.assertIn("signature[1] != 0x4B", source)
        self.assertIn("new[] { GraphicsDeviceType.OpenGLES2 }", source)
        self.assertIn("File.Exists(outputPath)", source)
        self.assertIn("SHA256.Create()", source)
        self.assertIn('Path.GetTempPath()', source)
        self.assertNotIn('"Library/GLES2ShaderProbe.apk"', source)
        audit_runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("ValidateTmpGles2Shader(", audit_runner)
        self.assertIn('"#pragma target 2.0"', audit_runner)
        self.assertIn('Shader.Find(shaderName)', audit_runner)

    def test_probe_restores_player_settings_and_removes_temporary_assets(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn("GetUseDefaultGraphicsAPIs(BuildTarget.Android)", source)
        self.assertIn("GetGraphicsAPIs(BuildTarget.Android)", source)
        self.assertIn("SetUseDefaultGraphicsAPIs(BuildTarget.Android, useDefaultApis)", source)
        self.assertIn("SetUseDefaultGraphicsAPIs(BuildTarget.Android, false)", source)
        self.assertIn("SetGraphicsAPIs(BuildTarget.Android, originalApis)", source)
        self.assertIn("originalExportAsGoogleAndroidProject", source)
        self.assertIn("SceneManager.SetActiveScene(originalActiveScene)", source)
        self.assertIn("Refusing to overwrite an existing probe folder", source)
        self.assertIn("AssetDatabase.DeleteAsset(ProbeRoot)", source)
        self.assertIn('OpenSceneMode.Single', source)
        self.assertIn('SceneManager.sceneCount > 1', source)
        self.assertIn('File.Delete(BuildPath)', source)

    def test_probe_handles_batchmode_untitled_scene_without_discarding_dirty_scene(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn("bool hasSavedActiveScene", source)
        self.assertIn("activeScene.isDirty", source)
        self.assertIn("NewSceneMode.Single", source)
        self.assertIn("NewSceneMode.Additive", source)
        self.assertIn("Save the current untitled scene before running the GLES2 probe", source)


if __name__ == "__main__":
    unittest.main()
