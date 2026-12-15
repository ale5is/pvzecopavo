import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GAME_MANAGER = (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
STORE = (ROOT / "Assets/Scripts/00_Core/GameSettingsStore.cs").read_text(encoding="utf-8")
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
        self.assertIn("Screen.fullScreen = setting.isFullScreen", load)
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
