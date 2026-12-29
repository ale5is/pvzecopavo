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
