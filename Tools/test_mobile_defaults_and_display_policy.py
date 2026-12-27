import re
import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


class MobileDefaultsAndDisplayPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.set_panel = read("Assets/Scripts/05_UI/SetPanel.cs") + read("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs")
        cls.setting_save = read("Assets/Scripts/04_Save/Models/SettingSave.cs")
        cls.settings_store = read("Assets/Scripts/00_Core/GameSettingsStore.cs")
        cls.mobile_resolution = read("Assets/Scripts/00_Core/MobileDisplayResolution.cs")
        cls.resolution_options = read("Assets/Scripts/00_Core/DisplayResolutionOptionsCatalog.cs")
        cls.frame_rate_catalog = read("Assets/Scripts/00_Core/FrameRateCatalog.cs")
        cls.setting_save = read("Assets/Scripts/04_Save/Models/SettingSave.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.mobile_camera = read("Assets/Scripts/00_Core/MobileAspectCamera.cs")
        cls.mobile_canvas = read("Assets/Scripts/00_Core/MobileCanvasScalerPolicy.cs")
        cls.boot = read("Assets/Scenes/Boot.unity")
        cls.gameplay_ui = read("Assets/Scenes/GameplayUI.unity")
        cls.camera_scene = read("Assets/Scenes/CameraPresentation.unity")

    def test_held_plant_selection_is_disabled_for_new_profiles_and_scene_defaults(self):
        self.assertRegex(self.seed_bank, r"public bool CardSelector\s*=\s*false\s*;")
        self.assertIn("CardSelector: 0", self.camera_scene)
        self.assertRegex(self.setting_save, r"public bool isCardSelector\s*=\s*false\s*;")
        # Existing explicit user preferences remain loadable; only the default changes.
        self.assertIn('json.IndexOf("\\\"isCardSelector\\\""', self.settings_store)
        self.assertIn("seedBankSettingsContext.CardSelector = save.isCardSelector;", self.set_panel)

    def test_60_fps_is_applied_even_without_a_settings_file(self):
        self.assertRegex(self.set_panel, r"public int FrameType\s*=\s*0\s*;")
        start = self.set_panel.split("private void Start()", 1)[1].split("private void PlayButtonSound()", 1)[0]
        self.assertIn("Application.targetFrameRate = SetFrameType(FrameType);", start)
        self.assertIn("QualitySettings.vSyncCount = isVsync ? 1 : 0;", start)
        frame_zero = re.search(r"case 0:\s*return new FrameRateOption\(0, 60, \"60\"\);", self.frame_rate_catalog)
        self.assertIsNotNone(frame_zero)
        self.assertIn("FrameRateCatalog.Resolve(frameType)", self.set_panel)
        self.assertIn("public int FrameType = 0;", self.setting_save)
        self.assertIn("public bool isCardSelector = false;", self.setting_save)
        self.assertIn("public bool CardSelector = false;", self.seed_bank)

    def test_mobile_resolution_selector_changes_render_scale_not_physical_panel_mode(self):
        self.assertIn("MobileDisplayResolution.AppendOptions(destination);", self.resolution_options)
        self.assertIn("MobileDisplayResolution.TryApply(width, height, out string error)", self.set_panel)
        self.assertIn("pipeline.renderScale = GetRenderScale(width, height);", self.mobile_resolution)
        self.assertIn("new Vector2Int(960, 540)", self.mobile_resolution)
        self.assertIn("new Vector2Int(1920, 1080)", self.mobile_resolution)
        mobile_branch = self.set_panel.split("if (IsMobileResolutionPlatform())", 1)[1].split("Screen.SetResolution(", 1)[0]
        self.assertIn("MobileDisplayResolution.TryApply", mobile_branch)

    def test_mobile_camera_and_canvas_policies_are_wired_into_runtime_scenes(self):
        camera_guid = re.search(r"guid:\s*([0-9a-f]{32})", read("Assets/Scripts/00_Core/MobileAspectCamera.cs.meta")).group(1)
        canvas_guid = re.search(r"guid:\s*([0-9a-f]{32})", read("Assets/Scripts/00_Core/MobileCanvasScalerPolicy.cs.meta")).group(1)
        self.assertIn(camera_guid, self.boot)
        self.assertIn(camera_guid, self.camera_scene)
        self.assertIn(canvas_guid, self.boot)
        self.assertIn(canvas_guid, self.gameplay_ui)
        self.assertIn("targetCamera.rect = new Rect(0f, 0f, 1f, 1f);", self.mobile_camera)
        self.assertIn("CalculateOrthographicSize(", self.mobile_camera)
        self.assertIn("referenceSize * targetAspect / screenAspect", self.mobile_camera)
        self.assertIn("targetCamera.orthographicSize = referenceOrthographicSize;", self.mobile_camera)
        migration = read("Assets/Editor/MobileDisplayMigration.cs")
        self.assertIn('aspectCameraSource.Contains("CalculateOrthographicSize")', migration)
        self.assertNotIn('aspectCameraSource.Contains("CalculateViewportRect")', migration)
        self.assertIn("CanvasScaler.ScreenMatchMode.Shrink", self.mobile_canvas)
        self.assertIn("CanvasScaler.ScreenMatchMode.Expand", self.mobile_canvas)


if __name__ == "__main__":
    unittest.main()
