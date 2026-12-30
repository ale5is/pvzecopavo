using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class LVLevelPartialMigration
{
    private static readonly string[] PartialFiles =
    {
        "LVLevels_10.cs",
        "LVLevels_11.cs",
        "LVLevels_12.cs",
        "LVLevels_20.cs"
    };

    private static readonly int[] ExpectedCounts = { 55, 35, 10, 25 };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "LV.cs"));
        Require(!Regex.IsMatch(mainSource, @"(?m)^\s*private\s+void\s+LV\d+\s*\("),
            "LV.cs still contains numbered level-definition methods.");

        int total = 0;
        for (int i = 0; i < PartialFiles.Length; i++)
        {
            string source = File.ReadAllText(Path.Combine(worldPath, PartialFiles[i]));
            MatchCollection matches = Regex.Matches(source, @"(?m)^\s*private\s+void\s+(LV\d+)\s*\(");
            Require(matches.Count == ExpectedCounts[i],
                PartialFiles[i] + " expected " + ExpectedCounts[i] + " level methods but found " + matches.Count + ".");
            Require(source.Contains("public partial class LV"),
                PartialFiles[i] + " is not part of the LV partial class.");
            total += matches.Count;
        }

        MethodInfo[] methods = typeof(LV).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic);
        int reflectedCount = 0;
        for (int i = 0; i < methods.Length; i++)
        {
            if (Regex.IsMatch(methods[i].Name, @"^LV\d{5}$"))
                reflectedCount++;
        }
        Require(total == 125 && reflectedCount == 125,
            "LV partial split changed the compiled numbered level-method set.");

        Debug.Log("[LVLevelPartialMigration] PASS: 125 level methods preserved across 4 partial source files.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
