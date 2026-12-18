#!/usr/bin/env python3
"""Verify the committed NormalSprite catalog migration and compatibility facade."""
import csv
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
FIELDS = (
    "SpriteDisplay CheckBox CheckBox2 CheckBoxYes CheckBoxYes2 CheckBoxNo "
    "YardDay YardNight SwampDay SwampNight CustomYard YardMiniGame "
    "Almanac Store Shovel MoneyBag Trophy ZombieNote Taco "
    "NoWeather Clear SmallRain MidRain BigRain ThunderRain SmallSnow MidSnow BigSnow "
    "SmallHail MidHail BigHail Wind RainCool SunTypeIncrease MoonTypeIncrease "
    "ZombieHotRestless PlantButter SeaweedSprites"
).split()


class NormalSpriteCatalogMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog_source = (ROOT / "Assets/Scripts/00_Core/NormalSpriteCatalog.cs").read_text(encoding="utf-8")
        cls.facade_source = (ROOT / "Assets/Scripts/00_Core/NormalSprite.cs").read_text(encoding="utf-8")
        cls.scene_source = (ROOT / "Assets/Scenes/CoreServices.unity").read_text(encoding="utf-8")
        cls.gameplay_world = (ROOT / "Assets/Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.level0_source = (ROOT / "Assets/Scenes/level0.unity").read_text(encoding="utf-8")
        cls.asset_source = (ROOT / "Assets/Data/NormalSpriteCatalog.asset").read_text(encoding="utf-8")
        cls.migration_source = (ROOT / "Assets/Editor/NormalSpriteCatalogMigration.cs").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/UnityEditor/NormalSpriteCatalog-migration-map.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.mapping = list(csv.DictReader(stream))

    def test_catalog_has_all_38_data_fields(self):
        for field in FIELDS:
            with self.subTest(field=field):
                self.assertRegex(self.catalog_source, r"\bpublic\s+(?:GameObject|Sprite|List<Sprite>)\s+" + re.escape(field) + r"\s*(?:;|=)")
        self.assertEqual(38, len(FIELDS))

    def test_facade_exposes_only_read_only_catalog_backed_properties(self):
        for field in FIELDS:
            with self.subTest(field=field):
                self.assertRegex(self.facade_source, r"\b" + re.escape(field) + r"\s*=>\s*catalog\s*!=\s*null")
                self.assertNotRegex(self.facade_source, r"\b(?:public|protected|internal)\s+(?:GameObject|Sprite|List<Sprite>)\s+" + re.escape(field) + r"\s*;")
        self.assertIn("public static NormalSprite Instance", self.facade_source)

    def test_scene_keeps_catalog_reference_and_removes_duplicated_legacy_asset_fields(self):
        metadata = (ROOT / "Assets/Scripts/00_Core/NormalSprite.cs.meta").read_text(encoding="utf-8")
        guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", metadata).group(1)
        component = re.search(r"(?m)^--- !u!114 &\d+\nMonoBehaviour:\n(?P<body>.*?)(?=\n--- !u!|\Z)", self.scene_source, re.S)
        components = [match for match in re.finditer(r"(?m)^--- !u!114 &\d+\nMonoBehaviour:\n(?P<body>.*?)(?=\n--- !u!|\Z)", self.scene_source, re.S)
                      if "guid: " + guid + ", type: 3}" in match.group("body")]
        self.assertEqual(1, len(components))
        component = components[0]
        self.assertIsNotNone(component)
        body = component.group("body")
        self.assertRegex(body, r"(?m)^  catalog: \{fileID: 11400000, guid: [0-9a-f]{32}, type: 2\}$")
        for field in FIELDS:
            with self.subTest(field=field):
                self.assertNotRegex(body, r"(?m)^  " + re.escape(field) + r":")
        self.assertIn("m_Name: NormalSprite", self.scene_source)
        self.assertNotIn("guid: " + guid + ", type: 3}", self.gameplay_world)
        self.assertIn('private const string ScenePath = "Assets/Scenes/CoreServices.unity";', self.migration_source)
        self.assertIn('root.name == "NormalSprite"', self.migration_source)
        self.assertNotIn("m_Name: NormalSprite", self.level0_source)

    def test_all_75_asset_references_are_mapped_and_preserve_guid_fileid(self):
        self.assertEqual(75, len(self.mapping))
        self.assertEqual(75, len({row["catalog_property_path"] for row in self.mapping}))
        for row in self.mapping:
            with self.subTest(property=row["catalog_property_path"]):
                self.assertEqual(row["source_property_path"], row["catalog_property_path"])
                self.assertEqual(32, len(row["target_asset_guid"]))
                self.assertTrue(row["target_local_file_id"])
                self.assertEqual("Assets/Data/NormalSpriteCatalog.asset", row["catalog_asset_path"])
        self.assertIn("m_Script: {fileID: 11500000, guid: e899f34731e90964ea1aaa7132ee2b07, type: 3}", self.asset_source)


if __name__ == "__main__":
    unittest.main()
