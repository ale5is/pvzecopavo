import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
VIEW_FIELDS = (
    "TimeText", "WeatherText", "TemperatureText", "WindText", "WindPointer",
    "TemptMeter", "CurrWeather", "NextWeather", "NextWeatherText", "NextWeather2", "NextWeather2Text",
)
ADAPTER_FIELDS = (
    "timeText", "weatherText", "temperatureText", "windText", "windPointer",
    "temperatureMeter", "currentWeather", "nextWeather", "nextWeatherText", "nextWeather2", "nextWeather2Text",
)
TARGET_IDS = (4790, 1370891949, 1251857427, 1886223270, 4807, 1041341942, 889728513, 1656155659, 1153165809, 528173925, 1141013865)


class TimetablePresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/01_Gameplay/World/Timetable.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/01_Gameplay/World/ITimetableView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/TimetableViewAdapter.cs").read_text(encoding="utf-8")
        cls.weather_port = (ROOT / "Assets/Scripts/05_UI/WeatherPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.weather_catalog = (ROOT / "Assets/Scripts/01_Gameplay/World/TimetableWeatherCatalog.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/TimetablePresentationMigration.cs").read_text(encoding="utf-8")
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

    def test_view_interface_and_adapter_own_all_eleven_serialized_targets(self):
        self.assertIn("public interface ITimetableView", self.contract)
        self.assertIn("SetCurrentWeather(string weather, Sprite icon, string wind)", self.contract)
        self.assertIn("SetWeatherReport(int slot, Sprite icon, string text, bool updateIcon)", self.contract)
        for field in ADAPTER_FIELDS:
            with self.subTest(field=field):
                self.assertRegex(self.adapter, rf"(?m)^\s*\[SerializeField\]\s+private\s+.+\s+{field};$")
        self.assertIn("MonoBehaviour, ITimetableView", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_uses_lazy_interface_discovery_without_ui_serialization(self):
        self.assertIn("private ITimetableView view;", self.controller)
        self.assertIn("private ITimetableView View", self.controller)
        self.assertIn("if (!viewResolved)", self.controller)
        self.assertIn("OfType<ITimetableView>().ToArray()", self.controller)
        self.assertIn("viewResolved = true;", self.controller)
        self.assertNotIn("UnityEngine.UI", self.controller)
        for field in VIEW_FIELDS:
            with self.subTest(field=field):
                self.assertNotRegex(self.controller, rf"(?m)^\s*\[SerializeField\].*\b{field}\b")
        self.assertIn("public class Timetable : MonoBehaviour, IMapFocusPresentation", self.controller)

    def test_scene_moves_all_exact_targets_to_same_hierarchy_inactive_gameobject(self):
        game_object = self._block(1, 1367)
        controller = self._block(114, 6193)
        adapter = self._block(114, 196579865)
        self.assertIn("m_Name: Timetable", game_object)
        self.assertIn("m_IsActive: 1", game_object)
        self.assertIn("- component: {fileID: 196579865}", game_object)
        self.assertIn("guid: 8d2be01024b744008df5d54305a69549", controller)
        self.assertIn("m_GameObject: {fileID: 1367}", controller)
        self.assertIn("maxShakeAngle: 30", controller)
        self.assertIn("shakeFrequency: 5", controller)
        self.assertIn("guid: d36bfed5d0114028ae6dad2c649bd770", adapter)
        self.assertIn("m_GameObject: {fileID: 1367}", adapter)
        for field, target_id in zip(ADAPTER_FIELDS, TARGET_IDS):
            with self.subTest(field=field):
                self.assertIn(f"{field}: {{fileID: {target_id}}}", adapter)
        for field in VIEW_FIELDS:
            with self.subTest(field=field):
                self.assertNotRegex(controller, rf"(?m)^  {re.escape(field)}:")

    def test_existing_weather_port_still_targets_the_original_controller(self):
        weather_port = self._block(114, 196579829)
        self.assertIn("timetable: {fileID: 6193}", weather_port)
        self.assertIn("timetable.UpdateTime(time)", self.weather_port)
        self.assertIn("timetable.UpdateWeather()", self.weather_port)
        self.assertIn("timetable.UpdateWeatherReport()", self.weather_port)

    def test_no_external_script_or_persistent_event_targets_moved_fields(self):
        pattern = re.compile(r"\bTimetable\.Instance\.\b(?:" + "|".join(VIEW_FIELDS) + r")\b")
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path.name == "Timetable.cs":
                continue
            self.assertIsNone(pattern.search(path.read_text(encoding="utf-8", errors="replace")), str(path))
        self.assertFalse(any(
            row.get("target_component_file_id", "").endswith("-6193-0") or
            row.get("target_component_file_id", "").endswith("-196579865-0")
            for row in self.events
        ))

    def test_editor_validator_is_registered_and_covers_lazy_calls_and_reopen(self):
        self.assertIn("TimetablePresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("controller.UpdateTime(125)", self.editor)
        self.assertIn("inactive hierarchy was enabled", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("ValidateWeatherCatalogBehavior()", self.editor)

    def test_weather_mapping_is_owned_by_catalog_not_timetable_controller(self):
        self.assertIn("TimetableWeatherCatalog.ResolveCurrent", self.controller)
        self.assertIn("TimetableWeatherCatalog.ResolveReport", self.controller)
        self.assertNotIn("switch (type)", self.controller)
        for weather in ("Nope", "Clear", "Rain", "Thunder", "Snow", "Wind", "Hail"):
            with self.subTest(weather=weather):
                self.assertIn(f"case WeatherType.{weather}:", self.weather_catalog)
        for label in ("雷雨", "小雨", "中雨", "大雨", "小雪", "中雪", "大雪", "轻雹", "中雹", "重雹", "晴朗"):
            with self.subTest(label=label):
                self.assertIn(label, self.weather_catalog)
        self.assertIn("sprites.MidRain", self.weather_catalog)
        self.assertIn("scale <= 7 ? sprites.MidSnow : sprites.BigSnow", self.weather_catalog)
        self.assertIn("scale <= 7 ? sprites.MidHail : sprites.BigHail", self.weather_catalog)

    def test_canvas_field_inventory_tracks_all_eleven_adapter_bindings(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "TimetableViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "Timetable" and row["source_property"] in VIEW_FIELDS]
        self.assertEqual(11, len(adapter_rows))
        self.assertEqual([], stale_rows)
        self.assertEqual({"same Canvas subtree"}, {row["dependency_class"] for row in adapter_rows})


if __name__ == "__main__":
    unittest.main()
