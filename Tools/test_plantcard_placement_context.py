import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(source, signature):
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
    raise AssertionError(f"Unclosed method: {signature}")


class PlantCardPlacementContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.card = read("Assets/Scripts/05_UI/PlantCard.cs")
        cls.seed_bank = (read_seed_bank_source(ROOT) +
                         read("Assets/Scripts/05_UI/SeedBank.Selection.cs") +
                         read("Assets/Scripts/05_UI/SeedBank.Placement.cs"))
        cls.editor = read("Assets/Editor/PlantCardPlacementContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_plantcard_uses_one_nonserialized_seedbank_context(self):
        self.assertIn("[System.NonSerialized] private IPlantCardSeedBankContext seedBankContext", self.card)
        bind = method_body(self.card, "public void BindSeedBankContext(")
        self.assertIn("seedBankContext = context", bind)
        self.assertIn("private IPlantPlacementContext plantPlacementContext => seedBankContext", self.card)
        self.assertIn("private IZombiePlacementContext zombiePlacementContext => seedBankContext", self.card)

    def test_plantcard_placement_checks_and_commits_use_gameplay_services(self):
        for member in ("CanPlacePlant", "ConfirmPlant", "CanPlaceZombie", "ConfirmZombie"):
            self.assertIn(f"{member}(", self.card)
        self.assertIn("PlantPlacementService.CanPlacePlant(", method_body(self.card, "private bool CanPlacePlant("))
        self.assertIn("PlantPlacementService.TryPlacePlant(", method_body(self.card, "private bool ConfirmPlant("))
        self.assertIn("ZombiePlacementService.CanPlaceZombie(", method_body(self.card, "private bool CanPlaceZombie("))
        self.assertIn("ZombiePlacementService.TryPlaceZombie(", method_body(self.card, "private bool ConfirmZombie("))
        self.assertNotIn("SeedBank.Instance", self.card)

    def test_seedbank_binds_context_before_every_plantcard_initialization(self):
        self.assertIn("public partial class SeedBank : MonoBehaviour, IPlantCardSeedBankContext, ILevelSeedBankContext, ISeedBankSettingsContext, ISeedBankNetworkContext, ISeedBankCommandContext, ISeedBankPersistenceContext, ISeedBankCardInventoryContext, IPlayerManagerSeedBankContext, IGloveSeedBankContext, IGuestPlayerSeedBankContext, ISeedBankCardChooserContext, IPlantManagerSeedBankContext, ISeedBankCardAnimationRegistry, ISeedBankVaseContext, ISeedBankResourceAnchorContext, IDropCardSpawnReceiver", self.seed_bank)
        paths = (
            ("private PlantCard SpawnDropCard(", "card.BindSeedBankContext(this)", "card.InitForDrop("),
            ("private PlantCard SpawnSkyCard(", "card.BindSeedBankContext(this)", "card.InitForSky("),
            ("public PlantCard SpawnBeltCard(", "card.BindSeedBankContext(this)", "card.InitForBelt()"),
            ("public void SpawnCardSlot(", "component.BindSeedBankContext(this)", "component.CardSlotInit()"),
            ("public void AddCard(", "component.BindSeedBankContext(this)", "component.CardSlotInit()"),
        )
        for signature, binding, init in paths:
            body = method_body(self.seed_bank, signature)
            self.assertLess(body.index(binding), body.index(init), signature)

    def test_editor_migration_verifies_the_injected_port_instances(self):
        self.assertIn("PlantCardPlacementContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("card.BindSeedBankContext(context)", self.editor)
        self.assertIn("ReferenceEquals(contextField.GetValue(card), context)", self.editor)


if __name__ == "__main__":
    unittest.main()
