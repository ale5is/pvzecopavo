using System;
using System.Reflection;
using UnityEngine;

public static class OnlineSeedBankCardAuthorityPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "UpdateCD", "CanUsePlantCard", "CanUseZombieCard", "ClearCD"
    };

    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineSeedBank.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineSeedBank.AuthoritativeCards.cs"));
        string selection = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineSeedBank.CardSelection.cs"));
        const string declaration = "public partial class OnlineSeedBank : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration), "Card authority methods must remain on the original OnlineSeedBank MonoBehaviour.");

        MethodInfo[] methods = typeof(OnlineSeedBank).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        int count = 0;
        foreach (MethodInfo method in methods)
        {
            if (Array.IndexOf(MethodNames, method.Name) < 0) continue;
            count++;
            Require(method.IsPublic && !method.IsStatic, method.Name + " must preserve its public instance API.");
            Require(method.ReturnType == (method.Name == "UpdateCD" ? typeof(void) : method.Name == "CanUsePlantCard" || method.Name == "CanUseZombieCard" || method.Name == "ClearCD" ? typeof(bool) : typeof(void)),
                method.Name + " must preserve its return type.");
        }
        Require(count == MethodNames.Length, "All four online card authority/cooldown methods must remain compiled on OnlineSeedBank.");
        foreach (string name in MethodNames)
        {
            Require(partial.Contains(name + "("), name + " must be declared in the authoritative cards partial.");
            Require(!System.Text.RegularExpressions.Regex.IsMatch(main, @"(?m)^\s*public\s+(?:bool|void)\s+" + name + @"\s*\("), name + " must not remain declared in the main source file.");
        }

        string update = ExtractMethod(partial, "public void UpdateCD(");
        string plant = ExtractMethod(partial, "public bool CanUsePlantCard(");
        string zombie = ExtractMethod(partial, "public bool CanUseZombieCard(");
        string clear = ExtractMethod(partial, "public bool ClearCD(");
        Require(update.Contains("localCardToOnlineSlot.TryGetValue(") && update.Contains("card.CDEnter()") && update.Contains("card.currTimeForCd = 0f"),
            "Cooldown updates must continue resolving host slots from the authenticated sender's local card ID.");
        foreach (string token in new[] { "localCardId < 0", "localCardToOnlineSlot.TryGetValue(", "card.isChoosed", "card.CanPlace", "card.currTimeForCd <= 0f" })
        {
            Require(plant.Contains(token), "Plant card authority is missing guard: " + token);
            Require(zombie.Contains(token), "Zombie card authority is missing guard: " + token);
        }
        Require(plant.Contains("card.CardPlantType == plantType") && plant.Contains("card.isImitater == isImitater"),
            "Plant card validation must preserve exact type and imitater matching.");
        Require(zombie.Contains("card.CardZombieType == zombieType"), "Zombie card validation must preserve exact type matching.");
        Require(clear.Contains("card.CardPlantType == type") && clear.Contains("card.currTimeForCd = 0f") && clear.Contains("return false"),
            "Host cooldown clearing must keep its type-specific success/failure behavior.");
        Require(main.Contains("private void Awake(") && selection.Contains("public void ChooseCard(") && selection.Contains("public void ClearChoose("),
            "OnlineSeedBank lifecycle and card selection mutations must remain on the original component.");

        Debug.Log("[OnlineSeedBankCardAuthorityPartialMigration] PASS: four public card authority/cooldown methods moved to a partial; slot mapping, selected state, type/imitater, CanPlace and cooldown guards remain intact.");
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing method: " + signature);
        int opening = source.IndexOf('{', start);
        int depth = 0;
        for (int index = opening; index < source.Length; index++)
        {
            if (source[index] == '{') depth++;
            else if (source[index] == '}' && --depth == 0) return source.Substring(start, index - start + 1);
        }
        throw new InvalidOperationException("Unclosed method: " + signature);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
