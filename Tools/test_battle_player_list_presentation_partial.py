#!/usr/bin/env python3
"""Protect the BattlePlayerList presentation partial extraction."""

import hashlib
import re
from pathlib import Path
import unittest

from battle_player_list_source import read_battle_player_list_source


ROOT = Path(__file__).resolve().parents[1]
MULTIPLAYER = ROOT / "Assets/Scripts/03_Multiplayer"


def method_hashes(source: str, name: str) -> list[str]:
    declaration = re.compile(
        r"(?m)^[ \t]*(?:public|private|protected|internal)\s+"
        r"(?:(?:static|virtual|override|async|new|sealed)\s+)*"
        r"(?:[\w<>\[\],?. ]+)\s+" + re.escape(name) + r"\s*\("
    )
    hashes = []
    for match in declaration.finditer(source):
        start = source.rfind("\n", 0, match.start()) + 1
        opening = source.index("{", match.end())
        depth = 0
        for index in range(opening, len(source)):
            if source[index] == "{":
                depth += 1
            elif source[index] == "}":
                depth -= 1
                if depth == 0:
                    end = index + 1
                    if end < len(source) and source[end] == "\r":
                        end += 1
                    if end < len(source) and source[end] == "\n":
                        end += 1
                    hashes.append(hashlib.sha256(source[start:end].encode()).hexdigest())
                    break
        else:
            raise AssertionError(f"Unclosed method body: {name}")
    return hashes


class BattlePlayerListPresentationPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.combined = read_battle_player_list_source(ROOT)
        cls.main = (MULTIPLAYER / "BattlePlayerList.cs").read_text(encoding="utf-8")
        cls.partial = (MULTIPLAYER / "BattlePlayerList.Presentation.cs").read_text(encoding="utf-8")

    def test_original_component_owns_the_presentation_partial_and_serialized_bindings(self):
        declaration = "public partial class BattlePlayerList : MonoBehaviour"
        self.assertIn(declaration, self.main)
        self.assertIn(declaration, self.partial)
        for field in ("HostShow", "Player2Show", "Player3Show", "Player4Show", "ShovelAnimNum", "HammerAnimNum"):
            with self.subTest(field=field):
                self.assertRegex(self.main, rf"(?m)^\s*(?:public|private)\s+[^;]+\b{field}\b")
                self.assertNotRegex(self.partial, rf"(?m)^\s*(?:public|private)\s+[^;]+\b{field}\b")

    def test_presentation_methods_exist_only_in_the_partial(self):
        names = (
            "UpdateAllMapSprites", "UpdateMapSprite", "PreviewPlant", "PreviewZombie", "CanPreview",
            "ShowGridSelector", "ClearPlantPreview", "ClearZombiePreview", "HideGridSelector",
            "PreviewShovel", "PlayShovelAnimation", "GetNextAnimator", "PlayShovelSound",
            "PlayHammerAnimation", "ClearPreview",
        )
        for name in names:
            with self.subTest(method=name):
                self.assertTrue(method_hashes(self.partial, name))
                self.assertEqual([], method_hashes(self.main, name))
                self.assertIn(name, self.combined)

    def test_extracted_method_bodies_match_the_frozen_implementation(self):
        expected = {
            "UpdateAllMapSprites": ["c5d308ddf23f7b47f01923b67a06228800c2951e3fe0adc7e37021fe2c29be98"],
            "UpdateMapSprite": [
                "9fe50c835e41ead1f2c9914fe629e2872bab35282c88356514b2e9e492dedfa5",
                "5a0d05fd98c0ccaa0a4032e02170696f30d3bdb36b1b567e0a6086ab2537b6e8",
            ],
            "PreviewPlant": ["7c596546c68f2777cd6e7623030598d33dfe1576140070990945187b8eda0bf2"],
            "PreviewZombie": ["c92fe3f0dd9d06ad05146a91347e26c99e906adb220e8aa81b71547e50da1979"],
            "CanPreview": [
                "f2c7eff85f5d76b09e3ae802a527316517337162d3626662f92a5301a2906a7e",
                "3a83955c56b5eb1a72db91c4cf5f0bb20033f5da53c704ebc1337a97220251b6",
            ],
            "ShowGridSelector": ["c5fd113b7d622f48bec933b32cdb5af1ac403fea585b2336eb9f1f90e7fe6fbb"],
            "ClearPlantPreview": ["af39b1df02a3e69405b7717f03d1fed84c2c8830ef45f095a08d139fd3995cee"],
            "ClearZombiePreview": ["6c5bb0942c7715d7bb6f23883fc1e348cf9af883bc24591ad0bef214f010920b"],
            "HideGridSelector": ["d96b0e035bbf7eebb3f1144b712220a88d6c6d552a9133cbfd527e7a51c25ea8"],
            "PreviewShovel": ["58d520f6140adeff9e2f7bad060e5937d5fff24ed3eae9dcadbe063ab39c44db"],
            "PlayShovelAnimation": ["35e6ec3232a64f302abf2ade06ce1c0f27e9bedd7cde84522730f5c53635e29d"],
            "GetNextAnimator": ["ce7359b13c7842f4bae5389cf746fefdb0db3716af70d4fbeb342c2f8ed52e58"],
            "PlayShovelSound": ["d74a803fcbedd8409db37de98c7a84752ce0f25e09930391d88f7468117e0444"],
            "PlayHammerAnimation": ["02683fe7a3bd18ba164ff49c86fd2fbb199f5f84da856930d0355e80a29c7b12"],
            "ClearPreview": ["52851780ead61d68ba631c374e9f919c80c53502427109e3c0ea67a057d737c2"],
        }
        for name, hashes in expected.items():
            with self.subTest(method=name):
                self.assertEqual(hashes, method_hashes(self.partial, name))


if __name__ == "__main__":
    unittest.main()
