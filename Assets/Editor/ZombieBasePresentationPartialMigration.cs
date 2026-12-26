using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class ZombieBasePresentationPartialMigration
{
    private static readonly string[] PresentationMethods =
    {
        "ResetAnimationSpeed", "ResetColor", "SetAnimatorChange", "SetAllColor", "SetAlpha",
        "SetAllBrightness", "BrightnessEffect", "DoorBrightnessEffect", "AnimFailSound",
        "GetEquipSprite", "FrameChangeEvent", "OnBurnEvent", "OnAttackEvent", "SpriteChangeEvent",
        "CurrGridChangeEvent", "InWaterChangeEvent", "OutInWaterEvent", "ChangeFacingEvent",
        "SpecialAnimEvent1", "SpecialAnimEvent2", "SpecialAnimEvent3", "SpecialAnimEvent4",
        "SpecialAnimEvent5", "SpecialAnimEvent6"
    };

    public static void ValidateCurrentProject()
    {
        string zombiesPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Zombies");
        string mainSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.cs"));
        string presentationSource = File.ReadAllText(Path.Combine(zombiesPath, "ZombieBase.Presentation.cs"));

        Require(mainSource.Contains("public abstract partial class ZombieBase : MonoBehaviour") &&
            presentationSource.Contains("public abstract partial class ZombieBase"),
            "ZombieBase must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < PresentationMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(PresentationMethods[i]) + @"\s*\(";
            int expected = PresentationMethods[i] == "SpriteChangeEvent" ? 2 : 1;
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "ZombieBase.cs still declares presentation method " + PresentationMethods[i] + ".");
            Require(Regex.Matches(presentationSource, declarationPattern).Count == expected,
                "ZombieBase.Presentation.cs must contain exactly " + expected + " " + PresentationMethods[i] + " declarations.");
        }

        MethodInfo[] methods = typeof(ZombieBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < PresentationMethods.Length; i++)
        {
            int expected = PresentationMethods[i] == "SpriteChangeEvent" ? 2 : 1;
            int found = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == PresentationMethods[i])
                    found++;
            Require(found == expected,
                "Compiled ZombieBase has " + found + " " + PresentationMethods[i] + " overloads; expected " + expected + ".");
        }

        Debug.Log("[ZombieBasePresentationPartialMigration] PASS: 25 presentation/animation declarations remain on the same compiled ZombieBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
