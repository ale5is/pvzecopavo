import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


def component_block(scene_text, file_id):
    match = re.search(
        rf"(?ms)^--- !u!114 &{file_id}\nMonoBehaviour:\n(.*?)(?=^--- !u!|\Z)",
        scene_text,
    )
    if not match:
        raise AssertionError(f"Missing scene component {file_id}")
    return match.group(1)


class GameManagerMapSeriesSelectionPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.game_manager = (
            (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Progress.cs").read_text(encoding="utf-8")
        )
        cls.select_map = (ROOT / "Assets/Scripts/02_StartScene/SelectMap.cs").read_text(encoding="utf-8")
        cls.booty = (ROOT / "Assets/Scripts/00_Core/Booty.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IMapSeriesSelectionContext.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/MapSeriesSelectionRegistry.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GameManagerMapSeriesSelectionMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.gameplay_scene = (ROOT / "Assets/Scenes/level0.unity").read_text(encoding="utf-8")
        cls.frontend_scene = (ROOT / "Assets/Scenes/FrontendCatalog.unity").read_text(encoding="utf-8")

    def test_game_manager_uses_only_the_map_series_contract(self):
        self.assertNotIn("SelectMap", self.game_manager)
        self.assertNotIn("MapStoneBase", self.game_manager)
        self.assertNotIn("SelectedStone", self.game_manager)
        self.assertIn("IMapSeriesSelectionContext mapSelection = MapSeriesSelectionRegistry.Current", self.game_manager)
        self.assertIn("mapSelection.TrySelectSeries(series)", self.game_manager)
        self.assertIn("mapSelection.TrySelectSeries(1)", self.game_manager)
        self.assertIn("mapSelection.TryGetSelectedSeriesCounts(", self.game_manager)
        self.assertIn("public bool TryGetSelectedSeriesCounts(", self.game_manager)

    def test_select_map_implements_and_registers_the_context_without_changing_scene_data(self):
        self.assertIn("public class SelectMap : MonoBehaviour, IMapSeriesSelectionContext", self.select_map)
        self.assertIn("MapSeriesSelectionRegistry.Register(this)", self.select_map)
        self.assertIn("MapSeriesSelectionRegistry.Unregister(this)", self.select_map)
        self.assertIn("if (Instance == this)", self.select_map)
        self.assertIn("public int SeriesCount => Stones != null ? Stones.Count : 0", self.select_map)
        self.assertIn("public bool TrySelectSeries(int oneBasedSeriesId)", self.select_map)
        self.assertIn("public bool TryGetSelectedSeriesCounts(", self.select_map)
        self.assertIn("adventureCount = SelectedStone.AdventureLvNum", self.select_map)
        self.assertIn("miniGameCount = SelectedStone.MiniGameLvNum", self.select_map)
        self.assertIn("puzzleCount = SelectedStone.PuzzleLvNum", self.select_map)
        self.assertIn("public interface IMapSeriesSelectionContext", self.contract)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_booty_uses_selected_series_data_without_reaching_into_the_map_view(self):
        self.assertIn("GameManager.Instance.TryGetSelectedSeriesCounts(", self.booty)
        self.assertIn("out int adventureCount", self.booty)
        self.assertNotIn("SelectedStone", self.booty)

    def test_scene_preserves_select_map_and_both_original_stone_bindings(self):
        self.assertNotIn("m_Name: MoregameScene", self.gameplay_scene)
        self.assertIn("m_Name: MoregameScene", self.frontend_scene)
        select_map = component_block(self.frontend_scene, 4890)
        self.assertIn("m_GameObject: {fileID: 21}", select_map)
        self.assertIn("guid: 48d88e72c63a51e0e0c0d8ba508e2f73", select_map)
        self.assertRegex(select_map, r"(?m)^  Stones:\n  - \{fileID: 5289\}\n  - \{fileID: 5821\}$")
        self.assertIn("SelectedStone: {fileID: 0}", select_map)

    def test_editor_validation_checks_scene_identity_and_registry_lifecycle(self):
        self.assertIn('FrontendScenePath = "Assets/Scenes/FrontendCatalog.unity"', self.migration)
        self.assertIn('selectors[0].gameObject.scene.path != FrontendScenePath', self.migration)
        self.assertIn('selectors[0].transform.root.name != "MoregameScene"', self.migration)
        self.assertIn('hasOtherLoadedScene ? OpenSceneMode.Additive : OpenSceneMode.Single', self.migration)
        self.assertIn('SceneManager.SetActiveScene(previousActiveScene)', self.migration)
        self.assertIn("GlobalObjectId.GetGlobalObjectIdSlow(selector).ToString(), 4890", self.migration)
        self.assertIn("GlobalObjectId.GetGlobalObjectIdSlow(selector.gameObject).ToString(), 21", self.migration)
        self.assertIn("RequireReference(stones.GetArrayElementAtIndex(0), 5289", self.migration)
        self.assertIn("RequireReference(stones.GetArrayElementAtIndex(1), 5821", self.migration)
        self.assertIn("ValidateRegistryIdentity()", self.migration)
        self.assertIn("An old context cleared a newer map-series registration", self.migration)
        self.assertIn("GameManagerMapSeriesSelectionMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
