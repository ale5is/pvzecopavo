using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class LVManagerLifecyclePartialMigration
{
    private static readonly string[] LifecycleMethods =
    {
        "QuitBattleGame", "ReStartGame", "StopLevelCoroutines", "ResetScence", "ClearRuntimeObjects", "ResetLv"
    };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.cs"));
        string lifecycleSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.Lifecycle.cs"));

        Require(mainSource.Contains("public partial class LVManager : MonoBehaviour") &&
            lifecycleSource.Contains("public partial class LVManager"),
            "LVManager must remain the same MonoBehaviour split across partial source files.");

        for (int i = 0; i < LifecycleMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(LifecycleMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "LVManager.cs still declares lifecycle method " + LifecycleMethods[i] + ".");
            Require(Regex.Matches(lifecycleSource, declarationPattern).Count == 1,
                "LVManager.Lifecycle.cs must contain exactly one " + LifecycleMethods[i] + " declaration.");
        }

        MethodInfo[] methods = typeof(LVManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < LifecycleMethods.Length; i++)
        {
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == LifecycleMethods[i])
                    found++;
            Require(found == 1,
                "Compiled LVManager must expose exactly one " + LifecycleMethods[i] + " declaration.");
        }

        Debug.Log("[LVManagerLifecyclePartialMigration] PASS: six reset/restart lifecycle methods remain on the same compiled LVManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
