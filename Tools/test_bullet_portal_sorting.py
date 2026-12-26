import pathlib
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[1]


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening + 1:index]
    raise AssertionError(f"Unclosed method body: {signature}")


class BulletPortalSortingTests(unittest.TestCase):
    def test_portal_transfer_updates_destination_line_sorting(self):
        bullet_base = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/BulletBase.cs").read_text(encoding="utf-8")
        self.assertGreaterEqual(bullet_base.count("SetSortingOrder(CurrLine * 200 + 199);"), 3)

    def test_star_projectiles_apply_portal_sorting_to_their_rendered_sprite(self):
        cases = {
            "BigGreenStar.cs": "Bullet.GetComponent<SpriteRenderer>().sortingOrder = sorting;",
            "GreenStar.cs": "Bullet.sortingOrder = sorting;",
            "Star.cs": "Bullet.sortingOrder = sorting;",
        }
        for filename, assignment in cases.items():
            with self.subTest(projectile=filename):
                source = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects" / filename).read_text(encoding="utf-8")
                body = method_body(source, "protected override void SetSortingOrder(int sorting)")
                self.assertIn(assignment, body)


if __name__ == "__main__":
    unittest.main()
