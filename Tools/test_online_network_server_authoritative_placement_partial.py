"""Protect authoritative plant/zombie routing and the narrow SeedBank placement contract."""

import hashlib
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
SERVER_DIR = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
MAIN = SERVER_DIR / "OnlineNetworkServer.cs"
GAMEPLAY = SERVER_DIR / "OnlineNetworkServer.GameplayMessages.cs"
PARTIAL = SERVER_DIR / "OnlineNetworkServer.AuthoritativePlacement.cs"
PLACEMENT_CONTEXT = ROOT / "Assets/Scripts/00_Core/IOnlinePlacementContext.cs"
NETWORK_CONTEXT = ROOT / "Assets/Scripts/00_Core/ISeedBankNetworkContext.cs"
SEED_BANK = ROOT / "Assets/Scripts/05_UI/SeedBank.cs"
SEED_BANK_PLACEMENT = ROOT / "Assets/Scripts/05_UI/SeedBank.Placement.cs"
MIGRATION = ROOT / "Assets/Editor/OnlineNetworkServerAuthoritativePlacementPartialMigration.cs"


def body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineNetworkServerAuthoritativePlacementPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.gameplay = GAMEPLAY.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.placement_context = PLACEMENT_CONTEXT.read_text(encoding="utf-8")
        cls.network_context = NETWORK_CONTEXT.read_text(encoding="utf-8")
        cls.seed_bank = SEED_BANK.read_text(encoding="utf-8")
        cls.seed_bank_placement = SEED_BANK_PLACEMENT.read_text(encoding="utf-8")
        cls.migration = MIGRATION.read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_authoritative_handlers_are_on_the_original_server_partial_only(self):
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.partial)
        for name in ("TryResolveServerPlacementGrid", "PlacePlant", "PlaceZombie"):
            pattern = r"(?m)^\s*private\s+(?:static\s+)?[\w<>,\[\]?]+\s+" + re.escape(name) + r"\s*\("
            self.assertRegex(self.partial, pattern)
            self.assertNotRegex(self.main, pattern)
            self.assertNotRegex(self.gameplay, pattern)

    def test_gameplay_dispatch_and_tool_validation_still_call_shared_helpers(self):
        process = body(self.gameplay, "private void ProcessGameMessage(")
        self.assertIn("PlacePlant(", process)
        self.assertIn("PlaceZombie(", process)
        plant = body(self.partial, "private void PlacePlant(")
        zombie = body(self.partial, "private void PlaceZombie(")
        self.assertIn("TryResolveServerPlacementGrid(", plant)
        self.assertIn("TryResolveServerPlacementGrid(", zombie)
        tool = body(self.gameplay, "private void ApplyTool(")
        self.assertIn("ReversePvP(", tool)
        self.assertIn("GetGridByWorldPos(", tool)

    def test_plant_and_zombie_handlers_call_the_existing_authoritative_services(self):
        plant = body(self.partial, "private void PlacePlant(")
        zombie = body(self.partial, "private void PlaceZombie(")
        for token in ("CanUsePlantCard(", "PlantPlacementService.CanPlacePlant(", "PlantPlacementService.TryPlacePlant(", "placementContext.ResolvePlantCost(", "placementContext.PlaceLikeColumn(", "SendJson(2, 4, cd)"):
            self.assertIn(token, plant)
        for token in ("CanUseZombieCard(", "ZombiePlacementService.CanPlaceZombie(", "ZombiePlacementService.TryPlaceZombie(", "placementContext.PlaceLikeColumn(", "SendJson(2, 4, cd)"):
            self.assertIn(token, zombie)
        self.assertNotIn("seedBankNetworkContext", plant)
        self.assertNotIn("seedBankNetworkContext", zombie)

    def test_server_uses_a_narrow_nonserialized_placement_capability(self):
        self.assertIn("[NonSerialized] private IOnlinePlacementContext placementContext", self.main)
        self.assertIn("IPlantPlacementContext, IZombiePlacementContext", self.placement_context)
        self.assertIn("PlaceLikeColumn(", self.placement_context)
        self.assertIn(": IOnlinePlacementContext", self.network_context)
        self.assertIn("placementContext = context", self.main)
        self.assertIn("placementContext = null", self.main)

    def test_seedbank_keeps_existing_service_adapters_for_local_placement(self):
        self.assertIn("IOnlinePlacementContext.PlaceLikeColumn", self.seed_bank)
        for token in ("PlantPlacementService.CanPlacePlant(", "PlantPlacementService.TryPlacePlant(", "ZombiePlacementService.CanPlaceZombie(", "ZombiePlacementService.TryPlaceZombie("):
            self.assertIn(token, self.seed_bank_placement)

    def test_editor_validator_checks_compiled_composition_and_is_registered(self):
        for token in ("MethodNames", "StaticMethodNames", "PlantPlacementService.CanPlacePlant", "ZombiePlacementService.TryPlaceZombie", "IOnlinePlacementContext"):
            self.assertIn(token, self.migration)
        self.assertIn("OnlineNetworkServerAuthoritativePlacementPartialMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
