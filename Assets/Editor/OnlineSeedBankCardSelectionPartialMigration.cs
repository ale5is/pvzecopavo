using System;
using System.Reflection;
using UnityEngine;

public static class OnlineSeedBankCardSelectionPartialMigration
{
    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineSeedBank.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineSeedBank.CardSelection.cs"));
        string authority = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineSeedBank.AuthoritativeCards.cs"));
        const string declaration = "public partial class OnlineSeedBank : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration) && authority.Contains(declaration), "Card selection and authority must remain on the original OnlineSeedBank component.");

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        MethodInfo[] methods = typeof(OnlineSeedBank).GetMethods(flags);
        int count = 0;
        foreach (MethodInfo method in methods)
        {
            if (method.Name == "SpawnCardSlot" || method.Name == "ClearCardSlot" || method.Name == "ChooseCard" || method.Name == "ClearChoose")
            {
                count++;
                Require(method.IsPublic && method.ReturnType == typeof(void), method.Name + " must preserve its public void API.");
            }
            else if (method.Name == "UpdateSeedBankSize")
            {
                count++;
                Require(method.IsPrivate && method.ReturnType == typeof(void), "UpdateSeedBankSize must remain private.");
            }
        }
        Require(count == 6, "The five selection/slot method names and two ChooseCard overloads must remain compiled (six methods total).");
        Require(typeof(OnlineSeedBank).GetMethod("ChooseCard", flags, null, new[] { typeof(UIPlantCardNC), typeof(bool) }, null) != null &&
                typeof(OnlineSeedBank).GetMethod("ChooseCard", flags, null, new[] { typeof(UIPlantCardNC), typeof(bool), typeof(int) }, null) != null,
            "Both public ChooseCard overloads must retain their exact parameter signatures.");

        foreach (string name in new[] { "SpawnCardSlot", "ClearCardSlot", "ChooseCard", "ClearChoose" })
            Require(partial.Contains("public void " + name + "("), name + " must be declared in the card selection partial.");
        Require(partial.Contains("private void UpdateSeedBankSize("), "UpdateSeedBankSize must be declared in the card selection partial.");
        Require(!System.Text.RegularExpressions.Regex.IsMatch(main, @"(?m)^\s*public\s+void\s+(?:SpawnCardSlot|ClearCardSlot|ChooseCard|ClearChoose)\s*\("),
            "Card selection methods must not remain in the main OnlineSeedBank source.");
        Require(!main.Contains("private void UpdateSeedBankSize("), "UpdateSeedBankSize must not remain in the main source.");

        Require(main.Contains("private void ResolveView(") && main.Contains("private void Awake(") && main.Contains("private bool EnsureInitialized(") &&
                main.Contains("public Transform group") && main.Contains("public PlayerShow OwnerShow;") &&
                main.Contains("private List<UIPlantCard> slotList") && main.Contains("localCardToOnlineSlot"),
            "View resolution, lifecycle, serialized owner/group compatibility and slot state must remain on the original component.");
        string spawn = ExtractMethod(partial, "public void SpawnCardSlot(");
        string choose = ExtractMethod(partial, "public void ChooseCard(\n" +
            "        UIPlantCardNC nC,\n" +
            "        bool needAnim,\n" +
            "        int localCardId)");
        string clear = ExtractMethod(partial, "public void ClearChoose(");
        Require(spawn.Contains("EnsureInitialized()") && spawn.Contains("Object.Instantiate(") && spawn.Contains("component.transform.SetParent("),
            "Slot creation must preserve initialization, prefab instantiation and parent assignment.");
        Require(choose.Contains("localCardToOnlineSlot[") && choose.Contains("selectedCard.isChoosed = true") && choose.Contains("nC.IsChoosed = true"),
            "Card selection must preserve local-to-online mapping and selected-state mutations.");
        Require(choose.Contains("OwnerShow.transform.position") && choose.Contains("PoolManager.Instance.GetObj("),
            "Card selection animation must preserve the owner target and pool path.");
        Require(clear.Contains("localCardToOnlineSlot.Remove") && clear.Contains("uIPlantCard.ClearChoose("),
            "Card clearing must preserve slot-map removal and selected-card cleanup.");

        Debug.Log("[OnlineSeedBankCardSelectionPartialMigration] PASS: six slot/selection methods moved to a partial; exact public overloads, local-slot mapping, OwnerShow animation and original component state remain intact.");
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
