#!/usr/bin/env python3
"""Guard the first verified additive-scene migration batch."""
from pathlib import Path
import csv
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
ROOT_NAMES = {"AcvmentScence", "AlmanacScence", "AwardScene", "StoreScence"}
TARGET_SCENE = ROOT / "Assets/Scenes/FrontendCatalog.unity"
SOURCE_SCENE = ROOT / "Assets/Scenes/level0.unity"
MAPPING = ROOT / "AuditReports/UnityEditor/FrontendCatalog-migration-map.csv"
MIGRATION_SUMMARY = ROOT / "AuditReports/UnityEditor/FrontendCatalog-migration-summary.md"
ROOT_EDGES = ROOT / "AuditReports/46-scene-root-dependency-summary.csv"
UNITY_EVENTS = ROOT / "AuditReports/44-scene-unityevent-exact-index.csv"


def meta_guid(path: Path) -> str:
    match = re.search(r"^guid: ([0-9a-f]{32})$", path.with_suffix(path.suffix + ".meta").read_text(encoding="utf-8"), re.M)
    if not match:
        raise AssertionError(f"Missing GUID in meta for {path}")
    return match.group(1)


class FrontendCatalogMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.target_text = TARGET_SCENE.read_text(encoding="utf-8")
        cls.source_text = SOURCE_SCENE.read_text(encoding="utf-8")
        cls.bootstrap = (ROOT / "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.game_manager = (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")

    def test_four_catalog_roots_exist_only_in_additive_scene(self):
        for name in ROOT_NAMES:
            with self.subTest(root=name):
                self.assertIn("m_Name: " + name, self.target_text)
                self.assertNotIn("m_Name: " + name, self.source_text)
        self.assertEqual(4, len(re.findall(r"m_Father: \{fileID: 0\}", self.target_text)))
        build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
        self.assertIn("Assets/Scenes/FrontendCatalog.unity", build_settings)

    def test_additive_bootstrap_loads_before_profile_startup(self):
        self.assertIn("RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)", self.bootstrap)
        self.assertIn("SceneManager.sceneLoaded += OnSceneLoaded", self.bootstrap)
        self.assertIn("SceneManager.LoadSceneAsync(", self.bootstrap)
        self.assertIn("CatalogSceneName,", self.bootstrap)
        self.assertIn("LoadSceneMode.Additive", self.bootstrap)
        wait = self.game_manager.index("while (FrontendCatalogSceneBootstrap.IsRequired")
        load_settings = self.game_manager.index("LoadSetting()")
        self.assertLess(wait, load_settings)

    def test_migration_report_preserves_all_901_persistent_fileids(self):
        with MAPPING.open(encoding="utf-8-sig", newline="") as stream:
            rows = list(csv.DictReader(stream))
        self.assertEqual(901, len(rows))
        source_guid = meta_guid(SOURCE_SCENE)
        target_guid = meta_guid(TARGET_SCENE)
        for row in rows:
            old_id = row["old_global_object_id"]
            new_id = row["new_global_object_id"]
            self.assertEqual(new_id, old_id.replace(source_guid, target_guid))
            old_asset_guid = row["old_asset_guid"]
            expected_asset_guid = target_guid if old_asset_guid == source_guid else old_asset_guid
            self.assertEqual(expected_asset_guid, row["new_asset_guid"])
            self.assertEqual(row["old_local_file_id"], row["new_local_file_id"])
            old_owner = row["old_owner_gameobject_global_id"]
            new_owner = row["new_owner_gameobject_global_id"]
            if old_owner:
                self.assertEqual(new_owner, old_owner.replace(source_guid, target_guid))

    def test_1099_serialized_references_were_verified_and_no_external_root_edges_exist(self):
        summary = MIGRATION_SUMMARY.read_text(encoding="utf-8")
        self.assertIn("Persistent asset GUID/local fileIDs checked and preserved: 901", summary)
        self.assertIn("Transient non-persistent MeshFilter components skipped (not serialized): 3", summary)
        self.assertIn("serialized object references verified before and after disk reload: 1099", summary)
        with ROOT_EDGES.open(encoding="utf-8-sig", newline="") as stream:
            for row in csv.DictReader(stream):
                source = row["source_root"]
                target = row["target_root"]
                if source != target:
                    self.assertFalse(source in ROOT_NAMES or target in ROOT_NAMES, row)
        with UNITY_EVENTS.open(encoding="utf-8-sig", newline="") as stream:
            for row in csv.DictReader(stream):
                source_root = row["source_gameobject_path"].split("/")[0]
                target_root = row["target_gameobject_path"].split("/")[0]
                self.assertFalse(target_root in ROOT_NAMES and source_root not in ROOT_NAMES, row)


if __name__ == "__main__":
    unittest.main()
