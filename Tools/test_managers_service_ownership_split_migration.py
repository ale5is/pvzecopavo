#!/usr/bin/env python3
"""Guard the explicit scene ownership split for shared gameplay services."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ManagersServiceOwnershipSplitMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.core = (ASSETS / "Scenes/CoreServices.unity").read_text(encoding="utf-8")
        cls.runtime = (ASSETS / "Scenes/WorldRuntime.unity").read_text(encoding="utf-8")
        cls.world = (ASSETS / "Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.sky = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ManagersServiceOwnershipSplitMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_each_service_has_one_scene_owned_root(self):
        for script, scene in (
            ("NormalSprite", self.core),
            ("LvItemManager", self.runtime),
            ("GlobalEffectStateService", self.world),
        ):
            with self.subTest(script=script):
                metadata = list((ASSETS / "Scripts").rglob(script + ".cs.meta"))
                self.assertEqual(1, len(metadata))
                guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", metadata[0].read_text(encoding="utf-8")).group(1)
                self.assertIn("m_Name: " + script, scene)
                self.assertIn("guid: " + guid + ", type: 3}", scene)

    def test_player_manager_has_its_own_gameplay_world_root_and_keeps_wallet_state(self):
        metadata = list((ASSETS / "Scripts").rglob("PlayerManager.cs.meta"))
        self.assertEqual(1, len(metadata))
        guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", metadata[0].read_text(encoding="utf-8")).group(1)
        root_match = re.search(
            r"(?ms)^--- !u!1 &(\d+)\nGameObject:\n(?:(?!^--- !u!).)*?m_Name: PlayerManager\n(?:(?!^--- !u!).)*",
            self.world,
        )
        self.assertIsNotNone(root_match, "GameplayWorld must own a dedicated PlayerManager root.")
        root_id = root_match.group(1)
        managers_match = re.search(
            r"(?ms)^--- !u!1 &(\d+)\nGameObject:\n(?:(?!^--- !u!).)*?m_Name: Managers\n(?:(?!^--- !u!).)*",
            self.world,
        )
        self.assertIsNotNone(managers_match)
        self.assertNotIn("guid: " + guid + ", type: 3}", managers_match.group(0))
        component_match = re.search(
            r"(?ms)^--- !u!114 &\d+\nMonoBehaviour:\n(?:(?!^--- !u!).)*?m_GameObject: \{fileID: "
            + re.escape(root_id)
            + r"\}\n(?:(?!^--- !u!).)*?guid: " + guid + r", type: 3\}(?:(?!^--- !u!).)*",
            self.world,
        )
        self.assertIsNotNone(component_match, "The original PlayerManager component must be attached to its new root.")
        for serialized_state in ("IsDebug: 0", "Coins: []", "GetSunUp: 0", "NormalSunUp: 0"):
            self.assertIn(serialized_state, component_match.group(0))

    def test_migration_preserves_serialized_component_state_and_guards_live_item_state(self):
        self.assertIn("EditorUtility.CopySerialized(source, destination)", self.migration)
        self.assertIn("DestroyImmediate(source, true)", self.migration)
        self.assertIn("items.AllVase.Count != 0", self.migration)
        self.assertIn("sprites.Catalog == null", self.migration)
        self.assertIn("RequireReference(effects, \"plantManager\", plants)", self.migration)
        self.assertIn("RequireReference(effects, \"zombieManager\", zombies)", self.migration)
        self.assertIn("ValidateSceneReferenceBoundaries(coreServices, worldRuntime, gameplayWorld, gameplay)", self.migration)

    def test_sky_manager_uses_runtime_item_manager_singleton(self):
        self.assertIn("private LvItemManager lvItemManager => LvItemManager.Instance;", self.sky)
        self.assertNotIn("[SerializeField] private LvItemManager lvItemManager", self.sky)

    def test_editor_audit_validates_the_split(self):
        self.assertIn("ManagersServiceOwnershipSplitMigration.ValidateCurrentProject()", self.runner)
        self.assertNotIn("typeof(LV2)", self.migration)
        self.assertIn("five tightly-coupled gameplay manager components", self.migration)
        self.assertIn('MoveComponentToRoot<PlayerManager>(managers, gameplayWorld, "PlayerManager", true);', self.migration)
        self.assertIn("CoreServicesPath", self.migration)
        self.assertIn("WorldRuntimePath", self.migration)
        self.assertIn("GameplayWorldPath", self.migration)


if __name__ == "__main__":
    unittest.main()
