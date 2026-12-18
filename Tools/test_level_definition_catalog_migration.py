#!/usr/bin/env python3
"""Guard extraction of conveyor-level definitions from the Managers scene root."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
LEGACY_GUID = "f3a8a91f3eda4edbbe4d6e3fc634acc4"


class LevelDefinitionCatalogMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ASSETS / "Scripts/01_Gameplay/World/LevelDefinitionCatalog.cs").read_text(encoding="utf-8")
        cls.catalog_meta = (ASSETS / "Scripts/01_Gameplay/World/LevelDefinitionCatalog.cs.meta").read_text(encoding="utf-8")
        cls.level = (ASSETS / "Scripts/01_Gameplay/World/LV.cs").read_text(encoding="utf-8")
        cls.world = (ASSETS / "Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/LevelDefinitionCatalogMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.smoke = (ASSETS / "Editor/SceneRuntimeReadinessSmokeTest.cs").read_text(encoding="utf-8")

    def test_catalog_is_pure_and_preserves_both_factories(self):
        self.assertIn("public static class LevelDefinitionCatalog", self.catalog)
        self.assertIn("public static List<SubLv> GetLvSubs()", self.catalog)
        self.assertIn("public static List<SubLv> GetLvSubs2()", self.catalog)
        self.assertNotIn("MonoBehaviour", self.catalog)
        self.assertNotIn("LV2.Instance", self.level)
        self.assertIn("LevelDefinitionCatalog.GetLvSubs()", self.level)
        self.assertIn("ReferenceEquals(first[0].GeneralCardPool, fresh[0].GeneralCardPool)", self.migration)

    def test_legacy_component_is_removed_and_script_guid_is_preserved(self):
        self.assertIn("guid: " + LEGACY_GUID, self.catalog_meta)
        self.assertNotIn("guid: " + LEGACY_GUID + ", type: 3}", self.world)
        self.assertIn("RemoveLegacyComponentFromSceneYaml()", self.migration)
        self.assertIn("Managers does not contain exactly one reference", self.migration)
        self.assertIn("LevelDefinitionCatalogMigration.ValidateCurrentProject()", self.runner)

    def test_runtime_readiness_checks_the_catalog_not_a_scene_singleton(self):
        self.assertIn("LevelDefinitionCatalog.GetLvSubs().Count", self.smoke)
        self.assertNotIn("LV2.Instance", self.smoke)


if __name__ == "__main__":
    unittest.main()
