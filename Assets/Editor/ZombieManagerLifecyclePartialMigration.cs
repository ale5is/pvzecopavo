using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class ZombieManagerLifecyclePartialMigration
{
    private static readonly string[] LifecycleMethods =
    {
        "ResetAllSpeedRate", "GameOverPause", "ClearAllZombie", "LvReset", "BigHurtAllZombie",
        "BigHurtMapZombie", "ZombieStartIdel", "CheckAllZombieDeadForLV", "AddAllZombieDeadAction",
        "RemoveAllZombieDeadAction", "Yell", "DoYell"
    };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/00_Core");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "ZombieManager.cs"));
        string lifecycleSource = File.ReadAllText(Path.Combine(worldPath, "ZombieManager.Lifecycle.cs"));

        Require(mainSource.Contains("public partial class ZombieManager : MonoBehaviour") &&
            lifecycleSource.Contains("public partial class ZombieManager"),
            "ZombieManager must remain the same MonoBehaviour across its partial source files.");

        MethodInfo[] methods = typeof(ZombieManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < LifecycleMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(LifecycleMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "ZombieManager.cs still declares lifecycle method " + LifecycleMethods[i] + ".");
            Require(Regex.Matches(lifecycleSource, pattern).Count == 1,
                "ZombieManager.Lifecycle.cs must contain exactly one " + LifecycleMethods[i] + " declaration.");

            int compiledCount = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == LifecycleMethods[i])
                    compiledCount++;
            Require(compiledCount == 1,
                "Compiled ZombieManager must expose exactly one " + LifecycleMethods[i] + " declaration.");
        }

        Require(mainSource.Contains("private void Start()") && mainSource.Contains("Yell();") &&
            mainSource.Contains("private void OnDestroy()"),
            "ZombieManager Unity lifecycle entry points must remain on the original component.");

        Debug.Log("[ZombieManagerLifecyclePartialMigration] PASS: 12 lifecycle/death-event methods remain on the same compiled ZombieManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
