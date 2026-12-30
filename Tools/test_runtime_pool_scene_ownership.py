from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]


class RuntimePoolSceneOwnershipTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.pool = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolManager.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolRegistry.cs").read_text(encoding="utf-8")
        cls.parenting = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolSceneParenting.cs").read_text(encoding="utf-8")
        cls.plants = (ROOT / "Assets/Scripts/00_Core/PlantManager.cs").read_text(encoding="utf-8")
        cls.plant_factory = (ROOT / "Assets/Scripts/00_Core/PlantFactory.cs").read_text(encoding="utf-8")
        cls.zombies = (
            (ROOT / "Assets/Scripts/00_Core/ZombieManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/ZombieManager.Spawning.cs").read_text(encoding="utf-8")
        )
        cls.zombie_factory = (ROOT / "Assets/Scripts/00_Core/ZombieFactory.cs").read_text(encoding="utf-8")

    def test_pooled_instance_moves_to_parent_scene_before_activation(self):
        self.assertIn("using UnityEngine.SceneManagement;", self.parenting)
        get_obj = re.search(
            r"public GameObject GetObj\(GameObject prefab, Transform activeParent = null\)\s*\{([\s\S]*?)\n    \}",
            self.registry,
        )
        self.assertIsNotNone(get_obj)
        body = get_obj.group(1)
        self.assertLess(body.index("PoolSceneParenting.ParentToScene(instanceObject, activeParent)"), body.index("instanceObject.SetActive(true)"))

        parent_to_scene = re.search(
            r"public static void ParentToScene\(GameObject instanceObject, Transform activeParent\)\s*\{([\s\S]*?)\n    \}",
            self.parenting,
        )
        self.assertIsNotNone(parent_to_scene)
        body = parent_to_scene.group(1)
        detach = body.index("instanceObject.transform.SetParent(null, true)")
        move = body.index("SceneManager.MoveGameObjectToScene(instanceObject, destinationScene)")
        attach = body.index("instanceObject.transform.SetParent(activeParent, true)")
        self.assertLess(detach, move)
        self.assertLess(move, attach)
        self.assertIn("destinationScene.isLoaded", body)

    def test_runtime_pool_and_attach_helper_use_the_shared_runtime_root(self):
        self.assertIn("LVManager.Instance.RuntimeObjectsRoot", self.pool)
        self.assertIn("ParentToScene(runtimeObject, LVManager.Instance.RuntimeObjectsRoot)", self.pool)

    def test_plant_and_zombie_pooled_creation_use_runtime_aware_getter(self):
        self.assertIn("PlantFactory.Create(config, PoolManager.Instance, RuntimeObjectsRoot, type)", self.plants)
        self.assertIn("poolManager.GetRuntimeObj(prefab)", self.plant_factory)
        self.assertEqual(self.zombies.count("ZombieFactory.CreateFromPrefab(PoolManager.Instance, prefab)"), 2)
        self.assertNotIn("PoolManager.Instance.GetRuntimeObj(prefab)", self.zombies)
        self.assertIn("poolManager.GetRuntimeObj(prefab)", self.zombie_factory)
        self.assertIn(
            "PoolManager.Instance.GetRuntimeObj(GameManager.Instance.GameConf.ZombieOutGround)",
            self.zombies,
        )
        self.assertNotIn("PoolManager.Instance.GetObj(prefab)", self.zombies)
        self.assertIn("poolManager.GetRuntimeObj(prefab)", self.plant_factory)

    def test_map_owned_bullets_and_hail_move_to_the_map_scene(self):
        pool = self.pool
        self.assertIn("ParentToScene(runtimeObject, map.transform)", pool)
        bullet_base = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/BulletBase.cs").read_text(encoding="utf-8")
        self.assertIn("PoolManager.AttachToMapRoot(base.gameObject, CurrMap)", bullet_base)
        hail = (ROOT / "Assets/Scripts/01_Gameplay/World/FallHail.cs").read_text(encoding="utf-8")
        self.assertIn("PoolManager.AttachToMapRoot(base.gameObject, nearestMap)", hail)

    def test_shared_transients_use_runtime_owner_before_reset(self):
        melt = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/Melt.cs").read_text(encoding="utf-8")
        splash = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/Splash.cs").read_text(encoding="utf-8")
        plant_base = (
            (ROOT / "Assets/Scripts/01_Gameplay/Plants/PlantBase.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/01_Gameplay/Plants/PlantBase.Presentation.cs").read_text(encoding="utf-8")
        )
        items = (ROOT / "Assets/Scripts/01_Gameplay/World/LvItemManager.cs").read_text(encoding="utf-8")
        self.assertIn("PoolManager.AttachToRuntimeRoot(base.gameObject)", melt)
        self.assertIn("PoolManager.AttachToRuntimeRoot(base.gameObject)", splash)
        self.assertIn("PoolManager.Instance.GetRuntimeObj(prefab)", plant_base)
        self.assertIn("PoolManager.Instance.GetRuntimeObj(prefab)", items)
        self.assertNotIn("component.transform.SetParent(null)", items)


if __name__ == "__main__":
    unittest.main()
