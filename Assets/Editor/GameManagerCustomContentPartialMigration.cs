using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class GameManagerCustomContentPartialMigration
{
    private static readonly string[] ContentMethods =
    {
        "GetCustomContentPath", "SaveCustomMapFile", "SaveCustomLevelFile", "DeleteManagedCustomContentFile",
        "GetCustomMapReference", "TryGetCustomMapReference", "DeleteCustomMapFile", "DeleteCustomLevelFile",
        "LoadCustomMapFile", "CreateNewCustomMap", "LoadCustomLevelFile", "LoadCustomLevelFileInternal",
        "CreateNewCustomLv"
    };

    public static void ValidateCurrentProject()
    {
        string corePath = Path.Combine(Application.dataPath, "Scripts/00_Core");
        string mainSource = File.ReadAllText(Path.Combine(corePath, "GameManager.cs"));
        string contentSource = File.ReadAllText(Path.Combine(corePath, "GameManager.CustomContent.cs"));

        Require(mainSource.Contains("public partial class GameManager : MonoBehaviour") &&
            contentSource.Contains("public partial class GameManager"),
            "GameManager must remain the same MonoBehaviour split across partial source files.");

        for (int i = 0; i < ContentMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(ContentMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "GameManager.cs still declares custom-content method " + ContentMethods[i] + ".");
            int expected = ContentMethods[i] == "DeleteCustomMapFile" ||
                ContentMethods[i] == "LoadCustomMapFile" ||
                ContentMethods[i] == "LoadCustomLevelFileInternal" ? 2 : 1;
            Require(Regex.Matches(contentSource, declarationPattern).Count == expected,
                "GameManager.CustomContent.cs must contain exactly " + expected + " " + ContentMethods[i] + " declarations.");
        }

        MethodInfo[] methods = typeof(GameManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < ContentMethods.Length; i++)
        {
            int expected = ContentMethods[i] == "DeleteCustomMapFile" ||
                ContentMethods[i] == "LoadCustomMapFile" ||
                ContentMethods[i] == "LoadCustomLevelFileInternal" ? 2 : 1;
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == ContentMethods[i])
                    found++;
            Require(found == expected,
                "Compiled GameManager has " + found + " " + ContentMethods[i] + " overloads; expected " + expected + ".");
        }

        Debug.Log("[GameManagerCustomContentPartialMigration] PASS: 16 custom-content declarations remain on the same compiled GameManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
