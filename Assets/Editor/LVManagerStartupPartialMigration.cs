using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class LVManagerStartupPartialMigration
{
    private static readonly string[] StartupMethods =
    {
        "StartGame", "StartGameRoutine", "TryFinalizeLevelStart", "WaitForBattleUI", "StartLv",
        "StartPendingLevelActions", "FailLevelStart", "LoadBattlePlayerList", "CalculatePvPCardNumbers",
        "CalculateNormalCardNumbers", "CreateLoadLVBag", "PlayChooseCardBgAudio", "PLayChooseCard", "LoadFixedCard",
        "SetChoosers", "StartRunLv", "LVStartCameraAction", "LVStartCameraBackAction", "LVStartEFOver",
        "AddLVStartActionListenr"
    };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.cs"));
        string startupSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.Startup.cs"));

        Require(mainSource.Contains("public partial class LVManager : MonoBehaviour") &&
            startupSource.Contains("public partial class LVManager"),
            "LVManager must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < StartupMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(StartupMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "LVManager.cs still declares startup method " + StartupMethods[i] + ".");
            Require(Regex.Matches(startupSource, declarationPattern).Count == 1,
                "LVManager.Startup.cs must contain exactly one " + StartupMethods[i] + " declaration.");
        }

        MethodInfo[] methods = typeof(LVManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < StartupMethods.Length; i++)
        {
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == StartupMethods[i])
                    found++;
            Require(found == 1,
                "Compiled LVManager must expose exactly one startup method " + StartupMethods[i] + ".");
        }

        Debug.Log("[LVManagerStartupPartialMigration] PASS: 20 level-startup and transition methods remain on the same compiled LVManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
