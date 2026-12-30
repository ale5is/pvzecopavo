#!/usr/bin/env python3
"""Guards extraction of prefab-keyed pool ownership behind PoolManager."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"


class PoolRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (WORLD / "PoolManager.cs").read_text(encoding="utf-8")
        cls.registry = (WORLD / "PoolRegistry.cs").read_text(encoding="utf-8")
        cls.parenting = (WORLD / "PoolSceneParenting.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PoolRegistryMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_poolmanager_preserves_compatibility_surface(self):
        self.assertIn("private readonly PoolRegistry poolRegistry", self.manager)
        self.assertIn("public Dictionary<GameObject, List<GameObject>> poolDataDic", self.manager)
        self.assertIn("poolDataDic = poolRegistry.PoolData", self.manager)
        self.assertIn("return poolRegistry.GetObj(prefab, activeParent)", self.manager)
        self.assertIn("poolRegistry.PushObj(prefab, obj)", self.manager)
        self.assertIn("poolRegistry.ClearPool()", self.manager)

    def test_registry_preserves_lifo_reentrancy_and_activation_order(self):
        self.assertIn("pendingPush.Contains(obj) || pooledInstances.Contains(obj)", self.registry)
        self.assertIn("pendingPush.Add(obj)", self.registry)
        self.assertIn("pendingPush.Remove(obj)", self.registry)
        self.assertIn("pooledObjects[lastIndex]", self.registry)
        self.assertLess(self.registry.index("PoolSceneParenting.ParentToScene(instanceObject, activeParent)"),
                        self.registry.index("instanceObject.SetActive(true)"))
        self.assertLess(self.registry.index("instanceObject.SetActive(true)"),
                        self.registry.index("PerformanceMode.ApplyTo(instanceObject)"))

    def test_scene_parenting_preserves_detach_move_parent_order(self):
        detach = self.parenting.index("instanceObject.transform.SetParent(null, true)")
        move = self.parenting.index("SceneManager.MoveGameObjectToScene(instanceObject, destinationScene)")
        attach = self.parenting.index("instanceObject.transform.SetParent(activeParent, true)")
        self.assertLess(detach, move)
        self.assertLess(move, attach)

    def test_editor_contract_is_registered_and_covers_pool_invariants(self):
        self.assertIn("PoolRegistryMigration.ValidateCurrentProject()", self.runner)
        for marker in ("last-in-first-out", "Duplicate returns", "Destroyed pooled entries",
                       "keyed by prefab reference", "parented before it is returned active", "ClearPool"):
            self.assertIn(marker, self.migration)


if __name__ == "__main__":
    unittest.main()
