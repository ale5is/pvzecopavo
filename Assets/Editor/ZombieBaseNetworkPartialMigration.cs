using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class ZombieBaseNetworkPartialMigration
{
    private static readonly string[] NetworkMethods =
    {
        "ServerSendSyn", "OnlineSyn", "OnlineSynZombie", "CustomHp", "CustomSpeed", "CustomAttack"
    };

    public static void ValidateCurrentProject()
    {
        string zombiesPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Zombies");
        string mainSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.cs"));
        string networkSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.Network.cs"));

        Require(mainSource.Contains("public abstract partial class ZombieBase : MonoBehaviour") &&
            networkSource.Contains("public abstract partial class ZombieBase"),
            "ZombieBase must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < NetworkMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(NetworkMethods[i]) + @"\s*\(";
            int expected = NetworkMethods[i] == "ServerSendSyn" ? 2 : 1;
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "ZombieBase.cs still declares network method " + NetworkMethods[i] + ".");
            Require(Regex.Matches(networkSource, declarationPattern).Count == expected,
                "ZombieBase.Network.cs must contain exactly " + expected + " " + NetworkMethods[i] + " declarations.");
        }

        MethodInfo[] methods = typeof(ZombieBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < NetworkMethods.Length; i++)
        {
            int expected = NetworkMethods[i] == "ServerSendSyn" ? 2 : 1;
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == NetworkMethods[i])
                    found++;
            Require(found == expected,
                "Compiled ZombieBase has " + found + " " + NetworkMethods[i] + " overloads; expected " + expected + ".");
        }

        Debug.Log("[ZombieBaseNetworkPartialMigration] PASS: 7 sync/custom-state declarations remain on the same compiled ZombieBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
