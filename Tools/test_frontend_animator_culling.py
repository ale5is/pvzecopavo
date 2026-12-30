#!/usr/bin/env python3
"""Keep off-screen frontend preview/store animators culled without changing menu loops."""
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
SCENES = (
    ROOT / "Assets/Scenes/FrontendCatalog.unity",
    ROOT / "Assets/Scenes/FrontendStart.unity",
    ROOT / "Assets/Scenes/FrontendAlmanac.unity",
    ROOT / "Assets/Scenes/FrontendStore.unity",
    ROOT / "Assets/Scenes/FrontendCustom.unity",
    ROOT / "Assets/Scenes/FrontendAward.unity",
)

CULLED_PATHS = {
    "StoreScence/CrazyDave",
    "StoreScence/StoreCar",
    "CustomScence/Plantern",
    "AlmanacScence/Menu/AlmanacBoxPlant/Sunflower/Animation",
    "AlmanacScence/Menu/AlmanacBoxZombie/Zombie/Animation",
}
MENU_PATHS = {
    "StartScenes/WoodSign",
    "StartScenes/startBackRight",
    "StartScenes/startBackRight/ZombieHand",
    "StartScenes/startBackRight/SelectorScreenGrass",
    "StartScenes/BackCenter",
    "StartScenes/BackLeft",
    "StartScenes/Cloud",
}


def animator_culling_by_path(source: str) -> dict[str, int]:
    documents = re.split(r"(?=^--- !u!)", source, flags=re.MULTILINE)
    names: dict[str, str] = {}
    transforms: dict[str, tuple[str, str]] = {}
    animators: list[tuple[str, str, int]] = []

    for document in documents:
        header = re.match(r"--- !u!(\d+) &(\d+)", document)
        if header is None:
            continue
        kind, file_id = header.groups()

        if kind == "1":
            name = re.search(r"(?m)^  m_Name: (.*)$", document)
            if name:
                names[file_id] = name.group(1)
        elif kind == "4":
            game_object = re.search(r"(?m)^  m_GameObject: \{fileID: (\d+)\}", document)
            parent = re.search(r"(?m)^  m_Father: \{fileID: (\d+)\}", document)
            if game_object and parent:
                transforms[file_id] = (game_object.group(1), parent.group(1))
        elif kind == "95":
            game_object = re.search(r"(?m)^  m_GameObject: \{fileID: (\d+)\}", document)
            culling = re.search(r"(?m)^  m_CullingMode: (\d+)$", document)
            if game_object and culling:
                animators.append((file_id, game_object.group(1), int(culling.group(1))))

    transform_by_game_object = {
        game_object: (transform_id, parent)
        for transform_id, (game_object, parent) in transforms.items()
    }

    def object_path(game_object: str) -> str:
        if game_object not in transform_by_game_object:
            raise AssertionError(f"GameObject {game_object} has no Transform")
        transform_id, parent = transform_by_game_object[game_object]
        parts = [names.get(game_object, "<unnamed>")]
        while parent != "0":
            if parent not in transforms:
                raise AssertionError(f"Missing parent Transform {parent}")
            parent_game_object, parent = transforms[parent]
            parts.append(names.get(parent_game_object, "<unnamed>"))
        return "/".join(reversed(parts))

    return {object_path(game_object): culling for _, game_object, culling in animators}


class FrontendAnimatorCullingTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.animators = {}
        for scene in SCENES:
            cls.animators.update(animator_culling_by_path(scene.read_text(encoding="utf-8")))

    def test_offscreen_catalog_animators_cull_completely(self):
        for path in sorted(CULLED_PATHS):
            with self.subTest(animator=path):
                self.assertEqual(self.animators.get(path), 2)

    def test_primary_menu_animators_keep_always_animate(self):
        for path in sorted(MENU_PATHS):
            with self.subTest(animator=path):
                self.assertEqual(self.animators.get(path), 0)

    def test_only_the_intended_frontend_animators_are_changed(self):
        self.assertEqual(set(self.animators), CULLED_PATHS | MENU_PATHS)


if __name__ == "__main__":
    unittest.main()
