#!/usr/bin/env python3
"""Guards extraction of AudioConf clip selection from AudioManager."""
from pathlib import Path
import re
import unittest
from audio_manager_source import read_audio_manager_source

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class AudioClipCatalogTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ASSETS / "Scripts/00_Core/AudioClipCatalog.cs").read_text(encoding="utf-8")
        cls.manager = read_audio_manager_source(ROOT)
        cls.editor = (ASSETS / "Editor/AudioClipCatalogMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_all_fifteen_bgm_mappings_are_explicit(self):
        expected = {
            "Nor": "Nor", "GrassWalk": "GrassWalk", "MoonGrains": "MoonGrains",
            "WateryGraves": "WateryGraves", "RigorMormist": "RigorMormist",
            "GrazeTheRoof": "GrazeTheRoof", "SwampDay": "SwampDay", "SwampNight": "SwampNight",
            "BrainiacManiac": "BrainiacManiac", "Loonboon": "Loonboon", "UltimateBattle": "UltimateBattle",
            "ZenGarden": "ZenGarden", "Cerebrawl": "Cerebrawl", "ChooseYourSeeds": "ChooseYourSeeds",
            "NightChooseSeeds": "NightChooseSeeds",
        }
        for kind, field in expected.items():
            with self.subTest(kind=kind):
                self.assertIn(f"case BgmType.{kind}: return config.{field};", self.catalog)
        self.assertIn("case BgmType.Nope", self.catalog) if "case BgmType.Nope" in self.catalog else self.assertIn("default: return null;", self.catalog)

    def test_weather_clip_thresholds_are_preserved(self):
        self.assertIn("scale <= 4 ? config.Rain1 : scale > 7 ? config.Rain3 : config.Rain2", self.catalog)
        self.assertIn("scale > 6 ? config.BigHail : config.SmallHail", self.catalog)
        self.assertIn("scale >= 3 ? config.BigWind : config.SmallWind", self.catalog)
        self.assertIn("if (config == null)", self.catalog)

    def test_audio_manager_keeps_playback_and_uses_catalog(self):
        self.assertIn("AudioClipCatalog.GetMusic(config, type)", self.manager)
        self.assertIn("AudioClipCatalog.GetRain(GameManager.Instance.AudioConf, rainScale)", self.manager)
        self.assertIn("AudioClipCatalog.GetHail(GameManager.Instance.AudioConf, hailScale)", self.manager)
        self.assertIn("AudioClipCatalog.GetWind(GameManager.Instance.AudioConf, windScale)", self.manager)
        self.assertIn("CrossFadeRoutine(", self.manager)
        self.assertIn("AudioFade(", self.manager)
        self.assertIn("PlayBgAudio(BgmType type)", self.manager)

    def test_editor_validator_checks_clip_identity_and_boundaries(self):
        self.assertIn("musicTypes", self.editor)
        self.assertIn("rain scale 4", self.editor)
        self.assertIn("rain scale 8", self.editor)
        self.assertIn("hail scale 6", self.editor)
        self.assertIn("hail scale 7", self.editor)
        self.assertIn("wind scale 2", self.editor)
        self.assertIn("wind scale 3", self.editor)
        self.assertIn("AudioClipCatalogMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
