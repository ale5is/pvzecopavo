using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class CardDistributionServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "Scripts/01_Gameplay/World/LVManager.cs"));
        string managerStartupPath = Path.Combine(Path.GetDirectoryName(managerPath), "LVManager.Startup.cs");
        string managerSource = File.ReadAllText(managerPath) + File.ReadAllText(managerStartupPath);
        Require(managerSource.Contains("CardDistributionService.CalculatePvpCardCounts("),
            "LVManager PvP card allocation no longer delegates to CardDistributionService.");
        Require(managerSource.Contains("CardDistributionService.CalculateNormalCardCounts(cardNum, players.Count)"),
            "LVManager normal card allocation no longer delegates to CardDistributionService.");
        Require(managerSource.Contains("seedBankContext.CardNum = 0;") &&
            managerSource.Contains("players[i] ==") &&
            managerSource.Contains("GameManager.Instance.LocalPlayerSave.playerName"),
            "LVManager must retain local-player slot selection and the existing no-profile fallback.");

        List<int> pvp = CardDistributionService.CalculatePvpCardCounts(
            new[] { "red-a", "red-b", "red-c", "blue-a", "blue-b", "spectator" },
            new[] { "red-a", "red-b", "red-c" },
            new[] { "blue-a", "blue-b" },
            8);
        Require(pvp.SequenceEqual(new[] { 4, 2, 2, 4, 4, 0 }),
            "PvP card distribution changed team split, first-member remainder or outsider handling.");

        List<int> uneven = CardDistributionService.CalculateNormalCardCounts(8, 3);
        List<int> fewerCards = CardDistributionService.CalculateNormalCardCounts(2, 4);
        Require(uneven.SequenceEqual(new[] { 3, 3, 2 }) && fewerCards.SequenceEqual(new[] { 1, 1, 0, 0 }) &&
            CardDistributionService.CalculateNormalCardCounts(0, 2).SequenceEqual(new[] { 0, 0 }) &&
            CardDistributionService.CalculateNormalCardCounts(8, 0).Count == 0,
            "Normal card distribution changed remainder order or empty-input behavior.");

        bool rejectedNegative = false;
        try
        {
            CardDistributionService.CalculateNormalCardCounts(-1, 2);
        }
        catch (ArgumentOutOfRangeException)
        {
            rejectedNegative = true;
        }
        Require(rejectedNegative, "Normal card distribution no longer rejects a negative list capacity.");

        UnityEngine.Debug.Log("[CardDistributionServiceMigration] PASS: PvP team allocation, normal remainder distribution and compatibility facades.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
