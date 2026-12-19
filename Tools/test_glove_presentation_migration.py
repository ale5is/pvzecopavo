import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SPRITES = (
    ("AllGlove1", "allGlove1", "Assets/Sprite/AllGlove1.asset", "8e6296719e28937479d024da272ca8df"),
    ("AllGlove2", "allGlove2", "Assets/Sprite/AllGlove2.asset", "5159e29e44d536145b28901ae5a4fe21"),
    ("PlantGlove1", "plantGlove1", "Assets/Sprite/PlantGlove1.asset", "61670f899e7c4a9438c0d92ec0d19383"),
    ("PlantGlove2", "plantGlove2", "Assets/Sprite/PlantGlove2.asset", "72d69caa487b0214299bfc41a2cb9cf6"),
    ("ZombieGlove1", "zombieGlove1", "Assets/Sprite/ZombieGlove1.asset", "11e375039e1d5934fae20cc19c5d9a9c"),
    ("ZombieGlove2", "zombieGlove2", "Assets/Sprite/ZombieGlove2.asset", "5bccfcdc4beed704ebc4b124135045dc"),
)


class GlovePresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.glove = (ROOT / "Assets/Scripts/05_UI/Glove.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/IGloveView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/GloveViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/GlovePresentationMigration.cs").read_text(encoding="utf-8")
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

    def test_contract_and_adapter_own_six_sprites_and_lazy_cursor_child(self):
        self.assertIn("public interface IGloveView", self.contract)
        self.assertIn("Transform GloveImage { get; }", self.contract)
        self.assertIn("MonoBehaviour, IGloveView", self.adapter)
        for _, field, _, _ in SPRITES:
            with self.subTest(field=field):
                self.assertRegex(self.adapter, rf"(?m)^\s*\[SerializeField\]\s+private\s+Sprite\s+{field};$")
        self.assertIn('transform.Find("glove")', self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable|OnDisable)\s*\(")

    def test_glove_keeps_writable_compatibility_properties_and_input_context(self):
        for name, _, _, _ in SPRITES:
            with self.subTest(property=name):
                self.assertRegex(self.glove, rf"(?s)public\s+Sprite\s+{name}\s*\{{.*?get\s*=>\s*View.*?set\s*\{{.*?View\.")
                self.assertNotRegex(self.glove, rf"(?m)^\s*public\s+Sprite\s+{name}\s*;")
        self.assertRegex(self.glove, r"(?m)^\s*public\s+Transform\s+Indicator;")
        self.assertIn("IGloveSeedBankContext seedBankContext", self.glove)
        self.assertIn("BindSeedBankContext", self.glove)
        self.assertIn("UnbindSeedBankContext", self.glove)
        self.assertIn("IPointerClickHandler", self.glove)
        self.assertIn("IPointerEnterHandler", self.glove)
        self.assertIn("IPointerExitHandler", self.glove)
        self.assertNotIn("gloveImg", self.glove)
        self.assertNotRegex(self.glove, r"(?m)^\s*private\s+void\s+Start\s*\(")
        self.assertIn("View.GloveImage", self.glove)

    def test_scene_moves_six_sprite_refs_to_same_object_adapter_and_preserves_cursor_hierarchy(self):
        go = self._block(1, 158)
        controller = self._block(114, 5019)
        adapter = self._block(114, 196579876)
        child_go = self._block(1, 936)
        child_transform = self._block(224, 4475)
        child_image = self._block(114, 1760620984)
        self.assertIn("m_Name: Glove", go)
        self.assertIn("- component: {fileID: 5019}", go)
        self.assertIn("- component: {fileID: 196579876}", go)
        self.assertIn("m_GameObject: {fileID: 158}", adapter)
        self.assertIn("m_Name: glove", child_go)
        self.assertIn("m_GameObject: {fileID: 936}", child_transform)
        self.assertIn("m_GameObject: {fileID: 936}", child_image)
        self.assertIn("Indicator: {fileID: 0}", controller)
        for name, field, _, guid in SPRITES:
            with self.subTest(sprite=name):
                self.assertNotRegex(controller, rf"(?m)^  {name}:")
                self.assertIn(f"{field}: {{fileID: 21300000, guid: {guid}, type: 2}}", adapter)

    def test_all_six_sprite_asset_paths_and_guids_are_documented(self):
        for _, field, asset_path, guid in SPRITES:
            with self.subTest(field=field):
                self.assertIn(asset_path, self.editor)
                self.assertIn(guid, self.editor)

    def test_editor_validator_is_registered_and_checks_runtime_cursor_and_saved_scene_reopen(self):
        self.assertIn("GlovePresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)
        self.assertIn("gloveImage.GetValue(controller)", self.editor)
        self.assertIn("LocalFileId(imageTransform) != 4475", self.editor)
        self.assertIn("LocalFileId(image) != 1760620984", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertNotIn("EditorSceneManager.SaveScene", self.editor)

    def test_canvas_inventory_tracks_six_adapter_assets_and_no_stale_glove_fields(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "GloveViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "Glove" and row["source_property"] in tuple(x[0] for x in SPRITES)]
        self.assertEqual(6, len(adapter_rows))
        self.assertEqual({"158"}, {row["source_gameobject_file_id"] for row in adapter_rows})
        self.assertEqual({"Canvas/Inicio/Glove"}, {row["source_gameobject_path"] for row in adapter_rows})
        self.assertEqual([], stale_rows)

    def test_no_persistent_unity_events_target_glove_or_its_view_adapter(self):
        moved_ids = ("5019", "196579876")
        self.assertFalse(any(
            any(row.get("target_component_file_id", "").endswith("-" + file_id + "-0") for file_id in moved_ids)
            for row in self.events
        ))


if __name__ == "__main__":
    unittest.main()
