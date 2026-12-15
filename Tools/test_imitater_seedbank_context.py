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


class ImitaterSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.imitater = read("Assets/Scripts/01_Gameplay/Plants/Imitater.cs")

    def test_imitater_does_not_access_seedbank_singleton(self):
        self.assertNotIn("SeedBank.Instance", self.imitater)

    def test_plant_transformation_uses_bound_context_and_preserves_contract(self):
        event = method_body(self.imitater, "public override void SpecialAnimEvent2()")
        self.assertIn("PlantManager plantManager = PlantManager.Instance", event)
        self.assertIn("plantManager != null ? plantManager.SeedBankPlantTransformationContext : null", event)
        self.assertIn("if (placementContext == null)", event)
        self.assertIn("placementContext.CheckPlant(newPlant, base.currGrid, -2, PlacePlayer)", event)
        self.assertIn("placementContext.PlantConfirm(newPlant, base.currGrid, -2, 1, PlacePlayer)", event)
        self.assertIn("Object.Destroy(newPlant.gameObject)", event)
        self.assertIn("newPlant.Hypno()", event)
        self.assertIn("newPlant.RatThis()", event)

    def test_clients_do_not_author_plant_transformation(self):
        event = method_body(self.imitater, "public override void SpecialAnimEvent2()")
        self.assertLess(event.index("if (GameManager.Instance.isClient)"), event.index("PlantManager plantManager"))


if __name__ == "__main__":
    unittest.main()
