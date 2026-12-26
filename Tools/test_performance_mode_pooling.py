#!/usr/bin/env python3
"""Ensure pooled cosmetic effects inherit the active performance mode."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class PerformanceModePoolingTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.performance = (ROOT / "Assets/Scripts/00_Core/PerformanceMode.cs").read_text(encoding="utf-8")
        cls.pool = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolManager.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolRegistry.cs").read_text(encoding="utf-8")
        cls.parenting = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolSceneParenting.cs").read_text(encoding="utf-8")

    def test_pooled_effects_are_reduced_when_reactivated_during_maximum_performance(self):
        apply_to = method_body(self.performance, "public static void ApplyTo(GameObject root)")
        components = {
            "ArmDropEF": "armDrop",
            "EquipDropEF": "equipDrop",
            "HeadDropEF": "headDrop",
            "ZombieHeadParticle": "zombieHead",
        }
        for component, variable in components.items():
            with self.subTest(component=component):
                self.assertIn(f"root.GetComponentsInChildren<{component}>(true)", apply_to)
                self.assertIn(f"{variable}.SetMaximumPerformance(true)", apply_to)

    def test_pool_applies_performance_mode_after_activation(self):
        public_get_obj = method_body(self.pool, "public GameObject GetObj(GameObject prefab)")
        self.assertIn("return GetObj(prefab, null)", public_get_obj)

        get_obj = method_body(self.registry, "public GameObject GetObj(GameObject prefab, Transform activeParent = null)")
        self.assertLess(get_obj.index("PoolSceneParenting.ParentToScene(instanceObject, activeParent)"), get_obj.index("instanceObject.SetActive(true)"))
        self.assertLess(get_obj.index("instanceObject.SetActive(true)"), get_obj.index("PerformanceMode.ApplyTo(instanceObject)"))

        parent_to_scene = method_body(self.parenting, "public static void ParentToScene(GameObject instanceObject, Transform activeParent)")
        self.assertLess(parent_to_scene.index("instanceObject.transform.SetParent(null, true)"),
                        parent_to_scene.index("SceneManager.MoveGameObjectToScene(instanceObject, destinationScene)"))
        self.assertIn("instanceObject.transform.SetParent(activeParent, true)", parent_to_scene)

    def test_runtime_effect_pool_path_parents_before_activation(self):
        get_runtime_obj = method_body(self.pool, "public GameObject GetRuntimeObj(GameObject prefab)")
        self.assertIn("LVManager.Instance.RuntimeObjectsRoot", get_runtime_obj)
        self.assertIn("return GetObj(prefab, runtimeRoot)", get_runtime_obj)


if __name__ == "__main__":
    unittest.main()
