#!/usr/bin/env python3
"""Static source-contract guards for Cattail and its homing TrackBullet.

These tests inspect source structure only. They do not execute Unity, animation
events, projectile physics, target selection, or pool behavior at runtime.
"""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(text, signature):
    """Return one C# method body, ignoring braces inside comments/literals."""
    start = text.index(signature)
    opening = text.index("{", start + len(signature))
    depth = 0
    index = opening
    state = "code"
    while index < len(text):
        char = text[index]
        next_char = text[index + 1] if index + 1 < len(text) else ""

        if state == "line_comment":
            if char == "\n":
                state = "code"
        elif state == "block_comment":
            if char == "*" and next_char == "/":
                state = "code"
                index += 1
        elif state in ("string", "verbatim_string", "char"):
            if state == "verbatim_string":
                if char == '"' and next_char == '"':
                    index += 1
                elif char == '"':
                    state = "code"
            elif char == "\\":
                index += 1
            elif (state == "string" and char == '"') or (state == "char" and char == "'"):
                state = "code"
        else:
            if char == "/" and next_char == "/":
                state = "line_comment"
                index += 1
            elif char == "/" and next_char == "*":
                state = "block_comment"
                index += 1
            elif char == "@" and next_char == '"':
                state = "verbatim_string"
                index += 1
            elif char == '"':
                state = "string"
            elif char == "'":
                state = "char"
            elif char == "{":
                depth += 1
            elif char == "}":
                depth -= 1
                if depth == 0:
                    return text[opening:index + 1]

        index += 1

    raise AssertionError(f"Unclosed method body: {signature}")


class CattailTrackBulletContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.cattail = source("Assets/Scripts/01_Gameplay/Plants/Cattail.cs")
        cls.track_bullet = source("Assets/Scripts/01_Gameplay/CombatEffects/TrackBullet.cs")
        cls.plant_anim_event = source("Assets/Scripts/01_Gameplay/Plants/PlantAnimEvent.cs")
        cls.game_conf = source("Assets/Resources/GameConf.asset")
        cls.cattail_prefab = source("Assets/GameObject/Cattail.prefab")
        cls.cattail_prefab_meta = source("Assets/GameObject/Cattail.prefab.meta")
        cls.cattail_shooting_clip = source("Assets/AnimationClip/anim_shooting_12.anim")
        cls.track_bullet_prefab = source("Assets/GameObject/TrackBullet.prefab")
        cls.track_bullet_prefab_meta = source("Assets/GameObject/TrackBullet.prefab.meta")

    def test_cattail_animation_callback_dispatches_bullet_and_both_shot_phases(self):
        callback = method_body(self.cattail, "public override void SpecialAnimEvent1(")
        self.assertIn("CreateBullet();", callback)
        self.assertIn("if (HitNum == 0)", callback)
        self.assertIn("HitNum++;", callback)
        self.assertIn("SetAnimChange(0);", callback)
        self.assertIn("HitNum = 0;", callback)
        self.assertIn("SetAnimChange(12);", callback)

    def test_animation_event_bridge_forwards_both_special_event_slots(self):
        first = method_body(self.plant_anim_event, "public void SpecialEvent1(")
        second = method_body(self.plant_anim_event, "public void SpecialEvent2(")
        self.assertIn("target.SpecialAnimEvent1();", first)
        self.assertIn("target.SpecialAnimEvent2();", second)
        self.assertIn("if (!EventDisable)", first)
        self.assertIn("if (!EventDisable)", second)
        self.assertIn("guid: 2863bd2dfa6791edeebbeb7317290a92", self.cattail_prefab)
        self.assertIn("guid: c8efd57e2207af34d9c56ca194400df8", self.cattail_prefab)
        self.assertIn("guid: b6b5a625e266cd5a0abd36f4f0073177", self.cattail_prefab)
        self.assertIn("guid: cc5d0ebafa3a59b4da455b5d8f700d4c", self.cattail_prefab_meta)
        self.assertIn("functionName: SpecialEvent1", self.cattail_shooting_clip)

    def test_cattail_spawns_configured_trackbullet_with_attack_and_hypno_state(self):
        create = method_body(self.cattail, "private void CreateBullet(")
        self.assertIn("GameManager.Instance.GameConf.CattailBullet", create)
        self.assertIn("GetComponent<TrackBullet>()", create)
        self.assertIn("component.transform.SetParent(null);", create)
        self.assertIn("component.Init(base.transform.position + creatBulletOffsetPos, GetAttackValue(), isHypno);", create)
        self.assertIn("CattailBullet:", self.game_conf)
        self.assertIn("Cattail:", self.game_conf)
        self.assertIn("guid: 60950c770458d5841b385c80c34d2194", self.game_conf)
        self.assertIn("guid: 60950c770458d5841b385c80c34d2194", self.track_bullet_prefab_meta)
        self.assertIn("guid: cc5d0ebafa3a59b4da455b5d8f700d4c", self.game_conf)
        self.assertIn("m_Name: TrackBullet", self.track_bullet_prefab)
        self.assertIn("m_Script: {fileID: 11500000, guid: f93517e34bbabad813fb3288030b9914, type: 3}", self.track_bullet_prefab)
        self.assertIn("Bullet: {fileID: 4884547391421755}", self.track_bullet_prefab)

    def test_trackbullet_init_resets_reused_projectile_state(self):
        init = method_body(self.track_bullet, "public void Init(")
        for expected in (
            "percent = 0f;",
            "isHit = false;",
            "isHypno = isHyp;",
            "targetplant = null;",
            "targetzombie = null;",
            "this.attackValue = attackValue;",
            "startPos = pos;",
            "lastPos = pos - new Vector2(1f, 1f);",
            "base.transform.position = pos;",
            "Bullet.rotation = Quaternion.Euler(0f, 0f, 0f);",
            "MapManager.Instance.GetCurrMap(pos)",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, init)

    def test_trackbullet_update_invalidates_targets_then_reacquires_when_empty(self):
        update = method_body(self.track_bullet, "private void Update(")
        for expected in (
            "targetzombie.gameObject.activeSelf",
            "targetzombie.Hp <= 0",
            "targetzombie.collider2d.enabled",
            "targetzombie is BalloonZombie",
            "targetzombie = null;",
            "targetplant.gameObject.activeSelf",
            "targetplant.Hp <= 0f",
            "targetplant = null;",
            "if (targetzombie == null && targetplant == null)",
            "GetTargetZombie();",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, update)

    def test_trackbullet_update_follows_current_target_and_applies_damage_before_pool_return(self):
        update = method_body(self.track_bullet, "private void Update(")
        zombie_follow = update.rindex("lastTargetPos = targetzombie.transform.position;")
        plant_follow = update.rindex("lastTargetPos = targetplant.transform.position;")
        bezier = update.index("MyTool.Bezier(percent, startPos, midPos, lastTargetPos)")
        self.assertLess(zombie_follow, bezier)
        self.assertLess(plant_follow, bezier)
        self.assertIn("targetzombie.Hurt(attackValue, Vector2.zero);", update)
        self.assertIn("targetplant.Hurt(attackValue, Vector2.zero, null);", update)
        self.assertIn("if (percent >= 1f)", update)
        self.assertIn("Destroy();", update)
        self.assertIn("if (MapManager.Instance.GetCurrMap(base.transform.position) == null)", update)

        destroy = method_body(self.track_bullet, "private void Destroy(")
        self.assertIn("PoolManager.Instance.PushObj(GameManager.Instance.GameConf.CattailBullet, base.gameObject);", destroy)

    def test_trackbullet_target_selection_prefers_valid_zombies_then_falls_back_to_plants(self):
        select = method_body(self.track_bullet, "private void GetTargetZombie(")
        self.assertIn("ZombieManager.Instance.GetAllZombies(base.transform.position, isHypno)", select)
        self.assertIn("allZombies[i].Hp > 0", select)
        self.assertIn("allZombies[i].collider2d.enabled || allZombies[i] is BalloonZombie", select)
        self.assertIn("targetzombie = zombieBase;", select)
        zombie_return = select.index("if (!(targetzombie == null))")
        plant_lookup = select.index("MapManager.Instance.GetAllPlant(base.transform.position, !isHypno)")
        self.assertLess(zombie_return, plant_lookup)
        self.assertIn("targetplant = plantBase;", select)

    def test_trackbullet_target_selection_uses_nearest_or_farthest_x_for_both_factions(self):
        select = method_body(self.track_bullet, "private void GetTargetZombie(")
        hypno = select[select.index("if (isHypno)"):select.index("else", select.index("if (isHypno)"))]
        normal_start = select.index("else", select.index("if (isHypno)"))
        normal = select[normal_start:select.index("targetzombie = zombieBase;")]
        self.assertIn("float.MinValue", hypno)
        self.assertIn("position.x > num", hypno)
        self.assertIn("float.MaxValue", normal)
        self.assertIn("position.x < num2", normal)

        plant_start = select.index("if (isHypno)", select.index("MapManager.Instance.GetAllPlant"))
        plant_hypno = select[plant_start:select.index("else", plant_start)]
        plant_normal_start = select.index("else", plant_start)
        plant_normal = select[plant_normal_start:select.index("targetplant = plantBase;")]
        self.assertIn("float.MinValue", plant_hypno)
        self.assertIn("position.x > num3", plant_hypno)
        self.assertIn("float.MaxValue", plant_normal)
        self.assertIn("position.x < num4", plant_normal)
        self.assertIn("allPlant[k].Hp > 0f", plant_hypno)
        self.assertIn("allPlant[l].Hp > 0f", plant_normal)


if __name__ == "__main__":
    unittest.main()
