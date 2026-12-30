#!/usr/bin/env python3
"""Guard extraction of the gameplay Managers owner and its presentation boundaries."""
import csv
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


def yaml_block(text, kind, file_id):
    match = re.search(rf"(?ms)^--- !u!{kind} &{file_id}\n.*?(?=^--- !u!|\Z)", text)
    return match.group(0) if match else None


class ManagersGameplayWorldMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.gameplay = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.world = (ASSETS / "Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.core = (ASSETS / "Scenes/CoreServices.unity").read_text(encoding="utf-8")
        cls.world_runtime = (ASSETS / "Scenes/WorldRuntime.unity").read_text(encoding="utf-8")
        cls.camera = (ASSETS / "Scenes/CameraPresentation.unity").read_text(encoding="utf-8")
        cls.ui = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.sky = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.sky_suns = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.Suns.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ManagersGameplayWorldMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.smoke = (ASSETS / "Editor/SceneRuntimeReadinessSmokeTest.cs").read_text(encoding="utf-8")

    def test_managers_root_exposes_five_individually_editable_manager_objects(self):
        self.assertNotIn("m_Name: Managers", self.gameplay)
        self.assertIn("m_Name: Managers", self.world)
        root = re.search(r"(?ms)^--- !u!1 &\d+\nGameObject:\n(?:(?!^--- !u!).)*?m_Name: Managers\n(?:(?!^--- !u!).)*", self.world)
        self.assertIsNotNone(root)
        self.assertIn("  m_Component:\n  - component: {fileID: 1765}\n", root.group(0))
        self.assertIn("  m_Children:", yaml_block(self.world, 4, 1765))
        for script in (
            "PlantManager", "ZombieManager", "LV", "LVManager", "SkyManager",
        ):
            meta = list((ASSETS / "Scripts").rglob(script + ".cs.meta"))
            self.assertEqual(1, len(meta), script)
            guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta[0].read_text(encoding="utf-8")).group(1)
            self.assertIn("guid: " + guid + ", type: 3}", self.world, script)
            component = re.search(
                r"(?ms)^--- !u!114 &(\d+)\nMonoBehaviour:\n(?:(?!^--- !u!).)*?guid: " + guid + r", type: 3\}(?:(?!^--- !u!).)*",
                self.world,
            )
            self.assertIsNotNone(component, script)
            owner_id = re.search(r"(?m)^  m_GameObject: \{fileID: (\d+)\}$", component.group(0)).group(1)
            owner = yaml_block(self.world, 1, owner_id)
            self.assertIsNotNone(owner, script)
            self.assertIn("m_Name: " + script, owner, script)
        self.assertNotIn("LV2.Instance", self.world)
        self.assertNotIn("LV2.cs", self.world)
        self.assertIn("managers.transform.childCount != 6", self.migration)
        self.assertIn("GetComponentsInChildren(type, true)", self.migration)
        self.assertIn("GameplayManagersInspectorMigration.ValidateCurrentProject()", self.runner)
        self.assertIn('"RuntimeObjects"', (ASSETS / "Editor/GameplayManagersInspectorMigration.cs").read_text(encoding="utf-8"))
        self.assertIn("RuntimeObjectsRoot", self.smoke)
        self.assertIn('FindRoot(gameplayWorld, "PlayerManager")', self.migration)
        self.assertIn('typeof(PlayerManager)', self.migration)
        self.assertIn("ManagersServiceOwnershipSplitMigration.RunBatch()", self.migration)

    def test_shared_sprite_and_world_item_services_have_explicit_scene_owners(self):
        owners = (
            ("NormalSprite", self.core),
            ("LvItemManager", self.world_runtime),
            ("GlobalEffectStateService", self.world),
        )
        for script, scene in owners:
            with self.subTest(script=script):
                meta = list((ASSETS / "Scripts").rglob(script + ".cs.meta"))
                self.assertEqual(1, len(meta), script)
                guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta[0].read_text(encoding="utf-8")).group(1)
                self.assertIn("m_Name: " + script, scene)
                self.assertIn("guid: " + guid + ", type: 3}", scene)
        self.assertIn("private LvItemManager lvItemManager => LvItemManager.Instance;", self.sky)
        self.assertNotIn("[SerializeField] private LvItemManager lvItemManager", self.sky)

    def test_sky_manager_resolves_lv_owners_through_exact_singleton_properties(self):
        self.assertIn("private LV lv => LV.Instance;", self.sky)
        self.assertIn("private LVManager lvManager => LVManager.Instance;", self.sky)
        self.assertNotIn("[SerializeField] private LV lv", self.sky)
        self.assertNotIn("[SerializeField] private LVManager lvManager", self.sky)
        self.assertIn('RequireProperty(typeof(SkyManager), "lv", typeof(LV), flags);', self.migration)
        self.assertIn('RequireProperty(typeof(SkyManager), "lvManager", typeof(LVManager), flags);', self.migration)
        self.assertIn('RequireNoField(typeof(SkyManager), flags, "lv", "lvManager");', self.migration)
        self.assertIn('RequireSingletonCleanup(typeof(LVManager), flags);', self.migration)
        sky_component = yaml_block(self.world, 114, 5456)
        self.assertIsNotNone(sky_component)
        self.assertNotRegex(sky_component, r"(?m)^  (?:lv|lvManager):")
        for guard in (
            "lvManager != null && lvManager.GameIsStart && lv != null",
            "!isClient && lv != null && lvManager != null",
            "if (lv == null)",
            "lv != null &&\n                    lv.CurrLVType == LVType.PvP",
        ):
            self.assertIn(guard, self.sky + "\n" + self.sky_suns)

    def test_camera_weather_provider_preserves_original_camera_children(self):
        adapter = (ASSETS / "Scripts/01_Gameplay/World/WeatherWorldPresentationAdapter.cs").read_text(encoding="utf-8")
        registry = (ASSETS / "Scripts/00_Core/WeatherWorldPresentationRegistry.cs").read_text(encoding="utf-8")
        interface = (ASSETS / "Scripts/00_Core/IWeatherWorldPresentation.cs").read_text(encoding="utf-8")
        for field, property_name in (("normalLightning", "NormalLightning"), ("scrollFog", "ScrollFog"), ("rainParticle", "RainParticle"), ("snowParticle", "SnowParticle"), ("hailParticle", "HailParticle")):
            self.assertIn("\"" + field + "\"", self.migration)
            self.assertIn(field, adapter)
            self.assertIn(property_name, interface)
        self.assertIn("WeatherWorldPresentationRegistry.Register(this)", adapter)
        self.assertIn("WeatherWorldPresentationRegistry.Unregister(this)", adapter)
        self.assertIn("ReferenceEquals(Current, presentation)", registry)

    def test_sky_manager_uses_runtime_capabilities_not_canvas_or_camera_fields(self):
        for field in ("weatherPresentationComponent", "gameplayPortsComponent"):
            self.assertNotIn(field, self.sky)
        self.assertIn("WeatherPresentationRegistry.Current", self.sky)
        self.assertIn("SkyManagerGameplayPortsRegistry.Current", self.sky)
        self.assertIn("WeatherWorldPresentationRegistry.Current", self.sky)
        self.assertIn("LvItemManager.Instance", self.sky)
        self.assertNotIn("public GameObject NormalLightning;", self.sky)
        self.assertNotIn("public ParticleSystem RainParticle;", self.sky)

    def test_hud_consumers_resolve_manager_owners_at_runtime(self):
        expectations = {
            "00_Core/UIManager.cs": ("private LVManager lvManager => LVManager.Instance;", "lvManager"),
            "05_UI/SeedChooser.cs": ("private LV lv => LV.Instance;", "lvManager"),
            "01_Gameplay/World/Timetable.cs": ("private NormalSprite normalSprite => NormalSprite.Instance;", "lv"),
            "01_Gameplay/World/FlagMeter.cs": ("private OnlineNetworkServer socketServer => OnlineNetworkServer.Instance;", "lvManager"),
        }
        for path, snippets in expectations.items():
            source = (ASSETS / "Scripts" / path).read_text(encoding="utf-8")
            for snippet in snippets:
                self.assertIn(snippet, source, path)
        create_panel = (ASSETS / "Scripts/05_UI/CreatePanel.cs").read_text(encoding="utf-8")
        self.assertIn("InitializeSelectionNamesWhenReady()", create_panel)
        self.assertIn("PlantManager.Instance == null || ZombieManager.Instance == null", create_panel)

    def test_singletons_clear_only_their_own_instance_on_destroy(self):
        paths = (
            "03_Multiplayer/PlayerManager.cs", "00_Core/PlantManager.cs", "00_Core/ZombieManager.cs",
            "01_Gameplay/World/LV.cs", "01_Gameplay/World/LVManager.cs",
        )
        for path in paths:
            source = (ASSETS / "Scripts" / path).read_text(encoding="utf-8")
            self.assertIn("private void OnDestroy()", source, path)
            self.assertIn("if (Instance == this)", source, path)

    def test_migration_is_part_of_editor_audit_and_runtime_readiness(self):
        self.assertIn("ManagersGameplayWorldMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ManagersServiceOwnershipSplitMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("LevelDefinitionCatalogMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("GameplayWorld", self.migration)
        self.assertIn("ValidateNoCrossSceneReferences(gameplay, coreServices, worldRuntime, gameplayWorld, cameraPresentation, gameplayUI)", self.migration)
        self.assertIn("FindRoot(gameplayUI, \"Canvas\")", self.migration)
        self.assertIn("FindRoot(cameraPresentation, \"Main Camera\")", self.migration)
        self.assertIn("WeatherWorldPresentationRegistry.Current", self.smoke)
        self.assertIn("PlayerManager.Instance", self.smoke)
        self.assertIn('root.name == "PlayerManager"', self.smoke)
        self.assertIn("AssertRuntimeProperty(flagMeter, \"lvManager\")", self.smoke)

    def test_scene_dependency_report_has_no_cross_scene_object_bindings(self):
        report = ROOT / "AuditReports/45-scene-object-reference-edges.csv"
        with report.open(encoding="utf-8-sig", newline="") as stream:
            edges = list(csv.DictReader(stream))
        cross_scene = [row for row in edges if row.get("cross_scene", "").lower() == "true"]
        self.assertEqual([], cross_scene)
        self.assertFalse(any(row.get("source_root") == "Managers" and row.get("target_root") in {"Canvas", "Main Camera"} for row in edges))


if __name__ == "__main__":
    unittest.main()
