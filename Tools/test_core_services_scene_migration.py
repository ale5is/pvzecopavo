import csv
import re
import unittest
from pathlib import Path
from audio_manager_source import read_audio_manager_source


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class CoreServicesSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.core_services = (ASSETS / "Scenes/CoreServices.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.bootstrap = (ASSETS / "Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/CoreServicesSceneMigration.cs").read_text(encoding="utf-8")
        cls.audio = read_audio_manager_source(ROOT)
        cls.ui = (ASSETS / "Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ASSETS / "Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.sky = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")

    def test_audio_manager_and_owned_audio_sources_live_in_core_services(self):
        self.assertIn("m_Name: AudioManager", self.core_services)
        self.assertNotIn("m_Name: AudioManager", self.level0)
        audio_meta = (ASSETS / "Scripts/00_Core/AudioManager.cs.meta").read_text(encoding="utf-8")
        audio_guid = re.search(r"(?m)^guid: ([0-9a-f]+)$", audio_meta).group(1)
        self.assertIn(f"guid: {audio_guid}", self.core_services)
        for field in ("windAudio", "windAudio2", "weatherAudio", "weatherAudio2"):
            self.assertRegex(self.core_services, rf"(?m)^  {field}: \{{fileID: [1-9][0-9]*\}}$")

    def test_audio_consumers_resolve_the_core_service_without_serialized_fields(self):
        self.assertIn("private AudioManager audioManager => AudioManager.Instance", self.ui)
        self.assertNotIn("[SerializeField] private AudioManager audioManager", self.ui)
        self.assertIn("private ISkyWeatherAudioCommands WeatherAudio => AudioManager.Instance", self.sky)
        self.assertNotIn("weatherAudioCommandsComponent", self.sky)
        self.assertIn("private void OnDestroy()", self.audio)
        self.assertIn("if (Instance == this)", self.audio)
        self.assertIn("Instance = null", self.audio)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.audio)

    def test_core_services_loads_before_the_other_required_scenes_and_gates_readiness(self):
        self.assertIn('CoreServicesSceneName = "CoreServices"', self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(CoreServicesSceneName, () =>", self.bootstrap)
        core_load = self.bootstrap.index("EnsureRequiredSceneLoaded(CoreServicesSceneName")
        catalog_load = self.bootstrap.index("EnsureRequiredSceneLoaded(CatalogSceneName)")
        multiplayer_load = self.bootstrap.index("EnsureRequiredSceneLoaded(MultiplayerSceneName)")
        self.assertLess(core_load, catalog_load)
        self.assertLess(catalog_load, multiplayer_load)
        self.assertIn("coreServices.IsValid() && coreServices.isLoaded", self.bootstrap)
        self.assertIn("CoreServicesSceneMigration.ValidateCurrentProject()", (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8"))

    def test_migration_and_build_settings_gate(self):
        self.assertIn('MoveRoot(gameplayScene, coreServicesScene, "AudioManager")', self.migration)
        self.assertIn('GetField("audioManager"', self.migration)
        self.assertIn('GetField("weatherAudioCommandsComponent"', self.migration)
        self.assertIn("CoreServices must be enabled in Build Settings", self.migration)
        self.assertRegex(self.build_settings, r"(?s)path: Assets/Scenes/CoreServices\.unity\s+guid: [0-9a-f]{32}")

    def test_exact_graph_has_no_serialized_consumers_or_cross_scene_references(self):
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        cross_scene = [
            row for row in graph
            if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]
        ]
        self.assertEqual([], cross_scene)
        inbound = [row for row in graph if row["target_gameobject_path"] == "AudioManager" and row["source_root"] != "AudioManager"]
        self.assertEqual([], inbound)
        self.assertIn("Assets/Scenes/CoreServices.unity", {row["scene_path"] for row in graph})


if __name__ == "__main__":
    unittest.main()
