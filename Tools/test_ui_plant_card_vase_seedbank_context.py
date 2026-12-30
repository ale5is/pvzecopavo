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


class UIPlantCardVaseSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.card = read("Assets/Scripts/05_UI/UIPlantCard.cs")
        cls.vase = read("Assets/Scripts/01_Gameplay/World/Vase.cs")
        cls.manager = read("Assets/Scripts/01_Gameplay/World/LvItemManager.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankVaseContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/SeedBankVaseContextRegistry.cs")
        cls.editor = read("Assets/Editor/VaseSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_remote_card_imitater_lookup_uses_the_same_chooser_fallback_order(self):
        self.assertNotIn("SeedBank.Instance", self.card)
        resolve = method_body(self.card, "private static UIPlantCardNC ResolvePlantCardInfo(")
        self.assertIn("SeedChooser.Instance.GetCardInfo(plantType)", resolve)
        self.assertIn("ZombieChooser.Instance.GetCardInfo(plantType)", resolve)
        add_choose = method_body(self.card, "public void AddChoose(")
        self.assertIn("ResolvePlantCardInfo(preCard.CardPlantType)", add_choose)
        self.assertIn("ResolvePlantCardInfo(PlantType.Imitater)", add_choose)

    def test_vase_uses_only_its_injected_context_for_card_lookup_and_drop_spawn(self):
        self.assertNotIn("SeedBank.Instance", self.vase)
        self.assertIn("[System.NonSerialized] private ISeedBankVaseContext seedBankContext", self.vase)
        create = method_body(self.vase, "public void CreateInit(")
        self.assertIn("ISeedBankVaseContext context", self.vase)
        self.assertIn("BindSeedBankContext(context)", create)
        self.assertIn("seedBankContext.GetPlantCardInfo(type.plantType)", create)
        break_event = method_body(self.vase, "public void BreakEvent(")
        self.assertIn("seedBankContext.SpawnDropCard(", break_event)

    def test_lv_item_manager_is_the_composition_root_and_passes_context_to_vases(self):
        self.assertIn("[System.NonSerialized] private ISeedBankVaseContext seedBankVaseContext", self.manager)
        bind = method_body(self.manager, "public void BindSeedBankVaseContext(")
        unbind = method_body(self.manager, "public void UnbindSeedBankVaseContext(")
        destroy = method_body(self.manager, "private void OnDestroy()")
        self.assertIn("seedBankVaseContext = context", bind)
        self.assertIn("ReferenceEquals(seedBankVaseContext, context)", unbind)
        self.assertIn("UnbindSeedBankVaseContext(seedBankVaseContext)", destroy)
        self.assertIn("if (Instance == this)", destroy)
        self.assertIn("Instance = null", destroy)
        create = method_body(self.manager, "public Vase CreateVase(")
        self.assertIn("component.CreateInit(grid, type, seedBankVaseContext)", create)

    def test_seedbank_binds_and_unbinds_lv_item_manager_in_either_awake_order(self):
        self.assertIn("ISeedBankVaseContext", self.seed_bank.splitlines()[5])
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("LvItemManager.Instance.BindSeedBankVaseContext(this)", awake)
        self.assertIn("LvItemManager.Instance.UnbindSeedBankVaseContext(this)", destroy)
        self.assertIn("SeedBankVaseContextRegistry.Register(this)", awake)
        self.assertIn("SeedBankVaseContextRegistry.Unregister(this)", destroy)
        self.assertIn("BindSeedBankVaseContext(SeedBankVaseContextRegistry.Current)", method_body(self.manager, "private void Awake()"))
        self.assertNotIn("SeedBank.Instance", self.manager)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_contract_and_editor_migration_cover_binding_orders_and_cleanup(self):
        self.assertIn("UIPlantCardNC GetPlantCardInfo(PlantType plantType)", self.contract)
        self.assertIn("void SpawnDropCard(PlantType plantType, ZombieType zombieType, Vector2 position)", self.contract)
        self.assertIn("VaseSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("LvItemManager Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before LvItemManager Awake", self.editor)
        self.assertIn("AssertUnbound", self.editor)
        self.assertIn("SeedBankVaseContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
