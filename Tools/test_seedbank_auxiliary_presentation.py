import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SEED_BANK = (ROOT / "Assets/Scripts/05_UI/SeedBank.cs").read_text(encoding="utf-8")
CONVEYOR = (ROOT / "Assets/Scripts/05_UI/ConveyorBelt.cs").read_text(encoding="utf-8")
SLOT = (ROOT / "Assets/Scripts/05_UI/SlotMachine.cs").read_text(encoding="utf-8")
CONTRACT = (ROOT / "Assets/Scripts/00_Core/ISeedBankAuxiliaryPresentation.cs").read_text(encoding="utf-8")
ADAPTER = (ROOT / "Assets/Scripts/05_UI/SeedBankAuxiliaryPresentationAdapter.cs").read_text(encoding="utf-8")
MIGRATION = (ROOT / "Assets/Editor/SeedBankAuxiliaryPresentationMigration.cs").read_text(encoding="utf-8")
RUNNER = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")


class SeedBankAuxiliaryPresentationTests(unittest.TestCase):
    def test_seedbank_no_longer_depends_on_concrete_view_singletons(self):
        self.assertNotIn("ConveyorBelt.Instance", SEED_BANK)
        self.assertNotIn("SlotMachine.Instance", SEED_BANK)
        self.assertIn("ISeedBankAuxiliaryPresentation", SEED_BANK)
        self.assertIn("auxiliaryPresentationComponent", SEED_BANK)

    def test_conveyor_and_slot_machine_use_explicit_seedbank_bindings(self):
        for source in (CONVEYOR, SLOT):
            with self.subTest(source="ConveyorBelt" if source is CONVEYOR else "SlotMachine"):
                self.assertIn("[SerializeField] private SeedBank seedBank", source)
                self.assertNotIn("SeedBank.Instance", source)

    def test_contract_and_adapter_cover_the_existing_seedbank_calls(self):
        for method in (
            "RemoveConveyorCard", "AddConveyorCard", "ClearConveyorCards",
            "StartConveyorMove", "StartConveyorMoveBack", "StartSlotMachineMove",
            "StartSlotMachineMoveBack",
        ):
            with self.subTest(method=method):
                self.assertIn(method, CONTRACT)
                self.assertIn(method, ADAPTER)
        self.assertIn("[SerializeField] private ConveyorBelt conveyorBelt", ADAPTER)
        self.assertIn("[SerializeField] private SlotMachine slotMachine", ADAPTER)

    def test_editor_migration_preserves_existing_scene_identity_and_bindings(self):
        for token in (
            "GlobalObjectId", "ValidateTransform", "CountGameObjects", "CountComponents",
            "auxiliaryPresentationComponent", "conveyorBelt", "slotMachine", "seedBank",
            "ValidatePreviewDispatch", "No GameObjects were created, deleted or reparented",
        ):
            with self.subTest(token=token):
                self.assertIn(token, MIGRATION)
        self.assertIn("SeedBankAuxiliaryPresentationMigration.ValidateCurrentProject();", RUNNER)


if __name__ == "__main__":
    unittest.main()
