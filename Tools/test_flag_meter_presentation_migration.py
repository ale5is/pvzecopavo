import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class FlagMeterPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/01_Gameplay/World/FlagMeter.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/01_Gameplay/World/IFlagMeterView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/01_Gameplay/World/FlagMeterViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/FlagMeterPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))

    def test_adapter_owns_all_twelve_ui_targets(self):
        fields = (
            ("Image Head", "[SerializeField] private Image head;"),
            ("Image MaskImg", "[SerializeField] private Image maskImg;"),
            ("RectTransform SizeMark1", "[SerializeField] private RectTransform sizeMark1;"),
            ("RectTransform SizeMark2", "[SerializeField] private RectTransform sizeMark2;"),
            ("RectTransform SizeMark3", "[SerializeField] private RectTransform sizeMark3;"),
            ("Text Name1", "[SerializeField] private Text name1;"),
            ("Text Name2", "[SerializeField] private Text name2;"),
            ("Text Name3", "[SerializeField] private Text name3;"),
            ("Text LvSpText1", "[SerializeField] private Text lvSpText1;"),
            ("Text LvSpText2", "[SerializeField] private Text lvSpText2;"),
            ("Text LvSpText3", "[SerializeField] private Text lvSpText3;"),
            ("Text NextSubLvText", "[SerializeField] private Text nextSubLvText;"),
        )
        for contract, field in fields:
            with self.subTest(contract=contract):
                self.assertIn(contract, self.contract)
                self.assertIn(field, self.adapter)
        self.assertIn("MonoBehaviour, IFlagMeterView", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_keeps_prefab_singleton_and_gameplay_api(self):
        self.assertIn("[SerializeField] private LVFlag lvFlagPrefab;", self.controller)
        self.assertIn("public static FlagMeter Instance;", self.controller)
        self.assertIn("OfType<IFlagMeterView>()", self.controller)
        self.assertIn("views.Length != 1", self.controller)
        for field in (
            "Head", "MaskImg", "SizeMark1", "SizeMark2", "SizeMark3", "name1", "name2", "name3",
            "LvSpText1", "LvSpText2", "LvSpText3", "NextSubLvText",
        ):
            self.assertNotRegex(self.controller, rf"(?m)^\s*\[SerializeField\]\s+public\s+.*\b{field}\s*;")
        for method in ("SetLvlName", "UpdateHead", "IZUpdate", "SetRestTimeText", "ClientSyn", "CreateFlag", "FlagRise"):
            self.assertRegex(self.controller, rf"public\s+void\s+{method}\s*\(")

    def test_scene_moves_only_view_references_and_retains_lvflag_prefab(self):
        game_object = self._block(1, 574)
        controller = self._block(114, 5428)
        adapter = self._block(114, 196579860)
        self.assertIn("- component: {fileID: 196579860}", game_object)
        self.assertIn("m_Name: FlagMeter", game_object)
        self.assertIn("m_IsActive: 1", game_object)
        self.assertIn("guid: 958ba7cf48b461732796a07259fa2aed", controller)
        self.assertIn("lvFlagPrefab: {fileID: 114703437598541787, guid: a4f71e517825f4c4c963634c79941773, type: 3}", controller)
        for field in ("Head", "MaskImg", "SizeMark1", "SizeMark2", "SizeMark3", "name1", "name2", "name3", "LvSpText1", "LvSpText2", "LvSpText3", "NextSubLvText"):
            self.assertNotRegex(controller, rf"(?m)^  {field}:")
        self.assertIn("guid: 7d9f1a3b5c6e4a82b4d6f8c0132e5a79", adapter)
        self.assertIn("m_GameObject: {fileID: 574}", adapter)
        for binding in (
            "head: {fileID: 1330785236}", "maskImg: {fileID: 1082318308}",
            "sizeMark1: {fileID: 4858}", "sizeMark2: {fileID: 3894}", "sizeMark3: {fileID: 4321}",
            "name1: {fileID: 795245468}", "name2: {fileID: 912737642}", "name3: {fileID: 1235774095}",
            "lvSpText1: {fileID: 1431906639}", "lvSpText2: {fileID: 1213788410}",
            "lvSpText3: {fileID: 4150}", "nextSubLvText: {fileID: 945275252}",
        ):
            self.assertIn(binding, adapter)

    def test_no_external_script_field_consumers_or_persistent_unityevents(self):
        pattern = re.compile(
            r"\bFlagMeter\.Instance\.(?:Head|MaskImg|SizeMark1|SizeMark2|SizeMark3|name1|name2|name3|"
            r"LvSpText1|LvSpText2|LvSpText3|NextSubLvText)\b"
        )
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path.name == "FlagMeter.cs":
                continue
            self.assertIsNone(pattern.search(path.read_text(encoding="utf-8", errors="replace")), str(path))
        self.assertNotRegex(self.scene, r"(?m)^\s*m_Target: \{fileID: 5428\}$")

    def test_editor_validator_is_registered_and_checks_runtime_binding_and_reopen(self):
        self.assertIn("FlagMeterPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateControllerBindingFixture()", self.editor)
        self.assertIn("AssetDatabase.TryGetGUIDAndLocalFileIdentifier", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("activeInHierarchy", self.editor)

    def test_canvas_inventory_attributes_twelve_view_refs_to_adapter_and_keeps_prefab_on_controller(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "FlagMeterViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "FlagMeter" and row["source_property"] in (
            "Head", "MaskImg", "SizeMark1", "SizeMark2", "SizeMark3", "name1", "name2", "name3",
            "LvSpText1", "LvSpText2", "LvSpText3", "NextSubLvText",
        )]
        prefab_rows = [row for row in self.field_inventory if row["source_component"] == "FlagMeter" and row["source_property"] == "lvFlagPrefab"]
        self.assertEqual(12, len(adapter_rows))
        self.assertEqual([], stale_rows)
        self.assertEqual(1, len(prefab_rows))

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.scene,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
