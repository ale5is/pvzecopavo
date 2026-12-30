using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class LVManagerGameOverPartialMigration
{
    private static readonly string[] GameOverMethods =
    {
        "ZombieGameOver", "GameOver2", "PvPGameOver", "OverPanelEvent", "GameWin"
    };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.cs"));
        string gameOverSource = File.ReadAllText(Path.Combine(worldPath, "LVManager.GameOver.cs"));

        Require(mainSource.Contains("public partial class LVManager : MonoBehaviour") &&
            gameOverSource.Contains("public partial class LVManager"),
            "LVManager must remain the same MonoBehaviour split across partial source files.");

        for (int i = 0; i < GameOverMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(GameOverMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "LVManager.cs still declares game-over method " + GameOverMethods[i] + ".");
            Require(Regex.Matches(gameOverSource, declarationPattern).Count == 1,
                "LVManager.GameOver.cs must contain exactly one " + GameOverMethods[i] + " declaration.");
        }

        MethodInfo[] methods = typeof(LVManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < GameOverMethods.Length; i++)
        {
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == GameOverMethods[i])
                    found++;
            Require(found == 1,
                "Compiled LVManager must expose exactly one " + GameOverMethods[i] + " declaration.");
        }

        Debug.Log("[LVManagerGameOverPartialMigration] PASS: five game-over methods remain on the same compiled LVManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
