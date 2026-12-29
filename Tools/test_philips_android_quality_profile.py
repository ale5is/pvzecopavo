from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]


class PhilipsAndroidQualityProfileTests(unittest.TestCase):
    def test_android_uses_very_low_quality_without_changing_other_platforms(self):
        source = (ROOT / "ProjectSettings/QualitySettings.asset").read_text(encoding="utf-8")
        self.assertIn("name: Very Low", source)
        self.assertIn("name: Low", source)
        self.assertIn("name: Medium", source)
        self.assertIn("Android: 0", source)
        self.assertIn("Standalone: 5", source)
        self.assertIn("Windows Store Apps: 5", source)

    def test_every_urp_profile_has_its_selected_lod_dither_texture(self):
        settings = ROOT / "Assets/Settings"
        profiles = sorted(settings.glob("*_PipelineAsset.asset"))
        self.assertGreaterEqual(len(profiles), 6)
        for profile in profiles:
            source = profile.read_text(encoding="utf-8")
            with self.subTest(profile=profile.name):
                if "m_LODCrossFadeDitheringType: 1" in source:
                    self.assertRegex(
                        source,
                        r"blueNoise64LTex: \{fileID: (?!0\})[0-9]+, guid: [0-9a-f]{32}, type: 3\}",
                    )

    def test_very_low_urp_profile_keeps_renderer2d_and_reduces_legacy_gpu_cost(self):
        source = (ROOT / "Assets/Settings/Very Low_PipelineAsset.asset").read_text(encoding="utf-8")
        self.assertIn("guid: 45358aa4b2226ce4bb57d44e29727d8b", source)
        self.assertIn("m_MainLightShadowsSupported: 0", source)
        self.assertIn("m_AdditionalLightShadowsSupported: 0", source)
        self.assertIn("m_AdditionalLightsCookieResolution: 256", source)
        self.assertIn("m_AdditionalLightsCookieFormat: 2", source)
        self.assertIn("m_SupportsLightCookies: 1", source)


if __name__ == "__main__":
    unittest.main()
