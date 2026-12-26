#!/usr/bin/env python3
"""Static source-contract checks for the ThreePeater three-lane volley.

These checks verify the production producer, animation-event bridge, serialized
prefab/controller/clip wiring and the maintained Unity smoke fixture. They do
not execute Unity, animation events, projectile physics, damage or pooling.
"""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(text, signature):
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


class ThreePeaterThreeLaneVolleyContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.threepeater = source("Assets/Scripts/01_Gameplay/Plants/ThreePeater.cs")
        cls.plant_anim_event = source("Assets/Scripts/01_Gameplay/Plants/PlantAnimEvent.cs")
        cls.prefab = source("Assets/GameObject/ThreePeater.prefab")
        cls.prefab_meta = source("Assets/GameObject/ThreePeater.prefab.meta")
        cls.game_conf = source("Assets/Resources/GameConf.asset")
        cls.controller = source("Assets/AnimatorController/ThreePeater_Controller.controller")
        cls.shooting1 = source("Assets/AnimationClip/anim_shooting1.anim")
        cls.shooting2 = source("Assets/AnimationClip/anim_shooting2.anim")
        cls.shooting3 = source("Assets/AnimationClip/anim_shooting3.anim")
        cls.smoke = source("Assets/Editor/GameplayPlacementCombatSmokeTest.cs")

    def test_one_special_event_dispatches_the_single_three_shot_producer(self):
        callback = method_body(self.threepeater, "public override void SpecialAnimEvent1(")
        create = method_body(self.threepeater, "private void CreatePea(")
        self.assertIn("CreatePea();", callback)
        self.assertEqual(3, create.count("PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Pea)"))
        self.assertEqual(6, create.count("component.Init(GetAttackValue(),"),
                         "Each of the three lane initializations must cover both facing directions.")
        self.assertEqual(6, create.count("GetAttackValue()"))
        self.assertIn("base.currGrid.Point.y - 1", create)
        self.assertIn("base.currGrid.Point.y, Vector2.right", create)
        self.assertIn("base.currGrid.Point.y + 1", create)
        self.assertIn("StartVerticalMove(1.4f)", create)
        self.assertIn("StartVerticalMove(-1.1f)", create)
        self.assertIn("canAttack = false;", create)

    def test_prefab_and_gameconf_keep_the_real_threepeater_component_and_heads(self):
        self.assertIn("guid: c993f8d8120813d7225fcbf6dff7e2b6", self.prefab)
        self.assertIn("HeadRederer2:", self.prefab)
        self.assertIn("HeadRederer3:", self.prefab)
        self.assertIn("guid: 1d4c935792c8e1e4dbebc485af12739c", self.prefab_meta)
        self.assertIn("ThreePeater: {fileID: 1709254077376921, guid: 1d4c935792c8e1e4dbebc485af12739c, type: 2}", self.game_conf)

    def test_head_one_shooting_state_owns_the_only_special_event_clip(self):
        self.assertIn("m_Name: anim_shooting1", self.controller)
        self.assertIn("m_Motion: {fileID: 7400000, guid: 81eb5b5bec86ab045aa686a7e2361737, type: 2}", self.controller)
        self.assertIn("m_Events:\n  - time: 0.5\n    functionName: SpecialEvent1", self.shooting1)
        self.assertEqual(1, self.shooting1.count("functionName: SpecialEvent1"))
        self.assertIn("m_Events: []", self.shooting2)
        self.assertIn("m_Events: []", self.shooting3)

    def test_animation_event_bridge_reaches_the_parent_plant_once(self):
        event = method_body(self.plant_anim_event, "public void SpecialEvent1(")
        self.assertIn("if (!EventDisable)", event)
        self.assertIn("PlantBase target = ResolvePlant();", event)
        self.assertIn("target.SpecialAnimEvent1();", event)

    def test_maintained_unity_smoke_covers_three_lanes_damage_and_exact_pool_reuse(self):
        self.assertIn("yield return VerifyThreePeaterThreeLaneVolley(firstMap, playerName);", self.smoke)
        fixture = method_body(self.smoke, "private static IEnumerator VerifyThreePeaterThreeLaneVolley(")
        for expected in (
            "PlantType.ThreePeater",
            "targetLines = { plantGrid.Point.y - 1, plantGrid.Point.y, plantGrid.Point.y + 1 }",
            "eventReceiver.SpecialEvent1();",
            "Assert.AreEqual(3, volley.Length",
            "Assert.AreEqual(20, (int)finalDamage.GetValue(pea)",
            "peaTrigger.Invoke(pea, new object[] { target.collider2d });",
            "Assert.AreEqual(hpBefore - 20, target.Hp",
            "peaPool.Contains(pea.gameObject)",
            "expectedPooled.Remove(reacquiredObject)",
            "finally",
            "target.DirectDead(canDropItem: false, delay: 0f, synClient: true)",
            "plant.Dead(synClient: true, deadRattle: false)",
            "original.Key.GetCurrentMap();",
            "Physics2D.SyncTransforms();",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, fixture)
        self.assertLess(fixture.index("original.Key.transform.position = original.Value;"),
                        fixture.index("original.Key.GetCurrentMap();"))

    def test_real_level_smoke_waits_for_the_production_camera_and_intro_start_callback(self):
        smoke = method_body(
            self.smoke,
            "public IEnumerator RealLevelCanPlacePeashooterFirePeaDamageZombieAndReturnProjectileToPool(",
        )
        setup_time = smoke.index("LV.Instance.SetupTime = Vector2.zero;")
        start_run = smoke.index("levelManager.StartRunLv();")
        self.assertLess(setup_time, start_run,
                        "SetupTime must be prepared before the asynchronous production start sequence.")
        self.assertNotIn("levelManager.LVStartEFOver();", smoke,
                         "The smoke must not bypass the camera-back callback and LVStartEF animation event.")
        start_deadline = smoke.index("float startSequenceDeadline = Time.realtimeSinceStartup + 15f;")
        start_wait = smoke.index(
            "while (!levelManager.GameIsStart && Time.realtimeSinceStartup < startSequenceDeadline)",
        )
        started_assertion = smoke.index("Assert.IsTrue(levelManager.GameIsStart,")
        first_wave_wait = smoke.index("float waveDeadline = Time.realtimeSinceStartup + 12f;")
        self.assertLess(start_run, start_deadline)
        self.assertLess(start_deadline, start_wait)
        self.assertLess(start_wait, started_assertion)
        self.assertLess(started_assertion, first_wave_wait,
                        "Do not spawn test targets until the real start callback has completed.")

    def test_real_level_smoke_provisions_and_cleans_a_deterministic_second_lane_splash_zombie(self):
        combat = method_body(self.smoke, "private static IEnumerator VerifyPlantPlacementAndProjectileCombat(")
        for expected in (
            "bool hasSecondNormalZombie = existingZombies.Any(",
            "int supportLine = target.CurrLine < maxMapLine ? target.CurrLine + 1 : target.CurrLine - 1;",
            "ZombieManager.Instance.UpdateZombie(",
            "splashSupport.collider2d.enabled = false;",
            "existingZombies.Add(splashSupport);",
            "fixtureSpawnedZombies.Add(splashSupport);",
            "fixtureSpawnedZombie.DirectDead(canDropItem: false, delay: 0f, synClient: true);",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, combat)
        self.assertLess(combat.index("try"), combat.index("bool hasSecondNormalZombie"))
        self.assertLess(combat.index("fixtureSpawnedZombies.Add(splashSupport)"), combat.index(
            "Assert.IsNotNull(splashSupport"))
        self.assertLess(combat.index("try"), combat.index("finally"))
        self.assertLess(combat.index("finally"), combat.index(
            "fixtureSpawnedZombie.DirectDead(canDropItem: false, delay: 0f, synClient: true);"))
        self.assertIn("zombie.CurrLine != target.CurrLine", method_body(
            self.smoke, "private static void VerifyRepeaterAndSnowProjectileFamilies("))
        snow = method_body(self.smoke, "private static void VerifyRepeaterAndSnowProjectileFamilies(")
        melon = method_body(self.smoke, "private static IEnumerator VerifyMelonPultFamily(")
        self.assertIn("zombie.CurrLine != target.CurrLine", melon)
        self.assertLess(snow.index("fixtureSpawnedZombies.Add(aoeTarget)"), snow.index(
            "Assert.IsNotNull(aoeTarget"))
        self.assertIn("aoeTarget.DirectDead(canDropItem: false, delay: 0f, synClient: true);", snow)
        for fixture in (snow, melon):
            for expected in (
                "try",
                "finally",
                "aoeTarget.transform.position =",
                "aoeTarget.collider2d.enabled =",
                "Physics2D.SyncTransforms();",
            ):
                with self.subTest(fixture="snow/melon AOE cleanup", expected=expected):
                    self.assertIn(expected, fixture)

    def test_real_level_smoke_releases_peashooter_corridor_and_restores_its_event_animator(self):
        smoke = method_body(
            self.smoke,
            "private static IEnumerator VerifyPlantPlacementAndProjectileCombat(",
        )
        disable = smoke.index("eventAnimator.enabled = false;")
        restore = smoke.index("eventAnimator.enabled = eventAnimatorOriginalEnabled;", disable)
        release = smoke.index("selectedPlant.Dead(synClient: true, deadRattle: false);")
        snapshot = smoke.index("preexistingActivePlants = new HashSet<PlantBase>")
        cleanup = smoke.index("ReturnFixturePlantsToPool(firstMap, playerName, preexistingActivePlants);", release)
        threepeater = smoke.index("yield return VerifyThreePeaterThreeLaneVolley(firstMap, playerName);")
        self.assertLess(disable, restore)
        self.assertLess(restore, release)
        self.assertLess(snapshot, release)
        self.assertLess(release, cleanup)
        self.assertLess(cleanup, threepeater,
                        "All newly placed fixture plants must release their grids before reserving three projectile lanes.")
        self.assertIn("Assert.IsNull(placementGrid.CurrPlantBase", smoke)
        cleanup = smoke[smoke.rindex("finally"):]
        self.assertIn("eventAnimator.enabled = eventAnimatorOriginalEnabled;", cleanup)
        self.assertIn("PlantManager.Instance.PlantDeadRemove(selectedPlant);", cleanup)

    def test_real_level_smoke_returns_only_new_test_plants_and_restores_helper_animators(self):
        return_plants = method_body(self.smoke, "private static int ReturnFixturePlantsToPool(")
        disable_animator = method_body(self.smoke, "private static void DisableFixturePlantEventAnimator(")
        place_test_plant = method_body(self.smoke, "private static PlantBase PlaceTestPlant(")
        for expected in (
            "Resources.FindObjectsOfTypeAll<PlantBase>()",
            "plant.PlacePlayer",
            "preexistingActivePlants.Contains(plant)",
            "plant.CurrMap == map",
            "fixturePlant.Dead(synClient: true, deadRattle: false);",
            "Physics2D.SyncTransforms();",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, return_plants)
        self.assertLess(
            disable_animator.index("FixtureEventAnimatorStates.Add(eventAnimator, eventAnimator.enabled)"),
            disable_animator.index("eventAnimator.enabled = false;"),
        )
        self.assertIn("DisableFixturePlantEventAnimator(plant, type.ToString());", place_test_plant)
        self.assertIn("DisableFixturePlantEventAnimator(cabbagePlant, \"Cabbagepult\");", self.smoke)

    def test_gatling_fixture_recalculates_map_after_restoring_parked_zombies(self):
        fixture = method_body(self.smoke, "private static IEnumerator VerifyGatlingPeaSixShot(")
        finally_block = fixture[fixture.rindex("finally"):]
        self.assertIn("colliderState.Key.transform.position = originalPosition;", finally_block)
        self.assertIn("colliderState.Key.GetCurrentMap();", finally_block)
        self.assertLess(finally_block.index("colliderState.Key.transform.position = originalPosition;"),
                        finally_block.index("colliderState.Key.GetCurrentMap();"))

    def test_maintained_unity_smoke_waits_for_real_outer_pea_vertical_trajectories(self):
        fixture = method_body(self.smoke, "private static IEnumerator VerifyThreePeaterThreeLaneVolley(")
        upper_offset = fixture.index("plant.transform.position.y - 0.12f")
        trajectory = fixture.index("Assert.GreaterOrEqual(Time.timeScale, 0.1f")
        teleport = fixture.index("pea.transform.position = target.collider2d.bounds.center;")
        self.assertLess(upper_offset, trajectory)
        self.assertLess(trajectory, teleport)
        for expected in (
            "Pea lowerPea = volley[0];",
            "Pea upperPea = volley[2];",
            "float upperStartY = upperPea.transform.position.y;",
            "float middleStartY = middlePea.transform.position.y;",
            "float lowerStartY = lowerPea.transform.position.y;",
            "float trajectoryDeadline = trajectoryStartRealtime + 5f;",
            "while (!trajectoryComplete && Time.realtimeSinceStartup < trajectoryDeadline)",
            "corridorGrid.Position.x > candidate.PlantGrid.Position.x + 0.2f",
            "corridorGrid.Position.x <= lane.TargetGrid.Position.x",
            ".All(corridorGrid => corridorGrid.CurrPlantBase == null)",
            "plantableCenterGridCount",
            "placementFound",
            "occupiedPlants",
            "rowSummary",
            "bool[] originalTargetColliderStates = spawnedTargets",
            'string[] isolatedProjectileTags = { "Wall", "Obstacle", "Torchwood", "ZombieTorch" };',
            "Collider2D[] mapProjectileBlockers = map.GetComponentsInChildren<Collider2D>(true)",
            "bool[] originalMapProjectileBlockerStates = mapProjectileBlockers",
            "foreach (ZombieBase target in spawnedTargets)",
            "target.collider2d.enabled = false;",
            "foreach (Collider2D blocker in mapProjectileBlockers)",
            "blocker.enabled = false;",
            "float trajectoryStartRealtime = Time.realtimeSinceStartup;",
            "float trajectoryDeadline = trajectoryStartRealtime + 5f;",
            "while (!trajectoryComplete && Time.realtimeSinceStartup < trajectoryDeadline)",
            "yield return null;",
            "lowerPea.transform.position.y >= lowerStartY + 1.4f",
            "upperPea.transform.position.y <= upperStartY - 1.1f",
            "Assert.IsTrue(trajectoryComplete",
            "Time.realtimeSinceStartup - trajectoryStartRealtime",
            "Assert.AreEqual(middleStartY, middlePea.transform.position.y, 0.01f",
            "Assert.IsTrue(upperPea.gameObject.activeInHierarchy",
            "Assert.IsTrue(lowerPea.gameObject.activeInHierarchy",
            "Assert.IsFalse((bool)peaHit.GetValue(upperPea)",
            "Assert.IsFalse((bool)peaHit.GetValue(lowerPea)",
            "finally",
            "spawnedTargets[index].collider2d.enabled = originalTargetColliderStates[index];",
            "mapProjectileBlockers[index].enabled = originalMapProjectileBlockerStates[index];",
            "Physics2D.SyncTransforms();",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, fixture)
        self.assertLess(fixture.index("Assert.IsTrue(trajectoryComplete"), teleport)


if __name__ == "__main__":
    unittest.main()
