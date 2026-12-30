using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class PlantBasePresentationPartialMigration
{
    private static readonly string[] PresentationMethods =
    {
        "ResetColor", "SetAlpha", "SetColor", "SetAllBrightness", "SetSpriteEnable", "SetSprite",
        "SetAnimChange", "WaitAnim", "sss", "ResetAnimationSpeed", "SetAnimSpeed", "SetPaper",
        "StartFlash", "StopFlash", "flash", "SetEyeTex", "PlayAnim", "CloseEyes",
        "GetPooledPlantEffect", "OpenBlackAndWhite", "BrightnessEffect", "BrightnessEffect2"
    };

    public static void ValidateCurrentProject()
    {
        string plantsPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Plants");
        string mainSource = File.ReadAllText(Path.Combine(plantsPath, "PlantBase.cs"));
        string presentationSource = File.ReadAllText(Path.Combine(plantsPath, "PlantBase.Presentation.cs"));

        Require(mainSource.Contains("public abstract partial class PlantBase : MonoBehaviour") &&
            presentationSource.Contains("public abstract partial class PlantBase"),
            "PlantBase must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < PresentationMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(PresentationMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "PlantBase.cs still declares presentation method " + PresentationMethods[i] + ".");
            Require(Regex.Matches(presentationSource, declarationPattern).Count == 1,
                "PlantBase.Presentation.cs must contain exactly one " + PresentationMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(PlantBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);
        for (int i = 0; i < PresentationMethods.Length; i++)
            Require(compiledMethods.Contains(PresentationMethods[i]),
                "Compiled PlantBase is missing presentation method " + PresentationMethods[i] + ".");

        Debug.Log("[PlantBasePresentationPartialMigration] PASS: 22 presentation/animation methods remain on the same compiled PlantBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
