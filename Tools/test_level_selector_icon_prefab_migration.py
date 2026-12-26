import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PREFAB_PATH = "Assets/GameObject/MapInfoIcon.prefab"
PREFAB_GUID = "09d34825c25c90148a9d70dfca0f1995"
PREFAB_FILE_ID = 1709254077376921


class LevelSelectorIconPrefabMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/05_UI/LevelSelector.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/ILevelSelectorPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/LevelSelectorPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/LevelSelectorPresentationMigration.cs").read_text(encoding="utf-8")
        cls.inventory_generator = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.events = list(csv.DictReader(stream))

    def _block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_interface_and_adapter_own_map_icon_prefab(self):
        self.assertIn("GameObject IconPrefab { get; set; }", self.contract)
        self.assertIn("void CreateMapIcon(Sprite mapSprite)", self.contract)
        self.assertIn("[SerializeField] private GameObject iconPrefab", self.adapter)
        self.assertRegex(self.adapter, r"(?s)public\s+GameObject\s+IconPrefab\s*\{.*?get\s*=>\s*iconPrefab;.*?set\s*=>\s*iconPrefab\s*=")
        self.assertIn("Instantiate(iconPrefab)", self.adapter)
        self.assertNotIn("CreateMapIcon(GameObject prefab", self.adapter)

    def test_controller_keeps_writable_compatibility_property_and_level_display_controllers(self):
        self.assertRegex(self.controller, r"(?s)public\s+GameObject\s+IconPrefab\s*\{.*?get\s*=>\s*Presentation.*?set\s*\{.*?Presentation\.IconPrefab")
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+GameObject\s+IconPrefab\s*;")
        self.assertIn("private ILevelSelectorPresentation Presentation", self.controller)
        self.assertIn("ResolvePresentation();", self.controller)
        for field in ("DisPlay1", "DisPlay2", "DisPlay3", "DisPlay4"):
            self.assertRegex(self.controller, rf"(?m)^\s*public\s+LevelDisPlay\s+{field};")
        self.assertIn("Presentation.CreateMapIcon(mapBase.GotoSprite)", self.controller)

    def test_scene_moves_exact_prefab_reference_to_existing_same_object_adapter(self):
        controller = self._block(114, 5607)
        adapter = self._block(114, 196579850)
        self.assertIn("m_GameObject: {fileID: 753}", controller)
        self.assertIn("m_GameObject: {fileID: 753}", adapter)
        self.assertNotRegex(controller, r"(?m)^  IconPrefab:")
        self.assertIn(f"iconPrefab: {{fileID: {PREFAB_FILE_ID}, guid: {PREFAB_GUID}, type: 3}}", adapter)
        for field, file_id in (("DisPlay1", 6122), ("DisPlay2", 1789396819), ("DisPlay3", 937330542), ("DisPlay4", 744667144)):
            self.assertIn(f"{field}: {{fileID: {file_id}}}", controller)

    def test_editor_validator_checks_prefab_identity_and_rejects_legacy_serialization(self):
        self.assertIn(PREFAB_PATH, self.editor)
        self.assertIn(PREFAB_GUID, self.editor)
        self.assertIn(str(PREFAB_FILE_ID), self.editor)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)
        self.assertIn("controller.IconPrefab = null", self.editor)
        self.assertIn('serialized.FindProperty("iconPrefab")', self.editor)
        self.assertIn('legacy.FindProperty(field)', self.editor)
        self.assertIn('"IconPrefab"', self.editor)
        fixture = self.editor.split("private static void ValidateCompatibilityFixture()", 1)[1].split("private static void ValidateScene", 1)[0]
        self.assertLess(fixture.index("owner.SetActive(false);"), fixture.index("owner.AddComponent<LevelSelector>()"))
        self.assertGreater(fixture.count("LevelSelector.Instance != previousInstance"), 1)
        self.assertIn('row["property_path"] == "m_GameObject"', self.inventory_generator)
        self.assertIn('source_owner_rows[0]["target_local_file_id"]', self.inventory_generator)

    def test_canvas_inventory_tracks_one_adapter_asset_and_no_legacy_icon_prefab(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "LevelSelectorPresentationAdapter" and row["source_property"] == "iconPrefab"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "LevelSelector" and row["source_property"] == "IconPrefab"]
        display_rows = [row for row in self.field_inventory if row["source_component"] == "LevelSelector" and row["source_property"].startswith("DisPlay")]
        self.assertEqual(1, len(adapter_rows))
        self.assertEqual("753", adapter_rows[0]["source_gameobject_file_id"])
        self.assertEqual("Canvas/LevelSelect", adapter_rows[0]["source_gameobject_path"])
        self.assertEqual([], stale_rows)
        self.assertEqual(4, len(display_rows))

    def test_no_persistent_unity_event_targets_the_presentation_adapter(self):
        self.assertFalse(any(
            row.get("target_component_file_id", "").endswith("-196579850-0")
            for row in self.events
        ))


if __name__ == "__main__":
    unittest.main()
