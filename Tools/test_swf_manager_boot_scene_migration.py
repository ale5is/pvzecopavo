#!/usr/bin/env python3
"""Guard the persistent SWF runtime manager ownership in Boot."""
import csv
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class SwfManagerBootSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.boot = (ASSETS / "Scenes/Boot.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.manager = (ASSETS / "Scripts/07_Framework/FTRuntime/SwfManager.cs").read_text(encoding="utf-8")
        cls.clip = (ASSETS / "Scripts/07_Framework/FTRuntime/SwfClip.cs").read_text(encoding="utf-8")
        cls.controller = (ASSETS / "Scripts/07_Framework/FTRuntime/SwfClipController.cs").read_text(encoding="utf-8")
        cls.boot_loader = (ASSETS / "Scripts/00_Core/BootLoader/BootLoader.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/SwfManagerBootSceneMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_root_moves_to_boot_with_original_ids(self):
        self.assertNotIn("--- !u!1 &1370", self.level0)
        self.assertIn("m_Name: SwfManager", self.boot)
        self.assertIn("--- !u!1 &1370", self.boot)
        self.assertIn("--- !u!4 &2019", self.boot)
        self.assertIn("--- !u!114 &6198", self.boot)
        self.assertIn("m_Script: {fileID: 11500000, guid: 2b36c11a3792eef3101461c45e4a696f, type: 3}", self.boot)

    def test_manager_has_singleton_persistence_and_cleanup_lifecycle(self):
        self.assertIn("RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)", self.manager)
        self.assertIn("private static void ResetInstance()", self.manager)
        self.assertIn("private void Awake()", self.manager)
        self.assertIn("DontDestroyOnLoad(gameObject)", self.manager)
        self.assertIn("if (Application.isPlaying)", self.manager)
        self.assertIn("private void OnDestroy()", self.manager)
        self.assertIn("if (_instance == this)", self.manager)
        self.assertIn("FindObjectOfType<SwfManager>()", self.manager)
        self.assertIn("allow_create && !_instance && Application.isPlaying", self.manager)
        self.assertIn('new GameObject("SwfManager")', self.manager)

    def test_swfs_register_themselves_when_loaded_after_boot(self):
        self.assertIn("SwfManager.GetInstance(allow_create: true)", self.clip)
        self.assertIn("instance.AddClip(this)", self.clip)
        self.assertIn("instance.RemoveClip(this)", self.clip)
        self.assertIn("SwfManager.GetInstance(allow_create: true)", self.controller)
        self.assertIn("instance.AddController(this)", self.controller)
        self.assertIn("instance.RemoveController(this)", self.controller)

    def test_boot_is_first_and_loads_level0_as_the_single_scene(self):
        build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
        self.assertLess(build_settings.index("Assets/Scenes/Boot.unity"), build_settings.index("Assets/Scenes/level0.unity"))
        self.assertIn('private string firstScene = "level0"', self.boot_loader)
        self.assertIn("SceneManager.LoadSceneAsync(firstScene)", self.boot_loader)
        self.assertIn("DontDestroyOnLoad(gameObject)", self.boot_loader)
        loader_meta = (ASSETS / "Scripts/00_Core/BootLoader/BootLoader.cs.meta").read_text(encoding="utf-8")
        loader_guid = re.search(r"(?m)^guid: ([0-9a-f]+)$", loader_meta).group(1)
        component_blocks = re.findall(r"--- !u!114 &(\d+)\nMonoBehaviour:\n(.*?)(?=--- !u!|\Z)", self.boot, re.S)
        loader_blocks = [block for _, block in component_blocks if f"guid: {loader_guid}" in block]
        self.assertEqual(1, len(loader_blocks))
        self.assertIn("m_GameObject: {fileID: 982973669}", loader_blocks[0])
        self.assertIn("firstScene: level0", loader_blocks[0])
        self.assertIn("progressSlider: {fileID: 1716867507}", loader_blocks[0])
        self.assertIn("progressText: {fileID: 258481162}", loader_blocks[0])

    def test_editor_gate_is_registered_and_checks_boot_ownership(self):
        self.assertIn("SwfManagerBootSceneMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("public static void ValidateCurrentProject()", self.migration)
        self.assertIn("SwfManager must be absent from level0", self.migration)
        self.assertIn("Boot must remain the first enabled build scene", self.migration)
        self.assertIn("BootLoader must be attached to the root Canvas", self.migration)

    def test_exact_graph_has_no_external_manager_references_or_unityevents(self):
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        cross_scene = [row for row in graph if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]]
        self.assertEqual([], cross_scene)
        inbound = [row for row in graph if row["target_gameobject_path"] == "SwfManager" and row["source_root"] != "SwfManager"]
        self.assertEqual([], inbound)
        manager_rows = [row for row in graph if row["source_root"] == "SwfManager"]
        self.assertTrue(manager_rows)
        self.assertEqual({"Assets/Scenes/Boot.unity"}, {row["scene_path"] for row in manager_rows})
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            events = list(csv.DictReader(stream))
        self.assertFalse(any("SwfManager" in " ".join(str(value) for value in row.values()) for row in events))


if __name__ == "__main__":
    unittest.main()
