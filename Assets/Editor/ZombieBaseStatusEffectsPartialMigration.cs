using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class ZombieBaseStatusEffectsPartialMigration
{
    private static readonly string[] StatusMethods =
    {
        "Hypno", "RatThis", "hypZombie", "Frozen", "UnFrozen", "UnFrozenOne", "Ice",
        "UnIce", "Butter", "UnButter", "Yuck", "Dizzy", "DeDizzy", "UnDizzy",
        "DoFuncWait", "GameOverFakeDeath"
    };

    public static void ValidateCurrentProject()
    {
        string zombiesPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Zombies");
        string mainSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.cs"));
        string statusSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.StatusEffects.cs"));

        Require(mainSource.Contains("public abstract partial class ZombieBase : MonoBehaviour") &&
            statusSource.Contains("public abstract partial class ZombieBase"),
            "ZombieBase must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < StatusMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(StatusMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "ZombieBase.cs still declares status method " + StatusMethods[i] + ".");
            Require(Regex.Matches(statusSource, declarationPattern).Count == 1,
                "ZombieBase.StatusEffects.cs must contain exactly one " + StatusMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(ZombieBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);
        for (int i = 0; i < StatusMethods.Length; i++)
            Require(compiledMethods.Contains(StatusMethods[i]),
                "Compiled ZombieBase is missing status method " + StatusMethods[i] + ".");

        Debug.Log("[ZombieBaseStatusEffectsPartialMigration] PASS: 16 status methods remain on the same compiled ZombieBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
