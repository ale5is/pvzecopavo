#!/usr/bin/env python3
"""Guards extraction of MapBase's transient grid-selector presentation."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapGridSelectorPresenterTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_base = (ASSETS / "Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.presenter = (ASSETS / "Scripts/01_Gameplay/World/MapGridSelectorPresenter.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapGridSelectorPresenterMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_base_retains_prefab_and_public_facades(self):
        self.assertIn("private GridSelector gridSelectorPrefab", self.map_base)
        self.assertIn("MapGridSelectorPresenter.Display(", self.map_base)
        self.assertIn("MapGridSelectorPresenter.Hide(gridSelectors)", self.map_base)
        self.assertIn("MapGridSelectorPresenter.GetValidSelectors(gridSelectors)", self.map_base)

    def test_presenter_preserves_order_parenting_and_activation(self):
        for marker in (
            "selectors.RemoveAll(selector => selector == null)",
            "selectors[i].grid",
            "Object.Instantiate(prefab)",
            "selector.transform.SetParent(owner, true)",
            "selectors[i].gameObject.SetActive(true)",
            "selectors[i].gameObject.SetActive(false)",
        ):
            self.assertIn(marker, self.presenter)

    def test_editor_migration_covers_runtime_selector_contract(self):
        for marker in ("firstGrid", "secondGrid", "MapGridSelectorPresenter.Hide(selectors)",
                       "GetValidSelectors(null)", "DestroyImmediate"):
            self.assertIn(marker, self.migration)
        self.assertIn("MapGridSelectorPresenterMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
