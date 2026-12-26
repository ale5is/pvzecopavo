using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class PlantBaseStatusEffectsPartialMigration
{
    private static readonly string[] StatusMethods =
    {
        "Hypno", "RatThis", "hypPlant", "UnFrozen", "UnFrozenOne", "Ice", "UnIce",
        "UnIceTimer", "ClearIce", "Butter", "UnButter", "DoFuncWait", "Dizzy",
        "DeDizzy", "UnDizzy", "GoAwake", "GoSleep", "GameOverFakeDeath",
        "OnIceEvent", "GoAwakeSpecial", "GoSleepSpecial", "GameOverSpecial"
    };

    public static void ValidateCurrentProject()
    {
        string plantsPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Plants");
        string mainSource = File.ReadAllText(Path.Combine(plantsPath, "PlantBase.cs"));
        string statusSource = File.ReadAllText(Path.Combine(plantsPath, "PlantBase.StatusEffects.cs"));

        Require(mainSource.Contains("public abstract partial class PlantBase : MonoBehaviour") &&
            statusSource.Contains("public abstract partial class PlantBase"),
            "PlantBase must remain one MonoBehaviour split across partial source files.");
        Require(Regex.IsMatch(mainSource, @"(?m)^\s*public\s+void\s+Frozen\s*\(") &&
            !Regex.IsMatch(statusSource, @"(?m)^\s*public\s+void\s+Frozen\s*\("),
            "Frozen evolution must remain in the main file for its result-aware placement contract.");

        for (int i = 0; i < StatusMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(StatusMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "PlantBase.cs still declares status method " + StatusMethods[i] + ".");
            Require(Regex.Matches(statusSource, declarationPattern).Count == 1,
                "PlantBase.StatusEffects.cs must contain exactly one " + StatusMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(PlantBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);
        for (int i = 0; i < StatusMethods.Length; i++)
            Require(compiledMethods.Contains(StatusMethods[i]),
                "Compiled PlantBase is missing status method " + StatusMethods[i] + ".");

        Debug.Log("[PlantBaseStatusEffectsPartialMigration] PASS: 22 status methods remain on the same compiled PlantBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
