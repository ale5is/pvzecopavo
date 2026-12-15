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


class SunSeedBankResourceAnchorContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.sun = read("Assets/Scripts/00_Core/Sun.cs")
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankResourceAnchorContext.cs")

    def test_sun_resolves_anchors_through_a_nonserialized_context(self):
        self.assertIn("[System.NonSerialized] private ISeedBankResourceAnchorContext seedBankResourceAnchorContext", self.sun)
        resolve = method_body(self.sun, "private void ResolveSeedBankResourceAnchorContext()")
        self.assertIn("SeedBank.Instance", resolve)
        self.assertIn("contextObject == null", resolve)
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


if __name__ == "__main__":
    unittest.main()
