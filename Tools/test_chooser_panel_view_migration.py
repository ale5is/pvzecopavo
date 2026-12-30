import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
MOVED_FIELDS = ("Pages", "ForGetSizeNc", "ChangeChooserBtn", "CallBtn", "LookGroundBtn")
ADAPTER_FIELDS = ("pages", "forGetSizeNc", "changeChooserButton", "callButton", "lookGroundButton")
SEED_TARGETS = (4295, 4605, 4915, 4599, 4656, 4114)
ZOMBIE_TARGETS = (4689, 5386, 3993, 4097, 4834)


class ChooserPanelViewMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.seed = (ROOT / "Assets/Scripts/05_UI/SeedChooser.cs").read_text(encoding="utf-8")
        cls.zombie = (ROOT / "Assets/Scripts/05_UI/ZombieChooser.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/IChooserPanelView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/ChooserPanelViewAdapter.cs").read_text(encoding="utf-8")
        cls.chooser_port = (ROOT / "Assets/Scripts/05_UI/ChooserPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.card_animation = (ROOT / "Assets/Scripts/05_UI/UIPlantCardAnimation.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/ChooserPanelPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.events = list(csv.DictReader(stream))

    def _block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_shared_view_contract_and_adapter_own_all_five_binding_kinds(self):
        self.assertIn("public interface IChooserPanelView", self.contract)
        self.assertIn("List<Transform> Pages", self.contract)
        self.assertIn("UIPlantCardNC[] GetPageCards(int pageIndex)", self.contract)
        self.assertIn("SetPageActive(int pageIndex, bool active)", self.contract)
        for field in ADAPTER_FIELDS:
            with self.subTest(field=field):
                self.assertRegex(self.adapter, rf"(?m)^\s*\[SerializeField\]\s+private\s+.+\s+{field}(?:\s*=.*)?;$")
        self.assertIn("MonoBehaviour, IChooserPanelView", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_seed_chooser_uses_lazy_view_and_keeps_compatibility_properties(self):
        self.assertIn("private IChooserPanelView View", self.seed)
        self.assertIn("OfType<IChooserPanelView>().ToArray()", self.seed)
        self.assertIn("view.GetPageCards(", self.seed)
        self.assertIn("view.SetPageActive(", self.seed)
        self.assertIn("view.SetControlActive(", self.seed)
        self.assertIn("List<Transform> Pages", self.seed)
        self.assertIn("UIPlantCardNC ForGetSizeNc", self.seed)
        for field in MOVED_FIELDS:
            with self.subTest(field=field):
                self.assertNotRegex(self.seed, rf"(?m)^\s*public\s+(?:List<Transform>|UIPlantCardNC|Transform)\s+{field}\s*;")

    def test_zombie_chooser_uses_lazy_view_and_keeps_compatibility_properties(self):
        self.assertIn("private IChooserPanelView View", self.zombie)
        self.assertIn("OfType<IChooserPanelView>().ToArray()", self.zombie)
        self.assertIn("view.GetPageCards(", self.zombie)
        self.assertIn("view.SetPageActive(", self.zombie)
        self.assertIn("view.SetControlActive(", self.zombie)
        self.assertIn("List<Transform> Pages", self.zombie)
        self.assertIn("UIPlantCardNC ForGetSizeNc", self.zombie)
        for field in MOVED_FIELDS:
            with self.subTest(field=field):
                self.assertNotRegex(self.zombie, rf"(?m)^\s*public\s+(?:List<Transform>|UIPlantCardNC|Transform)\s+{field}\s*;")

    def test_scene_moves_exact_seed_and_zombie_targets_to_same_object_adapters(self):
        seed_go = self._block(1, 486)
        zombie_go = self._block(1, 102)
        seed_controller = self._block(114, 5330)
        zombie_controller = self._block(114, 4972)
        seed_adapter = self._block(114, 196579866)
        zombie_adapter = self._block(114, 196579867)
        self.assertIn("m_Name: SeedChooser", seed_go)
        self.assertIn("- component: {fileID: 196579866}", seed_go)
        self.assertIn("m_Name: ZombieChooser", zombie_go)
        self.assertIn("- component: {fileID: 196579867}", zombie_go)
        self.assertIn("guid: 8466c52d214e82d276afb185ab57640e", seed_controller)
        self.assertIn("battlePlayerList: {fileID: 5914}", seed_controller)
        self.assertIn("startButton: {fileID: 5939}", seed_controller)
        self.assertIn("guid: e4fb64d36261b57f914fb92f9b35391c", zombie_controller)
        self.assertIn("startButton: {fileID: 6243}", zombie_controller)
        for field in MOVED_FIELDS:
            with self.subTest(field=field):
                self.assertNotRegex(seed_controller, rf"(?m)^  {re.escape(field)}:")
                self.assertNotRegex(zombie_controller, rf"(?m)^  {re.escape(field)}:")
        self.assertIn("m_GameObject: {fileID: 486}", seed_adapter)
        self.assertIn("m_GameObject: {fileID: 102}", zombie_adapter)
        for target_id in SEED_TARGETS:
            with self.subTest(seed_target=target_id):
                self.assertIn(f"fileID: {target_id}", seed_adapter)
        for target_id in ZOMBIE_TARGETS:
            with self.subTest(zombie_target=target_id):
                self.assertIn(f"fileID: {target_id}", zombie_adapter)

    def test_existing_chooser_and_card_animation_callers_keep_compatibility(self):
        self.assertIn("seedChooser.Pages.Count", self.chooser_port)
        self.assertIn("zombieChooser.Pages.Count", self.chooser_port)
        self.assertIn("seedChooser.ChangeChooserBtn", self.chooser_port)
        self.assertIn("zombieChooser.ChangeChooserBtn", self.chooser_port)
        self.assertIn("SeedChooser.Instance.ForGetSizeNc", self.card_animation)

    def test_editor_validator_is_registered_and_checks_lazy_fixture_and_scene_reopen(self):
        self.assertIn("ChooserPanelPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("seed.CurrPage = 1", self.editor)
        self.assertIn("chooserPort.GetPlantPageCount() != 2", self.editor)
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("chooserPort.gameObject != battleRoot", self.editor)
        self.assertIn("BattleGameObjectId", self.editor)
        self.assertIn("chooserPort.isActiveAndEnabled", self.editor)

    def test_canvas_inventory_tracks_eleven_adapter_bindings_and_no_stale_controller_fields(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "ChooserPanelViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] in ("SeedChooser", "ZombieChooser") and row["source_property"] in (
            "Pages.Array.data[0]", "Pages.Array.data[1]", "ForGetSizeNc", "ChangeChooserBtn", "CallBtn", "LookGroundBtn",
        )]
        self.assertEqual(11, len(adapter_rows))
        self.assertEqual([], stale_rows)

    def test_no_persistent_unity_events_target_the_moved_controllers_or_adapters(self):
        moved_ids = ("5330", "4972", "196579866", "196579867")
        self.assertFalse(any(
            any(row.get("target_component_file_id", "").endswith("-" + file_id + "-0") for file_id in moved_ids)
            for row in self.events
        ))


if __name__ == "__main__":
    unittest.main()
