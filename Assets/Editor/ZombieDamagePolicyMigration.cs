using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ZombieDamagePolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string zombiePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Zombies/ZombieBase.cs"));
        string zombieCombatPath = Path.Combine(Path.GetDirectoryName(zombiePath), "ZombieBase.Combat.cs");
        string zombieSource = File.ReadAllText(zombiePath) + File.ReadAllText(zombieCombatPath);

        Require(zombieSource.Contains("ZombieDamagePolicy.CalculateAttack(attackValue, customAttack)"),
            "ZombieBase.GetAttack must delegate to the pure damage policy.");
        Require(Count(zombieSource, "ZombieDamagePolicy.ScaleDizzyDamage(attackValue)") == 2,
            "Normal and boom damage must preserve both dizzy scaling callsites.");
        Require(Count(zombieSource, "ZombieDamagePolicy.ApplyArmorAbsorption(") == 2,
            "Normal and hammer damage must share the original armor absorption arithmetic.");
        Require(Count(zombieSource, "ZombieDamagePolicy.CalculateHammerDamage(") == 2,
            "Hammer damage must use the same threshold policy for door and body HP.");
        Require(!zombieSource.Contains("for (int i = 0; i < HammerDoorHpState.Count") &&
            !zombieSource.Contains("for (int j = 0; j < HammerHpState.Count"),
            "Hammer threshold arithmetic must have a single owner.");

        Require(ZombieDamagePolicy.CalculateAttack(7.5f, 2f) == 15 &&
            ZombieDamagePolicy.CalculateAttack(7f, 0.5f) == 3,
            "Attack scaling must retain C# truncation toward zero.");
        Require(ZombieDamagePolicy.ScaleDizzyDamage(5) == 7 &&
            ZombieDamagePolicy.ScaleDizzyDamage(-5) == -7,
            "Dizzy scaling must retain the original float multiplication and integer cast.");

        Require(ZombieDamagePolicy.ApplyArmorAbsorption(12, 5, out int armorDamage) == 7 && armorDamage == 5,
            "Armor must absorb its configured amount when incoming damage exceeds it.");
        Require(ZombieDamagePolicy.ApplyArmorAbsorption(3, 5, out armorDamage) == 0 && armorDamage == 3,
            "Armor must absorb only the incoming amount when damage is smaller.");
        Require(ZombieDamagePolicy.ApplyArmorAbsorption(-2, 5, out armorDamage) == 0 && armorDamage == -2,
            "Armor arithmetic must preserve legacy negative-input behavior after subclass hooks.");

        List<int> thresholds = new List<int> { 1000, 700, 300 };
        Require(ZombieDamagePolicy.CalculateHammerDamage(900, thresholds) == 300 &&
            ZombieDamagePolicy.CalculateHammerDamage(500, thresholds) == 400 &&
            ZombieDamagePolicy.CalculateHammerDamage(200, thresholds) == 300,
            "Hammer damage must retain the original threshold iteration and interval arithmetic.");
        Require(ZombieDamagePolicy.CalculateHammerDamage(1001, thresholds) == 500 &&
            ZombieDamagePolicy.CalculateHammerDamage(100, new List<int>()) == 500,
            "Hammer damage must retain the legacy 500 fallback for unmatched/empty thresholds.");

        Debug.Log("[ZombieDamagePolicyMigration] PASS: attack/dizzy truncation, armor absorption and hammer threshold fixtures.");
    }

    private static int Count(string source, string marker)
    {
        return source.Split(new[] { marker }, StringSplitOptions.None).Length - 1;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
