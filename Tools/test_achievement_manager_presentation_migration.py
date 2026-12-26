import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class AchievementManagerPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ASSETS / "Scripts/05_UI/AcvmentManager.cs").read_text(encoding="utf-8")
        cls.catalog = (ASSETS / "Scripts/00_Core/AchievementCatalog.cs").read_text(encoding="utf-8")
        cls.progress = (ASSETS / "Scripts/00_Core/AchievementProgressService.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/IAcvmentManagerView.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/00_Core/AcvmentManagerPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/AcvmentManagerPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/FrontendCatalog.unity").read_text(encoding="utf-8")

    def test_controller_keeps_gameplay_awards_and_delegates_presentation(self):
        self.assertIn("private IAcvmentManagerView view", self.controller)
        self.assertIn("OfType<IAcvmentManagerView>().ToArray()", self.controller)
        self.assertIn("StatsRecorder.AddStatsNum(StatsEnum.OverAcvNum)", self.controller)
        self.assertIn("GameManager.Instance.SaveSAInfo()", self.controller)
        self.assertIn("AchievementCatalog.GetName(achiv)", self.controller)
        self.assertIn("View?.ShowAchievements(savedCounts)", self.controller)
        self.assertIn("progress.TryRecord(achiv, save)", self.controller)
        self.assertIn("progress.ResetLevel()", self.controller)
        self.assertNotIn("CurrLvOverAcv", self.controller)
        self.assertNotIn("GetOnlyOne", self.controller)
        for presentation_detail in ("Instantiate(", "SpriteRenderer", "TextMesh", "GetAchivName(", "GetAchivContent(", "AchivPrefab", "EmptyIcon", "AcvIcons"):
            self.assertNotIn(presentation_detail, self.controller)

    def test_catalog_preserves_all_17_achievement_names_and_descriptions(self):
        self.assertIn("IReadOnlyList<Acvname> DisplayOrder", self.catalog)
        self.assertEqual(self.catalog.count("case Acvname."), 34)
        for name in ("Potato5", "Cherry25", "Popcorn4", "Squash10", "IceShroom20", "ClickMoney100", "SunFull", "RollNut5", "Plant49", "UnitAsOne", "Sunflower200", "Money100w", "LuckCorn5", "UltimateKill", "CheatSquash50", "ChaosZombie", "FlatSquash"):
            self.assertIn("Acvname." + name, self.catalog)

    def test_adapter_owns_rows_icons_and_progress_rendering(self):
        self.assertIn("MonoBehaviour, IAcvmentManagerView", self.adapter)
        for detail in ("Instantiate(achivPrefab, transform)", "transform.Find(\"AcvIcons\")", "transform.Find(\"AcvTitle\")", "transform.Find(\"AcvContent\")", "transform.Find(\"AcvOverNum\")", "AchievementCatalog.GetName(achievement)", "AchievementCatalog.GetDescription(achievement)", "loadedCounts[i].text"):
            self.assertIn(detail, self.adapter)
        self.assertIn("void ShowAchievements(IReadOnlyList<int> savedCounts);", self.contract)

    def test_progress_service_owns_duplicate_suppression_and_counter_rules(self):
        self.assertIn("HashSet<Acvname> completedThisLevel", self.progress)
        self.assertIn("Acvname.Plant49", self.progress)
        self.assertIn("Acvname.Money100w", self.progress)
        self.assertIn("completedThisLevel.Contains(achievement)", self.progress)
        self.assertIn("completedThisLevel.Clear()", self.progress)
        self.assertIn("previousCount == 0", self.progress)
        self.assertIn("previousCount + 1", self.progress)
        self.assertIn("previousCount < int.MaxValue", self.progress)
        self.assertIn("while (savedCounts.Count < requiredCount)", self.progress)
        self.assertIn("new AchievementProgressResult(true, firstCompletion, savedCounts[index])", self.progress)

    def test_editor_audit_requires_progress_service_ownership(self):
        self.assertIn("typeof(AchievementProgressService)", self.editor)
        self.assertIn("AchievementProgressService.TryRecord", self.editor)
        self.assertIn("CurrLvOverAcv", self.editor)
        self.assertIn("GetOnlyOne", self.editor)
        self.assertIn("ValidateProgressServiceBehavior()", self.editor)
        self.assertIn("Single-completion achievement must remain capped", self.editor)
        self.assertIn("Repeatable achievement must increment once per level", self.editor)
        self.assertIn("saturate safely", self.editor)

    def test_frontend_scene_preserves_controller_and_moves_original_bindings(self):
        game_object = re.search(r"(?ms)^--- !u!1 &707\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        controller = re.search(r"(?ms)^--- !u!114 &5566\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        adapter = re.search(r"(?ms)^--- !u!114 &196580120\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        self.assertIn("m_Name: AcvmentScence", game_object)
        self.assertIn("- component: {fileID: 5566}", game_object)
        self.assertIn("- component: {fileID: 196580120}", game_object)
        self.assertIn("guid: d790ff077c13964cee316176e9318f6d", controller)
        self.assertIn("guid: 99584ad994b942ae83f9467cd4293938", adapter)
        self.assertIn("m_GameObject: {fileID: 707}", adapter)
        self.assertIn("achivPrefab: {fileID: 1709254077376921, guid: 3b2c1e68cdeb3864e84eda924ebeb83d, type: 3}", adapter)
        self.assertNotIn("AchivPrefab:", controller)
        self.assertNotIn("EmptyIcon:", controller)
        self.assertNotIn("AcvIcons:", controller)
        self.assertEqual(len(re.findall(r"^  - \{fileID: 21300000, guid:", adapter, re.MULTILINE)), 17)

    def test_editor_validation_is_registered_and_reopens_scene(self):
        self.assertIn("AcvmentManagerPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("AchievementCatalog.DisplayOrder.Distinct()", self.editor)
        self.assertIn("Enum.GetValues(typeof(Acvname))", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("AssetDatabase.AssetPathToGUID", self.editor)


if __name__ == "__main__":
    unittest.main()
