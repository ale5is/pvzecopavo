import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


def yaml_block(text, kind, file_id):
    match = re.search(rf"(?ms)^--- !u!{kind} &{file_id}\n.*?(?=^--- !u!|\Z)", text)
    return match.group(0) if match else None


class GameplayWorldSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.gameplay_world = (ASSETS / "Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.bootstrap = (ASSETS / "Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/GameplayWorldSceneMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")

    def test_block_sprite_moves_with_original_gameobject_transform_and_renderer_ids(self):
        self.assertIn("m_Name: BlockSprite", self.gameplay_world)
        self.assertIsNotNone(yaml_block(self.gameplay_world, 1, 920))
        self.assertIsNotNone(yaml_block(self.gameplay_world, 4, 1868))
        self.assertIsNotNone(yaml_block(self.gameplay_world, 212, 2706))
        self.assertIsNone(yaml_block(self.level0, 1, 920))
        metadata = (ASSETS / "Sprite/BlockSprite.asset.meta").read_text(encoding="utf-8")
        guid = re.search(r"(?m)^guid: ([0-9a-f]+)$", metadata).group(1)
        self.assertIn(f"guid: {guid}", yaml_block(self.gameplay_world, 212, 2706))

    def test_gameplay_world_contains_only_the_static_sprite_and_preserves_its_pose(self):
        root = yaml_block(self.gameplay_world, 1, 920)
        transform = yaml_block(self.gameplay_world, 4, 1868)
        renderer = yaml_block(self.gameplay_world, 212, 2706)
        self.assertIn("m_IsActive: 1", root)
        self.assertIn("m_Children: []", transform)
        self.assertIn("m_LocalPosition: {x: -43.5742, y: -9.5647, z: 1}", transform)
        self.assertIn("m_LocalScale: {x: 10, y: 8.601, z: 1}", transform)
        self.assertIn("m_Enabled: 1", renderer)
        self.assertIn("guid: 46eff2bfa5ff457479bd977946ae1287", renderer)
        self.assertIn("Assets/Scenes/GameplayWorld.unity", self.migration)

    def test_gameplay_world_validator_allows_the_dedicated_player_manager_root(self):
        self.assertIn('root.name != "PlayerManager"', self.migration)
        self.assertIn("m_Name: PlayerManager", self.gameplay_world)

    def test_bootstrap_loads_gameplay_world_before_frontend_and_waits_for_it(self):
        self.assertIn('GameplayWorldSceneName = "GameplayWorld"', self.bootstrap)
        world_runtime = self.bootstrap.index("EnsureRequiredSceneLoaded(WorldRuntimeSceneName")
        gameplay_world = self.bootstrap.index("EnsureRequiredSceneLoaded(GameplayWorldSceneName")
        catalog = self.bootstrap.index("EnsureRequiredSceneLoaded(CatalogSceneName)")
        self.assertLess(world_runtime, gameplay_world)
        self.assertLess(gameplay_world, catalog)
        self.assertIn("gameplayWorld.IsValid() && gameplayWorld.isLoaded", self.bootstrap)
        self.assertIn("scene.name == GameplayWorldSceneName", self.bootstrap)
        self.assertIn("GameplayWorldSceneMigration.ValidateCurrentProject()", self.runner)

    def test_build_settings_and_startup_gate_include_gameplay_world(self):
        self.assertRegex(self.build_settings, r"(?s)path: Assets/Scenes/GameplayWorld\.unity\s+guid: [0-9a-f]{32}")
        self.assertRegex(self.build_settings, r"(?s)m_Scenes:\s*\n\s*- enabled: 1\s+path: Assets/Scenes/Boot\.unity")
        self.assertIn("EnsureBuildSettingsScene()", self.migration)
        game_manager = (
            (ASSETS / "Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        )
        self.assertIn("while (FrontendCatalogSceneBootstrap.IsRequired", game_manager)
        self.assertIn("!FrontendCatalogSceneBootstrap.IsReady", game_manager)

    def test_exact_graph_has_no_external_references_or_unityevents_for_block_sprite(self):
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        self.assertIn("Assets/Scenes/GameplayWorld.unity", {row["scene_path"] for row in graph})
        inbound = [row for row in graph if row["target_gameobject_path"] == "BlockSprite" and row["source_root"] != "BlockSprite"]
        self.assertEqual([], inbound)
        cross_scene = [
            row for row in graph
            if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]
        ]
        self.assertEqual([], cross_scene)
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            events = list(csv.DictReader(stream))
        self.assertFalse(any("BlockSprite" in " ".join(str(value) for value in row.values()) for row in events))
        runtime_scripts = (ASSETS / "Scripts").rglob("*.cs")
        self.assertFalse(any("BlockSprite" in path.read_text(encoding="utf-8", errors="ignore") for path in runtime_scripts))


if __name__ == "__main__":
    unittest.main()
