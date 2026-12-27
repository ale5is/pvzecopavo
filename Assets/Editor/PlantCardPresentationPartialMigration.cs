using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class PlantCardPresentationPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] PresentationMethods = { "SkyDown", "Disappear", "DoJump" };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.cs"));
        string initializationSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Initialization.cs"));
        string presentationSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Presentation.cs"));

        Require(mainSource.Contains("public partial class PlantCard : MonoBehaviour") &&
            presentationSource.Contains("public partial class PlantCard"),
            "PlantCard presentation partial must retain the original MonoBehaviour identity.");

        MethodInfo[] compiled = typeof(PlantCard).GetMethods(Flags);
        for (int i = 0; i < PresentationMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*private\s+[^\n]*\b" +
                Regex.Escape(PresentationMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "PlantCard.cs still declares presentation coroutine " + PresentationMethods[i] + ".");
            Require(Regex.Matches(presentationSource, pattern).Count == 1,
                "PlantCard.Presentation.cs must contain one " + PresentationMethods[i] + " coroutine.");
            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == PresentationMethods[i])
                    count++;
            Require(count == 1, "Compiled PlantCard must expose exactly one " + PresentationMethods[i] + " coroutine.");
        }

        Require(typeof(PlantCard).GetMethod("SkyDown", Flags, null, new[] { typeof(float) }, null)?.ReturnType == typeof(IEnumerator) &&
            typeof(PlantCard).GetMethod("Disappear", Flags, null, Type.EmptyTypes, null)?.ReturnType == typeof(IEnumerator) &&
            typeof(PlantCard).GetMethod("DoJump", Flags, null, new[] { typeof(bool), typeof(float) }, null)?.ReturnType == typeof(IEnumerator),
            "PlantCard presentation coroutine signatures changed.");

        Require(mainSource.Contains("public bool WantPlace") &&
            mainSource.Contains("public SpriteRenderer ImgRenderer") &&
            mainSource.Contains("public BoxCollider2D boxCollider") &&
            initializationSource.Contains("StartCoroutine(SkyDown(downTargetPosY))") &&
            initializationSource.Contains("StartCoroutine(Disappear())") &&
            initializationSource.Contains("StartCoroutine(DoJump(isLeft, x))") &&
            presentationSource.Contains("yield return new WaitForSeconds(15f)") &&
            presentationSource.Contains("DropNeedDes = true") &&
            presentationSource.Contains("ZombieManager.Instance.OutGround(") &&
            presentationSource.Contains("seedBankContext.RemoveDropCard(this)") &&
            presentationSource.Contains("boxCollider.enabled = false") &&
            presentationSource.Contains("boxCollider.enabled = true") &&
            presentationSource.Contains("Time.timeScale > 0f"),
            "Presentation coroutines must preserve spawn timing, fade/expiry and jump/collider behavior.");

        Debug.Log("[PlantCardPresentationPartialMigration] PASS: 3 spawn/expiry/jump coroutines and their initialization handoffs remain on the same PlantCard type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
