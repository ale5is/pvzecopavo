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


class SeedChooserSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.chooser = read("Assets/Scripts/05_UI/SeedChooser.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)

    def test_seedbank_reference_is_runtime_only_and_resolved_from_the_registry(self):
        self.assertNotIn("[SerializeField] private SeedBank seedBank", self.chooser)
        self.assertNotIn("[SerializeField] private CameraControl cameraControl", self.chooser)
        self.assertIn("[System.NonSerialized] private ISeedBankCardChooserContext seedBankContext", self.chooser)
        awake = method_body(self.chooser, "private void Awake()")
        self.assertIn("BindSeedBankContext(SeedBankCardChooserContextRegistry.Current)", awake)
        self.assertNotIn("SeedBank.Instance", awake)
        resolve = method_body(self.chooser, "private void ResolveDependencies()")
        self.assertNotIn("SeedBank.Instance", resolve)

    def test_seedchooser_uses_context_world_position_and_unbinds_card_views(self):
        start = method_body(self.chooser, "public void StartMove()")
        self.assertIn("seedBankContext == null", start)
        self.assertIn("seedBankContext.WorldPosition", start)
        self.assertNotIn("seedBank.transform.position", start)
        bind = method_body(self.chooser, "public void BindSeedBankContext(")
        unbind = method_body(self.chooser, "public void UnbindSeedBankContext(")
        self.assertIn("pageCards[j].BindSeedBankContext(context)", bind)
        self.assertIn("ReferenceEquals(seedBankContext, context)", unbind)
        self.assertIn("pageCards[j].UnbindSeedBankContext(context)", unbind)
        destroy = method_body(self.chooser, "private void OnDestroy()")
        self.assertIn("UnbindSeedBankContext(seedBankContext)", destroy)

    def test_seedbank_composes_seedchooser_context_in_both_lifecycle_orders(self):
        awake = method_body(self.chooser, "private void Awake()")
        self.assertIn("BindSeedBankContext(SeedBankCardChooserContextRegistry.Current)", awake)
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("SeedChooser.Instance.BindSeedBankContext(context)", method_body(self.seed_bank, "private void BindCardChooserContexts("))
        self.assertIn("SeedChooser.Instance.UnbindSeedBankContext(context)", method_body(self.seed_bank, "private void UnbindCardChooserContexts("))
        self.assertIn("BindCardChooserContexts(this)", awake)
        self.assertIn("SeedChooser.Instance.BindSeedBankContext(context)", method_body(self.seed_bank, "private void BindCardChooserContexts("))
        self.assertIn("UnbindCardChooserContexts(this)", destroy)


if __name__ == "__main__":
    unittest.main()
