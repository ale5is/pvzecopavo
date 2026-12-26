using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class GameManagerProgressPartialMigration
{
    private static readonly string[] ProgressMethods =
    {
        "AddNewPlant", "GetLvSave", "LoadLvInfo", "TryGetSelectedSeriesCounts", "SaveLvInfo"
    };

    public static void ValidateCurrentProject()
    {
        string corePath = Path.Combine(Application.dataPath, "Scripts/00_Core");
        string mainSource = File.ReadAllText(Path.Combine(corePath, "GameManager.cs"));
        string progressSource = File.ReadAllText(Path.Combine(corePath, "GameManager.Progress.cs"));

        Require(mainSource.Contains("public partial class GameManager : MonoBehaviour") &&
            progressSource.Contains("public partial class GameManager"),
            "GameManager must remain the same MonoBehaviour split across partial source files.");

        for (int i = 0; i < ProgressMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(ProgressMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "GameManager.cs still declares progression method " + ProgressMethods[i] + ".");
            Require(Regex.Matches(progressSource, declarationPattern).Count == 1,
                "GameManager.Progress.cs must contain exactly one " + ProgressMethods[i] + " declaration.");
        }

        MethodInfo[] methods = typeof(GameManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < ProgressMethods.Length; i++)
        {
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == ProgressMethods[i])
                    found++;
            Require(found == 1,
                "Compiled GameManager must expose exactly one " + ProgressMethods[i] + " declaration.");
        }

        Debug.Log("[GameManagerProgressPartialMigration] PASS: five progression facades remain on the same compiled GameManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
