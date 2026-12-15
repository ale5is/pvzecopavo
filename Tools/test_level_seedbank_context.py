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


class LevelSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.context = read("Assets/Scripts/00_Core/ILevelSeedBankContext.cs")
        cls.level = read("Assets/Scripts/01_Gameplay/World/LVManager.cs")
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.editor = read("Assets/Editor/LVManagerSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_contract_covers_only_level_orchestration_operations(self):
        for member in (
            "int CardNum { get; set; }",
            "List<CardType> LastSelectCard { get; }",
            "bool IsCardClickEnabled { get; set; }",
            "void SpawnCardSlot()",
            "void ClearCardSlot()",
            "void StartMoveBack(bool fade)",
            "void CancelAllCardPlacement(bool cancelSelection)",
            "void StartMove(SeedBankType type)",
            "void AddCards(List<CardType> cardTypes, bool canAddSlot)",
            "void StartAllCooldowns()",
            "void ClearAllCooldowns()",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.context)

    def test_lvmanager_uses_nonserialized_context_and_only_composes_with_singleton_in_awake(self):
        self.assertIn("[System.NonSerialized] private ILevelSeedBankContext seedBankContext", self.level)
        awake = method_body(self.level, "private void Awake()")
        self.assertIn("BindSeedBankContext(SeedBank.Instance)", awake)
        self.assertEqual(3, self.level.count("SeedBank.Instance"))
        self.assertNotIn("SeedBank.Instance", self.level.replace(awake, ""))
        self.assertIn("if (ReferenceEquals(seedBankContext, context))", method_body(self.level, "public void UnbindSeedBankContext("))

    def test_seedbank_implements_context_and_binds_in_either_awake_order(self):
        self.assertIn("IPlantCardSeedBankContext, ILevelSeedBankContext, ISeedBankSettingsContext, ISeedBankNetworkContext, ISeedBankCommandContext, ISeedBankPersistenceContext, ISeedBankCardInventoryContext, IGloveSeedBankContext, IGuestPlayerSeedBankContext, ISeedBankCardChooserContext, ISeedBankPlantTransformationContext, ISeedBankCooldownContext, ISeedBankCardAnimationRegistry, ISeedBankVaseContext, ISeedBankResourceAnchorContext, IDropCardSpawnReceiver", self.seed_bank)
        awake = method_body(self.seed_bank, "private void Awake()")
        self.assertIn("LVManager.Instance.BindSeedBankContext(this)", awake)
        self.assertIn("LVManager.Instance.BindSeedBankCardChooserContext(this)", awake)
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("LVManager.Instance.UnbindSeedBankContext(this)", destroy)
        self.assertIn("LVManager.Instance.UnbindSeedBankCardChooserContext(this)", destroy)

    def test_editor_audit_exercises_both_awake_orders_and_unbinding(self):
        self.assertIn("LVManagerSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("LVManager Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before LVManager Awake", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("SeedBank card chooser context was not injected", self.editor)

    def test_lvmanager_no_longer_depends_on_concrete_seedbank_api(self):
        self.assertNotIn("SeedBank.Instance", self.level.replace(method_body(self.level, "private void Awake()"), ""))
        for member in (
            "seedBankContext.CardNum",
            "seedBankContext.LastSelectCard",
            "seedBankContext.IsCardClickEnabled",
            "seedBankContext.SpawnCardSlot()",
            "seedBankContext.ClearCardSlot()",
            "seedBankContext.StartMoveBack(false)",
            "seedBankContext.CancelAllCardPlacement(true)",
            "seedBankContext.StartMove(",
            "seedBankContext.AddCards(",
            "seedBankContext.StartAllCooldowns()",
            "seedBankContext.ClearAllCooldowns()",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.level)


if __name__ == "__main__":
    unittest.main()
