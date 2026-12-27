#!/usr/bin/env python3
"""Protect the Inspector-friendly GameplayWorld manager hierarchy and runtime cleanup."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
WORLD = (ASSETS / "Scenes/GameplayWorld.unity").read_text(encoding="utf-8")


def yaml_block(kind, file_id):
    match = re.search(rf"(?ms)^--- !u!{kind} &{file_id}\n.*?(?=^--- !u!|\Z)", WORLD)
    return match.group(0) if match else None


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


class GameplayManagersInspectorMigrationTests(unittest.TestCase):
    MANAGERS = {
        "PlantManager": (5452, 6000000001, 6000000011, True),
        "ZombieManager": (5453, 6000000002, 6000000012, True),
        "LV": (5455, 6000000003, 6000000013, False),
        "LVManager": (5454, 6000000004, 6000000014, True),
        "SkyManager": (5456, 6000000005, 6000000015, True),
    }

    def test_manager_components_are_separate_inspector_targets_and_keep_fileids(self):
        root = yaml_block(1, 597)
        transform = yaml_block(4, 1765)
        self.assertIsNotNone(root)
        self.assertIsNotNone(transform)
        self.assertIn("m_Name: Managers", root)
        self.assertEqual(["  - component: {fileID: 1765}"], re.findall(r"(?m)^  - component: \{fileID: \d+\}$", root))
        child_transforms = {int(value) for value in re.findall(r"(?m)^  - \{fileID: (\d+)\}$", transform.split("m_Children:", 1)[1].split("m_Father:", 1)[0])}
        self.assertEqual({6000000011, 6000000012, 6000000013, 6000000014, 6000000015, 6000000016}, child_transforms)

        for name, (component_id, game_object_id, transform_id, uses_runtime) in self.MANAGERS.items():
            with self.subTest(manager=name):
                game_object = yaml_block(1, game_object_id)
                child_transform = yaml_block(4, transform_id)
                component = yaml_block(114, component_id)
                self.assertIsNotNone(game_object)
                self.assertIsNotNone(child_transform)
                self.assertIsNotNone(component)
                self.assertIn("m_Name: " + name, game_object)
                self.assertIn("  - component: {fileID: " + str(transform_id) + "}", game_object)
                self.assertIn("  - component: {fileID: " + str(component_id) + "}", game_object)
                self.assertIn("m_GameObject: {fileID: " + str(game_object_id) + "}", component)
                self.assertIn("m_GameObject: {fileID: " + str(game_object_id) + "}", child_transform)
                self.assertIn("m_Father: {fileID: 1765}", child_transform)
                if uses_runtime:
                    self.assertIn("runtimeObjectsRoot: {fileID: 6000000016}", component)
                else:
                    self.assertNotIn("runtimeObjectsRoot:", component)

        runtime_root = yaml_block(1, 6000000006)
        runtime_transform = yaml_block(4, 6000000016)
        self.assertIn("m_Name: RuntimeObjects", runtime_root)
        self.assertIn("m_Father: {fileID: 1765}", runtime_transform)

    def test_serialized_service_bindings_keep_original_manager_component_ids(self):
        service = re.search(
            r"(?ms)^--- !u!114 &\d+\nMonoBehaviour:\n(?:(?!^--- !u!).)*?guid: 08b56b4999cf41fab7d9a445cb7c8209, type: 3\}(?:(?!^--- !u!).)*",
            WORLD,
        )
        self.assertIsNotNone(service)
        self.assertIn("plantManager: {fileID: 5452}", service.group(0))
        self.assertIn("zombieManager: {fileID: 5453}", service.group(0))

    def test_runtime_parenting_and_level_reset_share_one_explicit_container(self):
        expected = {
            "Assets/Scripts/00_Core/PlantManager.cs": ("SetParent(RuntimeObjectsRoot)", 0),
            "Assets/Scripts/00_Core/PlantFactory.cs": ("SetParent(runtimeObjectsRoot)", 1),
            "Assets/Scripts/00_Core/ZombieManager.cs": ("SetParent(RuntimeObjectsRoot)", 9),
            "Assets/Scripts/00_Core/ZombieFactory.cs": ("SetParent(runtimeObjectsRoot)", 1),
            "Assets/Scripts/01_Gameplay/World/SkyManager.Suns.cs": ("SetParent(RuntimeObjectsRoot)", 3),
        }
        for path, (marker, count) in expected.items():
            source = (ROOT / path).read_text(encoding="utf-8")
            if path.endswith("ZombieManager.cs"):
                source += (ROOT / "Assets/Scripts/00_Core/ZombieManager.Spawning.cs").read_text(encoding="utf-8")
            self.assertEqual(count, source.count(marker), path)
            self.assertNotIn("SetParent(base.transform)", source, path)
            self.assertNotIn("SetParent(transform)", source, path)

        lv_manager = (
            (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs").read_text(encoding="utf-8")
        )
        self.assertIn("Transform runtimeRoot = RuntimeObjectsRoot", lv_manager)
        self.assertIn("runtimeRoot.childCount", lv_manager)
        self.assertIn("runtimeRoot.GetChild(i)", lv_manager)
        self.assertIn("ClearRuntimeObjects();", lv_manager)
        melt = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/Melt.cs").read_text(encoding="utf-8")
        self.assertIn("PoolManager.AttachToRuntimeRoot(base.gameObject)", melt)
        for path in (
            "Assets/Scripts/01_Gameplay/CombatEffects/Splash.cs",
            "Assets/Scripts/05_UI/UIPlantCard.cs",
            "Assets/Scripts/03_Multiplayer/BattlePlayerList.cs",
            "Assets/Scripts/03_Multiplayer/local/GuestPlayer.cs",
        ):
            self.assertNotIn("PlantManager.Instance.transform", (ROOT / path).read_text(encoding="utf-8"), path)

    def test_editor_migration_and_playmode_smoke_guard_the_new_hierarchy(self):
        migration = (ASSETS / "Editor/GameplayManagersInspectorMigration.cs").read_text(encoding="utf-8")
        runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        smoke = (ASSETS / "Editor/SceneRuntimeReadinessSmokeTest.cs").read_text(encoding="utf-8")
        self.assertIn("GameplayManagersInspectorMigration.ValidateCurrentProject()", runner)
        self.assertIn("GetLocalFileId(component)", migration)
        self.assertIn("runtimeObjectsRoot", migration)
        self.assertIn("RuntimeObjectsRoot", smoke)
        self.assertIn("independently selectable in the Inspector", smoke)
        self.assertIn("GetRuntimeObj(GameManager.Instance.GameConf.PeaParticle)", smoke)
        self.assertIn("pooledParticle == null", smoke)

    def test_unparented_pooled_transients_are_owned_by_runtime_or_map(self):
        pool_manager = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolManager.cs").read_text(encoding="utf-8")
        pool_registry = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolRegistry.cs").read_text(encoding="utf-8")
        pool_parenting = (ROOT / "Assets/Scripts/01_Gameplay/World/PoolSceneParenting.cs").read_text(encoding="utf-8")
        self.assertIn("public GameObject GetRuntimeObj(GameObject prefab)", pool_manager)
        self.assertIn("return GetObj(prefab, runtimeRoot)", pool_manager)
        get_obj = method_body(pool_registry, "public GameObject GetObj(GameObject prefab, Transform activeParent = null)")
        self.assertIn("PoolSceneParenting.ParentToScene(instanceObject, activeParent)", get_obj)
        self.assertLess(get_obj.index("PoolSceneParenting.ParentToScene(instanceObject, activeParent)"),
                        get_obj.index("instanceObject.SetActive(true)"))
        parent_to_scene = method_body(pool_parenting, "public static void ParentToScene(GameObject instanceObject, Transform activeParent)")
        self.assertIn("SceneManager.MoveGameObjectToScene(instanceObject, destinationScene)", parent_to_scene)
        self.assertIn("instanceObject.transform.SetParent(activeParent, true)", parent_to_scene)
        self.assertIn("PoolSceneParenting.ParentToScene(runtimeObject, LVManager.Instance.RuntimeObjectsRoot)", pool_manager)
        self.assertIn("PoolSceneParenting.ParentToScene(runtimeObject, map.transform)", pool_manager)
        migration = (ASSETS / "Editor/GameplayManagersInspectorMigration.cs").read_text(encoding="utf-8")
        self.assertIn('"PoolManager.AttachToRuntimeRoot(base.gameObject)"', migration)
        self.assertIn('"PoolSceneParenting.ParentToScene(instanceObject, activeParent)"', migration)
        self.assertIn('"ParentToScene(runtimeObject, map.transform)"', migration)

        runtime_effect_files = (
            "Assets/Scripts/00_Core/Booty.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/BigGreenStar.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/GreenStar.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/Icecone.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/MeltPea.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/Pea.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/ShroomPuff.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/SnowPea.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/Star.cs",
            "Assets/Scripts/01_Gameplay/Plants/Cabbage.cs",
            "Assets/Scripts/01_Gameplay/Plants/CannonCob.cs",
            "Assets/Scripts/01_Gameplay/Plants/Cherry.cs",
            "Assets/Scripts/01_Gameplay/Plants/FumeShroom.cs",
            "Assets/Scripts/01_Gameplay/Plants/GloomShroom.cs",
            "Assets/Scripts/01_Gameplay/Plants/IceShroom.cs",
            "Assets/Scripts/01_Gameplay/Plants/Melon.cs",
            "Assets/Scripts/01_Gameplay/Plants/PotatoMine.cs",
            "Assets/Scripts/01_Gameplay/Plants/Squash.cs",
            "Assets/Scripts/01_Gameplay/Plants/Tallnut.cs",
            "Assets/Scripts/01_Gameplay/Plants/WallNut.cs",
            "Assets/Scripts/01_Gameplay/Plants/Wintermelon.cs",
        )
        for path in runtime_effect_files:
            with self.subTest(path=path):
                source = (ROOT / path).read_text(encoding="utf-8")
                self.assertIn("GetRuntimeObj(", source, path)

        zombie_base = (ROOT / "Assets/Scripts/01_Gameplay/Zombies/ZombieBase.cs").read_text(encoding="utf-8")
        self.assertIn("GameObject pooledObject = PoolManager.Instance.GetRuntimeObj(prefab);", zombie_base)
        self.assertIn("GameObject pooledObject = PoolManager.Instance.GetObj(prefab);", zombie_base)

        runtime_owner_files = (
            "Assets/Scripts/01_Gameplay/Zombies/CharredZombie.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/Doom.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/EquipDropEF.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/ArmDropEF.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/HeadDropEF.cs",
            "Assets/Scripts/01_Gameplay/CombatEffects/JalapenoBoom.cs",
        )
        for path in runtime_owner_files:
            with self.subTest(path=path):
                source = (ROOT / path).read_text(encoding="utf-8")
                self.assertIn("PoolManager.AttachToRuntimeRoot(base.gameObject)", source, path)

        map_owner_files = (
            "Assets/Scripts/01_Gameplay/CombatEffects/Basketball.cs",
            "Assets/Scripts/01_Gameplay/World/SteelWheel.cs",
            "Assets/Scripts/01_Gameplay/World/Crater.cs",
            "Assets/Scripts/01_Gameplay/World/Iceroad.cs",
            "Assets/Scripts/01_Gameplay/World/Puddle.cs",
            "Assets/Scripts/01_Gameplay/World/MapCloud.cs",
            "Assets/Scripts/01_Gameplay/World/Snow.cs",
        )
        for path in map_owner_files:
            with self.subTest(path=path):
                source = (ROOT / path).read_text(encoding="utf-8")
                self.assertIn("SetParent(", source, path)

        for path in (
            "Assets/Scripts/01_Gameplay/World/LVManager.cs",
            "Assets/Scripts/01_Gameplay/Plants/Imitater.cs",
            "Assets/Scripts/01_Gameplay/Plants/RottenImitater.cs",
        ):
            source = (ROOT / path).read_text(encoding="utf-8")
            self.assertIn("PoolManager.AttachToRuntimeRoot(", source, path)

        for path in (
            "Assets/Scripts/01_Gameplay/Plants/GoldMagnet.cs",
            "Assets/Scripts/01_Gameplay/Plants/Magnetshroom.cs",
        ):
            source = (ROOT / path).read_text(encoding="utf-8")
            self.assertIn("SetParent(base.transform, true)", source, path)


if __name__ == "__main__":
    unittest.main()
