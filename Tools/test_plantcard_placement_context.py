import unittest
from pathlib import Path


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
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.editor = read("Assets/Editor/PlantCardPlacementContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_plantcard_uses_nonserialized_injected_placement_ports(self):
        self.assertIn("[System.NonSerialized] private IPlantPlacementContext plantPlacementContext", self.card)
        self.assertIn("[System.NonSerialized] private IZombiePlacementContext zombiePlacementContext", self.card)
        bind = method_body(self.card, "public void BindPlacementContexts(")
        self.assertIn("plantPlacementContext = plantContext", bind)
        self.assertIn("zombiePlacementContext = zombieContext", bind)

    def test_plantcard_placement_checks_and_commits_use_gameplay_services(self):
        for member in ("CanPlacePlant", "ConfirmPlant", "CanPlaceZombie", "ConfirmZombie"):
            self.assertIn(f"{member}(", self.card)
        self.assertIn("PlantPlacementService.CanPlacePlant(", method_body(self.card, "private bool CanPlacePlant("))
        self.assertIn("PlantPlacementService.TryPlacePlant(", method_body(self.card, "private bool ConfirmPlant("))
        self.assertIn("ZombiePlacementService.CanPlaceZombie(", method_body(self.card, "private bool CanPlaceZombie("))
        self.assertIn("ZombiePlacementService.TryPlaceZombie(", method_body(self.card, "private bool ConfirmZombie("))
        for forbidden in (
            "SeedBank.Instance.CheckPlant(", "SeedBank.Instance.PlantConfirm(",
            "SeedBank.Instance.CheckZombie(", "SeedBank.Instance.ZombieConfirm(",
        ):
            self.assertNotIn(forbidden, self.card)

    def test_seedbank_binds_both_contexts_before_every_plantcard_initialization(self):
        self.assertIn("public class SeedBank : MonoBehaviour, IPlantPlacementContext, IZombiePlacementContext, IDropCardSpawnReceiver", self.seed_bank)
        paths = (
            ("private PlantCard SpawnDropCard(", "card.BindPlacementContexts(this, this)", "card.InitForDrop("),
            ("private PlantCard SpawnSkyCard(", "card.BindPlacementContexts(this, this)", "card.InitForSky("),
            ("public PlantCard SpawnBeltCard(", "card.BindPlacementContexts(this, this)", "card.InitForBelt()"),
            ("public void SpawnCardSlot(", "component.BindPlacementContexts(this, this)", "component.CardSlotInit()"),
            ("public void AddCard(", "component.BindPlacementContexts(this, this)", "component.CardSlotInit()"),
        )
        for signature, binding, init in paths:
            body = method_body(self.seed_bank, signature)
            self.assertLess(body.index(binding), body.index(init), signature)

    def test_editor_migration_verifies_the_injected_port_instances(self):
        self.assertIn("PlantCardPlacementContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("card.BindPlacementContexts(plantContext, zombieContext)", self.editor)
        self.assertIn("ReferenceEquals(plantField.GetValue(card), plantContext)", self.editor)
        self.assertIn("ReferenceEquals(zombieField.GetValue(card), zombieContext)", self.editor)


if __name__ == "__main__":
    unittest.main()
