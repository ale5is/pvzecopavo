#!/usr/bin/env python3
"""Static source-contract checks for the Cornpult Butter/Kernal smoke fixture.

These checks validate the production projectile path and the maintained Unity
fixture's placement, damage, status, pooling and cleanup contracts. They do not
execute Unity or projectile physics.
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


class CornpultButterKernalContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.cornpult = source("Assets/Scripts/01_Gameplay/Plants/Cornpult.cs")
        cls.bullet_pult = source("Assets/Scripts/01_Gameplay/CombatEffects/BulletPult.cs")
        cls.butter = source("Assets/Scripts/01_Gameplay/CombatEffects/Butter.cs")
        cls.kernal = source("Assets/Scripts/01_Gameplay/Plants/Kernal.cs")
        cls.zombie_base = (
            source("Assets/Scripts/01_Gameplay/Zombies/ZombieBase.cs")
            + source("Assets/Scripts/01_Gameplay/Zombies/ZombieBase.StatusEffects.cs")
        )
        cls.smoke = source("Assets/Editor/GameplayPlacementCombatSmokeTest.cs")

    def test_cornpult_animation_event_reaches_the_production_butter_kernal_selector(self):
        event = method_body(self.cornpult, "public override void SpecialAnimEvent1(")
        create = method_body(self.cornpult, "private void CreateBullet(")
        self.assertIn("CreateBullet();", event)
        self.assertIn("SetAnimChange(12);", event)
        self.assertIn("if (ButterRenderer.enabled)", create)
        self.assertIn("PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Butter)", create)
        self.assertIn("component.Init(plantBase, zombieBase, base.transform.position + vector, GetAttackValue(),", create)
        self.assertIn("ButterRenderer.enabled = false;", create)
        self.assertIn("PoolManager.Instance.GetObj(GameManager.Instance.GameConf.Kernal)", create)
        self.assertIn("component2.Init(plantBase, zombieBase, base.transform.position + vector2, GetAttackValue() / 2,", create)

    def test_cornpult_base_damage_and_projectile_speeds_remain_40_and_20(self):
        self.assertIn("protected override int attackValue => 40;", self.cornpult)
        self.assertIn("protected override float Speed => 6f;", self.butter)
        self.assertIn("protected override float Speed => 6f;", self.kernal)
        self.assertIn("GetAttackValue() / 2", method_body(self.cornpult, "private void CreateBullet("))

    def test_butter_applies_the_four_second_zombie_status_and_kernal_does_not(self):
        butter_hit = method_body(self.butter, "protected override void HitEvent(")
        kernal_hit = method_body(self.kernal, "protected override void HitEvent(")
        zombie_butter = method_body(self.zombie_base, "public void Butter(bool isSyn = false)")
        self.assertIn("zombie.Butter();", butter_hit)
        self.assertNotIn("zombie.Butter", kernal_hit)
        self.assertIn("isButter = true;", zombie_butter)
        self.assertIn("DoFuncWait(() =>", zombie_butter)
        self.assertIn("}, 4f));", zombie_butter)
        self.assertIn("private void UnButter()", self.zombie_base)

    def test_bulletpult_uses_captured_final_damage_and_returns_to_its_prefab_pool(self):
        final_damage = method_body(self.bullet_pult, "protected int FinalDamage")
        update = method_body(self.bullet_pult, "private void Update(")
        destroy = method_body(self.bullet_pult, "private void Destroy(")
        self.assertIn("attackValue * (1f + windRate * 2f)", final_damage)
        self.assertIn("return (int)num;", final_damage)
        self.assertIn("targetzombie.Hurt(FinalDamage, Vector2.down);", update)
        self.assertIn("HitEvent(targetplant, targetzombie,", update)
        self.assertIn("Destroy();", update)
        self.assertIn("PoolManager.Instance.PushObj(Prefab, base.gameObject);", destroy)

    def test_projectile_stepper_is_explicitly_not_a_physics_trigger_simulation(self):
        stepper = method_body(self.smoke, "private static IEnumerator StepPultToImpact(")
        fixture = method_body(self.smoke, "private static IEnumerator VerifyCornpultButterAndKernal(")
        self.assertIn("Deterministically advance the production ballistic Update path.", stepper)
        self.assertIn("does not simulate Unity's Physics2D trigger scheduler/OnTriggerEnter2D.", stepper)
        self.assertIn("projectileStepper=direct-Update; physicsTriggerSimulation=False", fixture)

    def test_maintained_real_level_smoke_calls_cornpult_after_threepeater(self):
        smoke = method_body(
            self.smoke,
            "private static IEnumerator VerifyPlantPlacementAndProjectileCombat(",
        )
        threepeater = smoke.index("yield return VerifyThreePeaterThreeLaneVolley(firstMap, playerName);")
        cornpult = smoke.index(
            "yield return VerifyCornpultButterAndKernal(firstMap, target, playerName, fixtureSpawnedZombies);")
        self.assertLess(threepeater, cornpult,
                        "Cornpult must reserve a grid after the existing projectile fixtures have placed their plants.")

    def test_fixture_reserves_a_fresh_same_lane_plant_and_zombie_grid_pair(self):
        fixture = method_body(
            self.smoke,
            "private static IEnumerator VerifyCornpultButterAndKernal(",
        )
        for expected in (
            "PlantManager.Instance.GetNewPlant(PlantType.Cornpult)",
            "map.GridList",
            "PlantPlacementRules.CanPlaceOnGrid(cornPlant, plantGrid, false)",
            "spawnGrid.Point.y == plantGrid.Point.y",
            "spawnGrid.Position.x > plantGrid.Position.x + 2.5f",
            "spawnGrid.CanPlaceZombie",
            "plantGrid.CurrPlantBase == null",
            "SeedBank.Instance.CheckPlant(cornPlant, plantGrid, -2, playerName)",
            "SeedBank.Instance.PlantConfirm(cornPlant, plantGrid, -2, 0, playerName)",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, fixture)
        self.assertNotIn("plantGrid.isOccupied = true", fixture)
        self.assertNotRegex(fixture, r"plantGrid\.CurrPlantBase\s*=(?!=)")

    def test_fixture_isolates_a_real_zombie_and_registers_it_before_setup_assertions(self):
        fixture = method_body(
            self.smoke,
            "private static IEnumerator VerifyCornpultButterAndKernal(",
        )
        spawn = fixture.index("cornpultTarget = ZombieManager.Instance.UpdateZombie(")
        register = fixture.index("fixtureSpawnedZombies.Add(cornpultTarget)")
        first_assert = fixture.index("Assert.IsNotNull(cornpultTarget")
        self.assertLess(spawn, register)
        self.assertLess(register, first_assert)
        plant_acquire = fixture.index("cornPlant = PlantManager.Instance.GetNewPlant(PlantType.Cornpult)")
        for expected in (
            "Assert.IsNotNull(map,",
            "Assert.IsNotNull(map.GridList,",
            "Assert.IsNotNull(primaryTarget,",
            "Assert.IsNotNull(fixtureSpawnedZombies,",
            "Assert.IsNotNull(GameManager.Instance,",
            "Assert.IsNotNull(GameManager.Instance.GameConf,",
            "Assert.IsNotNull(MapManager.Instance,",
            "Assert.IsNotNull(ZombieManager.Instance,",
            "Assert.IsNotNull(PlantManager.Instance,",
            "Assert.IsNotNull(SeedBank.Instance,",
            "Assert.IsNotNull(PoolManager.Instance,",
            "Assert.IsNotNull(LVManager.Instance,",
            "Assert.IsNotNull(LVManager.Instance.RuntimeObjectsRoot,",
            "Assert.IsNotNull(ZombieManager.Instance.RuntimeObjectsRoot,",
            "Assert.IsNotNull(MapManager.Instance.mapList,",
            "Assert.IsTrue(MapManager.Instance.mapList.Contains(map),",
            "Assert.GreaterOrEqual(mapLines.Length, 3,",
            "Assert.IsTrue(map.GridList.Any(grid => grid != null),",
            "Assert.IsFalse(map.IsFacingLeft,",
            "Assert.AreSame(map, primaryTarget.CurrMap,",
            "Assert.AreSame(map, primaryTarget.GetCurrentMap(),",
            "Assert.IsTrue(primaryTarget.gameObject.activeInHierarchy && primaryTarget.Hp > 0 &&",
            "Assert.IsNotNull(primaryTarget.collider2d,",
            "Assert.IsTrue(primaryTarget.collider2d.enabled,",
            "Assert.IsFalse(primaryTarget.isHypno,",
            "Assert.IsTrue(mapLines.Contains(primaryTarget.CurrLine),",
            "ZombieType.NormalZombie",
            "cornpultTarget.CurrMap",
            "cornpultTarget.CurrLine",
            "cornpultTarget.collider2d.enabled",
            "sameLaneOriginalPositions",
            "sameLaneColliderStates",
            "sameLaneZombieStates",
            "new Vector3(-100f,",
            "cornpultTarget.State = ZombieState.Idel;",
            "hpField.SetValue(cornpultTarget, 1000);",
            "GetZombieByLineMinDisCanNoCollGet(",
            "GetMinDisPlant(",
            "cornPlant.IsFacingLeft, cornPlant.isHypno)",
            "cornPlant.IsFacingLeft, !cornPlant.isHypno)",
            "nearestPlant == null ||",
            "Vector2.Distance(candidate.PlantGrid.Position, nearestPlant.transform.position) >",
            "Vector2.Distance(candidate.PlantGrid.Position, candidate.SpawnGrid.Position)",
            "sameLaneZombie.transform.position = new Vector3(-100f,",
            "sameLaneZombie.GetCurrentMap();",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, fixture)
                if expected.startswith("Assert.IsNotNull(") or expected.startswith("Assert.IsTrue(MapManager.Instance.mapList") or expected.startswith("Assert.GreaterOrEqual(mapLines") or expected.startswith("Assert.IsTrue(map.GridList") or expected.startswith("Assert.AreSame(map, primaryTarget") or expected.startswith("Assert.IsFalse(primaryTarget"):
                    self.assertLess(fixture.index(expected), plant_acquire)
        self.assertNotIn("sameLaneZombie == primaryTarget", fixture)
        self.assertLess(fixture.index("sameLaneOriginalPositions[sameLaneZombie] ="),
                        fixture.index("sameLaneZombie.transform.position = new Vector3(-100f,"))
        self.assertLess(fixture.index("sameLaneZombie.transform.position = original.Value;"),
                        fixture.index("sameLaneZombie.GetCurrentMap();"))

    def test_fixture_forces_both_projectile_variants_and_checks_exact_damage_status_and_pool_reuse(self):
        fixture = method_body(
            self.smoke,
            "private static IEnumerator VerifyCornpultButterAndKernal(",
        )
        for expected in (
            "cornpult.ButterRenderer.enabled = true;",
            "cornpult.SpecialAnimEvent1();",
            "Resources.FindObjectsOfTypeAll<Butter>()",
            "targetzombie",
            "targetplant",
            "butterAttackValue",
            "Assert.AreEqual(40, butterAttackValue,",
            "butterFinalDamage",
            "yield return StepPultToImpact(butter, pultUpdate, cornpultTarget, hpBeforeButter);",
            "Assert.AreEqual(hpBeforeButter - butterFinalDamage, cornpultTarget.Hp,",
            "isButterField.GetValue(cornpultTarget)",
            "unButterMethod.Invoke(cornpultTarget, null);",
            "cornpult.ButterRenderer.enabled = false;",
            "Resources.FindObjectsOfTypeAll<Kernal>()",
            "spawnedButterInstances.AddRange(spawnedButters);",
            "spawnedKernalInstances.AddRange(spawnedKernals);",
            "kernalAttackValue",
            "Assert.AreEqual(20, kernalAttackValue,",
            "kernalFinalDamage",
            "yield return StepPultToImpact(kernal, pultUpdate, cornpultTarget, hpBeforeKernal);",
            "Assert.AreEqual(hpBeforeKernal - kernalFinalDamage, cornpultTarget.Hp,",
            "butterPool.Contains(butter.gameObject)",
            "kernalPool.Contains(kernal.gameObject)",
            "Assert.AreSame(butter.gameObject, butterReacquired,",
            "Assert.AreSame(kernal.gameObject, kernalReacquired,",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, fixture)
        for before, event in (
            ("butterBefore = new HashSet<Butter>", "cornpult.SpecialAnimEvent1();"),
            ("kernalBefore = new HashSet<Kernal>", "cornpult.SpecialAnimEvent1();"),
        ):
            self.assertLess(fixture.index(before), fixture.index(event, fixture.index(before)))
        self.assertLess(fixture.index("int hpBeforeButter = cornpultTarget.Hp;"),
                        fixture.index("yield return StepPultToImpact(butter"))
        self.assertLess(fixture.index("int hpBeforeKernal = cornpultTarget.Hp;"),
                        fixture.index("yield return StepPultToImpact(kernal"))
        self.assertLess(fixture.index("spawnedButterInstances.AddRange(spawnedButters);"),
                        fixture.index("Assert.IsFalse(cornpult.ButterRenderer.enabled,"))
        self.assertLess(fixture.index("spawnedKernalInstances.AddRange(spawnedKernals);"),
                        fixture.index("Assert.IsFalse(cornpult.ButterRenderer.enabled,", fixture.index(
                            "spawnedKernalInstances.AddRange(spawnedKernals);")))

    def test_fixture_finally_restores_lane_state_and_returns_target_plant_and_projectiles(self):
        fixture = method_body(
            self.smoke,
            "private static IEnumerator VerifyCornpultButterAndKernal(",
        )
        finally_block = fixture[fixture.rindex("finally"):]
        for expected in (
            "sameLaneOriginalPositions",
            "sameLaneColliderStates",
            "sameLaneZombieStates",
            "cornpultTarget.DirectDead(canDropItem: false, delay: 0f, synClient: true);",
            "cornPlant.Dead(synClient: true, deadRattle: false);",
            "PoolManager.Instance.PushObj(GameManager.Instance.GameConf.Cornpult, cornPlant.gameObject);",
            "butterPrefab",
            "kernalPrefab",
            "spawnedButterInstances",
            "spawnedKernalInstances",
            "PoolManager.Instance.PushObj",
            "Physics2D.SyncTransforms();",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, finally_block)
        self.assertNotIn("Resources.FindObjectsOfTypeAll<Butter>()", finally_block)
        self.assertNotIn("Resources.FindObjectsOfTypeAll<Kernal>()", finally_block)


if __name__ == "__main__":
    unittest.main(verbosity=2)
