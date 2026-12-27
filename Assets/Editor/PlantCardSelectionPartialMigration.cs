using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class PlantCardSelectionPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] SelectionMethods =
    {
        "WantPlaceThis", "AddChoose", "ClearChoose", "ClearChooseOk"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.cs"));
        string selectionSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Selection.cs"));

        Require(mainSource.Contains("public partial class PlantCard : MonoBehaviour") &&
            selectionSource.Contains("public partial class PlantCard"),
            "PlantCard selection partial must retain the original MonoBehaviour identity.");
        Require(mainSource.Contains("private UIPlantCardNC myPlantCard") &&
            mainSource.Contains("public bool isChoosed") &&
            mainSource.Contains("public PlantType CardPlantType") &&
            mainSource.Contains("public ZombieType CardZombieType") &&
            mainSource.Contains("private TextMesh WantSunText") &&
            mainSource.Contains("public SpriteRenderer grayImg") &&
            mainSource.Contains("public SpriteRenderer ImgRenderer"),
            "PlantCard serialized/display state must remain on the original component.");

        MethodInfo[] compiled = typeof(PlantCard).GetMethods(Flags);
        for (int i = 0; i < SelectionMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*public\s+[^\n]*\b" +
                Regex.Escape(SelectionMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "PlantCard.cs still declares selection method " + SelectionMethods[i] + ".");
            int expected = SelectionMethods[i] == "ClearChoose" ? 2 : 1;
            Require(Regex.Matches(selectionSource, pattern).Count == expected,
                "PlantCard.Selection.cs must contain " + expected + " declaration(s) of " + SelectionMethods[i] + ".");

            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == SelectionMethods[i])
                    count++;
            Require(count == expected,
                "Compiled PlantCard must expose " + expected + " declaration(s) of " + SelectionMethods[i] + ".");
        }

        Require(typeof(PlantCard).GetMethod("WantPlaceThis", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(PlantCard).GetMethod("AddChoose", Flags, null, new[] { typeof(UIPlantCardNC) }, null) != null &&
            typeof(PlantCard).GetMethod("ClearChoose", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(PlantCard).GetMethod("ClearChoose", Flags, null, new[] { typeof(bool) }, null) != null &&
            typeof(PlantCard).GetMethod("ClearChooseOk", Flags, null, Type.EmptyTypes, null) != null,
            "PlantCard public selection API or overloads changed.");

        Require(selectionSource.Contains("seedBankContext.CancelAllCardPlacement(cancelSelection: false)") &&
            selectionSource.Contains("seedBankContext.CancelCardSelection()") &&
            selectionSource.Contains("seedBankContext.GetPreviousCard(this)") &&
            selectionSource.Contains("seedBankContext.GetPlantCardInfo(preCard.CardPlantType)") &&
            selectionSource.Contains("seedBankContext.ClearCardChoice(myPlantCard, this)") &&
            selectionSource.Contains("SeedBankSelectionMessageFactory.CreateClientMessage(") &&
            selectionSource.Contains("SeedBankSelectionMessageFactory.CreateHostMessage("),
            "PlantCard selection partial must preserve SeedBank context and host/client message routing.");

        Debug.Log("[PlantCardSelectionPartialMigration] PASS: selection API, card-choice overloads and original PlantCard component identity remain intact.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
