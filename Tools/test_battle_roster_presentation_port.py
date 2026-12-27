#!/usr/bin/env python3
"""Guard the LVManager-to-Canvas battle roster presentation boundary."""

import importlib.util
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location(
    "battle_roster_presentation_report", ROOT / "Tools/generate_battle_roster_presentation_report.py"
)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class BattleRosterPresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rows = TOOL.read_graph()
        cls.report = TOOL.build_report(cls.rows)
        cls.lv_manager = (
            (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IBattlePlayerRosterPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/BattlePlayerListPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.shovel = (ROOT / "Assets/Scripts/05_UI/Shovel.cs").read_text(encoding="utf-8")
        cls.ui_manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.gameplay_scene = (ROOT / "Assets/Scenes/GameplayWorld.unity").read_text(encoding="utf-8")

    def test_contract_is_narrow_and_data_only(self):
        self.assertIn("interface IBattlePlayerRosterPresentation", self.contract)
        self.assertIn("bool LoadAllSeedBank(List<string> players, List<int> cardNumbers)", self.contract)
        self.assertIn("void PlayShovelAnimation(Vector2 gridPos, int sound, string playerName)", self.contract)
        self.assertNotIn("MonoBehaviour", self.contract)

    def test_ui_manager_caches_one_active_canvas_roster_provider(self):
        self.assertFalse((ROOT / "Assets/Scripts/00_Core/BattlePlayerRosterPresentationRegistry.cs").exists())
        self.assertIn("ResolveBattlePlayerRosterPresentation();", self.ui_manager)
        self.assertIn("OfType<IBattlePlayerRosterPresentation>()", self.ui_manager)
        self.assertIn("behaviour.enabled && behaviour.gameObject.activeInHierarchy", self.ui_manager)
        self.assertNotIn("behaviour.isActiveAndEnabled", self.ui_manager)
        self.assertIn("public IBattlePlayerRosterPresentation BattlePlayerRosterPresentation", self.ui_manager)
        self.assertNotIn("BattlePlayerRosterPresentationRegistry", self.adapter)
        self.assertNotIn("private void OnEnable()", self.adapter)
        self.assertNotIn("private void OnDisable()", self.adapter)

    def test_adapter_owns_the_old_ui_binding_and_activation_order(self):
        self.assertIn("playerListObject.SetActive(true)", self.adapter)
        self.assertIn("battlePlayerList.LoadAllSeedBank(players, cardNumbers)", self.adapter)
        self.assertIn("battlePlayerList.PlayShovelAnimation(gridPos, sound, playerName)", self.adapter)

    def test_both_shovel_paths_dispatch_through_the_canvas_adapter(self):
        dispatch = "UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation("
        self.assertEqual(2, self.shovel.count(dispatch))
        self.assertIn("gridPointByMouse.Position, 2, GameManager.Instance.LocalPlayerSave.playerName", self.shovel)
        self.assertIn("gridPointByMouse.Position, 1, GameManager.Instance.LocalPlayerSave.playerName", self.shovel)
        self.assertNotIn("UIManager.Instance.BattlePlayerList", self.shovel)
        self.assertNotIn("BattlePlayerList.Instance.PlayShovelAnimation", self.shovel)
        self.assertNotIn("BattlePlayerList", self.ui_manager)

    def test_editor_validator_reopens_read_only_and_checks_original_adapter_target(self):
        validator = (ROOT / "Assets/Editor/BattlePlayerRosterShovelPresentationMigration.cs").read_text(encoding="utf-8")
        validate = validator.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("if (scene.isDirty)", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("SceneManager.GetSceneByPath(ScenePath)", validator)
        self.assertIn("managerObject.FindProperty(\"BattlePlayerList\") != null", validator)
        self.assertIn("adapter.BoundPlayerList != playerList", validator)
        self.assertIn("ResolveBattlePlayerRosterPresentation", validator)
        self.assertIn("!object.ReferenceEquals(manager.BattlePlayerRosterPresentation, adapter)", validator)
        self.assertIn('RegexCount(shovelSource, "UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation(") != 2', validator)
        self.assertIn("Regex.Escape(value)", validator)
        self.assertIn("if (playerList.gameObject.activeSelf)", validator)
        self.assertIn("BattlePlayerList GameObject 1069 must retain its inactive startup state", validator)
        self.assertIn("PlayShovelAnimation", validator)

    def test_lvmanager_uses_only_the_port_not_direct_canvas_components(self):
        self.assertIn("UIManager.Instance.BattlePlayerRosterPresentation", self.lv_manager)
        self.assertIn("presentation.LoadAllSeedBank(", self.lv_manager)
        self.assertNotRegex(self.lv_manager, r"\[SerializeField\]\s+private\s+BattlePlayerList\s+battlePlayerList")
        self.assertNotRegex(self.lv_manager, r"\[SerializeField\]\s+private\s+FlagMeter\s+FlagMeterui")

    def test_exact_canvas_binding_and_scene_serialization_are_preserved(self):
        row = self.report[0]
        self.assertEqual("196579828", row["source_component_local_file_id"])
        self.assertEqual("5914", row["target_component_local_file_id"])
        self.assertEqual("Canvas", row["source_gameobject_path"])
        self.assertEqual("Canvas/Battle/PlayerList", row["target_gameobject_path"])
        canvas_adapter = self.scene.split("--- !u!114 &196579828", 1)[1].split("--- !u!", 1)[0]
        self.assertIn("battlePlayerList: {fileID: 5914}", canvas_adapter)
        manager_component = self.scene.split("--- !u!114 &5764", 1)[1].split("--- !u!", 1)[0]
        self.assertNotIn("BattlePlayerList:", manager_component)
        self.assertIn("m_IsActive: 1", self.scene.split("--- !u!1 &914", 1)[1].split("--- !u!", 1)[0])
        player_list_object = self.scene.split("--- !u!1 &1069", 1)[1].split("--- !u!", 1)[0]
        self.assertIn("m_Name: PlayerList", player_list_object)
        self.assertIn("m_IsActive: 0", player_list_object)
        manager_component = self.gameplay_scene.split("--- !u!114 &5454", 1)[1].split("--- !u!", 1)[0]
        self.assertNotIn("battlePlayerList:", manager_component)
        self.assertNotIn("FlagMeterui:", manager_component)

    def test_written_report_matches_the_exact_unity_graph(self):
        import csv
        with (ROOT / "AuditReports/53-battle-player-roster-presentation-binding.csv").open(encoding="utf-8-sig", newline="") as stream:
            self.assertEqual(self.report, list(csv.DictReader(stream)))


if __name__ == "__main__":
    unittest.main()
