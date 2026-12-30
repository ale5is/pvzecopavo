import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GAME_MANAGER = (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
UI_MANAGER = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
STORE = (ROOT / "Assets/Scripts/00_Core/GameSettingsStore.cs").read_text(encoding="utf-8")
SETTINGS = (ROOT / "Assets/Scripts/04_Save/Models/SettingSave.cs").read_text(encoding="utf-8")
SET_PANEL = (
    (ROOT / "Assets/Scripts/05_UI/SetPanel.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs").read_text(encoding="utf-8")
)
RESOLUTION_OPTIONS = (ROOT / "Assets/Scripts/00_Core/DisplayResolutionOptionsCatalog.cs").read_text(encoding="utf-8")
GAMEPLAY_UI = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
PLAYER_SETTINGS = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
EDITOR_TEST = (ROOT / "Assets/Editor/GameSettingsStoreMigration.cs").read_text(encoding="utf-8")
RUNNER = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method body: {signature}")


class GameSettingsStoreTests(unittest.TestCase):
    def test_game_manager_keeps_settings_application_facade(self):
        load = method_body(GAME_MANAGER, "private void LoadSetting(")
        save = method_body(GAME_MANAGER, "public void SaveSetting(")
        self.assertIn("GameSettingsStore.TryLoad(", load)
        self.assertIn("UIManager.Instance.SetPanel.SaveInit(setting)", load)
        self.assertIn("ResolveSavedProfilePath(setting.lastLoadSavePath)", load)
        self.assertNotIn("Screen.fullScreen = setting.isFullScreen", load)
        self.assertIn("FullScreenMode.ExclusiveFullScreen", SET_PANEL)
        self.assertIn("FullScreenMode.Windowed", SET_PANEL)
        self.assertIn("GameSettingsStore.Save(", save)
        self.assertIn("AudioManager.Instance.BgmVolume", save)
        self.assertIn("SkyManager.Instance.isRainFog", save)
        self.assertIn("seedBankPersistenceContext.CardSelector", save)

    def test_settings_store_has_no_presentation_or_scene_singleton_dependency(self):
        for forbidden in (
            "GameManager.Instance", "UIManager.Instance", "AudioManager.Instance",
            "SkyManager.Instance", "SeedBank.Instance", "Screen.", "MonoBehaviour",
        ):
            with self.subTest(forbidden=forbidden):
                self.assertNotIn(forbidden, STORE)

    def test_store_owns_backup_read_and_normalization(self):
        load = method_body(STORE, "public static bool TryLoad(")
        for token in (
            'file + ".bak"', "hasKnownSetting", "NormalizeVolume", "Mathf.Clamp(parsed.FrameType, 0, 5)",
            "isMaxPerformance", "normalQualityLevel",
        ):
            with self.subTest(token=token):
                self.assertIn(token, load)
        self.assertIn("ProfileStorageService.TryWriteFile", method_body(STORE, "public static bool Save("))

    def test_legacy_resolution_defaults_migrate_to_1080p_and_current_choice_is_preserved(self):
        load = method_body(STORE, "public static bool TryLoad(")
        save = method_body(STORE, "public static bool Save(")
        self.assertIn("CurrentResolutionPreferenceVersion = 2", STORE)
        self.assertIn("CurrentFrameDisplayPreferenceVersion = 1", STORE)
        self.assertIn("parsed.resolutionPreferenceVersion < CurrentResolutionPreferenceVersion", load)
        self.assertIn("parsed.frameDisplayPreferenceVersion < CurrentFrameDisplayPreferenceVersion", load)
        self.assertIn("parsed.isDisFrame = true", load)
        self.assertIn("parsed.isF1080P = true", load)
        self.assertIn("setting.resolutionPreferenceVersion = CurrentResolutionPreferenceVersion", save)
        self.assertIn("setting.frameDisplayPreferenceVersion = CurrentFrameDisplayPreferenceVersion", save)
        self.assertIn("public int resolutionPreferenceVersion = 1;", SETTINGS)
        self.assertIn("public int frameDisplayPreferenceVersion = 1;", SETTINGS)
        self.assertIn("public bool isDisFrame = true;", SETTINGS)
        self.assertIn("public int resolutionWidth = 1920;", SETTINGS)
        self.assertIn("public int resolutionHeight = 1080;", SETTINGS)
        self.assertIn("public bool is1080P = true;", SET_PANEL)
        self.assertIn("public bool isDisFrame = true;", SET_PANEL)
        self.assertIn("is1080P: 1", GAMEPLAY_UI)
        self.assertIn("defaultScreenWidth: 1920", PLAYER_SETTINGS)
        self.assertIn("defaultScreenHeight: 1080", PLAYER_SETTINGS)
        self.assertIn("defaultIsNativeResolution: 0", PLAYER_SETTINGS)
        self.assertEqual(1, GAMEPLAY_UI.count("m_ScreenMatchMode: 2"))
        self.assertIn("guid: 4d71398e0b878c34dba1dcd8ebef3c35", GAMEPLAY_UI)
        mobile_scaler = (ROOT / "Assets/Scripts/00_Core/MobileCanvasScalerPolicy.cs").read_text(encoding="utf-8")
        self.assertIn("CanvasScaler.ScreenMatchMode.Shrink", mobile_scaler)
        self.assertIn("CanvasScaler.ScreenMatchMode.Expand", mobile_scaler)
        boot_scene = (ROOT / "Assets/Scenes/Boot.unity").read_text(encoding="utf-8")
        self.assertEqual(1, boot_scene.count("m_ScreenMatchMode: 2"))
        self.assertIn("guid: 4d71398e0b878c34dba1dcd8ebef3c35", boot_scene)
        self.assertIn("ApplyStartupResolution();", SET_PANEL)
        self.assertIn("Application.isMobilePlatform", SET_PANEL)
        self.assertIn("SetPanel?.ApplyStartupResolution()", UI_MANAGER)
        self.assertIn("FullScreenMode.ExclusiveFullScreen", SET_PANEL)
        self.assertIn("FullScreenMode.Windowed", SET_PANEL)
        self.assertIn("Screen.resolutions", SET_PANEL)
        self.assertIn("resolutionOptionsForFullscreen == isFullScreen", SET_PANEL)
        self.assertIn("width > desktopWidth || height > desktopHeight", RESOLUTION_OPTIONS)
        self.assertIn("ChangeResolution(1)", SET_PANEL)
        self.assertIn("ChangeResolution(-1)", SET_PANEL)
        self.assertIn("public void SyncFullScreenState()", SET_PANEL)
        self.assertIn("SetPanel?.SyncFullScreenState()", UI_MANAGER)

    def test_no_settings_file_applies_the_scene_1080p_default(self):
        load = method_body(GAME_MANAGER, "private void LoadSetting(")
        start = method_body(SET_PANEL, "private void Start(")
        self.assertIn("UIManager.Instance.SetPanel.ApplyStartupResolution()", load)
        self.assertIn("public void ApplyStartupResolution()", SET_PANEL)
        self.assertIn("UIManager.Instance.SetFrameDisplayVisible(isDisFrame)", start)
        self.assertIn("SetFrameDisplayVisible(SetPanel == null || SetPanel.isDisFrame)", UI_MANAGER)

    def test_editor_runs_real_filesystem_settings_cases(self):
        for case in (
            "Canonical settings save failed.",
            "Empty canonical settings did not fall back to the normalized backup.",
            "Legacy settings defaults were not applied.",
            "Settings persistence left a temporary file behind.",
        ):
            with self.subTest(case=case):
                self.assertIn(case, EDITOR_TEST)
        self.assertIn("GameSettingsStoreMigration.ValidateCurrentProject();", RUNNER)


if __name__ == "__main__":
    unittest.main()
