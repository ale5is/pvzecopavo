"""Guard the scene-owned map-series selection boundary used by GameManager."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


class MapSeriesSelectionContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IMapSeriesSelectionContext.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/MapSeriesSelectionRegistry.cs").read_text(encoding="utf-8")
        cls.select_map = (ROOT / "Assets/Scripts/02_StartScene/SelectMap.cs").read_text(encoding="utf-8")
        cls.game_manager = (
            (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Progress.cs").read_text(encoding="utf-8")
        )
        cls.lv_manager = (
            (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs").read_text(encoding="utf-8")
        )
        cls.booty = (ROOT / "Assets/Scripts/00_Core/Booty.cs").read_text(encoding="utf-8")

    def test_contract_exposes_only_map_series_operations_and_counts(self):
        self.assertIn("public interface IMapSeriesSelectionContext", self.contract)
        self.assertIn("int SeriesCount { get; }", self.contract)
        self.assertIn("bool TrySelectSeries(int oneBasedSeriesId)", self.contract)
        self.assertIn("bool TryGetSelectedSeriesCounts(", self.contract)
        contract_body = self.contract.split("public interface IMapSeriesSelectionContext", 1)[1]
        self.assertNotIn("MapStoneBase", contract_body)
        self.assertNotIn("UnityEngine", contract_body)

    def test_select_map_owns_and_unregisters_the_context(self):
        self.assertIn("MonoBehaviour, IMapSeriesSelectionContext", self.select_map)
        self.assertIn("MapSeriesSelectionRegistry.Register(this)", self.select_map)
        self.assertIn("MapSeriesSelectionRegistry.Unregister(this)", self.select_map)
        self.assertIn("if (Instance == this)", self.select_map)
        self.assertIn("oneBasedSeriesId < 1 || oneBasedSeriesId > Stones.Count", self.select_map)
        self.assertIn("stone.SelectThis()", self.select_map)
        self.assertIn("SelectedStone == stone", self.select_map)

    def test_registry_is_identity_safe_and_resets_for_domain_reloads(self):
        self.assertIn("IMapSeriesSelectionContext Current", self.registry)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)
        self.assertIn("Current = null", self.registry)

    def test_game_manager_and_booty_no_longer_depend_on_mapstone_types(self):
        self.assertNotIn("SelectMap", self.game_manager)
        self.assertNotIn("MapStoneBase", self.game_manager)
        self.assertIn("MapSeriesSelectionRegistry.Current", self.game_manager)
        self.assertIn("mapSelection.TrySelectSeries(series)", self.game_manager)
        self.assertIn("TryGetSelectedSeriesCounts(", self.game_manager)
        self.assertIn("GameManager.Instance.TryGetSelectedSeriesCounts(", self.lv_manager)
        self.assertIn("GameManager.Instance.TryGetSelectedSeriesCounts(", self.booty)
        self.assertNotIn("GameManager.Instance.SelectedStone", self.booty)

    def test_no_remaining_gameplay_callsite_uses_game_manager_selected_stone(self):
        scripts = [
            path.read_bytes().decode("utf-8", errors="replace")
            for path in (ROOT / "Assets/Scripts").rglob("*.cs")
        ]
        self.assertFalse(any("GameManager.Instance.SelectedStone" in source for source in scripts))


if __name__ == "__main__":
    unittest.main()
