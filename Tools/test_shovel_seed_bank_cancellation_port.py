import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class ShovelSeedBankCancellationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.seed_bank = (
            (ROOT / "Assets/Scripts/05_UI/SeedBank.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/05_UI/SeedBank.Selection.cs").read_text(encoding="utf-8")
        )
        cls.shovel = (ROOT / "Assets/Scripts/05_UI/Shovel.cs").read_text(encoding="utf-8")
        cls.reconnect = (ROOT / "Assets/Scripts/03_Multiplayer/ReConnect.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/SeedBankCardPlacementCancellationRegistry.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/ISeedBankCardPlacementCancellationContext.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SeedBankCardPlacementCancellationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.camera_scene = (ROOT / "Assets/Scenes/CameraPresentation.unity").read_text(encoding="utf-8")
        cls.ui_scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_shovel_and_reconnect_resolve_only_the_cancellation_contract(self):
        for source in (self.shovel, self.reconnect):
            with self.subTest(source="Shovel" if source is self.shovel else "ReConnect"):
                self.assertNotIn("SeedBank.Instance", source)
                self.assertIn("SeedBankCardPlacementCancellationRegistry.Current", source)
                self.assertIn("BindSeedBankContext(ISeedBankCardPlacementCancellationContext context)", source)
                self.assertIn("UnbindSeedBankContext(ISeedBankCardPlacementCancellationContext context)", source)
        self.assertIn("CancelAllCardPlacement(cancelSelection: true)", self.shovel)
        self.assertIn("CancelAllCardPlacement(cancelSelection: true)", self.reconnect)
        self.assertIn("seedBankPlacementContext = SeedBankCardPlacementCancellationRegistry.Current", self.shovel)
        self.assertIn("seedBankPlacementContext = SeedBankCardPlacementCancellationRegistry.Current", self.reconnect)

    def test_seed_bank_registers_and_unbinds_the_provider_by_identity(self):
        awake = self.seed_bank.split("private void Awake()", 1)[1].split("private void OnDestroy()", 1)[0]
        destroy = self.seed_bank.split("private void OnDestroy()", 1)[1].split("private void Start()", 1)[0]
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Register(this)", awake)
        self.assertIn("Shovel.Instance.BindSeedBankContext(this)", awake)
        self.assertIn("ReConnect.Instance.BindSeedBankContext(this)", awake)
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Unregister(this)", destroy)
        self.assertIn("Shovel.Instance.UnbindSeedBankContext(this)", destroy)
        self.assertIn("ReConnect.Instance.UnbindSeedBankContext(this)", destroy)
        self.assertIn("if (Instance == this)", destroy)
        self.assertIn("public interface ISeedBankCardPlacementCancellationContext", self.contract)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_scene_keeps_original_seedbank_shovel_and_reconnect_components(self):
        expected = {
            5673: (self.camera_scene, "521882e2892b98f1c31eef96045ac7ba", 821),
            4912: (self.ui_scene, "c7b430c469db0421764b70ff9c06bc0d", 44),
            5271: (self.ui_scene, "a85f2be13042bcf885a2af3a6339d210", 429),
            6263: (self.ui_scene, "a85f2be13042bcf885a2af3a6339d210", 1438),
        }
        for component_id, (scene, guid, game_object_id) in expected.items():
            with self.subTest(component_id=component_id):
                match = re.search(
                    rf"(?ms)^--- !u!114 &{component_id}\nMonoBehaviour:\n(.*?)(?=^--- !u!|\Z)",
                    scene,
                )
                self.assertIsNotNone(match)
                block = match.group(1)
                self.assertIn(f"m_GameObject: {{fileID: {game_object_id}}}", block)
                self.assertIn(f"guid: {guid}", block)

    def test_editor_validation_checks_all_scene_instances_and_registry_identity(self):
        for token in (
            "GlobalObjectId.GetGlobalObjectIdSlow(seedBanks[0]).ToString(), 5673",
            "GlobalObjectId.GetGlobalObjectIdSlow(shovels[0]).ToString(), 4912",
            "GlobalObjectId.GetGlobalObjectIdSlow(activeReconnect).ToString(), 6263",
            "GlobalObjectId.GetGlobalObjectIdSlow(inactiveReconnect).ToString(), 5271",
            "An old SeedBank context cleared a newer registration",
            "second.CancelAllCardPlacement(true)",
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.migration)
        self.assertIn("SeedBankCardPlacementCancellationMigration.ValidateCurrentProject();", self.runner)


if __name__ == "__main__":
    unittest.main()
