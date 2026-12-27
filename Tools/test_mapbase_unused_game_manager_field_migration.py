#!/usr/bin/env python3
"""Guard behavior-preserving removal of dormant MapBase manager references."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
REMOVED_FIELDS = ("gameManager", "skyManager", "lv", "seedBank", "playerManager")
GAME_OBJECT_FILE_ID = "1709254077376921"
MAPS = {
    "BackYard": ("92ddc716598429945b3a7d16839b75ed", "114808113985169905", "10d581c97de8aac23548e14ec985021f"),
    "CustomYard": ("52b419d25907c724595c773fc65cf0f7", "114918264173551851", "187e8daf4175bf9a3f5a1b462dddff14"),
    "FrontSwamp": ("2c2266dbd0044744aad44ae9235791c0", "114694121525821480", "6883ee12e1969340529fa431b6d6ed50"),
    "FrontYard": ("04f9f215f28946546bb4335fc5aeae11", "114672306508523268", "c57275d5eeeddb5c5153ef1d4a554897"),
    "Roof": ("ede04db33cfbeef4086f7073818a80dc", "114313026266067498", "8561d27e44398ad72c520824277a46c1"),
    "BackSwamp": ("c20e3e5f8538a4a4a8162d3d0dadcd16", "114642988549198181", "6b394bed7e452ce353a974aa6e14bc55"),
    "PvPYard": ("efe5c9ed0692f6d4bbfb21e9f4fafa00", "114587765826080250", "cf5c3ad7d365f5ed70973ae9463f0731"),
}


def component_block(text: str, component_id: str) -> str:
    match = re.search(
        rf"(?ms)^--- !u!114 &{re.escape(component_id)}\n.*?(?=^--- !u!|\Z)",
        text,
    )
    if not match:
        raise AssertionError(f"Missing MonoBehaviour component {component_id}")
    return match.group(0)


class MapBaseDormantManagerReferencesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_base = (ROOT / "Assets/Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/MapBaseUnusedGameManagerFieldMigration.cs").read_text(encoding="utf-8")
        cls.game_conf = (ROOT / "Assets/Resources/GameConf.asset").read_text(encoding="utf-8")

    def test_removed_fields_and_assignments_are_absent_from_mapbase(self):
        for field_name in REMOVED_FIELDS:
            self.assertNotRegex(self.map_base, rf"\b{field_name}\b", field_name)
            self.assertNotRegex(self.map_base, rf"\b{field_name}\s*=", field_name)
        self.assertNotRegex(self.map_base, r"\bGetTimeTempt\s*\(")

    def test_null_derived_runtime_behavior_is_preserved(self):
        self.assertRegex(
            self.map_base,
            r"(?s)public bool GetIsDay\(\)\s*\{\s*//.*?return false;\s*\}",
        )
        self.assertRegex(
            self.map_base,
            r"(?s)public void RefreshNatureTemperature\(\)\s*\{\s*//.*?\}",
        )
        self.assertRegex(
            self.map_base,
            r"(?s)protected bool SkySunCondition\(\)\s*\{\s*//.*?return true;\s*\}",
        )

    def test_exact_seven_gameconf_maps_keep_component_and_prefab_identity_with_null_defaults(self):
        for name, (prefab_guid, component_id, script_guid) in MAPS.items():
            with self.subTest(map=name):
                prefab_path = ROOT / f"Assets/GameObject/{name}.prefab"
                prefab_text = prefab_path.read_text(encoding="utf-8")
                prefab_meta = Path(str(prefab_path) + ".meta").read_text(encoding="utf-8")
                self.assertRegex(prefab_meta, rf"(?m)^guid: {prefab_guid}$")
                block = component_block(prefab_text, component_id)
                self.assertIn(f"guid: {script_guid}, type: 3}}", block)
                self.assertIn(f"m_GameObject: {{fileID: {GAME_OBJECT_FILE_ID}}}", block)
                self.assertNotRegex(block, r"(?m)^  (?:skyManager|lv|seedBank|playerManager):")
                game_object = re.search(
                    rf"(?ms)^--- !u!1 &{GAME_OBJECT_FILE_ID}\n.*?(?=^--- !u!|\Z)",
                    prefab_text,
                )
                self.assertIsNotNone(game_object)
                self.assertRegex(game_object.group(0), rf"(?m)^  m_Name: {name}$")
                self.assertRegex(
                    self.game_conf,
                    rf"(?m)^  {name}: \{{fileID: {GAME_OBJECT_FILE_ID}, guid: {prefab_guid}, type: 2\}}$",
                )

    def test_editor_audit_covers_all_seven_prefabs_and_removed_fields(self):
        for name, (prefab_guid, component_id, script_guid) in MAPS.items():
            self.assertIn(f'Path = "Assets/GameObject/{name}.prefab"', self.migration)
            self.assertIn(f"ComponentFileId = {component_id}L", self.migration)
            self.assertIn(f'ScriptGuid = "{script_guid}"', self.migration)
            self.assertIn(f'PrefabGuid = "{prefab_guid}"', self.migration)
        for field_name in REMOVED_FIELDS:
            self.assertIn(f'"{field_name}"', self.migration)
        self.assertIn("ValidateCurrentProject()", self.migration)
        self.assertIn(r"(?m)^guid: ([0-9a-f]+)\r?$", self.migration)

    def test_subclass_and_api_callsite_contracts_are_explicit(self):
        scripts = ROOT / "Assets/Scripts"
        source_files = list(scripts.rglob("*.cs"))
        source = "\n".join(path.read_text(encoding="utf-8", errors="replace") for path in source_files)
        for subclass in ("BackYard.cs", "CustomYard.cs", "FrontYard.cs", "Roof.cs"):
            text = (scripts / "01_Gameplay/World" / subclass).read_text(encoding="utf-8")
            self.assertIn("SkySunCondition()", text, subclass)
        # GetIsDay and RefreshNatureTemperature have no external MapBase callsites;
        # their existing public signatures remain intact for compatibility.
        self.assertIn("public bool GetIsDay()", self.map_base)
        self.assertIn("public void RefreshNatureTemperature()", self.map_base)
        for path in source_files:
            if path.name == "MapBase.cs" or path.name == "SkyManager.cs" or path.name.startswith("SkyManager."):
                continue
            text = path.read_text(encoding="utf-8", errors="replace")
            self.assertNotRegex(text, r"(?<![.\w])GetIsDay\(\)", str(path.relative_to(ROOT)))
            self.assertNotIn("RefreshNatureTemperature(", text, str(path.relative_to(ROOT)))
        self.assertNotIn("GetTimeTempt()", source)


if __name__ == "__main__":
    unittest.main()
