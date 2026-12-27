"""Static regression checks for the GameplayUI chooser presentation port."""
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class ChooserPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IChooserPresentation.cs").read_text(encoding="utf-8")
        cls.manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/ChooserPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.almanac = (ROOT / "Assets/Scripts/02_StartScene/AlmanacScence.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.validator = (ROOT / "Assets/Editor/ChooserPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_contract_hides_concrete_chooser_types(self):
        self.assertNotRegex(self.contract, r"\b(?:SeedChooser|ZombieChooser)\b")
        for signature in (
            "void SetChooserType(SeedBankType type)",
            "void ChangeChooser()",
            "int GetPlantPageCount()",
            "int GetZombiePageCount()",
            "UIPlantCardNC[] GetPlantCardInfos(int page)",
            "UIPlantCardNC[] GetZombieCardInfos(int page)",
        ):
            self.assertIn(signature, self.contract)

    def test_ui_manager_discovers_one_provider_and_keeps_event_facade(self):
        self.assertNotRegex(self.manager, r"\[SerializeField\]\s+public\s+(?:SeedChooser|ZombieChooser)\s+")
        self.assertIn("OfType<IChooserPresentation>()", self.manager)
        self.assertIn("if (chooserPresentations.Length > 1)", self.manager)
        self.assertIn("else if (chooserPresentations.Length == 1)", self.manager)
        self.assertIn("chooserPresentationOwner = null;", self.manager)
        self.assertIn("chooserPresentationOwner?.SetChooserType(type)", self.manager)
        self.assertIn("chooserPresentationOwner?.ChangeChooser()", self.manager)
        self.assertRegex(self.manager, r"public\s+void\s+ChangeChooser\s*\(\)")

    def test_adapter_owns_original_targets_and_preserves_selection_behavior(self):
        self.assertIn("[SerializeField] private SeedChooser seedChooser;", self.adapter)
        self.assertIn("[SerializeField] private ZombieChooser zombieChooser;", self.adapter)
        for behavior in (
            "seedChooser.gameObject.SetActive(true)",
            "seedChooser.gameObject.SetActive(false)",
            "zombieChooser.gameObject.SetActive(true)",
            "zombieChooser.gameObject.SetActive(false)",
            "bool seed = !seedChooser.gameObject.activeSelf;",
            "seedChooser.Pages.Count",
            "zombieChooser.Pages.Count",
        ):
            self.assertIn(behavior, self.adapter)

    def test_almanac_uses_card_and_page_contract_without_changing_card_updates(self):
        self.assertNotIn("UIManager.Instance.seedChooser", self.almanac)
        self.assertNotIn("UIManager.Instance.zombieChooser", self.almanac)
        for call in (
            "GetPlantCardInfos(0)",
            "GetZombieCardInfos(0)",
            "GetPlantPageCount()",
            "GetZombiePageCount()",
            "GetPlantCardInfos(PageNum)",
            "GetZombieCardInfos(PageNum)",
            "PageNum = (PageNum + 1) % pageCount;",
            "cardSlots[i].UpdateInfo(cardInfos[i])",
            "cardSlots[i].ResetInfo()",
        ):
            self.assertIn(call, self.almanac)

    def test_scene_moves_only_the_two_chooser_edges_and_keeps_both_events(self):
        manager = re.search(r"(?ms)^--- !u!114 &5764\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        adapter = re.search(r"(?ms)^--- !u!114 &196579837\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        canvas = re.search(r"(?ms)^--- !u!1 &914\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        battle = re.search(r"(?ms)^--- !u!1 &1153\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        self.assertNotRegex(manager, r"(?m)^  (?:seedChooser|zombieChooser):")
        self.assertIn("seedChooser: {fileID: 5330}", adapter)
        self.assertIn("zombieChooser: {fileID: 4972}", adapter)
        self.assertIn("guid: 2d7e9a4c1b6f4380a5c2e8d1f7093b64", adapter)
        self.assertNotIn("- component: {fileID: 196579837}", canvas)
        self.assertIn("- component: {fileID: 196579837}", battle)
        self.assertIn("m_IsActive: 0", battle)
        self.assertIn("m_GameObject: {fileID: 1153}", adapter)
        events = re.findall(
            r"(?ms)^      - m_Target: \{fileID: 5764\}\n"
            r"        m_TargetAssemblyTypeName: UIManager, Assembly-CSharp\n"
            r"        m_MethodName: ChangeChooser\n"
            r"        m_Mode: 1\n        m_Arguments:.*?\n        m_CallState: 2$",
            self.scene,
        )
        self.assertEqual(2, len(events))
        self.assertEqual(2, len(re.findall(r"(?m)^        m_MethodName: ChangeChooser$", self.scene)))
        self.assertIn("guid: 8466c52d214e82d276afb185ab57640e", self.scene)
        self.assertIn("guid: e4fb64d36261b57f914fb92f9b35391c", self.scene)

    def test_editor_validator_is_wired_and_checks_saved_reopened_scene(self):
        self.assertIn("ChooserPresentationMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("if (wasLoaded && scene.isDirty)", self.validator)
        self.assertNotIn("EditorSceneManager.IsDirty(scene)", self.validator)
        self.assertIn("MigrateAdapterToBattleRoot();", self.validator)
        self.assertIn("File.Replace(temporaryPath, ScenePath, null)", self.validator)
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", self.validator)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.validator)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.validator)
        self.assertIn('File.ReadAllText(ScenePath).Replace("\\r\\n", "\\n").Replace(\'\\r\', \'\\n\')', self.validator)
        self.assertIn("providers.Length != 1", self.validator)
        self.assertIn("adapter.isActiveAndEnabled", self.validator)
        self.assertIn("typeof(ChooserPresentationAdapter).GetMethod(\"OnEnable\", flags) != null", self.validator)
        self.assertIn("LocalFileId(adapter) != AdapterId", self.validator)
        self.assertIn("LocalFileId(seedChooser) != SeedChooserId", self.validator)
        self.assertIn("LocalFileId(zombieChooser) != ZombieChooserId", self.validator)


if __name__ == "__main__":
    unittest.main()
