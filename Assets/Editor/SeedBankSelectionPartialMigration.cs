using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SeedBankSelectionPartialMigration
{
    private static readonly string[] SelectionMethods =
    {
        "SaveSelectedCard", "LoadLastCard", "ClickSelect", "CancelSelect", "PlantFailClearCD",
        "ChangeCard", "AddCards", "GetSelectedCardId", "SendSelect", "AddCard", "SpawnCardSlot", "ClearCardSlot",
        "AllCancelPlace", "ChooseCard", "GetPreCard", "ClearChoose", "AllNoSunPlace",
        "GetPlantNc", "GetZombieNc", "ClearCD", "StartAllCD", "ClearAllCD"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.cs"));
        string selectionSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.Selection.cs"));

        Require(mainSource.Contains("public partial class SeedBank : MonoBehaviour") &&
            selectionSource.Contains("public partial class SeedBank"),
            "SeedBank must retain the same MonoBehaviour identity across its partial source files.");

        MethodInfo[] methods = typeof(SeedBank).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < SelectionMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(SelectionMethods[i]) + @"\s*\(";
            int expectedDeclarations = SelectionMethods[i] == "ClearChoose" ? 2 : 1;
            Require(!Regex.IsMatch(mainSource, pattern),
                "SeedBank.cs still declares selection method " + SelectionMethods[i] + ".");
            Require(Regex.Matches(selectionSource, pattern).Count == expectedDeclarations,
                "SeedBank.Selection.cs must contain " + expectedDeclarations + " " + SelectionMethods[i] + " declarations.");

            int compiledCount = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == SelectionMethods[i])
                    compiledCount++;
            Require(compiledCount == expectedDeclarations,
                "Compiled SeedBank must expose " + expectedDeclarations + " " + SelectionMethods[i] + " declarations.");
        }

        Require(mainSource.Contains("private List<PlantCard> slotList = new List<PlantCard>();") &&
            mainSource.Contains("ISeedBankPersistenceContext.LoadLastCard() => LoadLastCard();"),
            "SeedBank must retain serialized/runtime card state and its existing context-interface bridges.");

        Require(selectionSource.Contains("SeedBankSelectionPersistenceService.Capture(slotList, LastSelectCard)") &&
            selectionSource.Contains("SeedBankSelectionPersistenceService.Restore(") &&
            selectionSource.Contains("SeedBankCardSelectionService.FindFirstAvailableIndex(slotList)") &&
            selectionSource.Contains("SeedBankCardSlotAllocationService.FindFirstEmptySlot(slotList)"),
            "Selection partial must preserve existing selection, persistence and slot-allocation services.");

        Debug.Log("[SeedBankSelectionPartialMigration] PASS: 23 card-selection/inventory declarations remain on the same compiled SeedBank type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
