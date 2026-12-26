using System;
using System.Collections.Generic;

/// <summary>Pure per-player card-slot distribution rules for normal and PvP level starts.</summary>
public static class CardDistributionService
{
    public static List<int> CalculatePvpCardCounts(
        IList<string> players,
        IList<string> redTeamNames,
        IList<string> blueTeamNames,
        int cardNum)
    {
        int redCount = redTeamNames.Count;
        int blueCount = blueTeamNames.Count;
        int redBase = redCount > 0 ? cardNum / redCount : 0;
        int redExtra = redCount > 0 ? cardNum % redCount : 0;
        int blueBase = blueCount > 0 ? cardNum / blueCount : 0;
        int blueExtra = blueCount > 0 ? cardNum % blueCount : 0;
        bool redAssigned = false;
        bool blueAssigned = false;
        List<int> cardCounts = new List<int>(players.Count);

        foreach (string player in players)
        {
            if (redTeamNames.Contains(player))
            {
                cardCounts.Add(redAssigned ? redBase : redBase + redExtra);
                redAssigned = true;
            }
            else if (blueTeamNames.Contains(player))
            {
                cardCounts.Add(blueAssigned ? blueBase : blueBase + blueExtra);
                blueAssigned = true;
            }
            else
            {
                cardCounts.Add(0);
            }
        }

        return cardCounts;
    }

    public static List<int> CalculateNormalCardCounts(int totalCards, int playerCount)
    {
        if (totalCards < 0)
            throw new ArgumentOutOfRangeException(nameof(totalCards));
        if (playerCount <= 0)
            return new List<int>();

        // Mirrors MyTool.SplitByNumberOfLists: earlier players receive the remainder first.
        int baseCards = totalCards / playerCount;
        int extraCards = totalCards % playerCount;
        List<int> cardCounts = new List<int>(playerCount);
        for (int i = 0; i < playerCount; i++)
            cardCounts.Add(baseCards + (i < extraCards ? 1 : 0));

        return cardCounts;
    }
}
