using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class PlantCardInitializationPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] InitializationMethods =
    {
        "InstantiatePlantZombie", "InitForAll", "CardSlotInit", "InitForSky",
        "InitForBelt", "InitForDrop", "OnLVStartAction"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.cs"));
        string initializationSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Initialization.cs"));
        string presentationSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Presentation.cs"));

        Require(mainSource.Contains("public partial class PlantCard : MonoBehaviour") &&
            initializationSource.Contains("public partial class PlantCard"),
            "PlantCard initialization partial must retain the original MonoBehaviour identity.");
        Require(mainSource.Contains("private bool isFromSky") &&
            mainSource.Contains("private float downTargetPosY") &&
            mainSource.Contains("private bool DropNeedDes") &&
            mainSource.Contains("public BoxCollider2D boxCollider") &&
            mainSource.Contains("private TextMesh WantSunText") &&
            mainSource.Contains("public SpriteRenderer ImgRenderer"),
            "Initialization and spawn state must remain on the original PlantCard component.");

        MethodInfo[] compiled = typeof(PlantCard).GetMethods(Flags);
        for (int i = 0; i < InitializationMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private)\s+[^\n]*\b" +
                Regex.Escape(InitializationMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "PlantCard.cs still declares initialization method " + InitializationMethods[i] + ".");
            Require(Regex.Matches(initializationSource, pattern).Count == 1,
                "PlantCard.Initialization.cs must contain one " + InitializationMethods[i] + " declaration.");
            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == InitializationMethods[i])
                    count++;
            Require(count == 1,
                "Compiled PlantCard must expose exactly one " + InitializationMethods[i] + " declaration.");
        }

        Require(initializationSource.Contains("PlantManager.Instance.GetNewPlant(CardPlantType)") &&
            initializationSource.Contains("ZombieManager.Instance.GetNewZombie(CardZombieType)") &&
            initializationSource.Contains("PlayerManager.Instance.AddSunNumUpdateActionListener(CheckState)") &&
            initializationSource.Contains("LVManager.Instance.AddLVStartActionListenr(OnLVStartAction)") &&
            initializationSource.Contains("CheckState()") &&
            initializationSource.Contains("seedBankContext.CancelCardSelection()") &&
            initializationSource.Contains("CancelPlace()") &&
            initializationSource.Contains("StartCoroutine(SkyDown(downTargetPosY))") &&
            initializationSource.Contains("StartCoroutine(Disappear())") &&
            initializationSource.Contains("StartCoroutine(DoJump(isLeft, x))") &&
            presentationSource.Contains("private IEnumerator SkyDown(float downTargetPosY)") &&
            presentationSource.Contains("private IEnumerator Disappear()") &&
            presentationSource.Contains("private IEnumerator DoJump(bool isLeft, float x)"),
            "PlantCard initialization must preserve manager registration, spawn setup and coroutine handoffs.");

        Debug.Log("[PlantCardInitializationPartialMigration] PASS: 7 initialization/level-start declarations and spawn setup remain on the same PlantCard component.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
