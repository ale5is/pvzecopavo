"""Protect inactive-safe fade presentation ownership and lifecycle."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
INTERFACE = ROOT / "Assets/Scripts/00_Core/IFadeEffectPresentation.cs"
FADE = ROOT / "Assets/Scripts/05_UI/FadeEffPanel.cs"
UI = ROOT / "Assets/Scripts/00_Core/UIManager.cs"
RESOLVER = ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs"
MAP = ROOT / "Assets/Scripts/01_Gameplay/World/GoOtherMap.cs"
WAVES = ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.Waves.cs"
VALIDATOR = ROOT / "Assets/Editor/FadeEffectPresentationMigration.cs"


class FadeEffectPresentationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.interface = INTERFACE.read_text(encoding="utf-8")
        cls.fade = FADE.read_text(encoding="utf-8")
        cls.ui = UI.read_text(encoding="utf-8")
        cls.resolver = RESOLVER.read_text(encoding="utf-8")
        cls.map = MAP.read_text(encoding="utf-8")
        cls.waves = WAVES.read_text(encoding="utf-8")
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_fade_contract_is_small_and_component_implements_it(self):
        for method in ("FadeOut", "FadeIn", "FadeOutIn"):
            self.assertIn(f"void {method}", self.interface)
            self.assertIn(f"public void {method}", self.fade)
        self.assertIn("IFadeEffectPresentation", self.fade)
        self.assertNotIn("static FadeEffPanel Instance", self.fade)

    def test_ui_manager_resolves_inactive_fade_provider(self):
        self.assertIn("private IFadeEffectPresentation fadeEffectPresentationOwner", self.ui)
        self.assertIn("public IFadeEffectPresentation FadeEffectPresentation", self.ui)
        self.assertIn("ResolveFadeEffectPresentation();", self.ui)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.resolver)
        self.assertIn("OfType<IFadeEffectPresentation>().ToArray()", self.resolver)

    def test_fade_view_activates_for_duration_and_deactivates_after_completion(self):
        self.assertIn("base.gameObject.SetActive(true)", self.fade)
        self.assertIn("yield return routine;", self.fade)
        self.assertIn("base.gameObject.SetActive(false)", self.fade)
        self.assertIn("private void OnDisable()", self.fade)

    def test_map_and_wave_callers_no_longer_depend_on_concrete_singleton(self):
        self.assertNotIn("FadeEffPanel.Instance", self.map)
        self.assertNotIn("FadeEffPanel.Instance", self.waves)
        self.assertIn("FadeEffectPresentation?.FadeIn()", self.map)
        self.assertIn("FadeEffectPresentation.FadeOutIn(", self.waves)

    def test_editor_validator_is_registered_and_preserves_inactive_scene_state(self):
        self.assertIn("GameplayUI.unity", self.validator)
        self.assertIn("provider.gameObject.activeSelf", self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("FadeEffectPresentationMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
