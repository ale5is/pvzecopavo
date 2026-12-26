using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class ZombieBaseMovementPartialMigration
{
    private static readonly string[] MovementMethods =
    {
        "ContainLine", "ResetMoveTarget", "Move", "EatEnterCheck", "EatOutCheck",
        "MoveInWater", "DirctInWater", "DirctOutWater", "MoveOutWater", "UpLadder",
        "ChangeLine", "MovetoLine", "TeleportTo"
    };

    public static void ValidateCurrentProject()
    {
        string zombiesPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Zombies");
        string mainSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.cs"));
        string movementSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.Movement.cs"));

        Require(mainSource.Contains("public abstract partial class ZombieBase : MonoBehaviour") &&
            movementSource.Contains("public abstract partial class ZombieBase"),
            "ZombieBase must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < MovementMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(MovementMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "ZombieBase.cs still declares movement method " + MovementMethods[i] + ".");
            Require(Regex.Matches(movementSource, declarationPattern).Count == 1,
                "ZombieBase.Movement.cs must contain exactly one " + MovementMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(ZombieBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);
        for (int i = 0; i < MovementMethods.Length; i++)
            Require(compiledMethods.Contains(MovementMethods[i]),
                "Compiled ZombieBase is missing movement method " + MovementMethods[i] + ".");

        Debug.Log("[ZombieBaseMovementPartialMigration] PASS: 13 movement methods remain on the same compiled ZombieBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
