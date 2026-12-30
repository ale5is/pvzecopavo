#!/usr/bin/env python3
"""Protect runtime weather capabilities and their camera/Canvas-owned presentation bindings."""

import csv
from pathlib import Path
import re
import unittest
from skymanager_source import read_sky_manager_source
from audio_manager_source import read_audio_manager_source

ROOT = Path(__file__).resolve().parents[1]


def component_block(scene, file_id):
    match = re.search(r"(?m)^--- !u!\d+ &" + str(file_id) + r"\n.*?(?=^--- !u!|\Z)", scene, re.S)
    if match is None:
        raise AssertionError("scene component fileID not found: " + str(file_id))
    return match.group(0)


class WeatherPresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.provider = (ROOT / "Assets/Scripts/00_Core/IWeatherStateProvider.cs").read_text(encoding="utf-8")
        cls.presentation = (ROOT / "Assets/Scripts/00_Core/IWeatherPresentation.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/WeatherStateRegistry.cs").read_text(encoding="utf-8")
        cls.presentation_registry = (ROOT / "Assets/Scripts/00_Core/WeatherPresentationRegistry.cs").read_text(encoding="utf-8")
        cls.world_interface = (ROOT / "Assets/Scripts/00_Core/IWeatherWorldPresentation.cs").read_text(encoding="utf-8")
        cls.world_registry = (ROOT / "Assets/Scripts/00_Core/WeatherWorldPresentationRegistry.cs").read_text(encoding="utf-8")
        cls.world_adapter = (ROOT / "Assets/Scripts/01_Gameplay/World/WeatherWorldPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.camera_volume_contract = (ROOT / "Assets/Scripts/00_Core/ICameraVolumePresentation.cs").read_text(encoding="utf-8")
        cls.camera_volume_registry = (ROOT / "Assets/Scripts/00_Core/CameraVolumePresentationRegistry.cs").read_text(encoding="utf-8")
        cls.camera_volume_adapter = (ROOT / "Assets/Scripts/01_Gameplay/World/CameraVolumePresentationAdapter.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/WeatherPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.audio_contract = (ROOT / "Assets/Scripts/00_Core/ISkyWeatherAudioCommands.cs").read_text(encoding="utf-8")
        cls.audio_manager = read_audio_manager_source(ROOT)
        cls.audio_catalog = (ROOT / "Assets/Scripts/00_Core/AudioClipCatalog.cs").read_text(encoding="utf-8")
        cls.sky = read_sky_manager_source(ROOT)
        cls.migration = (ROOT / "Assets/Editor/WeatherPresentationPortMigration.cs").read_text(encoding="utf-8")
        cls.timetable = (ROOT / "Assets/Scripts/01_Gameplay/World/Timetable.cs").read_text(encoding="utf-8")
        cls.timetable_weather_catalog = (ROOT / "Assets/Scripts/01_Gameplay/World/TimetableWeatherCatalog.cs").read_text(encoding="utf-8")
        cls.lv = (ROOT / "Assets/Scripts/01_Gameplay/World/LV.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.camera_scene = (ROOT / "Assets/Scenes/CameraPresentation.unity").read_text(encoding="utf-8")
        cls.managers_scene = (ROOT / "Assets/Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.summary = (ROOT / "AuditReports/UnityEditor/WeatherPresentationPort-migration-summary.md").read_text(encoding="utf-8")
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

    def test_canvas_weather_adapter_registers_its_timetable_capability(self):
        self.assertIn("public interface IWeatherPresentation", self.presentation)
        for method in ("UpdateTime(int time)", "UpdateWeather()", "UpdateWeatherReport()"):
            self.assertIn(method, self.presentation)
            self.assertIn("timetable." + method.split("(")[0], self.adapter)
        self.assertIn("MonoBehaviour, IWeatherPresentation", self.adapter)
        self.assertIn("[SerializeField] private Timetable timetable", self.adapter)
        self.assertIn("WeatherPresentationRegistry.Register(this)", self.adapter)
        self.assertIn("WeatherPresentationRegistry.Unregister(this)", self.adapter)
        self.assertIn("ReferenceEquals(Current, presentation)", self.presentation_registry)

    def test_camera_weather_adapter_owns_the_five_original_camera_visuals(self):
        self.assertIn("public interface IWeatherWorldPresentation", self.world_interface)
        self.assertIn("MonoBehaviour, IWeatherWorldPresentation", self.world_adapter)
        self.assertIn("WeatherWorldPresentationRegistry.Register(this)", self.world_adapter)
        self.assertIn("WeatherWorldPresentationRegistry.Unregister(this)", self.world_adapter)
        self.assertIn("ReferenceEquals(Current, presentation)", self.world_registry)
        for field, property_name in (("normalLightning", "NormalLightning"), ("scrollFog", "ScrollFog"), ("rainParticle", "RainParticle"), ("snowParticle", "SnowParticle"), ("hailParticle", "HailParticle")):
            self.assertIn(field, self.world_adapter)
            self.assertIn(property_name, self.world_interface)
        self.assertNotIn("Volume", self.world_interface)
        self.assertNotIn("volume", self.world_adapter)
        self.assertIn("WeatherWorldPresentationRegistry.Current", self.sky)

    def test_camera_volume_is_a_separate_camera_owned_capability(self):
        self.assertIn("public interface ICameraVolumePresentation", self.camera_volume_contract)
        self.assertIn("Volume Volume { get; }", self.camera_volume_contract)
        self.assertIn("MonoBehaviour, ICameraVolumePresentation", self.camera_volume_adapter)
        self.assertIn("[SerializeField] private Volume volume", self.camera_volume_adapter)
        self.assertIn("CameraVolumePresentationRegistry.Register(this)", self.camera_volume_adapter)
        self.assertIn("CameraVolumePresentationRegistry.Unregister(this)", self.camera_volume_adapter)
        self.assertIn("ReferenceEquals(Current, presentation)", self.camera_volume_registry)

    def test_sky_manager_uses_runtime_presentation_and_audio_capabilities(self):
        self.assertIn("private IWeatherPresentation WeatherPresentation => WeatherPresentationRegistry.Current", self.sky)
        self.assertIn("WeatherPresentationPortMigration.ValidateCurrentProject()", (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8"))
        self.assertIn("GameplayWorldScenePath", self.migration)
        for field in ("weatherPresentationComponent", "timetable", "audioManager", "weatherAudioCommandsComponent"):
            self.assertNotIn(field, self.sky)
        self.assertIn("private ISkyWeatherAudioCommands WeatherAudio => AudioManager.Instance", self.sky)

    def test_sky_manager_rebinds_particle_modules_when_camera_scene_registers_late(self):
        self.assertIn("WeatherWorldPresentationRegistry.Changed += HandleWeatherWorldPresentationChanged", self.sky)
        self.assertIn("WeatherWorldPresentationRegistry.Changed -= HandleWeatherWorldPresentationChanged", self.sky)
        self.assertIn("private void HandleWeatherWorldPresentationChanged()", self.sky)
        self.assertIn("private void BindWeatherParticleModules()", self.sky)
        self.assertIn("BindWeatherParticleModules();", self.sky)
        self.assertIn("RefreshPerformanceWeatherParticles();", self.sky)
        for method_name, particle in (("SetRainScale", "RainParticle"), ("SetSnowScale", "SnowParticle"), ("SetHailScale", "HailParticle")):
            method = re.search(r"public void\s+" + method_name + r"\s*\([\s\S]*?(?=\n    public void |\n    private void |\Z)", self.sky)
            self.assertIsNotNone(method, method_name)
            self.assertIn("BindWeatherParticleModules();", method.group(0))
            self.assertIn(particle, method.group(0))

    def test_weather_audio_commands_port_breaks_the_sky_manager_audio_cycle(self):
        self.assertIn("public interface ISkyWeatherAudioCommands", self.audio_contract)
        self.assertIn("class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands", self.audio_manager)
        self.assertNotIn("SkyManager.Instance", self.audio_manager)
        self.assertIn("SetWindVolume(bool isStart, bool needFade, int windScale)", self.audio_contract)
        self.assertIn("SetRainVolume(bool isStart, bool needFade, int rainScale)", self.audio_contract)
        self.assertIn("SetHailVolume(bool isStart, bool needFade, int hailScale)", self.audio_contract)
        self.assertIn("AudioClipCatalog.GetWind(GameManager.Instance.AudioConf, windScale)", self.audio_manager)
        self.assertIn("AudioClipCatalog.GetRain(GameManager.Instance.AudioConf, rainScale)", self.audio_manager)
        self.assertIn("AudioClipCatalog.GetHail(GameManager.Instance.AudioConf, hailScale)", self.audio_manager)
        self.assertIn("scale >= 3 ? config.BigWind : config.SmallWind", self.audio_catalog)
        self.assertIn("scale <= 4 ? config.Rain1 : scale > 7 ? config.Rain3 : config.Rain2", self.audio_catalog)
        self.assertIn("scale > 6 ? config.BigHail : config.SmallHail", self.audio_catalog)
        self.assertIn("WeatherAudio.SetRainVolume(", self.sky)
        self.assertIn("WeatherAudio.SetHailVolume(", self.sky)
        self.assertIn("CoreServicesSceneMigration.ValidateCurrentProject()", (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8"))

    def test_timetable_reads_weather_state_and_manager_singletons_without_sky_manager_reference(self):
        self.assertNotRegex(self.timetable, r"\b(?:public|private|protected)\s+SkyManager\s+skyManager\b")
        self.assertIn("WeatherStateRegistry.Current", self.timetable)
        self.assertIn("CameraVolumePresentationRegistry.Current", self.timetable)
        self.assertIn("CameraVolumePresentationRegistry.Changed += TryBindCameraVolume", self.timetable)
        self.assertIn("private LV lv => LV.Instance", self.timetable)
        self.assertIn("private NormalSprite normalSprite => NormalSprite.Instance", self.timetable)
        for name in ("RainScale", "SnowScale", "HailScale", "WindScale", "IsThunder"):
            self.assertIn("state." + name, self.timetable_weather_catalog)
        self.assertIn("weatherState.WindTowardRight", self.timetable)

    def test_external_lv_caller_no_longer_reaches_concrete_timetable(self):
        self.assertIn("SkyManager.Instance.UpdateWeatherReport()", self.lv)
        self.assertNotIn("SkyManager.Instance.timetable", self.lv)
        for path in (ROOT / "Assets").rglob("*.cs"):
            source = path.read_text(encoding="utf-8-sig", errors="replace")
            with self.subTest(path=path.relative_to(ROOT)):
                self.assertNotIn("SkyManager.Instance.timetable", source)

    def test_scene_uses_two_runtime_adapters_and_preserves_original_targets(self):
        sky = component_block(self.managers_scene, 5456)
        timetable = component_block(self.scene, 6193)
        canvas_adapter = component_block(self.scene, 196579829)
        camera_adapter = component_block(self.camera_scene, 5185)
        camera_volume_adapter = component_block(self.camera_scene, 5186)
        canvas = component_block(self.scene, 914)
        camera = component_block(self.camera_scene, 335)
        self.assertNotIn("weatherPresentationComponent:", sky)
        self.assertNotIn("gameplayPortsComponent:", sky)
        self.assertNotIn("timetable:", sky)
        self.assertNotIn("skyManager:", timetable)
        self.assertIn("timetable: {fileID: 6193}", canvas_adapter)
        self.assertIn("m_GameObject: {fileID: 914}", canvas_adapter)
        self.assertIn("- component: {fileID: 196579829}", canvas)
        for field, file_id in (("normalLightning", 308), ("scrollFog", 2807), ("rainParticle", 2384), ("snowParticle", 2386), ("hailParticle", 2385)):
            self.assertIn(field + ": {fileID: " + str(file_id) + "}", camera_adapter)
        self.assertIn("m_GameObject: {fileID: 335}", camera_adapter)
        self.assertIn("- component: {fileID: 5185}", camera)
        self.assertIn("m_GameObject: {fileID: 335}", camera_volume_adapter)
        self.assertIn("volume: {fileID: 5183}", camera_volume_adapter)
        self.assertIn("- component: {fileID: 5186}", camera)
        self.assertNotIn("weatherPresentationComponent", self.managers_scene)
        self.assertNotIn("gameplayPortsComponent", self.managers_scene)

    def test_scene_binding_report_contains_only_same_scene_presentation_targets(self):
        self.assertEqual(7, len(self.port_bindings))
        self.assertEqual(
            {"timetable", "normalLightning", "scrollFog", "rainParticle", "snowParticle", "hailParticle", "volume"},
            {row["property_path"] for row in self.port_bindings},
        )
        self.assertEqual({"IWeatherPresentation", "IWeatherWorldPresentation", "ICameraVolumePresentation"}, {row["port_contract"] for row in self.port_bindings})
        self.assertEqual({"Assets/Scenes/GameplayUI.unity", "Assets/Scenes/CameraPresentation.unity"}, {row["scene_path"] for row in self.port_bindings})
        self.assertIn("WeatherWorldPresentationRegistry", self.summary)


if __name__ == "__main__":
    unittest.main()
