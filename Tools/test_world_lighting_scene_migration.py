#!/usr/bin/env python3
"""Guard the additive WorldLighting scene extraction and global-light contract."""
import csv
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class WorldLightingSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.world_lighting = (ASSETS / "Scenes/WorldLighting.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.bootstrap = (ASSETS / "Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.game_manager = (
            (ASSETS / "Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.map_base = (ASSETS / "Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.map_light_presenter = (ASSETS / "Scripts/01_Gameplay/World/MapLightPresenter.cs").read_text(encoding="utf-8")
        cls.global_light = (ASSETS / "Scripts/01_Gameplay/World/GobalLight.cs").read_text(encoding="utf-8")
        cls.registry = (ASSETS / "Scripts/00_Core/GlobalLightContextRegistry.cs").read_text(encoding="utf-8")
        cls.sky_manager = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.presentation_registry = (ASSETS / "Scripts/00_Core/WorldLightingPresentationRegistry.cs").read_text(encoding="utf-8")
        cls.presentation_adapter = (ASSETS / "Scripts/01_Gameplay/World/WorldLightingPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/WorldLightingSceneMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_active_global_light_and_its_light2d_binding_live_only_in_world_lighting(self):
        self.assertNotIn("m_Name: GobalLight", self.level0)
        self.assertIn("m_Name: GobalLight", self.world_lighting)
        self.assertIn("m_IsActive: 1", self.world_lighting)
        self.assertIn("--- !u!114 &6312", self.world_lighting)
        self.assertIn("gobalLight: {fileID: 718916993}", self.world_lighting)
        self.assertNotIn("--- !u!1 &382", self.level0)
        self.assertNotIn("lightning: {fileID: 5228}", self.level0)
        self.assertIn("m_Name: Lightning", self.world_lighting)
        self.assertIn("--- !u!1 &382", self.world_lighting)
        self.assertIn("--- !u!114 &5228", self.world_lighting)
        lightning_root = self.world_lighting.split("--- !u!1 &382", 1)[1].split("--- !u!", 1)[0]
        self.assertIn("m_IsActive: 0", lightning_root)
        self.assertIn("MainLightning: {fileID: 2381}", self.world_lighting)
        self.assertIn("SubLightning: {fileID: 2387}", self.world_lighting)
        self.assertIn("MainSpotLight: {fileID: 418}", self.world_lighting)
        self.assertIn("AllLight: {fileID: 79}", self.world_lighting)
        self.assertIn("lightning: {fileID: 5228}", self.world_lighting)
        self.assertNotIn("--- !u!1 &1188", self.level0)
        self.assertIn("m_Name: Global Volume", self.world_lighting)
        self.assertIn("--- !u!1 &1188", self.world_lighting)
        self.assertIn("--- !u!114 &1401087722", self.world_lighting)
        self.assertIn("m_IsGlobal: 1", self.world_lighting)
        self.assertIn("sharedProfile: {fileID: 11400000, guid: 47f94f6665a7ec24ba0af7e94a6bb15f, type: 2}", self.world_lighting)
        self.assertIn("--- !u!114 &718916993", self.world_lighting)
        build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
        self.assertIn("Assets/Scenes/WorldLighting.unity", build_settings)

    def test_bootstrap_waits_for_world_lighting_before_profile_startup(self):
        self.assertIn("WorldLightingSceneName = \"WorldLighting\"", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(WorldLightingSceneName)", self.bootstrap)
        self.assertIn("worldLighting.IsValid() && worldLighting.isLoaded", self.bootstrap)
        self.assertIn("scene.name == WorldLightingSceneName", self.bootstrap)
        self.assertIn("FrontendCatalogSceneBootstrap.IsReady", self.game_manager)
        self.assertIn("while (FrontendCatalogSceneBootstrap.IsRequired", self.game_manager)

    def test_map_base_uses_the_scene_capability_and_global_light_registers_by_identity(self):
        self.assertNotIn("GobalLight gobalLight", self.map_base)
        self.assertIn("GlobalLightContextRegistry.Current", self.map_base)
        self.assertIn("globalLightContext.HasLight", self.map_base)
        self.assertIn("MapLightPresenter.UpdateLights(MapLights, globalLightContext, GetIsDay())", self.map_base)
        self.assertIn("globalLightContext.Intensity", self.map_light_presenter)
        self.assertIn("MapLightPresenter.UpdateLights(MapLights, globalLightContext, GetIsDay())", self.migration)
        self.assertIn("GlobalLightContextRegistry.Register(this)", self.global_light)
        self.assertIn("GlobalLightContextRegistry.Unregister(this)", self.global_light)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        self.assertNotIn("public Lightning lightning;", self.sky_manager)
        self.assertIn("public Lightning lightning => WorldLightingPresentationRegistry.Current?.Lightning", self.sky_manager)
        self.assertIn("WorldLightingPresentationRegistry.Register(this)", self.presentation_adapter)
        self.assertIn("WorldLightingPresentationRegistry.Unregister(this)", self.presentation_adapter)
        self.assertIn("ReferenceEquals(current, presentation)", self.presentation_registry)

    def test_editor_gate_is_registered_and_checks_scene_ownership_and_bootstrap(self):
        self.assertIn("WorldLightingSceneMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("public static void ValidateCurrentProject()", self.migration)
        self.assertIn("GobalLight must be absent from level0", self.migration)
        self.assertIn("WorldLighting.unity must be enabled in Build Settings", self.migration)

    def test_exact_scene_graph_has_no_cross_scene_object_references(self):
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        cross_scene = [row for row in graph if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]]
        self.assertEqual([], cross_scene)
        global_light_rows = [row for row in graph if row["source_root"] == "GobalLight"]
        self.assertTrue(global_light_rows)
        self.assertEqual({"Assets/Scenes/WorldLighting.unity"}, {row["scene_path"] for row in global_light_rows})
        self.assertTrue(all(row["target_scene_path"] in ("", "Assets/Scenes/WorldLighting.unity") for row in global_light_rows))
        self.assertFalse(any(row["source_root"] == "Managers" and row["target_gameobject_path"] == "Lightning" and row["property_path"] == "lightning" for row in graph))
        self.assertTrue(any(row["source_root"] == "GobalLight" and row["target_gameobject_path"] == "Lightning" and row["property_path"] == "lightning" for row in graph))


if __name__ == "__main__":
    unittest.main()
