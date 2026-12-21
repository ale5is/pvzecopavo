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


class BulletPultWorldGroundThresholdTests(unittest.TestCase):
    def test_init_uses_target_world_position_for_ground_threshold(self):
        source = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/BulletPult.cs").read_text(encoding="utf-8")
        body = method_body(source, "public void Init(")
        self.assertIn("lastTargetPos = targetplant.transform.position;", body)
        self.assertIn("lastTargetPos = targetzombie.transform.position;", body)
        self.assertIn("GroundY = lastTargetPos.y - 0.3f;", body)
        self.assertNotIn("GroundY = plant.currGrid.Position.y", body)
        self.assertNotIn("GroundY = zombie.CurrGrid.Position.y", body)

    def test_update_tracks_vertical_target_motion_in_world_space(self):
        source = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/BulletPult.cs").read_text(encoding="utf-8")
        body = method_body(source, "private void Update()")
        self.assertIn("lastTargetPos = targetzombie.transform.position;", body)
        self.assertIn("lastTargetPos = targetplant.transform.position;", body)
        self.assertIn("GroundY = lastTargetPos.y - 0.3f;", body)
        self.assertIn("base.transform.position.y < GroundY", body)


if __name__ == "__main__":
    unittest.main()
