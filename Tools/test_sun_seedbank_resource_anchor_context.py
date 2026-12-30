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


class SunSeedBankResourceAnchorContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.sun = read("Assets/Scripts/00_Core/Sun.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankResourceAnchorContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/SeedBankResourceAnchorRegistry.cs")
        cls.migration = read("Assets/Editor/SeedBankCardPlacementCancellationMigration.cs")

    def test_sun_resolves_anchors_through_a_nonserialized_context(self):
        self.assertNotIn("SeedBank.Instance", self.sun)
        self.assertIn("[System.NonSerialized] private ISeedBankResourceAnchorContext seedBankResourceAnchorContext", self.sun)
        resolve = method_body(self.sun, "private void ResolveSeedBankResourceAnchorContext()")
        self.assertIn("SeedBankResourceAnchorRegistry.Current", resolve)
        self.assertIn("contextObject == null", resolve)
        self.assertNotIn("SeedBank.Instance", resolve)
        self.assertNotIn("SeedBank.Instance", method_body(self.sun, "public void CollectSun("))

    def test_sun_and_moon_anchor_lookup_fails_back_to_the_current_position(self):
        collect = method_body(self.sun, "public void CollectSun(")
        self.assertIn("Vector3 vector = base.transform.position", collect)
        self.assertIn("seedBankResourceAnchorContext.SunAnchor", collect)
        self.assertIn("seedBankResourceAnchorContext.MoonAnchor", collect)
        self.assertIn("if (sunAnchor != null)", collect)
        self.assertIn("if (moonAnchor != null)", collect)

    def test_seedbank_exposes_only_anchor_transforms_through_the_contract(self):
        self.assertIn("Transform SunAnchor { get; }", self.contract)
        self.assertIn("Transform MoonAnchor { get; }", self.contract)
        self.assertIn("ISeedBankResourceAnchorContext.SunAnchor => SunPos != null ? SunPos.transform : null", self.seed_bank)
        self.assertIn("ISeedBankResourceAnchorContext.MoonAnchor => MoonPos != null ? MoonPos.transform : null", self.seed_bank)
        self.assertNotIn("SeedBank.Instance", method_body(self.sun, "public void CollectSun("))

    def test_seedbank_registers_and_unregisters_the_anchor_provider(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("SeedBankResourceAnchorRegistry.Register(this)", awake)
        self.assertIn("SeedBankResourceAnchorRegistry.Unregister(this)", destroy)
        self.assertIn("ISeedBankResourceAnchorContext", self.seed_bank.split("public partial class SeedBank", 1)[1].split("\n{", 1)[0])
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_editor_migration_validates_anchor_registry_replacement_and_cleanup(self):
        self.assertIn("ValidateResourceAnchorRegistryIdentity()", self.migration)
        self.assertIn("SeedBankResourceAnchorRegistry.Current.SunAnchor", self.migration)
        self.assertIn("SeedBankResourceAnchorRegistry.Current.MoonAnchor", self.migration)
        self.assertIn("An old SeedBank resource context cleared a newer registration", self.migration)
        self.assertIn("SeedBank resource anchor registry: PASS", self.migration)


if __name__ == "__main__":
    unittest.main()
