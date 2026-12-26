using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class GameManagerStartupPartialMigration
{
    private static readonly string[] StartupMethods =
    {
        "Start", "OnApplicationPause", "OnApplicationQuit", "InitializeStartup",
        "TryLoadSaveFile", "TryLoadLastSave", "TryLoadFirstAvailableSave",
        "PrepareEmptySaveState", "LoadStatsAndAchievements", "FirstLoadLvSeries"
    };

    public static void ValidateCurrentProject()
    {
        string corePath = Path.Combine(Application.dataPath, "Scripts/00_Core");
        string mainSource = File.ReadAllText(Path.Combine(corePath, "GameManager.cs"));
        string startupSource = File.ReadAllText(Path.Combine(corePath, "GameManager.Startup.cs"));

        Require(mainSource.Contains("public partial class GameManager : MonoBehaviour"),
            "GameManager must remain the single MonoBehaviour partial declaration.");
        Require(startupSource.Contains("public partial class GameManager"),
            "Startup routines must belong to the existing GameManager type.");

        for (int i = 0; i < StartupMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(StartupMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "GameManager.cs still declares startup method " + StartupMethods[i] + ".");
            Require(Regex.Matches(startupSource, declarationPattern).Count == 1,
                "GameManager.Startup.cs must contain exactly one " + StartupMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(GameManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);

        for (int i = 0; i < StartupMethods.Length; i++)
            Require(compiledMethods.Contains(StartupMethods[i]),
                "Compiled GameManager is missing startup method " + StartupMethods[i] + ".");

        Debug.Log("[GameManagerStartupPartialMigration] PASS: 10 startup/lifecycle methods remain on the same compiled GameManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
