import csv
import importlib.util
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location(
    "scene_component_binding_reports", ROOT / "Tools/generate_scene_component_binding_reports.py"
)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class SceneComponentBindingReportTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.graph = TOOL.read_csv(TOOL.SCENE_GRAPH)
        cls.code = TOOL.read_csv(TOOL.SCRIPT_EDGES)
        cls.bindings = TOOL.build_scene_bindings(cls.graph)
        cls.dependencies = TOOL.build_code_edges(cls.code)

    def test_exact_component_bindings_match_scene_graph(self):
        manager = [row for row in self.bindings if row["source_root"] == "Managers"]
        game_manager = [row for row in self.bindings if row["source_root"] == "GameManager"]
        choose_save = [row for row in self.bindings if row["source_component_type"] == "ChooseSavePresentationAdapter"]
        self.assertEqual(4, len(manager))
        self.assertEqual(0, len(game_manager))
        self.assertEqual(5, len(choose_save))
        self.assertEqual({"PlantManager", "ZombieManager", "LVManager", "SkyManager"}, {row["source_component_type"] for row in manager})
        self.assertEqual({"runtimeObjectsRoot"}, {row["property_path"] for row in manager})
        self.assertTrue(all(row["target_gameobject_path"] == "Managers/RuntimeObjects" for row in manager))
        catalog_binding = [row for row in self.graph if row["source_component_type"] == "NormalSprite" and row["property_path"] == "catalog"]
        self.assertEqual(1, len(catalog_binding))
        self.assertEqual("Assets/Data/NormalSpriteCatalog.asset", catalog_binding[0]["target_asset_path"])
        effect_bindings = [row for row in self.graph if row["source_component_type"] == "GlobalEffectStateService"
                           and row["property_path"] in {"plantManager", "zombieManager"}]
        self.assertEqual({"plantManager", "zombieManager"}, {row["property_path"] for row in effect_bindings})
        self.assertEqual({"PlantManager", "ZombieManager"}, {row["target_type"] for row in effect_bindings})
        self.assertEqual({"Managers/PlantManager", "Managers/ZombieManager"}, {row["target_gameobject_path"] for row in effect_bindings})
        self.assertEqual({"ChooseSavePresentationAdapter"}, {row["source_component_type"] for row in choose_save})
        self.assertEqual({"Canvas"}, {row["source_root"] for row in choose_save})

    def test_component_fileids_and_known_ui_edges_are_exact(self):
        manager = [row for row in self.bindings if row["source_root"] == "Managers"]
        self.assertTrue(all(row["source_component_local_file_id"] for row in manager))
        self.assertFalse(any(row["source_component_type"] == "SkyManager" and row["property_path"] in {"lv", "lvManager"} for row in self.bindings))
        with (ROOT / "AuditReports/43-scene-component-fileid-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            components = list(csv.DictReader(stream))
        actual_ids = {
            row["component_type"]: row["component_file_id"].rsplit("-", 2)[-2]
            for row in components
            if row["scene_path"] == "Assets/Scenes/GameplayWorld.unity"
            and row["root_name"] == "Managers"
            and row["gameobject_path"].startswith("Managers/")
            and row["component_type"] != "UnityEngine.Transform"
        }
        self.assertEqual({
            "PlantManager": "5452", "ZombieManager": "5453",
            "LV": "5455", "LVManager": "5454", "SkyManager": "5456",
        }, actual_ids)
        lv = [row for row in manager if row["source_component_type"] == "LVManager"]
        self.assertEqual({"5454"}, {row["source_component_local_file_id"] for row in lv})
        self.assertEqual({"runtimeObjectsRoot"}, {row["property_path"] for row in lv})
        sky_ports = [row for row in manager if row["source_component_type"] == "SkyManager" and row["target_root"] in {"Canvas", "ServerOnlineHost", "MultiplayerScene", "AudioManager"}]
        self.assertEqual(set(), {row["property_path"] for row in sky_ports})
        game_manager = [row for row in self.bindings if row["source_root"] == "GameManager"]
        self.assertEqual(set(), {row["property_path"] for row in game_manager})
        choose_save = [row for row in self.bindings if row["source_component_type"] == "ChooseSavePresentationAdapter"]
        self.assertEqual({"saveOptionPrefab", "content", "addUser", "editUser", "showCanvas"}, {row["property_path"] for row in choose_save})

    def test_nine_manager_scripts_keep_their_code_dependency_edges(self):
        scripts = {TOOL.manager_type_for_source(row["source_script"]) for row in self.dependencies}
        self.assertEqual(9, len(TOOL.MANAGER_SCRIPTS))
        self.assertEqual(TOOL.MANAGER_SCRIPTS, scripts)
        self.assertEqual(518, len(self.dependencies))
        award_flow_edges = {
            (Path(row["source_script"]).name, Path(row["target_script"]).name)
            for row in self.dependencies
            if Path(row["target_script"]).name in {
                "AwardScence.cs", "FrontendCatalogSceneBootstrap.cs"
            }
        }
        self.assertTrue({
            ("LV.cs", "AwardScence.cs"),
            ("LV.cs", "FrontendCatalogSceneBootstrap.cs"),
            ("LVManager.GameOver.cs", "AwardScence.cs"),
            ("LVManager.GameOver.cs", "FrontendCatalogSceneBootstrap.cs"),
            ("LVManager.Lifecycle.cs", "FrontendCatalogSceneBootstrap.cs"),
            ("LVManager.cs", "AwardScence.cs"),
        }.issubset(award_flow_edges))
        self.assertFalse(any(Path(row["target_script"]).stem == "FadeEffPanel" for row in self.dependencies))
        partial_sources = {Path(row["source_script"]).stem for row in self.dependencies}
        self.assertTrue({"LVManager.Startup", "LVManager.Waves", "LVManager.GameOver", "LVManager.Lifecycle", "SkyManager.Suns", "SkyManager.Weather", "SkyManager.Time", "SkyManager.Wind", "ZombieManager.SpatialQueries", "ZombieManager.Spawning", "ZombieManager.Lifecycle"}.issubset(partial_sources))
        self.assertIn("PlayerManager.Resources", partial_sources)
        self.assertFalse(any(stem.startswith("LVLevels_") for stem in partial_sources))
        self.assertFalse(any("BattlePlayerRosterPresentationRegistry" in row["source_script"] or
                             "BattlePlayerRosterPresentationRegistry" in row["target_script"]
                             for row in self.dependencies))
        lv_ui_manager = [
            row for row in self.dependencies
            if TOOL.manager_type_for_source(row["source_script"]) == "LVManager"
            and Path(row["source_script"]).stem == "LVManager.Waves"
            and Path(row["target_script"]).stem == "UIManager"
        ]
        self.assertEqual({"singleton-reference", "type-reference"}, {row["relationship"] for row in lv_ui_manager})
        self.assertTrue(all(row["occurrences"] == "5" for row in lv_ui_manager))
        moneybag_ownership = [
            row for row in self.dependencies
            if Path(row["source_script"]).stem == "LVManager"
            and row["relationship"] == "static-type-call"
            and row["symbol"] == "PoolManager.AttachToRuntimeRoot"
        ]
        self.assertEqual(1, len(moneybag_ownership))
        catalog_edges = [row for row in self.dependencies if Path(row["source_script"]).stem == "NormalSprite"]
        self.assertEqual(1, len(catalog_edges))
        self.assertEqual("NormalSpriteCatalog", catalog_edges[0]["symbol"])

    def test_written_binding_reports_match_exact_graph(self):
        for name, expected in (
            ("50-manager-component-binding-inventory.csv", [r for r in self.bindings if r["source_root"] == "Managers"]),
            ("51-persistent-game-manager-binding-inventory.csv", [r for r in self.bindings if r["source_root"] == "GameManager"]),
            ("52-manager-script-dependency-edges.csv", self.dependencies),
            ("56-choose-save-presentation-bindings.csv", [r for r in self.bindings if r["source_component_type"] == "ChooseSavePresentationAdapter"]),
        ):
            with (ROOT / "AuditReports" / name).open(encoding="utf-8-sig", newline="") as stream:
                self.assertEqual(expected, list(csv.DictReader(stream)), name)


if __name__ == "__main__":
    unittest.main()
