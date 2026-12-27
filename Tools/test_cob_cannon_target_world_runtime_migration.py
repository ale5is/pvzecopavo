import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


def yaml_block(text, kind, file_id):
    match = re.search(
        rf"(?ms)^--- !u!{kind} &{file_id}\n.*?(?=^--- !u!|\Z)", text
    )
    return match.group(0) if match else None


class CobCannonTargetWorldRuntimeMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.world_runtime = (ASSETS / "Scenes/WorldRuntime.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.target = (ASSETS / "Scripts/01_Gameplay/CombatEffects/CobCannonTarget.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/CobCannonTargetWorldRuntimeMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.bootstrap = (ASSETS / "Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")

    def test_original_root_and_component_fileids_move_intact(self):
        self.assertIn("m_Name: CobCannonTarget", self.world_runtime)
        self.assertNotIn("m_Name: CobCannonTarget", self.level0)
        self.assertIsNotNone(yaml_block(self.world_runtime, 1, 994))
        self.assertIsNotNone(yaml_block(self.world_runtime, 4, 1893))
        self.assertIsNotNone(yaml_block(self.world_runtime, 212, 2726))
        self.assertIsNotNone(yaml_block(self.world_runtime, 114, 5839))
        self.assertIsNotNone(yaml_block(self.world_runtime, 70, 2267))
        self.assertIsNone(yaml_block(self.level0, 1, 994))
        metadata = (ASSETS / "Scripts/01_Gameplay/CombatEffects/CobCannonTarget.cs.meta").read_text(encoding="utf-8")
        guid = re.search(r"(?m)^guid: ([0-9a-f]+)$", metadata).group(1)
        self.assertIn(f"guid: {guid}", self.world_runtime)

    def test_visual_and_pointer_target_state_are_preserved(self):
        root = yaml_block(self.world_runtime, 1, 994)
        transform = yaml_block(self.world_runtime, 4, 1893)
        sprite = yaml_block(self.world_runtime, 212, 2726)
        collider = yaml_block(self.world_runtime, 70, 2267)
        self.assertIn("m_IsActive: 1", root)
        self.assertIn("m_LocalPosition: {x: 0, y: 10, z: 0}", transform)
        self.assertIn("m_LocalScale: {x: 1.6, y: 1.6, z: 1}", transform)
        self.assertIn("m_Enabled: 1", sprite)
        self.assertIn("m_SortingOrder: 9999", sprite)
        self.assertIn("guid: 01b0bd7aba79a4d4aa9853cf24405c36", sprite)
        self.assertIn("m_Enabled: 1", collider)
        self.assertIn("m_IsTrigger: 0", collider)
        self.assertIn("m_Size: {x: 0.52833194, y: 0.52833194}", collider)

    def test_singleton_lifecycle_matches_additive_scene_ownership(self):
        self.assertIn("if (Instance != null && Instance != this)", self.target)
        self.assertIn("if (Instance == this)", self.target)
        self.assertIn("private void OnDestroy()", self.target)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.target)
        self.assertIn("private static void ResetInstance()", self.target)
        self.assertIn("CobCannonTargetWorldRuntimeMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("WorldRuntimeSceneMigration.ValidateCurrentProject()", self.runner)

    def test_all_existing_gameplay_consumers_remain_connected(self):
        callers = {
            "Assets/Scripts/01_Gameplay/Plants/CobCannon.cs": "CobCannonTarget.Instance.StartAim",
            "Assets/Scripts/01_Gameplay/Plants/Hepatica.cs": "CobCannonTarget.Instance.StartAim",
            "Assets/Scripts/05_UI/Glove.cs": "CobCannonTarget.Instance.StopAim",
            "Assets/Scripts/05_UI/Shovel.cs": "CobCannonTarget.Instance.StopAim",
            "Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs": "CobCannonTarget.Instance.StopAim",
        }
        for path, call in callers.items():
            self.assertIn(call, (ROOT / path).read_text(encoding="utf-8"), path)
            self.assertIn(call, self.migration)

    def test_world_runtime_is_ready_before_gameplay_and_has_no_external_scene_references(self):
        self.assertLess(
            self.bootstrap.index("EnsureRequiredSceneLoaded(WorldRuntimeSceneName"),
            self.bootstrap.index("EnsureRequiredSceneLoaded(CatalogSceneName)"),
        )
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        self.assertIn("Assets/Scenes/WorldRuntime.unity", {row["scene_path"] for row in graph})
        inbound = [
            row for row in graph
            if row["target_gameobject_path"] == "CobCannonTarget" and row["source_root"] != "CobCannonTarget"
        ]
        self.assertEqual([], inbound)
        cross_scene = [
            row for row in graph
            if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]
        ]
        self.assertEqual([], cross_scene)
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            events = list(csv.DictReader(stream))
        self.assertFalse(any("CobCannonTarget" in " ".join(str(value) for value in row.values()) for row in events))


if __name__ == "__main__":
    unittest.main()
