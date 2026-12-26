using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class ZombieBaseCombatPartialMigration
{
    private static readonly string[] CombatMethods =
    {
        "AnimAttack", "GetAttack", "Attack", "Hurt", "BoomHurt", "BoomDeadEvent",
        "HammerHurt", "PlaceCharred", "CleanerDead", "DirectDead", "ReturnToPool",
        "Dead", "DeadWait", "DropEquip", "DropArm", "DropHead", "TangkleStopAction",
        "TangkleStopActionVirtual", "HandleBoomHurt", "HandleHurt", "AttackEvent",
        "HpReduceEvent", "DoorHpReduceEvent", "DeadStateGetStaticBuff"
    };

    public static void ValidateCurrentProject()
    {
        string zombiesPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Zombies");
        string mainSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.cs"));
        string combatSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.Combat.cs"));

        Require(mainSource.Contains("public abstract partial class ZombieBase : MonoBehaviour") &&
            combatSource.Contains("public abstract partial class ZombieBase"),
            "ZombieBase must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < CombatMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(CombatMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "ZombieBase.cs still declares combat method " + CombatMethods[i] + ".");
            Require(Regex.Matches(combatSource, declarationPattern).Count == 1,
                "ZombieBase.Combat.cs must contain exactly one " + CombatMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(ZombieBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);
        for (int i = 0; i < CombatMethods.Length; i++)
            Require(compiledMethods.Contains(CombatMethods[i]),
                "Compiled ZombieBase is missing combat method " + CombatMethods[i] + ".");

        Debug.Log("[ZombieBaseCombatPartialMigration] PASS: 24 combat/death methods remain on the same compiled ZombieBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
