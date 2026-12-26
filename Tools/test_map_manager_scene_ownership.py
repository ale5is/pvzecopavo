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
        cls.map_cleanup = (ROOT / "Assets/Scripts/01_Gameplay/World/MapSceneCleanupService.cs").read_text(encoding="utf-8")
        cls.bootstrap = (ROOT / "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.camera = (ROOT / "Assets/Scripts/00_Core/CameraControl.cs").read_text(encoding="utf-8")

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

    def test_reset_clears_camera_focus_before_destroying_the_focused_map(self):
        reset_scene = re.search(r"public void ResetScence\s*\(\s*\)\s*\{([\s\S]*?)\n\t\}", self.map_manager)
        self.assertIsNotNone(reset_scene)
        body = reset_scene.group(1)
        clear_focus = body.index("CameraControl.Instance.ClearMapFocus()")
        cleanup = body.index("MapSceneCleanupService.ResetScene(")
        destroy_map = self.map_cleanup.index("Object.Destroy(map.gameObject)")
        clear_maps = self.map_cleanup.index("maps.Clear()")
        clear_portals = self.map_cleanup.index("portals.Clear()")
        self.assertLess(clear_focus, cleanup)
        self.assertLess(destroy_map, clear_maps)
        self.assertLess(clear_maps, clear_portals)
        self.assertIn("mapList.Contains(focusedMap)", body)
        self.assertIn("MapFocusRegistry.SetFocusedMap(null)", body)

    def test_camera_clear_focus_resets_both_camera_and_registry_state(self):
        clear_focus = re.search(r"internal void ClearMapFocus\s*\(\s*\)\s*\{([\s\S]*?)\n\t\}", self.camera)
        self.assertIsNotNone(clear_focus)
        body = clear_focus.group(1)
        self.assertIn("StopCameraMotion()", body)
        self.assertIn("CurrMap = null", body)

    def test_unused_map_manager_motion_coroutine_is_not_retained(self):
        self.assertNotRegex(self.map_manager, r"\bMoveUp\s*\(")
        self.assertNotIn("IEnumerator", self.map_manager)
        self.assertNotIn("WaitForSeconds", self.map_manager)


if __name__ == "__main__":
    unittest.main()
