using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class LVManagerWavesPartialMigration
{
    private static readonly string[] WaveMethods =
    {
        "OnAllZombieDeadAction", "StartLastStand", "startRunLV", "RunLv",
        "AutoStartNextWave", "OnZombieDeadEvent", "CheckNextWaveBtn",
        "NextWaveBtnEvent", "AutoNextWave", "AllTime", "WaitTimeDo",
        "ZombieNumChange", "SumWeight", "SettleLv", "GoNextSubLv",
        "GoNextSubLvRoutine", "SkipRest", "ClientShowBigWave", "RestZombie", "NextWave"
    };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.cs"));
        string partialSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.Waves.cs"));

        Require(mainSource.Contains("public partial class LVManager : MonoBehaviour"),
            "LVManager must remain the single MonoBehaviour partial declaration.");
        Require(partialSource.Contains("public partial class LVManager"),
            "Wave routines must belong to the same LVManager type.");

        for (int i = 0; i < WaveMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(WaveMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource,
                    @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                    Regex.Escape(WaveMethods[i]) + @"\s*\("),
                "LVManager.cs still declares wave method " + WaveMethods[i] + ".");
            Require(Regex.Matches(partialSource, declarationPattern).Count == 1,
                "LVManager.Waves.cs must contain exactly one " + WaveMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(LVManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);

        for (int i = 0; i < WaveMethods.Length; i++)
            Require(compiledMethods.Contains(WaveMethods[i]),
                "Compiled LVManager is missing wave method " + WaveMethods[i] + ".");

        Debug.Log("[LVManagerWavesPartialMigration] PASS: 20 wave lifecycle methods remain on the same compiled LVManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
