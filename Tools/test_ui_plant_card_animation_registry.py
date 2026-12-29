import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source
from online_seed_bank_source import read_online_seed_bank_source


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


class UIPlantCardAnimationRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCardAnimationRegistry.cs")
        cls.animation = read("Assets/Scripts/05_UI/UIPlantCardAnimation.cs")
        cls.adapter = read("Assets/Scripts/05_UI/SeedBankAuxiliaryPresentationAdapter.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.card = read("Assets/Scripts/05_UI/UIPlantCardNC.cs")
        cls.online_seed_bank = read_online_seed_bank_source(ROOT)
        cls.editor = read("Assets/Editor/UIPlantCardAnimationRegistryMigration.cs")
        cls.aux_editor = read("Assets/Editor/SeedBankAuxiliaryPresentationMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_animation_has_no_seedbank_singleton_dependency(self):
        self.assertNotIn("SeedBank.Instance", self.animation)
        self.assertIn("[System.NonSerialized] private ISeedBankCardAnimationRegistry animationRegistry", self.animation)

    def test_create_and_destroy_register_with_injected_registry(self):
        create = method_body(self.animation, "public void CreateInit(")
        destroy = method_body(self.animation, "public void DestroyThis()")
        self.assertIn("ISeedBankCardAnimationRegistry registry", self.animation)
        self.assertIn("registry == null", create)
        self.assertIn("animationRegistry.RegisterCardAnimation(this)", create)
        self.assertIn("animationRegistry.UnregisterCardAnimation(this)", destroy)
        self.assertIn("animationRegistry = null", destroy)

    def test_existing_scene_adapter_owns_runtime_animation_registry(self):
        self.assertIn("ISeedBankCardAnimationRegistry", self.adapter.splitlines()[8])
        self.assertIn("private readonly List<UIPlantCardAnimation> activeCardAnimations", self.adapter)
        self.assertIn("animation.CreateInit(cardInfo.transform.position, cardInfo, target, this)", self.adapter)
        self.assertIn("animation.CreateInit(initialScreenPosition, cardInfo, target, this)", self.adapter)
        register = method_body(self.adapter, "public void RegisterCardAnimation(")
        unregister = method_body(self.adapter, "public void UnregisterCardAnimation(")
        self.assertIn("!activeCardAnimations.Contains(animation)", register)
        self.assertIn("activeCardAnimations.Remove(animation)", unregister)

    def test_bulk_clear_cleans_adapter_and_legacy_seedbank_registries(self):
        clear = method_body(self.adapter, "public void ClearAnimations(")
        self.assertIn("activeCardAnimations", clear)
        self.assertIn("animation.DestroyThis()", clear)
        self.assertIn("activeCardAnimations.Clear()", clear)
        self.assertIn("registry.Clear()", clear)
        seed_clear = method_body(self.seed_bank, "public void ClearCardAnimations()")
        self.assertIn("CardSelectionPresentation.ClearAnimations(uICardAnims)", seed_clear)

    def test_remote_card_animations_receive_registry_through_their_source_card(self):
        self.assertIn("ISeedBankCardAnimationRegistry", self.seed_bank.splitlines()[5])
        self.assertIn("CardSelectionPresentation is ISeedBankCardAnimationRegistry registry", self.seed_bank)
        self.assertIn("seedBankContext as ISeedBankCardAnimationRegistry", self.card)
        self.assertIn("nC.CardAnimationRegistry", self.online_seed_bank)
        self.assertIn("sourceCard.CardAnimationRegistry", self.online_seed_bank)

    def test_editor_migration_covers_registration_destruction_and_legacy_clear(self):
        self.assertIn("UIPlantCardAnimationRegistryMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("animation.DestroyThis()", self.editor)
        self.assertIn("adapter.ClearAnimations(new List<UIPlantCardAnimation>())", self.editor)
        self.assertIn("adapter.ClearAnimations(legacyRegistry)", self.editor)
        self.assertIn("animation.CreateInit(Vector2.one, cardInfo, null, bankAdapter)", self.aux_editor)
        self.assertIn("activeAnimations.Count != 0", self.aux_editor)


if __name__ == "__main__":
    unittest.main()
