#!/usr/bin/env python3
"""Protect the extracted, self-contained GameplayUI scene and its startup order."""
import csv
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]


class GameplayUISceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.level0 = (ROOT / "Assets/Scenes/level0.unity").read_text(encoding="utf-8")
        cls.ui = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.bootstrap = (ROOT / "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GameplayUISceneMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.smoke = (ROOT / "Assets/Editor/SceneRuntimeReadinessSmokeTest.cs").read_text(encoding="utf-8")
        cls.build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/43-scene-component-fileid-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.index = list(csv.DictReader(stream))

    def test_level0_is_empty_and_original_canvas_identity_is_preserved_in_gameplayui(self):
        self.assertNotRegex(self.level0, r"(?m)^  m_Name: Canvas$")
        self.assertRegex(self.ui, r"(?ms)^--- !u!1 &914\nGameObject:\n.*?m_Name: Canvas")
        self.assertIn("m_RenderMode: 0", self.ui)
        self.assertIn("m_Camera: {fileID: 0}", self.ui)
        self.assertIn("m_GameObject: {fileID: 914}", self.ui)
        self.assertIn("- component: {fileID: 5764}", self.ui)

    def test_canvas_root_and_full_hud_hierarchy_are_preserved(self):
        rows = [row for row in self.index if row["scene_path"] == "Assets/Scenes/GameplayUI.unity"]
        self.assertEqual(3658, len(rows))
        self.assertEqual(1061, len({row["gameobject_path"] for row in rows}))
        self.assertEqual({"Canvas"}, {row["root_name"] for row in rows})
        for component in ("SeedChooser", "ZombieChooser", "ChooserPanelViewAdapter", "PlayerShowViewAdapter", "OnlineSeedBankViewAdapter", "GloveViewAdapter", "StartButtonViewAdapter", "UIPlantCardViewAdapter", "SeedCChangePageViewAdapter", "UIPlantCardNCViewAdapter", "FpsDisplayViewAdapter", "ChooserPresentationAdapter", "MoreOptionPresentationAdapter", "AddUserPresentationAdapter", "EditUserPresentationAdapter", "ChooseSavePresentationAdapter", "ChatInputPresentationAdapter", "ConfirmPanelViewAdapter", "SetPanelViewAdapter", "FlagMeterViewAdapter", "BigTitleViewAdapter", "GoOtherMapViewAdapter", "GlobalEffectViewAdapter", "ShovelViewAdapter", "Timetable", "TimetableViewAdapter", "ChooseSave", "BattlePlayerList", "UIManager", "LocalHostConnectionFormPresenter", "LocalJoinConnectionFormPresenter", "RelayHostConnectionFormPresenter", "RelayJoinConnectionFormPresenter", "UnityEngine.EventSystems.EventSystem"):
            self.assertTrue(any(row["component_type"] == component for row in rows), component)

    def test_canvas_root_has_no_serialized_camera_seedbank_or_volume_owner_fields(self):
        self.assertNotIn("[SerializeField] private SeedBank seedBank", (ROOT / "Assets/Scripts/05_UI/SeedChooser.cs").read_text(encoding="utf-8"))
        self.assertNotIn("[SerializeField] private CameraControl cameraControl", (ROOT / "Assets/Scripts/05_UI/SeedChooser.cs").read_text(encoding="utf-8"))
        self.assertNotIn("[SerializeField] private Volume volume", (ROOT / "Assets/Scripts/01_Gameplay/World/Timetable.cs").read_text(encoding="utf-8"))
        timetable = (ROOT / "Assets/Scripts/01_Gameplay/World/Timetable.cs").read_text(encoding="utf-8")
        self.assertIn("CameraVolumePresentationRegistry.Changed += TryBindCameraVolume", timetable)
        self.assertIn("CameraVolumePresentationRegistry.Current.Volume", timetable)

    def test_bootstrap_loads_gameplayui_after_camera_and_before_frontend(self):
        effects = self.bootstrap.index("EnsureRequiredSceneLoaded(GameplayEffectsSceneName")
        camera = self.bootstrap.index("EnsureRequiredSceneLoaded(CameraPresentationSceneName")
        ui = self.bootstrap.index("EnsureRequiredSceneLoaded(GameplayUISceneName")
        catalog = self.bootstrap.index("EnsureRequiredSceneLoaded(CatalogSceneName)")
        self.assertLess(effects, camera)
        self.assertLess(camera, ui)
        self.assertLess(ui, catalog)
        self.assertIn("gameplayUI.IsValid() && gameplayUI.isLoaded", self.bootstrap)
        self.assertIn("GameplayUISceneMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("GameplayUI", self.smoke)

    def test_gameplayui_is_enabled_in_build_settings(self):
        self.assertIn("Assets/Scenes/GameplayUI.unity", self.build_settings)


if __name__ == "__main__":
    unittest.main()
