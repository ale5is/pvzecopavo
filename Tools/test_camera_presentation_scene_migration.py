import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]


class CameraPresentationSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.migration = (ROOT / "Assets/Editor/CameraPresentationSceneMigration.cs").read_text(encoding="utf-8")
        cls.bootstrap = (ROOT / "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.camera_control = (ROOT / "Assets/Scripts/00_Core/CameraControl.cs").read_text(encoding="utf-8")
        cls.seed_chooser = (ROOT / "Assets/Scripts/05_UI/SeedChooser.cs").read_text(encoding="utf-8")
        cls.timetable = (ROOT / "Assets/Scripts/01_Gameplay/World/Timetable.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/01_Gameplay/World/WeatherWorldPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/WeatherWorldPresentationRegistry.cs").read_text(encoding="utf-8")
        cls.volume_adapter = (ROOT / "Assets/Scripts/01_Gameplay/World/CameraVolumePresentationAdapter.cs").read_text(encoding="utf-8")
        cls.volume_registry = (ROOT / "Assets/Scripts/00_Core/CameraVolumePresentationRegistry.cs").read_text(encoding="utf-8")
        cls.volume_contract = (ROOT / "Assets/Scripts/00_Core/ICameraVolumePresentation.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.smoke = (ROOT / "Assets/Editor/SceneRuntimeReadinessSmokeTest.cs").read_text(encoding="utf-8")

    def test_migration_moves_complete_camera_root_idempotently(self):
        self.assertIn('"Assets/Scenes/CameraPresentation.unity"', self.migration)
        self.assertIn('SceneManager.MoveGameObjectToScene(cameraRoot, cameraScene)', self.migration)
        self.assertIn("cameraInGameplay != null && cameraInPresentation != null", self.migration)
        self.assertIn('cameraRoot.transform.childCount != 11', self.migration)

    def test_migration_preserves_camera_and_world_owners(self):
        for value in ("CameraControl", "SeedBank", "ConveyorBelt", "SlotMachine", "WeatherWorldPresentationAdapter", "Volume"):
            self.assertIn(value, self.migration)

    def test_overlay_canvas_releases_camera_reference(self):
        self.assertIn("canvas.worldCamera = null", self.migration)
        self.assertIn("canvas.renderMode != RenderMode.ScreenSpaceOverlay", self.migration)

    def test_seed_chooser_uses_runtime_camera_and_seedbank_contexts(self):
        self.assertNotIn("[SerializeField] private SeedBank seedBank", self.seed_chooser)
        self.assertNotIn("[SerializeField] private CameraControl cameraControl", self.seed_chooser)
        self.assertIn("private CameraControl cameraControl => CameraControl.Instance", self.seed_chooser)
        self.assertIn("BindSeedBankContext(SeedBankCardChooserContextRegistry.Current)", self.seed_chooser)

    def test_timetable_binds_volume_after_provider_registration(self):
        self.assertNotIn("[SerializeField] private Volume volume", self.timetable)
        self.assertIn("CameraVolumePresentationRegistry.Changed += TryBindCameraVolume", self.timetable)
        self.assertIn("CameraVolumePresentationRegistry.Current.Volume", self.timetable)

    def test_camera_weather_and_volume_providers_are_independent(self):
        self.assertNotIn("public Volume Volume", self.adapter)
        self.assertIn("public bool IsReady", self.adapter)
        self.assertIn("MonoBehaviour, ICameraVolumePresentation", self.volume_adapter)
        self.assertIn("public Volume Volume => volume", self.volume_adapter)
        self.assertIn("volume != null", self.volume_adapter)
        self.assertIn("CameraVolumePresentationRegistry.Register(this)", self.volume_adapter)
        self.assertIn("CameraVolumePresentationRegistry.Unregister(this)", self.volume_adapter)
        self.assertIn("Volume Volume { get; }", self.volume_contract)
        self.assertIn("public static event Action Changed", self.registry)
        self.assertIn("public static event Action Changed", self.volume_registry)

    def test_bootstrap_loads_camera_scene_before_frontend(self):
        camera = self.bootstrap.index("EnsureRequiredSceneLoaded(CameraPresentationSceneName")
        catalog = self.bootstrap.index("EnsureRequiredSceneLoaded(CatalogSceneName)")
        self.assertLess(camera, catalog)
        self.assertIn("cameraPresentation.IsValid() && cameraPresentation.isLoaded", self.bootstrap)

    def test_project_audit_validates_camera_migration(self):
        self.assertIn("CameraPresentationSceneMigration.ValidateCurrentProject()", self.runner)

    def test_playmode_smoke_checks_camera_runtime_owners(self):
        for value in ("CameraPresentation", "GameplayEffects", "Camera.main", "CameraControl.Instance", "SeedBank.Instance", "ConveyorBelt.Instance", "SlotMachine.Instance"):
            self.assertIn(value, self.smoke)

    def test_camera_singleton_cleans_up_and_resets(self):
        self.assertIn("if (Instance == this)", self.camera_control)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.camera_control)


if __name__ == "__main__":
    unittest.main()
