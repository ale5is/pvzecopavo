using System;
using System.IO;
using UnityEngine;

public static class PlantDamagePolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string plantsPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Plants");
        string plantSource = File.ReadAllText(Path.Combine(plantsPath, "PlantBase.cs")) +
            File.ReadAllText(Path.Combine(plantsPath, "PlantBase.Combat.cs"));
        string handleHurt = ExtractMethod(plantSource, "protected virtual float HandleHurt(float hurt, bool isFlat)");
        string hurt = ExtractMethod(plantSource, "public void Hurt(float hurtValue, Vector2 dirction, ZombieBase zombie, bool isFlat = false)");

        Require(handleHurt.Contains("PlantDamagePolicy.ApplyEnvironmentalModifiers(") &&
            handleHurt.Contains("hurt, isSleeping, isIcetrap, hasUncoveredGrid, hailScale"),
            "Base HandleHurt must delegate only the environmental multiplier arithmetic.");
        Require(Count(hurt, "PlantDamagePolicy.ScaleDizzyDamage(hurtValue)") == 1 &&
            hurt.IndexOf("HandleHurt(hurtValue, isFlat)", StringComparison.Ordinal) <
            hurt.IndexOf("PlantDamagePolicy.ScaleDizzyDamage(hurtValue)", StringComparison.Ordinal) &&
            hurt.IndexOf("PlantDamagePolicy.ScaleDizzyDamage(hurtValue)", StringComparison.Ordinal) <
            hurt.IndexOf("Hp -= hurtValue", StringComparison.Ordinal),
            "Dizzy scaling must remain after virtual HandleHurt and before HP subtraction.");

        string[] derivedPlants = { "Pumpkin.cs", "SpikeRock.cs", "Tallnut.cs", "WallNut.cs" };
        for (int i = 0; i < derivedPlants.Length; i++)
        {
            string source = File.ReadAllText(Path.Combine(plantsPath, derivedPlants[i]));
            Require(source.Contains("override float HandleHurt("),
                derivedPlants[i] + " must retain its specialized virtual damage override.");
        }

        Require(Mathf.Approximately(PlantDamagePolicy.ApplyEnvironmentalModifiers(10f, false, false, false, 0), 10f),
            "Unmodified damage must remain unchanged.");
        Require(Mathf.Approximately(PlantDamagePolicy.ApplyEnvironmentalModifiers(10f, true, false, false, 0), 20f) &&
            Mathf.Approximately(PlantDamagePolicy.ApplyEnvironmentalModifiers(10f, false, true, false, 0), 20f) &&
            Mathf.Approximately(PlantDamagePolicy.ApplyEnvironmentalModifiers(10f, true, true, false, 0), 30f),
            "Sleeping and ice-trap damage modifiers must remain additive.");
        Require(Mathf.Approximately(PlantDamagePolicy.ApplyEnvironmentalModifiers(10f, false, false, true, 5), 20f) &&
            Mathf.Approximately(PlantDamagePolicy.ApplyEnvironmentalModifiers(10f, true, true, true, 5), 40f),
            "Uncovered-grid hail damage must remain additive to sleeping/ice-trap modifiers.");
        Require(PlantDamagePolicy.ScaleDizzyDamage(5f) == 7f &&
            PlantDamagePolicy.ScaleDizzyDamage(-5f) == -7f,
            "Dizzy damage must preserve the original integer cast toward zero.");

        Debug.Log("[PlantDamagePolicyMigration] PASS: environmental multipliers, dizzy truncation and derived overrides.");
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Require(start >= 0, "Missing method: " + signature);
        int open = source.IndexOf('{', start);
        int depth = 0;
        for (int i = open; i < source.Length; i++)
        {
            if (source[i] == '{') depth++;
            else if (source[i] == '}' && --depth == 0) return source.Substring(start, i - start + 1);
        }
        throw new InvalidOperationException("Unclosed method: " + signature);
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
