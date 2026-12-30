#!/usr/bin/env python3
"""Guard the isolated Unity 2022.3 Android GLES2 validation build entry point."""

from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/Editor/BuildCI.cs"


class AndroidGLES2BuildCITests(unittest.TestCase):
    def test_gles2_build_overrides_only_android_api_and_uses_gamma(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn("public static void BuildAndroidGLES2()", source)
        self.assertIn("const BuildTarget target = BuildTarget.Android", source)
        self.assertIn("PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.OpenGLES2 })", source)
        self.assertIn("PlayerSettings.colorSpace = ColorSpace.Gamma", source)
        self.assertIn("BuildOptions.StrictMode", source)
        self.assertNotIn("BuildOptions.Development", source)
        self.assertIn("PAVOPVZ-GLES2-validation.apk", source)

    def test_gles2_build_restores_every_temporary_player_setting(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn("GetUseDefaultGraphicsAPIs(target)", source)
        self.assertIn("GetGraphicsAPIs(target)", source)
        self.assertIn("ColorSpace originalColorSpace = PlayerSettings.colorSpace", source)
        self.assertIn("originalExportAsGoogleAndroidProject", source)
        self.assertIn("finally", source)
        self.assertIn("SetGraphicsAPIs(target, originalGraphicsApis)", source)
        self.assertIn("SetUseDefaultGraphicsAPIs(target, originalUseDefaultGraphicsApis)", source)
        self.assertIn("PlayerSettings.colorSpace = originalColorSpace", source)
        self.assertIn("EditorUserBuildSettings.exportAsGoogleAndroidProject = originalExportAsGoogleAndroidProject", source)

    def test_philips_qm152e_profile_temporarily_targets_armv7_only(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn("public static void BuildAndroidGLES2Armv7()", source)
        self.assertIn("AndroidArchitecture originalArchitectures = PlayerSettings.Android.targetArchitectures", source)
        self.assertIn("PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7", source)
        self.assertIn("BuildAndroidGLES2Armv7(\"Builds/Android/Validation/PAVOPVZ-PhilipsQM152E-ARMv7-GLES2-validation.apk\")", source)
        self.assertIn("PlayerSettings.Android.targetArchitectures = originalArchitectures", source)
        self.assertIn("AndroidPreferredInstallLocation originalInstallLocation = PlayerSettings.Android.preferredInstallLocation", source)
        self.assertIn("PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.ForceInternal", source)
        self.assertIn("PlayerSettings.Android.preferredInstallLocation = originalInstallLocation", source)
        self.assertIn("PlayerSettings.Android.forceSDCardPermission = true", source)
        self.assertIn("PlayerSettings.Android.forceSDCardPermission = originalForceSDCardPermission", source)
        self.assertIn("BuildAndroidGLES2Armv7FrontendRefactor", source)
        self.assertIn("private static void BuildAndroidGLES2(string outputPath)", source)
        self.assertIn("Build(target, outputPath, BuildOptions.StrictMode)", source)

    def test_manual_github_workflow_builds_armv7_only_philips_profile(self):
        workflow = (ROOT / ".github/workflows/pvz-validation-builds.yml").read_text(encoding="utf-8")
        self.assertIn("PavoPvZ.Editor.BuildCI.BuildAndroidGLES2Armv7", workflow)
        self.assertIn("Builds/Android/Validation/PAVOPVZ-PhilipsQM152E-ARMv7-GLES2-validation.apk", workflow)
        self.assertIn("lib/armeabi-v7a/", workflow)
        self.assertIn("must not contain ARM64 libraries", workflow)
        self.assertIn("if grep -q 'lib/arm64-v8a/'", workflow)
        self.assertIn("pvz-philips-qm152e-android5-armv7-gles2", workflow)

    def test_existing_desktop_and_default_android_build_entries_remain(self):
        source = SOURCE.read_text(encoding="utf-8")
        self.assertIn('Build(BuildTarget.StandaloneWindows64, "Builds/Windows/PAVOPVZ.exe")', source)
        self.assertIn('Build(BuildTarget.Android, "Builds/Android/PAVOPVZ.apk")', source)


if __name__ == "__main__":
    unittest.main()
