import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GAME_MANAGER = (
    (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
    + (ROOT / "Assets/Scripts/00_Core/GameManager.Progress.cs").read_text(encoding="utf-8")
)
STORE = (ROOT / "Assets/Scripts/00_Core/LevelProgressStore.cs").read_text(encoding="utf-8")
EDITOR_TEST = (ROOT / "Assets/Editor/LevelProgressStoreMigration.cs").read_text(encoding="utf-8")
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


class LevelProgressStoreTests(unittest.TestCase):
    def test_game_manager_keeps_profile_and_scene_facade(self):
        load = method_body(GAME_MANAGER, "public void LoadLvInfo(")
        save = method_body(GAME_MANAGER, "public void SaveLvInfo(")
        lookup = method_body(GAME_MANAGER, "public LvSave GetLvSave(")
        self.assertIn("IsValidProfileDirectory(lastSavePath)", load)
        self.assertIn("TryGetSelectedSeriesCounts(", load)
        self.assertIn("out int adventure", load)
        self.assertNotIn("SelectMap.Instance.SelectedStone", load)
        self.assertIn("LevelProgressStore.Load(", load)
        self.assertIn("LevelProgressStore.Save(file, CurrLvSeries, keyChars)", save)
        self.assertIn("LevelProgressStore.RecordLevelResult(", save)
        self.assertIn("LevelProgressStore.GetFirstSeries(CurrLvSeries)", lookup)
        self.assertIn("LevelProgressStore.FindSave(CurrLvSeries, LVid)", lookup)

    def test_game_manager_uses_scene_owned_map_series_context(self):
        first_load = method_body(GAME_MANAGER, "private void FirstLoadLvSeries(")
        counts = method_body(GAME_MANAGER, "public bool TryGetSelectedSeriesCounts(")
        self.assertIn("MapSeriesSelectionRegistry.Current", first_load)
        self.assertIn("mapSelection.TrySelectSeries(series)", first_load)
        self.assertIn("MapSeriesSelectionRegistry.Current", counts)
        self.assertIn("mapSelection.TryGetSelectedSeriesCounts(", counts)
        self.assertNotIn("SelectMap.Instance", GAME_MANAGER)

    def test_progress_store_has_no_scene_singleton_or_ui_dependency(self):
        for forbidden in (
            "GameManager.Instance", "SelectMap.Instance", "LV.Instance", "LVManager.Instance",
            "UIManager.Instance", "MonoBehaviour",
        ):
            with self.subTest(forbidden=forbidden):
                self.assertNotIn(forbidden, STORE)

    def test_progress_store_owns_recovery_normalization_and_result_rules(self):
        load = method_body(STORE, "public static LvSeries Load(")
        record = method_body(STORE, "public static bool RecordLevelResult(")
        for token in ('file + ".bak"', "legacyFile + \".bak\"", "seriesId * 10000", "seriesId * 11000", "seriesId * 12000"):
            with self.subTest(token=token):
                self.assertIn(token, load)
        self.assertIn("while (series.LvSavesMiniGame.Count > miniGameCount)", load)
        self.assertIn("while (series.LvSavesPuzzle.Count > puzzleCount)", load)
        self.assertIn("save.PassNum++", record)
        self.assertIn("save.HardPNum++", record)
        self.assertIn("passTime < save.PassTime", record)
        self.assertIn("passTime < save.HardPTime", record)
        self.assertIn("LvSave save = FindSave(series, levelId)", record)
        self.assertIn("public static LvSave FindSave(LvSeries series, int levelId)", STORE)

    def test_editor_runs_real_progress_recovery_and_result_cases(self):
        for case in (
            "Canonical level progress save failed.",
            "Empty canonical progress did not recover from the backup.",
            "Legacy Wsave filename was not recovered.",
            "A slower easy run replaced the best time or missed its counter.",
            "Hard best time/pass count did not update correctly.",
        ):
            with self.subTest(case=case):
                self.assertIn(case, EDITOR_TEST)
        self.assertIn("LevelProgressStoreMigration.ValidateCurrentProject();", RUNNER)
        self.assertIn("IMapSeriesSelectionContext", EDITOR_TEST)
        self.assertNotIn("SelectMap.Instance.SelectedStone.AdventureLvNum", EDITOR_TEST)


if __name__ == "__main__":
    unittest.main()
