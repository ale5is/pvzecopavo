using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SeedBankPresentationPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] PresentationMethods =
    {
        "RegisterCardAnimation", "UnregisterCardAnimation", "ClearCardAnimations",
        "UpdateSeedBankType", "UpdateSunNum", "UpdateMoonNum", "StartMove", "StartMoveBack", "DoMove"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.cs"));
        string presentationSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.Presentation.cs"));

        Require(mainSource.Contains("public partial class SeedBank : MonoBehaviour") &&
            presentationSource.Contains("public partial class SeedBank"),
            "SeedBank presentation partial must retain the original MonoBehaviour identity.");
        Require(mainSource.Contains("public List<UIPlantCardAnimation> uICardAnims") &&
            mainSource.Contains("private SpriteRenderer seedBank") &&
            mainSource.Contains("public GameObject MoonBank") &&
            mainSource.Contains("private ISeedBankAuxiliaryPresentation AuxiliaryPresentation") &&
            mainSource.Contains("private ISeedBankResourcePresentation ResourcePresentation") &&
            mainSource.Contains("private ISeedBankCardSelectionPresentation CardSelectionPresentation"),
            "Presentation state and serialized fields must remain on the original SeedBank component.");

        MethodInfo[] compiled = typeof(SeedBank).GetMethods(Flags);
        for (int i = 0; i < PresentationMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(PresentationMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SeedBank.cs still declares presentation method " + PresentationMethods[i] + ".");
            Require(Regex.Matches(presentationSource, pattern).Count == 1,
                "SeedBank.Presentation.cs must contain one " + PresentationMethods[i] + " declaration.");

            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == PresentationMethods[i])
                    count++;
            Require(count == 1,
                "Compiled SeedBank must expose exactly one " + PresentationMethods[i] + " declaration.");
        }

        Require(typeof(SeedBank).GetMethod("DoMove", Flags, null, new[] { typeof(float) }, null)?.ReturnType == typeof(IEnumerator) &&
            typeof(SeedBank).GetMethod("StartMove", Flags, null, new[] { typeof(SeedBankType) }, null) != null &&
            typeof(SeedBank).GetMethod("StartMoveBack", Flags, null, new[] { typeof(bool) }, null) != null,
            "SeedBank movement coroutine or public entry points changed.");

        InterfaceMapping animationMap = typeof(SeedBank).GetInterfaceMap(typeof(ISeedBankCardAnimationRegistry));
        ValidateInterfaceTarget(animationMap, "RegisterCardAnimation");
        ValidateInterfaceTarget(animationMap, "UnregisterCardAnimation");

        Require(presentationSource.Contains("CardSelectionPresentation.RegisterAnimation(") &&
            presentationSource.Contains("CardSelectionPresentation.UnregisterAnimation(") &&
            presentationSource.Contains("CardSelectionPresentation.ClearAnimations(") &&
            presentationSource.Contains("ResourcePresentation?.SetSunAmount(sunNum)") &&
            presentationSource.Contains("ResourcePresentation?.SetMoonAmount(moonNum)") &&
            presentationSource.Contains("AuxiliaryPresentation.StartConveyorMove()") &&
            presentationSource.Contains("AuxiliaryPresentation.StartConveyorMoveBack(fade)") &&
            presentationSource.Contains("AuxiliaryPresentation.StartSlotMachineMove()") &&
            presentationSource.Contains("AuxiliaryPresentation.StartSlotMachineMoveBack(fade)") &&
            presentationSource.Contains("StartCoroutine(RainCardSpawner())") &&
            presentationSource.Contains("StartCoroutine(DoMove(5.1f))") &&
            presentationSource.Contains("StartCoroutine(DoMove(6.8f))"),
            "Presentation partial must preserve animation/resource/auxiliary delegation and movement sequencing.");

        Debug.Log("[SeedBankPresentationPartialMigration] PASS: 9 presentation/movement declarations and animation registry interface remain on the same compiled SeedBank type.");
    }

    private static void ValidateInterfaceTarget(InterfaceMapping mapping, string methodName)
    {
        int matches = 0;
        for (int i = 0; i < mapping.InterfaceMethods.Length; i++)
        {
            if (mapping.InterfaceMethods[i].Name != methodName)
                continue;
            if (mapping.TargetMethods[i] == null || mapping.TargetMethods[i].DeclaringType != typeof(SeedBank))
                throw new InvalidOperationException("SeedBank animation registry target changed for " + methodName + ".");
            matches++;
        }
        Require(matches == 1, "SeedBank animation registry must map exactly one " + methodName + " target.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
