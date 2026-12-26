using System;
using System.IO;
using UnityEngine;

public static class PlantBehaviorPolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Plants/PlantBase.cs"));
        string source = File.ReadAllText(path);
        Require(source.Contains("PlantBehaviorPolicy.CanProduce("),
            "PlantBase.NormalProduceCondition must delegate to PlantBehaviorPolicy.");
        Require(source.Contains("PlantBehaviorPolicy.ShouldBlockAttack("),
            "PlantBase.NormalDontAttackCondition must delegate to PlantBehaviorPolicy.");
        Require(source.Contains("PlantBehaviorPolicy.GetBulletSortOrder(animatorSorting.sortingOrder, line, FixedInfo.BulletSort)"),
            "PlantBase.GetBulletSortOrder must delegate to PlantBehaviorPolicy.");
        Require(source.Contains("PlantBehaviorPolicy.GetAttackValue(attackValue, customAttack)"),
            "PlantBase.GetAttackValue must delegate to PlantBehaviorPolicy.");

        for (int mask = 0; mask < 64; mask++)
        {
            bool sleeping = (mask & 1) != 0;
            bool iceTrap = (mask & 2) != 0;
            bool gameStarted = (mask & 4) != 0;
            bool isIZombie = (mask & 8) != 0;
            bool bootyAppeared = (mask & 16) != 0;
            bool lastStand = (mask & 32) != 0;
            bool expected = !sleeping && !iceTrap && gameStarted &&
                !isIZombie && !bootyAppeared && !lastStand;
            Require(PlantBehaviorPolicy.CanProduce(
                sleeping, iceTrap, gameStarted, isIZombie, bootyAppeared, lastStand) == expected,
                "Plant production condition changed for fixture mask " + mask + ".");
        }

        for (int mask = 0; mask < 16; mask++)
        {
            bool sleeping = (mask & 1) != 0;
            bool iceTrap = (mask & 2) != 0;
            bool hasGrid = (mask & 4) != 0;
            bool gameStarted = (mask & 8) != 0;
            bool expected = sleeping || iceTrap || !hasGrid || !gameStarted;
            Require(PlantBehaviorPolicy.ShouldBlockAttack(sleeping, iceTrap, hasGrid, gameStarted) == expected,
                "Plant attack-block condition changed for fixture mask " + mask + ".");
        }

        Require(PlantBehaviorPolicy.GetBulletSortOrder(399, 0, 7) == 207,
            "Bullet sorting must preserve integer division for positive order values.");
        Require(PlantBehaviorPolicy.GetBulletSortOrder(-1, 0, 7) == 7,
            "Bullet sorting must preserve C# truncation toward zero for negative order values.");
        Require(PlantBehaviorPolicy.GetAttackValue(3, 0.5f) == 1,
            "Attack value must preserve truncation after float multiplication.");
        Require(PlantBehaviorPolicy.GetAttackValue(-3, 0.5f) == -1,
            "Negative attack values must preserve truncation toward zero.");

        Debug.Log("[PlantBehaviorPolicyMigration] PASS: all production/attack predicates, bullet sorting and attack-value truncation fixtures.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
