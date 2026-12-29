using System;
using System.Reflection;
using UnityEngine;

public static class BattlePlayerListCardAuthorityPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "CanUsePlayerPreview", "ResolveSelectedCardInfo", "SelectCard", "CanUsePlantCard",
        "CanUseZombieCard", "CancelCard", "IsLocalHostPlayer", "UpdateCardCD"
    };

    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "BattlePlayerList.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "BattlePlayerList.CardAuthority.cs"));
        string presentation = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "BattlePlayerList.Presentation.cs"));
        const string declaration = "public partial class BattlePlayerList : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration) && presentation.Contains(declaration), "Card authority must remain on the original BattlePlayerList MonoBehaviour.");

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        MethodInfo[] methods = typeof(BattlePlayerList).GetMethods(flags);
        int count = 0;
        foreach (MethodInfo method in methods)
        {
            if (Array.IndexOf(MethodNames, method.Name) < 0) continue;
            count++;
            bool expectedPublic = method.Name == "SelectCard" || method.Name == "CanUsePlantCard" || method.Name == "CanUseZombieCard" || method.Name == "CancelCard" || method.Name == "UpdateCardCD";
            bool expectedStatic = method.Name == "ResolveSelectedCardInfo";
            Type expectedReturn = method.Name == "ResolveSelectedCardInfo" ? typeof(UIPlantCardNC) :
                method.Name == "CanUsePlayerPreview" || method.Name == "CanUsePlantCard" || method.Name == "CanUseZombieCard" || method.Name == "IsLocalHostPlayer" ? typeof(bool) : typeof(void);
            Require(method.IsPublic == expectedPublic && method.IsStatic == expectedStatic && method.ReturnType == expectedReturn,
                method.Name + " must preserve its original visibility, static flag and return type.");
        }
        Require(count == MethodNames.Length, "All eight card-selection/authority methods must remain compiled on BattlePlayerList.");
        foreach (string name in MethodNames)
            Require(partial.Contains(name + "("), name + " must be declared in the card authority partial.");
        Require(!System.Text.RegularExpressions.Regex.IsMatch(main, @"(?m)^\s*(?:public|private)\s+(?:static\s+)?[\w<>\[\],?. ]+\s+(?:CanUsePlayerPreview|ResolveSelectedCardInfo|SelectCard|CanUsePlantCard|CanUseZombieCard|CancelCard|IsLocalHostPlayer|UpdateCardCD)\s*\("),
            "Card authority/selection methods must not remain declared in BattlePlayerList.cs.");

        string select = ExtractMethod(partial, "public void SelectCard(");
        string plant = ExtractMethod(partial, "public bool CanUsePlantCard(");
        string zombie = ExtractMethod(partial, "public bool CanUseZombieCard(");
        string cancel = ExtractMethod(partial, "public void CancelCard(");
        string updateCooldown = ExtractMethod(partial, "public void UpdateCardCD(");
        string localHost = ExtractMethod(partial, "private bool IsLocalHostPlayer(");
        Require(select.Contains("GetPlayerShow(") && select.Contains("show.SeedBank.ChooseCard(") && select.Contains("SeedBankSelectionMessageFactory.CreateHostMessage(") && select.Contains("OnlineNetworkServer.Instance.SelectCard("),
            "Card selection must preserve the same SeedBank UI update and host-origin message factory path.");
        Require(plant.Contains("show.SeedBank.CanUsePlantCard(cardId, plantType, isImitater)"), "Plant authority must delegate to the selected remote SeedBank card slot.");
        Require(zombie.Contains("show.SeedBank.CanUseZombieCard(cardId, zombieType)"), "Zombie authority must delegate to the selected remote SeedBank card slot.");
        Require(cancel.Contains("show.SeedBank.ClearChoose(") && cancel.Contains("SeedBankSelectionMessageFactory.CreateHostMessage("),
            "Card cancellation must preserve local UI clear and host-origin cancellation broadcast.");
        Require(updateCooldown.Contains("show.SeedBank.UpdateCD(") && updateCooldown.Contains("cardID,") && updateCooldown.Contains("isOk"),
            "Cooldown updates must remain delegated to the remote SeedBank slot.");
        Require(localHost.Contains("GameManager.Instance.isServer") && localHost.Contains("LocalPlayerSave.playerName"),
            "Only the local server host may emit host-origin selection messages.");
        Require(presentation.Contains("CanUsePlayerPreview("), "Presentation previews must continue using the extracted team/owner preview guard.");
        Require(main.Contains("private void Awake(") && main.Contains("private void OnDestroy(") && main.Contains("private PlayerShow GetPlayerShow(") && main.Contains("public PlayerShow HostShow"),
            "BattlePlayerList lifecycle, identity resolution and serialized roster fields must remain on the original component.");

        Debug.Log("[BattlePlayerListCardAuthorityPartialMigration] PASS: eight card selection/authority methods moved to a partial; host-only broadcast, remote SeedBank guards and preview policy remain intact.");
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
