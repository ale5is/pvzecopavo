using System;
using System.Reflection;
using UnityEngine;

public static class PlayerManagerResourcesPartialMigration
{
    private static readonly string[] PublicMethods = { "BindSeedBankResourcePresentation", "UnbindSeedBankResourcePresentation", "BindSeedBankCardInventoryContext", "UnbindSeedBankCardInventoryContext", "ReadSave", "GetSunNum", "AddSunNum", "SetSunNum", "ClientUpdateSunNum", "ClearCardUpdateEvent", "ResetSunNum", "ClearMoney", "AddSunNumUpdateActionListener", "LvReset" };
    private static readonly string[] PrivateMethods = { "SetMoney" };
    private static readonly string[] Properties = { "sunNum", "moonNum", "sunNumTeam", "moonNumTeam", "sunInfinite", "money", "SunNum", "MoonNum", "SunNumTeam", "MoonNumTeam", "Money", "SunInfinite", "SeedBankCardInventoryContext" };

    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "PlayerManager.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "PlayerManager.Resources.cs"));
        const string declaration = "public partial class PlayerManager : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration), "Resource APIs must remain on the original PlayerManager MonoBehaviour.");
        Require(main.Contains("private readonly PlayerResourceLedger resourceLedger") && main.Contains("private UnityAction SunNumUpdateAction") &&
                main.Contains("[System.NonSerialized] private ISeedBankResourcePresentation seedBankResourcePresentation") &&
                main.Contains("[System.NonSerialized] private ISeedBankCardInventoryContext seedBankCardInventoryContext"),
            "Ledger, listeners and nonserialized context fields must remain on the original PlayerManager component.");
        Require(main.Contains("private void Awake(") && main.Contains("private void OnDestroy(") && main.Contains("public bool EnableCreate"),
            "Unity lifecycle and creative-mode API must remain on the main PlayerManager component.");

        BindingFlags declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        int count = 0;
        MethodInfo[] methods = typeof(PlayerManager).GetMethods(declared);
        foreach (MethodInfo method in methods)
        {
            if (Array.IndexOf(PublicMethods, method.Name) >= 0)
            {
                count++;
                Require(method.IsPublic && !method.IsStatic, method.Name + " must preserve its public instance API.");
                continue;
            }
            if (Array.IndexOf(PrivateMethods, method.Name) >= 0)
            {
                count++;
                Require(method.IsPrivate && !method.IsStatic, method.Name + " must preserve its private instance signature.");
            }
        }
        Require(count == PublicMethods.Length + PrivateMethods.Length, "All fifteen resource/context methods must remain compiled on PlayerManager.");
        foreach (string name in PublicMethods)
            Require(partial.Contains("public " + (name == "GetSunNum" ? "float " : "void ") + name + "("), name + " must be declared in PlayerManager.Resources.cs.");
        Require(partial.Contains("private void SetMoney("), "SetMoney must remain a private helper in the resource partial.");
        foreach (string name in Properties)
        {
            PropertyInfo property = typeof(PlayerManager).GetProperty(name, declared);
            Require(property != null, "PlayerManager resource property is missing from the compiled partial type: " + name);
        }
        foreach (string name in PublicMethods)
            Require(!System.Text.RegularExpressions.Regex.IsMatch(main, @"(?m)^\s*public\s+(?:float|void)\s+" + name + @"\s*\("), name + " must not remain declared in PlayerManager.cs.");

        Require(main.Contains("PlayerResourceLedger") && partial.Contains("resourceLedger.GetRawResource") &&
                partial.Contains("seedBankResourcePresentation?.SetSunAmount") &&
                partial.Contains("seedBankResourcePresentation?.SetMoonAmount") && partial.Contains("OnlineNetworkServer.Instance.UpdateSunNum"),
            "Resource storage, HUD presentation and server replication must preserve the original facade behavior.");
        Debug.Log("[PlayerManagerResourcesPartialMigration] PASS: 28 resource properties/methods moved to a partial; ledger, public API, lifecycle, HUD and network replication remain on the original PlayerManager.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
