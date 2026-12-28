import csv
import re
import unittest
from pathlib import Path
from map_manager_source import read_map_manager_source


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class WorldRuntimeSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.world_runtime = (ASSETS / "Scenes/WorldRuntime.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.map_manager = read_map_manager_source(ROOT)
        cls.sky = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.bootstrap = (ASSETS / "Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/WorldRuntimeSceneMigration.cs").read_text(encoding="utf-8")
        cls.build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")

    def test_map_manager_root_moves_with_its_original_script_identity(self):
        self.assertIn("m_Name: MapManager", self.world_runtime)
        self.assertNotIn("m_Name: MapManager", self.level0)
        self.assertIn("m_Name: CobCannonTarget", self.world_runtime)
        self.assertNotIn("m_Name: CobCannonTarget", self.level0)
        metadata = (ASSETS / "Scripts/01_Gameplay/World/MapManager.cs.meta").read_text(encoding="utf-8")
        guid = re.search(r"(?m)^guid: ([0-9a-f]+)$", metadata).group(1)
        self.assertIn(f"guid: {guid}", self.world_runtime)

    def test_sky_manager_resolves_map_manager_through_runtime_singleton(self):
        self.assertIn("private MapManager mapManager => MapManager.Instance", self.sky)
        self.assertNotIn("[SerializeField] private MapManager mapManager", self.sky)
        self.assertIn("private void OnDestroy()", self.map_manager)
        self.assertIn("if (Instance != null && Instance != this)", self.map_manager)
        self.assertIn("if (Instance == this)", self.map_manager)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.map_manager)

    def test_bootstrap_loads_world_runtime_before_frontend_and_gates_readiness(self):
        self.assertIn('WorldRuntimeSceneName = "WorldRuntime"', self.bootstrap)
        core = self.bootstrap.index("EnsureRequiredSceneLoaded(CoreServicesSceneName")
        world = self.bootstrap.index("EnsureRequiredSceneLoaded(WorldRuntimeSceneName")
        gameplay_world = self.bootstrap.index("EnsureRequiredSceneLoaded(GameplayWorldSceneName")
        catalog = self.bootstrap.index("EnsureRequiredSceneLoaded(CatalogSceneName)")
        self.assertLess(core, world)
        self.assertLess(world, gameplay_world)
        self.assertLess(gameplay_world, catalog)
        self.assertIn("worldRuntime.IsValid() && worldRuntime.isLoaded", self.bootstrap)
        self.assertIn("WorldRuntimeSceneMigration.ValidateCurrentProject()", (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8"))

    def test_migration_and_build_settings_gate(self):
        self.assertIn('MoveRoot(gameplayScene, worldRuntimeScene, "MapManager")', self.migration)
        self.assertIn('GetProperty("mapManager"', self.migration)
        self.assertIn("WorldRuntime must be enabled in Build Settings", self.migration)
        self.assertRegex(self.build_settings, r"(?s)path: Assets/Scenes/WorldRuntime\.unity\s+guid: [0-9a-f]{32}")

    def test_exact_graph_has_no_serialized_consumers_or_cross_scene_references(self):
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        cross_scene = [
            row for row in graph
            if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]
        ]
        self.assertEqual([], cross_scene)
        inbound = [row for row in graph if row["target_gameobject_path"] == "MapManager" and row["source_root"] != "MapManager"]
        self.assertEqual([], inbound)
        self.assertIn("Assets/Scenes/WorldRuntime.unity", {row["scene_path"] for row in graph})


if __name__ == "__main__":
    unittest.main()
