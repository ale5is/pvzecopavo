import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
STAR = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/BigGreenStar.cs").read_text(encoding="utf-8")
BULLET_BASE = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/BulletBase.cs").read_text(encoding="utf-8")
WORKFLOW = (ROOT / ".github/workflows/pvz-static-audit.yml").read_text(encoding="utf-8")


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


class BigGreenStarContractTests(unittest.TestCase):
    def test_big_green_star_uses_its_direct_collision_path_not_pult_blow_path(self):
        self.assertIn("protected override bool canBlow => false", STAR)
        init = method_body(STAR, "public void Init(")
        self.assertIn("BaseInit();", init)
        self.assertIn("protected override void UpdateThis()", STAR)
        self.assertIn("protected override void TriggerEnter(Collider2D collision)", STAR)

    def test_unused_pult_hit_callback_is_a_safe_noop_not_an_exception(self):
        hit_event = method_body(STAR, "protected override void HitEvent()")
        self.assertIn("no catapult-impact callback", hit_event)
        self.assertNotIn("NotImplementedException", hit_event)
        self.assertNotIn("NotImplementedException", STAR)
        self.assertIn("protected abstract void HitEvent();", BULLET_BASE)

    def test_regression_test_is_in_static_ci(self):
        self.assertIn('"Tools/test_big_green_star_contract.py"', WORKFLOW)
        self.assertIn("python Tools/test_big_green_star_contract.py", WORKFLOW)


if __name__ == "__main__":
    unittest.main()
