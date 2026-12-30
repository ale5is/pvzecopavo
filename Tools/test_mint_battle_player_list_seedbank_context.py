import unittest
from pathlib import Path
from battle_player_list_source import read_battle_player_list_source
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


class MintBattlePlayerListSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.mint = read("Assets/Scripts/01_Gameplay/Plants/Mint.cs")
        cls.battle = read_battle_player_list_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCooldownContext.cs")
        cls.composite = read("Assets/Scripts/00_Core/IPlantManagerSeedBankContext.cs")
        cls.manager = read("Assets/Scripts/00_Core/PlantManager.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.editor = read("Assets/Editor/PlantManagerSeedBankContextMigration.cs")

    def test_mint_uses_injected_cooldown_context_for_all_three_plant_layers(self):
        self.assertNotIn("SeedBank.Instance", self.mint)
        over_awake = method_body(self.mint, "private void OverAwake()")
        self.assertIn("PlantManager.Instance.SeedBankCooldownContext", over_awake)
        self.assertEqual(3, over_awake.count("cooldownContext.ClearCooldown("))
        self.assertLess(over_awake.index("CarryPlant"), over_awake.index("CurrPlantBase.GetPlantType"))
        self.assertLess(over_awake.index("CurrPlantBase.GetPlantType"), over_awake.index("ProtectPlant"))

    def test_cooldown_contract_delegates_to_existing_seedbank_authority(self):
        self.assertIn("bool ClearCooldown(PlantType plantType)", self.contract)
        self.assertIn("IPlantManagerSeedBankContext", self.seed_bank.splitlines()[5])
        self.assertIn("ISeedBankCooldownContext", self.composite)
        self.assertIn("ISeedBankCooldownContext.ClearCooldown(PlantType plantType) => ClearCD(plantType)", self.seed_bank)
        clear_cd = method_body(self.seed_bank, "public bool ClearCD(")
        self.assertIn("SeedBankCooldownService.ClearCooldown(", clear_cd)
        self.assertIn("server.SendHostCD(cardId, true)", clear_cd)

    def test_plant_manager_binds_and_unbinds_cooldown_context_by_identity(self):
        self.assertIn("[NonSerialized] private ISeedBankCooldownContext seedBankCooldownContext", self.manager)
        self.assertIn("SeedBankCooldownContext =>", self.manager)
        bind = method_body(self.manager, "public void BindSeedBankCooldownContext(")
        unbind = method_body(self.manager, "public void UnbindSeedBankCooldownContext(")
        self.assertIn("seedBankCooldownContext = context", bind)
        self.assertIn("ReferenceEquals(seedBankCooldownContext, context)", unbind)
        binding = method_body(self.manager, "private void BindExistingSeedBankContexts()")
        self.assertIn("IPlantManagerSeedBankContext context = PlantManagerSeedBankContextRegistry.Current", binding)
        self.assertIn("BindSeedBankCooldownContext(context)", binding)

    def test_seedbank_awake_and_destroy_bind_both_plant_manager_contexts(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("BindSeedBankPlantTransformationContext(this)", awake)
        self.assertIn("BindSeedBankCooldownContext(this)", awake)
        self.assertIn("UnbindSeedBankPlantTransformationContext(this)", destroy)
        self.assertIn("UnbindSeedBankCooldownContext(this)", destroy)
        self.assertIn("cooldownContextField", self.editor)
        self.assertIn("AssertCooldownContext", self.editor)

    def test_battle_player_list_resolves_card_preview_from_chooser_views(self):
        self.assertNotIn("SeedBank.Instance", self.battle)
        resolve = method_body(self.battle, "private static UIPlantCardNC ResolveSelectedCardInfo(")
        self.assertIn("SeedChooser.Instance.GetCardInfo(plantType)", resolve)
        self.assertIn("ZombieChooser.Instance.GetCardInfo(plantType)", resolve)
        self.assertIn("ZombieChooser.Instance.GetCardInfo(zombieType)", resolve)
        select = method_body(self.battle, "public void SelectCard(")
        self.assertIn("ResolveSelectedCardInfo(plantType, zombieType)", select)


if __name__ == "__main__":
    unittest.main()
