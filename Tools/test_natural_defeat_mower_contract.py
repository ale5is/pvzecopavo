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


class NaturalDefeatMowerContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.zombie = (
            read("Assets/Scripts/01_Gameplay/Zombies/ZombieBase.cs")
            + read("Assets/Scripts/01_Gameplay/Zombies/ZombieBase.Movement.cs")
        )
        cls.mower = read("Assets/Scripts/01_Gameplay/World/LawnMower.cs")
        cls.back_yard = read("Assets/Scripts/01_Gameplay/World/BackYard.cs")
        cls.level = (
            read("Assets/Scripts/01_Gameplay/World/LVManager.cs")
            + read("Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs")
            + read("Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs")
        )
        cls.over_panel = read("Assets/Scripts/05_UI/OverPanel.cs")

    def test_natural_defeat_uses_the_real_left_facing_walk_boundary(self):
        move = method_body(self.zombie, "private void Move()")
        self.assertIn("if (State != ZombieState.Walk)", move)
        self.assertIn("if (IsFacingLeft && base.transform.position.x < CurrMap.EndLine)", move)
        self.assertIn("if (!isHypno)", move)
        self.assertIn("!GameManager.Instance.isClient && !IsCriticalState", move)
        self.assertIn("if (LV.Instance.CurrLVType == LVType.IZombie)", move)
        self.assertIn("CleanerDead()", move)
        self.assertIn("LVManager.Instance.ZombieGameOver(base.transform.position)", move)

    def test_real_mower_trigger_filters_zombie_and_launches_only_eligible_same_row(self):
        trigger = method_body(self.mower, "private void OnTriggerEnter2D(Collider2D collision)")
        self.assertIn('collision.tag == "Zombie"', trigger)
        self.assertIn("collision.GetComponent<ZombieBase>()", trigger)
        self.assertIn("component.CurrLine == CurrGrid.Point.y", trigger)
        self.assertIn("!component.isHypno && !component.GetDead()", trigger)
        self.assertIn("!(component is BungiZombie)", trigger)
        self.assertIn("Launch(synClient: false)", trigger)

    def test_launched_mower_cleans_its_lane_and_idle_mower_waits_for_a_zombie(self):
        update = method_body(self.mower, "private void Update()")
        self.assertIn("ZombieManager.Instance.GetZombiesByLine(", update)
        self.assertIn("if (IsRun)", update)
        self.assertIn("zombiesByLine[i].CleanerDead()", update)
        self.assertIn("if (!IsRun)", update)
        self.assertIn("Launch(synClient: false)", update)

    def test_backyard_creates_one_mower_per_row_and_uses_pool_cleaner_only_for_water_rows(self):
        spawn = method_body(self.back_yard, "private void SpMower(bool HavePoolCleaner)")
        self.assertIn("j < MapGridNum.y", spawn)
        self.assertIn("GetFarestGrid(base.transform.position, getLeft: true, j)", spawn)
        self.assertIn("farestGrid.isWaterGrid & HavePoolCleaner", spawn)
        self.assertIn("GameConf.PoolCleaner", spawn)
        self.assertIn("lawnMower.Init(farestGrid, new Vector2(farestGrid.Position.x - 1.2f", spawn)

    def test_natural_defeat_pauses_gameplay_and_uses_real_over_panel_animation_callback(self):
        game_over = method_body(self.level, "public void ZombieGameOver(Vector2 overPos)")
        self.assertIn("MapManager.Instance.GameOverPause()", game_over)
        self.assertIn("PlantManager.Instance.GameOverPause()", game_over)
        self.assertIn("ZombieManager.Instance.GameOverPause()", game_over)
        self.assertIn("UIManager.Instance?.OverPanelPresentation?.Over()", game_over)

        animation = method_body(self.over_panel, "public void AnimtionOver()")
        self.assertIn("LVManager.Instance.OverPanelEvent()", animation)
        over_event = method_body(self.level, "public void OverPanelEvent()")
        self.assertIn("ReStartGame()", over_event)


if __name__ == "__main__":
    unittest.main()
