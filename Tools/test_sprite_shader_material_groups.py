#!/usr/bin/env python3
"""Guard the separate 2D plant and base zombie sprite material groups."""
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
PLANT_MATERIAL_GUID = "7ccab87021924bb4aba3434f21dcd058"
ZOMBIE_MATERIAL_GUID = "d06d7c76918f05242837b6be50822413"
SPECIAL_ZOMBIE_MATERIAL_GUID = "7b3a32f523b95544381f0a22f8d69938"
SPECIAL_ZOMBIE_PREFIXES = ("Zombie_seaweed_", "Zombie_Flag")


def sprite_renderer_materials(prefab_path: str) -> dict[str, list[str]]:
    source = (ROOT / prefab_path).read_text(encoding="utf-8")
    game_object_names = {
        match.group(1): re.search(r"(?m)^  m_Name: (.+?)\s*$", match.group(2)).group(1)
        for match in re.finditer(
            r"(?ms)^--- !u!1 &(\d+)\s+GameObject:\s*(.*?)(?=^--- !u!|\Z)",
            source,
        )
        if re.search(r"(?m)^  m_Name: (.+?)\s*$", match.group(2))
    }

    result = {}
    for match in re.finditer(
        r"(?ms)^--- !u!212 &\d+\s+SpriteRenderer:\s*(.*?)(?=^--- !u!|\Z)",
        source,
    ):
        block = match.group(1)
        game_object = re.search(r"m_GameObject: \{fileID: (\d+)\}", block)
        if game_object is None:
            continue
        name = game_object_names.get(game_object.group(1))
        if name is None:
            continue
        material_array = re.search(
            r"(?m)^  m_Materials:\n(?P<entries>(?:^  - [^\n]*\n?)+)",
            block,
        )
        materials = (
            re.findall(r"guid: ([0-9a-f]{32}), type: 2", material_array.group("entries"))
            if material_array is not None
            else []
        )
        result[name] = materials
    return result


class SpriteShaderMaterialGroupTests(unittest.TestCase):
    def assert_hybrid_prefab_groups(self, prefab_path: str, plant_prefixes: tuple[str, ...]):
        renderers = sprite_renderer_materials(prefab_path)
        plant_layers = {
            name: materials for name, materials in renderers.items()
            if name.startswith(plant_prefixes)
        }
        zombie_layers = {
            name: materials for name, materials in renderers.items()
            if name.startswith("Zombie_") and not name.startswith(SPECIAL_ZOMBIE_PREFIXES)
        }
        special_layers = {
            name: materials for name, materials in renderers.items()
            if name.startswith(SPECIAL_ZOMBIE_PREFIXES)
        }

        self.assertTrue(plant_layers, f"No plant sprite layers found in {prefab_path}")
        self.assertTrue(zombie_layers, f"No zombie body layers found in {prefab_path}")
        self.assertTrue(special_layers, f"No special seaweed/flag layers found in {prefab_path}")
        for name, materials in {**plant_layers, **zombie_layers, **special_layers}.items():
            with self.subTest(prefab=prefab_path, sprite_renderer=name):
                self.assertEqual(len(materials), 1, "A SpriteRenderer must have exactly one material group.")
                if name in plant_layers:
                    expected = PLANT_MATERIAL_GUID
                elif name in special_layers:
                    expected = SPECIAL_ZOMBIE_MATERIAL_GUID
                else:
                    expected = ZOMBIE_MATERIAL_GUID
                self.assertEqual(materials[0], expected)

    def test_sunflower_zombie_keeps_plant_and_zombie_body_materials_separate(self):
        self.assert_hybrid_prefab_groups(
            "Assets/GameObject/SunflowerZombie.prefab",
            ("SUNFLOWER_",),
        )

    def test_cabbagepult_zombie_keeps_plant_and_zombie_body_materials_separate(self):
        self.assert_hybrid_prefab_groups(
            "Assets/GameObject/CabbagepultZombie.prefab",
            ("CABBAGEPULT_", "PEASHOOTER_"),
        )


if __name__ == "__main__":
    unittest.main()
