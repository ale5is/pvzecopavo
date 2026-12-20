#!/usr/bin/env python3
"""Protect runtime map ownership after splitting WorldRuntime additively."""

from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]


class MapManagerSceneOwnershipTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_manager = (ROOT / "Assets/Scripts/01_Gameplay/World/MapManager.cs").read_text(encoding="utf-8")
        cls.bootstrap = (ROOT / "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")

    def test_created_map_root_moves_to_the_scene_that_owns_map_manager_before_init(self):
        self.assertIn("using UnityEngine.SceneManagement;", self.map_manager)
        create_map = re.search(r"public void CreateMap\s*\([^)]*\)\s*\{([\s\S]*?)\n\t\}", self.map_manager)
        self.assertIsNotNone(create_map)
        body = create_map.group(1)
        move = body.index("SceneManager.MoveGameObjectToScene(mapObject, gameObject.scene)")
        initialize = body.index("map.BaseInitMap()")
        self.assertLess(move, initialize)
        self.assertIn("gameObject.scene.IsValid()", body)
        self.assertIn("gameObject.scene.isLoaded", body)

    def test_additive_bootstrap_does_not_change_active_scene_to_hide_ownership_errors(self):
        self.assertIn("SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive)", self.bootstrap)
        self.assertNotIn("SceneManager.SetActiveScene", self.bootstrap)


if __name__ == "__main__":
    unittest.main()
