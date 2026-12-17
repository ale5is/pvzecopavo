#!/usr/bin/env python3
"""Protect the SkyManager/Timetable weather port and its serialized identities."""

import csv
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]


def component_block(scene, file_id):
    match = re.search(
        r"(?m)^--- !u!\d+ &" + str(file_id) + r"\n.*?(?=^--- !u!|\Z)",
        scene,
        re.S,
    )
    if match is None:
        raise AssertionError("scene component fileID not found: " + str(file_id))
    return match.group(0)


class WeatherPresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.provider = (ROOT / "Assets/Scripts/00_Core/IWeatherStateProvider.cs").read_text(encoding="utf-8")
        cls.presentation = (ROOT / "Assets/Scripts/00_Core/IWeatherPresentation.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/WeatherStateRegistry.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/WeatherPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.audio_contract = (ROOT / "Assets/Scripts/00_Core/ISkyWeatherAudioCommands.cs").read_text(encoding="utf-8")
        cls.audio_manager = (ROOT / "Assets/Scripts/00_Core/AudioManager.cs").read_text(encoding="utf-8")
        cls.sky = (ROOT / "Assets/Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/WeatherPresentationPortMigration.cs").read_text(encoding="utf-8")
        cls.timetable = (ROOT / "Assets/Scripts/01_Gameplay/World/Timetable.cs").read_text(encoding="utf-8")
        cls.lv = (ROOT / "Assets/Scripts/01_Gameplay/World/LV.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/level0.unity").read_text(encoding="utf-8")
        cls.summary = (ROOT / "AuditReports/UnityEditor/WeatherPresentationPort-migration-summary.md").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/UnityEditor/WeatherPresentationPort-migration-map.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.mapping = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/54-weather-presentation-port-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.port_bindings = list(csv.DictReader(stream))

    def test_weather_state_contract_matches_sky_manager_properties(self):
        self.assertIn("public interface IWeatherStateProvider", self.provider)
        self.assertIn("bool TryGetCurrentTemperature(out float temperature)", self.provider)
        self.assertIn("public bool TryGetCurrentTemperature(out float temperature)", self.sky)
        for name in ("RainScale", "SnowScale", "HailScale", "WindScale", "WindTowardRight", "IsThunder"):
            self.assertRegex(self.provider, r"\b" + name + r"\s*\{\s*get;\s*\}")
            self.assertIsNotNone(re.search(r"\b" + name + r"\s*\{[\s\S]*?\bget\b", self.sky))
        self.assertIn("MonoBehaviour, IWeatherStateProvider", self.sky)

    def test_weather_presentation_port_and_adapter_delegate_all_commands(self):
        self.assertIn("public interface IWeatherPresentation", self.presentation)
        for method in ("UpdateTime(int time)", "UpdateWeather()", "UpdateWeatherReport()"):
            self.assertIn(method, self.presentation)
            self.assertIn("timetable." + method.split("(")[0], self.adapter)
        self.assertIn("MonoBehaviour, IWeatherPresentation", self.adapter)
        self.assertIn("[SerializeField] private Timetable timetable", self.adapter)

    def test_sky_manager_uses_port_and_registers_weather_state_lifecycle(self):
        self.assertIn("private IWeatherPresentation WeatherPresentation", self.sky)
        self.assertIn("Instance = this;\n        WeatherStateRegistry.Register(this);", self.sky)
        self.assertIn("WeatherStateRegistry.Register(this)", self.sky)
        self.assertIn("WeatherStateRegistry.Unregister(this)", self.sky)
        self.assertIn("public void UpdateWeatherReport()", self.sky)
        self.assertNotRegex(self.sky, r"\b(?:public|private|protected)\s+Timetable\s+timetable\b")
        self.assertNotIn("timetable.", self.sky)
        self.assertIn('[FormerlySerializedAs("audioManager")]', self.sky)
        self.assertIn("[SerializeField] private MonoBehaviour weatherAudioCommandsComponent", self.sky)
        self.assertIn("private ISkyWeatherAudioCommands WeatherAudio", self.sky)
        self.assertNotRegex(self.sky, r"\b(?:public|private|protected)\s+AudioManager\s+audioManager\b")
        self.assertNotIn("audioManager.", self.sky)

    def test_weather_audio_commands_port_breaks_the_sky_manager_audio_cycle(self):
        self.assertIn("public interface ISkyWeatherAudioCommands", self.audio_contract)
        self.assertIn("class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands", self.audio_manager)
        self.assertNotIn("SkyManager.Instance", self.audio_manager)
        self.assertIn("SetWindVolume(bool isStart, bool needFade, int windScale)", self.audio_contract)
        self.assertIn("SetRainVolume(bool isStart, bool needFade, int rainScale)", self.audio_contract)
        self.assertIn("SetHailVolume(bool isStart, bool needFade, int hailScale)", self.audio_contract)
        self.assertIn("windScale >= 3", self.audio_manager)
        self.assertIn("rainScale <= 4", self.audio_manager)
        self.assertIn("hailScale > 6", self.audio_manager)
        self.assertIn("WeatherAudio.SetRainVolume(", self.sky)
        self.assertIn("WeatherAudio.SetHailVolume(", self.sky)
        self.assertIn("WindScale", self.sky)
        self.assertIn("FormerlySerializedAs did not preserve the existing AudioManager component reference", self.migration)

    def test_timetable_reads_weather_state_without_sky_manager_reference(self):
        self.assertNotRegex(self.timetable, r"\b(?:public|private|protected)\s+SkyManager\s+skyManager\b")
        self.assertIn("WeatherStateRegistry.Current", self.timetable)
        for name in ("RainScale", "SnowScale", "HailScale", "WindScale", "WindTowardRight", "IsThunder"):
            self.assertIn("weatherState." + name, self.timetable)

    def test_external_lv_caller_no_longer_reaches_concrete_timetable(self):
        self.assertIn("SkyManager.Instance.UpdateWeatherReport()", self.lv)
        self.assertNotIn("SkyManager.Instance.timetable", self.lv)
        for path in (ROOT / "Assets").rglob("*.cs"):
            source = path.read_text(encoding="utf-8-sig", errors="replace")
            with self.subTest(path=path.relative_to(ROOT)):
                self.assertNotIn("SkyManager.Instance.timetable", source)

    def test_scene_uses_adapter_and_preserves_existing_component_ids(self):
        sky = component_block(self.scene, 5456)
        timetable = component_block(self.scene, 6193)
        adapter = component_block(self.scene, 196579829)
        canvas = component_block(self.scene, 914)
        self.assertIn("weatherPresentationComponent: {fileID: 196579829}", sky)
        self.assertIn("weatherAudioCommandsComponent: {fileID: 6149}", sky)
        self.assertNotRegex(sky, r"(?m)^  audioManager:")
        self.assertNotRegex(sky, r"(?m)^  timetable:")
        self.assertNotRegex(timetable, r"(?m)^  skyManager:")
        self.assertIn("timetable: {fileID: 6193}", adapter)
        self.assertIn("m_GameObject: {fileID: 914}", adapter)
        self.assertIn("- component: {fileID: 196579829}", canvas)
        self.assertEqual(4, len(self.mapping))
        self.assertIn("GlobalObjectId", self.summary)

    def test_migration_map_records_both_ports_and_adapter_ownership(self):
        rows = {(row["source_component"], row["removed_property"]): row for row in self.mapping}
        self.assertIn(("SkyManager", "timetable"), rows)
        self.assertIn(("Timetable", "skyManager"), rows)
        self.assertIn(("Canvas", "new adapter component"), rows)
        self.assertIn(("SkyManager", "audioManager"), rows)
        self.assertTrue(rows[("SkyManager", "timetable")]["previous_target_global_object_id"].endswith("-6193-0"))
        self.assertTrue(rows[("Timetable", "skyManager")]["previous_target_global_object_id"].endswith("-5456-0"))
        self.assertTrue(rows[("SkyManager", "audioManager")]["previous_target_global_object_id"].endswith("-6149-0"))

    def test_scene_binding_report_records_the_audio_port_target(self):
        self.assertEqual(3, len(self.port_bindings))
        audio = next(row for row in self.port_bindings if row["property_path"] == "weatherAudioCommandsComponent")
        self.assertEqual("AudioManager", audio["target_type"])
        self.assertEqual("6149", audio["target_component_local_file_id"])
        self.assertEqual("ISkyWeatherAudioCommands", audio["port_contract"])


if __name__ == "__main__":
    unittest.main()
