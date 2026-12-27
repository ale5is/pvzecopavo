using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class GameManagerProfilePartialMigration
{
    private static readonly string[] ProfileMethods =
    {
        "SaveUserProfile", "TryReadUserProfile", "IsManagedProfileDirectory", "IsCurrentProfileDirectory",
        "GetLegacyWindowsInstallRoot", "MigrateLegacyWindowsStorage", "ResolveSavedProfilePath",
        "Encrypt", "Decrypt", "TrySaveSelectedCard", "TryLoadLastCard", "LoadSave",
        "LoadSaveInternal", "SaveUserInfo", "SaveSAInfo", "IsValidProfileDirectory"
    };

    public static void ValidateCurrentProject()
    {
        string corePath = Path.Combine(Application.dataPath, "Scripts/00_Core");
        string mainSource = File.ReadAllText(Path.Combine(corePath, "GameManager.cs"));
        string profileSource = File.ReadAllText(Path.Combine(corePath, "GameManager.Profile.cs"));

        Require(mainSource.Contains("public partial class GameManager : MonoBehaviour") &&
            profileSource.Contains("public partial class GameManager"),
            "GameManager must remain the same MonoBehaviour split across partial source files.");

        for (int i = 0; i < ProfileMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(ProfileMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "GameManager.cs still declares profile method " + ProfileMethods[i] + ".");
            Require(Regex.Matches(profileSource, declarationPattern).Count == 1,
                "GameManager.Profile.cs must contain exactly one " + ProfileMethods[i] + " declaration.");
        }

        MethodInfo[] methods = typeof(GameManager).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < ProfileMethods.Length; i++)
        {
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == ProfileMethods[i])
                    found++;
            Require(found == 1,
                "Compiled GameManager must expose exactly one " + ProfileMethods[i] + " declaration.");
        }

        Debug.Log("[GameManagerProfilePartialMigration] PASS: 16 profile/persistence facades remain on the same compiled GameManager type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
