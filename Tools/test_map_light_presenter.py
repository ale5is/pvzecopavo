#!/usr/bin/env python3
"""Guards extraction of MapBase local-light presentation."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapLightPresenterTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_base = (ASSETS / "Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.presenter = (ASSETS / "Scripts/01_Gameplay/World/MapLightPresenter.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapLightPresenterMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_base_keeps_global_context_and_facade(self):
        self.assertIn("GlobalLightContextRegistry.Current", self.map_base)
        self.assertIn("MapLightPresenter.UpdateLights(MapLights, globalLightContext, GetIsDay())", self.map_base)

    def test_presenter_preserves_first_valid_light_quirk(self):
        self.assertIn("globalLightContext.Intensity < 0.5f", self.presenter)
        self.assertIn("if (shouldOpen == firstValidLight.activeSelf)", self.presenter)
        self.assertIn("mapLights[i].SetActive(shouldOpen)", self.presenter)
        self.assertIn("if (mapLights[i] != null)", self.presenter)

    def test_editor_migration_checks_day_night_and_partial_sync(self):
        for marker in ("context.HasLight = false", "context.Intensity = 0.4f", "context.Intensity = 0.8f",
                       "legacy behavior must not normalize later lights", "MapLightPresenterMigration.ValidateCurrentProject()"):
            self.assertIn(marker, self.migration if marker != "MapLightPresenterMigration.ValidateCurrentProject()" else self.runner)


if __name__ == "__main__":
    unittest.main()
