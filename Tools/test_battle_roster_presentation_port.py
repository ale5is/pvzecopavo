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
        cls.lv_manager = (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IBattlePlayerRosterPresentation.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/BattlePlayerRosterPresentationRegistry.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/BattlePlayerListPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/level0.unity").read_text(encoding="utf-8")

    def test_contract_is_narrow_and_data_only(self):
        self.assertIn("interface IBattlePlayerRosterPresentation", self.contract)
        self.assertIn("bool LoadAllSeedBank(List<string> players, List<int> cardNumbers)", self.contract)
        self.assertNotIn("MonoBehaviour", self.contract)

    def test_registry_has_scene_lifecycle_and_play_session_reset(self):
        self.assertIn("Register(IBattlePlayerRosterPresentation presentation)", self.registry)
        self.assertIn("Unregister(IBattlePlayerRosterPresentation presentation)", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)
        self.assertIn("ReferenceEquals(Current, presentation)", self.registry)

    def test_adapter_owns_the_old_ui_binding_and_activation_order(self):
        self.assertIn("BattlePlayerRosterPresentationRegistry.Register(this)", self.adapter)
        self.assertIn("BattlePlayerRosterPresentationRegistry.Unregister(this)", self.adapter)
        self.assertIn("playerListObject.SetActive(true)", self.adapter)
        self.assertIn("battlePlayerList.LoadAllSeedBank(players, cardNumbers)", self.adapter)

    def test_lvmanager_uses_only_the_port_not_direct_canvas_components(self):
        self.assertIn("BattlePlayerRosterPresentationRegistry.Current", self.lv_manager)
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
        manager_component = self.scene.split("--- !u!114 &5454", 1)[1].split("--- !u!", 1)[0]
        self.assertNotIn("battlePlayerList:", manager_component)
        self.assertNotIn("FlagMeterui:", manager_component)

    def test_written_report_matches_the_exact_unity_graph(self):
        import csv
        with (ROOT / "AuditReports/53-battle-player-roster-presentation-binding.csv").open(encoding="utf-8-sig", newline="") as stream:
            self.assertEqual(self.report, list(csv.DictReader(stream)))


if __name__ == "__main__":
    unittest.main()
