import csv
import re
import unittest
from pathlib import Path
from battle_player_list_source import read_battle_player_list_source


ROOT = Path(__file__).resolve().parents[1]
BINDINGS = (
    ("PlayerShow", 1556, 6339, 196579868, 329622703, 927588019, 2093904594, 5841),
    ("PlayerShow2", 475705161, 475705163, 196579869, 1437482179, 1202553517, 1606813771, 71418995),
    ("PlayerShow3", 1549315573, 1549315575, 196579870, 1324607855, 2067683584, 1482706695, 953539086),
    ("PlayerShow4", 968704165, 968704167, 196579871, 939135169, 1063993273, 769108209, 1341827512),
)
VISUAL_FIELDS = ("State", "MapSprite", "nameText")


class PlayerShowPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.player_show = (ROOT / "Assets/Scripts/03_Multiplayer/PlayerShow.cs").read_text(encoding="utf-8")
        cls.battle_player_list = read_battle_player_list_source(ROOT)
        cls.contract = (ROOT / "Assets/Scripts/05_UI/IPlayerShowView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/PlayerShowViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/PlayerShowPresentationMigration.cs").read_text(encoding="utf-8")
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

    def test_contract_and_adapter_own_only_three_visual_references(self):
        self.assertIn("public interface IPlayerShowView", self.contract)
        self.assertIn("Image State { get; set; }", self.contract)
        self.assertIn("Image MapSprite { get; set; }", self.contract)
        self.assertIn("Text NameText { get; set; }", self.contract)
        self.assertIn("MonoBehaviour, IPlayerShowView", self.adapter)
        for field in ("state", "mapSprite", "nameText"):
            with self.subTest(field=field):
                self.assertRegex(self.adapter, rf"(?m)^\s*\[SerializeField\]\s+private\s+.+\s+{field};$")
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable|OnDisable)\s*\(")

    def test_player_show_keeps_writable_compatibility_properties_and_gameplay_state(self):
        for name, type_name in (("State", "Image"), ("MapSprite", "Image"), ("nameText", "Text")):
            with self.subTest(property=name):
                self.assertRegex(self.player_show, rf"(?s)public\s+{type_name}\s+{name}\s*\{{.*?get\s*=>\s*View.*?set\s*\{{.*?View\.")
                self.assertNotRegex(self.player_show, rf"(?m)^\s*public\s+{type_name}\s+{name}\s*;")
        self.assertRegex(self.player_show, r"(?m)^\s*public\s+OnlineSeedBank\s+SeedBank;")
        self.assertRegex(self.player_show, r"(?m)^\s*public\s+PlantBase\s+plantInGrid;")
        self.assertRegex(self.player_show, r"(?m)^\s*public\s+ZombieBase\s+zombieInGrid;")
        self.assertIn("GetComponents<MonoBehaviour>()", self.player_show)
        self.assertIn("viewResolved", self.player_show)
        self.assertIn("State.color", self.player_show)
        self.assertIn("View.NameText", self.player_show)

    def test_all_four_same_object_adapters_preserve_exact_targets_and_seedbank_refs(self):
        for name, go_id, controller_id, adapter_id, state_id, map_id, text_id, seed_bank_id in BINDINGS:
            with self.subTest(player_show=name):
                go = self._block(1, go_id)
                controller = self._block(114, controller_id)
                adapter = self._block(114, adapter_id)
                self.assertIn(f"m_Name: {name}", go)
                self.assertIn(f"- component: {{fileID: {controller_id}}}", go)
                self.assertIn(f"- component: {{fileID: {adapter_id}}}", go)
                self.assertIn(f"m_GameObject: {{fileID: {go_id}}}", adapter)
                for field in VISUAL_FIELDS:
                    self.assertNotRegex(controller, rf"(?m)^  {field}:")
                self.assertIn(f"SeedBank: {{fileID: {seed_bank_id}}}", controller)
                self.assertIn("plantInGrid: {fileID: 0}", controller)
                self.assertIn("zombieInGrid: {fileID: 0}", controller)
                self.assertIn(f"state: {{fileID: {state_id}}}", adapter)
                self.assertIn(f"mapSprite: {{fileID: {map_id}}}", adapter)
                self.assertIn(f"nameText: {{fileID: {text_id}}}", adapter)

    def test_battle_player_list_and_pointer_handlers_keep_the_same_controller_api(self):
        for field in ("HostShow", "Player2Show", "Player3Show", "Player4Show"):
            self.assertRegex(self.battle_player_list, rf"(?m)^\s*public\s+PlayerShow\s+{field};")
        self.assertIn("show.nameText.text", self.battle_player_list)
        self.assertIn("show.MapSprite.sprite", self.battle_player_list)
        self.assertIn("show.IsPrepare", self.battle_player_list)
        self.assertIn("IPointerEnterHandler", self.player_show)
        self.assertIn("IPointerExitHandler", self.player_show)
        self.assertIn("public void OnPointerEnter", self.player_show)
        self.assertIn("public void OnPointerExit", self.player_show)

    def test_editor_validator_is_registered_and_reopens_without_saving_scene(self):
        self.assertIn("PlayerShowPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertNotIn("EditorSceneManager.SaveScene", self.editor)
        self.assertIn("show.SeedBank", self.editor)
        self.assertIn("show.plantInGrid != null", self.editor)
        self.assertIn("show.zombieInGrid != null", self.editor)

    def test_canvas_inventory_tracks_twelve_adapter_bindings_and_no_stale_visual_fields(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "PlayerShowViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "PlayerShow" and row["source_property"] in VISUAL_FIELDS]
        seed_bank_rows = [row for row in self.field_inventory if row["source_component"] == "PlayerShow" and row["source_property"] == "SeedBank"]
        self.assertEqual(12, len(adapter_rows))
        self.assertEqual([], stale_rows)
        self.assertEqual(4, len(seed_bank_rows))

    def test_no_persistent_unity_events_target_the_moved_player_show_components(self):
        moved_ids = ("6339", "475705163", "1549315575", "968704167", "196579868", "196579869", "196579870", "196579871")
        self.assertFalse(any(
            any(row.get("target_component_file_id", "").endswith("-" + file_id + "-0") for file_id in moved_ids)
            for row in self.events
        ))


if __name__ == "__main__":
    unittest.main()
