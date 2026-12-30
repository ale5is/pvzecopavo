import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method body: {signature}")


class GameManagerBootSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.boot = (ASSETS / "Scenes/Boot.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.game_manager = (
            (ASSETS / "Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.bootstrap = (ASSETS / "Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.boot_loader = (ASSETS / "Scripts/00_Core/BootLoader/BootLoader.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/GameManagerBootSceneMigration.cs").read_text(encoding="utf-8")
        cls.build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")

    def test_game_manager_moves_to_boot_preserving_its_component_identity(self):
        self.assertIn("m_Name: GameManager", self.boot)
        self.assertNotIn("m_Name: GameManager", self.level0)
        self.assertIn("--- !u!1 &1776070180", self.boot)
        self.assertIn("--- !u!114 &1776070181", self.boot)
        metadata = (ASSETS / "Scripts/00_Core/GameManager.cs.meta").read_text(encoding="utf-8")
        guid = re.search(r"(?m)^guid: ([0-9a-f]+)$", metadata).group(1)
        self.assertIn(f"guid: {guid}", self.boot)

    def test_consumers_resolve_game_manager_through_the_live_singleton(self):
        consumers = {
            "UIManager.cs": ASSETS / "Scripts/00_Core/UIManager.cs",
            "SkyManager.cs": ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs",
            "SeedChooser.cs": ASSETS / "Scripts/05_UI/SeedChooser.cs",
            "Timetable.cs": ASSETS / "Scripts/01_Gameplay/World/Timetable.cs",
        }
        for name, path in consumers.items():
            source = path.read_text(encoding="utf-8")
            self.assertIn("private GameManager gameManager => GameManager.Instance", source, name)
            self.assertNotIn("[SerializeField] private GameManager gameManager", source, name)
        self.assertIn("if (Instance == this)", self.game_manager)
        self.assertIn("if (Instance != null)", self.game_manager)
        self.assertIn("Destroy(gameObject)", self.game_manager)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.game_manager)
        self.assertIn("DontDestroyOnLoad(gameObject)", self.game_manager)

    def test_boot_marks_startup_required_before_level0_loads(self):
        self.assertIn('IsSceneLoaded("Boot")', self.bootstrap)
        self.assertIn("isRequired || IsSceneLoaded(\"Boot\")", self.bootstrap)
        self.assertIn('firstScene = "level0"', self.boot_loader)
        self.assertIn("SceneManager.LoadSceneAsync(firstScene)", self.boot_loader)
        self.assertIn("while (FrontendCatalogSceneBootstrap.IsRequired", self.game_manager)
        self.assertIn("if (FrontendCatalogSceneBootstrap.IsRequired &&", self.game_manager)
        startup = method_body(self.game_manager, "private IEnumerator InitializeStartup()")
        self.assertLess(startup.index("while (FrontendCatalogSceneBootstrap.IsRequired"), startup.index("LoadSetting()"))

    def test_scene_owned_contexts_bind_after_boot_game_manager_is_available(self):
        choose_save = (ASSETS / "Scripts/00_Core/ChooseSave.cs").read_text(encoding="utf-8")
        seed_bank = (ASSETS / "Scripts/05_UI/SeedBank.cs").read_text(encoding="utf-8")
        self.assertIn("GameManager.Instance.BindProfileSelectionPresentation(this)", choose_save)
        self.assertIn("GameManager.Instance.BindSeedBankPersistenceContext(this)", seed_bank)
        self.assertIn("GameManagerBootSceneMigration.ValidateCurrentProject()", (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8"))

    def test_build_order_and_exact_graph_have_no_cross_scene_game_manager_references(self):
        self.assertRegex(self.build_settings, r"(?s)m_Scenes:\s*\n\s*- enabled: 1\s+path: Assets/Scenes/Boot\.unity")
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        inbound = [row for row in graph if row["target_gameobject_path"] == "GameManager" and row["source_root"] != "GameManager"]
        self.assertEqual([], inbound)
        cross_scene = [
            row for row in graph
            if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]
        ]
        self.assertEqual([], cross_scene)


if __name__ == "__main__":
    unittest.main()
